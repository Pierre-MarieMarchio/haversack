---
type: feature
title: Fichiers
description: Comment ce projet stocke les fichiers que ses utilisateurs envoient, les contrôle avant que quiconque les lise, et les sert en retour.
---

# Fichiers

Comment ce projet stocke les fichiers que ses utilisateurs envoient, les contrôle avant que quiconque les lise, et les
sert en retour.

## Ce que cela apporte

Un appelant connecté enregistre un fichier sous une catégorie, dépose ses octets, et le relit une fois le fichier
inspecté. Les octets vivent dans un bucket compatible S3 ou un répertoire ; les lignes qui les décrivent vivent dans
le schéma `files`. Chaque fichier a un propriétaire, et le fichier d'un autre appelant répond `404` exactement comme
un fichier absent. Une feature qui a besoin d'un fichier stocke son `id`.

Un fichier passe par quatre états, et un client doit tous les traiter :

| `status` | Sens |
|---|---|
| `pending` | enregistré, une clé d'objet réservée, pas encore d'octets |
| `deposited` | les octets sont arrivés et correspondent à la déclaration ; pas inspecté, pas lisible |
| `available` | inspecté et accepté : le seul état dont le contenu peut être lu |
| `quarantined` | inspecté et refusé ; définitif |

## Catégories et visibilité

Une catégorie, déclarée sous `Files:Categories`, décide de tout pour un fichier : les types de média permis, la plus
grande taille, les modes d'envoi, si le contenu est analysé et si ses premiers octets doivent correspondre au type
déclaré, qui peut le lire, et le quota. Un fichier garde la catégorie sous laquelle il a été enregistré. Ce projet en
déclare deux :

| Catégorie | Types | Taille maximale | Visibilité |
|---|---|---|---|
| `document` | PDF, CSV, texte brut | 50 Mio | `Private` |
| `image` | PNG, JPEG, WebP | 10 Mio | `Authenticated` |

`Private` ne laisse que le propriétaire lire le contenu. `Authenticated` laisse tout appelant connecté lire le contenu
d'un fichier disponible par son identifiant, la forme d'un avatar : l'identifiant agit alors comme un droit d'accès,
donc garder les fichiers confidentiels hors d'une telle catégorie. Les métadonnées, les tags et la suppression
restent au propriétaire dans les deux cas. Un fichier dont la catégorie a été retirée de la configuration reste
lisible par son propriétaire et est traité comme `Private`.

## Envoyer : directement ou par l'API

Le réglage `UploadModes` d'une catégorie permet une voie ou les deux.

**Directement sur le store** (`Direct`, S3 seulement), donc aucun octet ne passe par l'API :

1. `POST /api/v1/files` avec les métadonnées : `category`, `name`, `declaredMediaType`, `sizeInBytes` et `checksum`
   (SHA-256 en hexadécimal). La réponse porte l'`id` du fichier et une autorisation d'envoi : une `url` signée, sa
   `method`, les `requiredHeaders` à renvoyer sans changement, et `expiresAt`, `Files:UploadWindow` (30 minutes) après
   la requête. Envoyer une `Idempotency-Key` : une nouvelle tentative qui n'en a pas crée un deuxième fichier.
2. Envoyer les octets à l'URL de l'autorisation. La signature couvre le type, la longueur et l'empreinte, donc le
   store refuse tout autre contenu.
3. Lire l'`ETag` du fichier, par `GET` ou `HEAD` sur `/api/v1/files/{fileId}` : la réponse d'enregistrement n'en porte
   pas. Puis `POST /api/v1/files/{fileId}/confirm` avec cet `ETag` dans `If-Match`
   ([ETag et If-Match](../architecture/api-http.md#etag-et-if-match)). L'API demande au store ce qu'il détient et ne
   passe le fichier à `deposited` que si cela correspond à la déclaration.

**Par l'API** (`Api`) : une requête `multipart/form-data` à `POST /api/v1/files/uploads` avec `category`, exactement
une partie nommée `file` et un `name` facultatif, jusqu'à `Files:ApiUploadMaxBytes` (10 Mio par défaut). L'API calcule
l'empreinte, enregistre, stocke et confirme, et répond `201` avec le fichier `deposited`. Une requête sans partie
nommée `file`, ou avec deux, répond `400` sur le champ `file` ; une partie fichier envoyée sous un autre nom est
ignorée, donc elle compte pour aucune. Cette route n'est pas idempotente : un envoi réessayé crée un deuxième fichier.

Un nom est un libellé, jamais un chemin : les séparateurs, les caractères de contrôle et de format (comme l'inversion
de droite à gauche qui déguise une extension, ou les caractères d'étiquette au-delà du plan de base), les surrogates
isolés et les noms de périphérique réservés sont refusés, et de même un nom qui commence par une espace ou qui finit
par une espace ou un point. La clé d'objet est générée à part. Les noms, les clés et les types de média sont refusés
sur le caractère, jamais nettoyés : une valeur nettoyée reste une valeur que l'appelant a choisie, réécrite par une
règle qu'il peut étudier. Ces règles gardent ce qui entre, pas ce qui est stocké : un fichier enregistré avant le
durcissement d'une règle se charge toujours sous son nom et avec ses tags, même au-delà du plafond actuel de
`StoredFile.MaxTags`, qu'un changement de ses tags applique toujours.

## Télécharger

`GET /api/v1/files/{fileId}/content` répond `302` vers une URL signée qui dure `Files:DownloadWindow` (5 minutes),
donc un `<img>` ou `curl -L` la suit sans code client. Cette URL est un droit au porteur : la réponse est
`Cache-Control: no-store`, et l'URL ne doit être ni journalisée ni partagée. Avec le store `FileSystem`, la même
requête répond `200` avec les octets en pièce jointe. Un contenu encore sans verdict est `409`
`storedFile.notAvailable` ; un contenu refusé est `409` `storedFile.quarantined`.

## Stockage

| `Files:Storage:Provider` | Envois directs | Téléchargement | Pour |
|---|---|---|---|
| `S3` (par défaut) | autorisations signées | `302` vers une URL signée | AWS S3, SeaweedFS, un autre store qui remplit la condition ci-dessous |
| `FileSystem` | refusés (`409` `storedFile.directUploadUnavailable`) | `200`, transmis en flux par l'API | un seul hôte, un disque monté |

Un store compatible S3 ne sert ce module que s'il vérifie avec les octets le `x-amz-checksum-sha256` que porte un PUT
présigné, et renvoie cette somme de contrôle sur un HEAD qui la demande ; sinon la confirmation ne peut pas lire
l'empreinte du store et refuse tout envoi. AWS S3 définit ce comportement, et SeaweedFS est testé dessus
(`SignedGrantTests`, `StoredObjectTests`). Un autre store, MinIO ou R2 par exemple, est compatible une fois que ces
deux suites passent contre lui.

Un fournisseur s'enregistre en une seule méthode à côté de ses adaptateurs, `AddS3FileStore` ou
`AddFileSystemFileStore` dans `src/Infrastructure/H.Infrastructure.Storage/Features/Files/Adapters/Providers/`, et
`StorageModule` y fait correspondre `Files:Storage:Provider` ; un autre nom arrête l'application au démarrage. Chaque
méthode enregistre aussi ce que son store sait faire : un store qui ne peut pas signer fait refuser à l'application de
démarrer sur une catégorie qui ne permet que les envois directs, quel que soit le nom du store
(`FilesCategoriesValidatorTests`).

En local, Compose lance SeaweedFS sous le nom `objectstore`, joint par l'API à `objectstore:9000` et par un navigateur
à `localhost:9000` ; `Files:Storage:S3:PublicEndpoint` est le nom signé dans chaque URL. Le bucket, ou le répertoire
racine, appartient à cette feature seule : le balayage des orphelins supprime tout ce qu'aucune ligne ne référence.
Laisser vide la paire de clés S3 en production pour que le SDK résolve un rôle d'instance, et ne jamais permettre de
lectures anonymes sur le bucket.

Une clé d'objet est `t0/<yyyyMM>/<128 random bits in hex>`, créée une seule fois et stockée sur la ligne, jamais une
formule sur l'identifiant du fichier, qui est ordonné et devinable. La tranche du mois garde ordonné le parcours du
balayage des orphelins, et `t0` est une partition réservée. Un envoi porte son SHA-256 et sa longueur déclarés, et le
store garde l'objet entier ou rien ; le store du système de fichiers calcule l'empreinte en écrivant et ne publie que
ce qui correspond. Une autorisation est un droit au porteur étroit : signée pour l'hôte qu'utilise le client
(`Files:Storage:S3:PublicEndpoint`), pour exactement les octets déclarés, avec tous les en-têtes signés, et pas plus
longtemps que `Files:Storage:S3:MaxGrantLifetime` ; l'application refuse de démarrer quand l'une des deux fenêtres le
dépasse, puisque chaque autorisation serait plus courte que ce que promet la fenêtre
(`FilesGrantWindowsValidatorTests`). Des fichiers servis par l'API elle-même, ou une partition par locataire à la
place de `t0`, rouvriraient ces choix. `ObjectKeyTests`, `SignedGrantTests` et `PublicEndpointTests` les vérifient, et
`StoredFileMapperObjectKeyTests` empêche la clé d'être modifiée entre la ligne et l'agrégat.

## Inspection et analyse

Un fichier déposé ne devient lisible qu'après le passage d'inspection. Celui-ci refuse, par mise en quarantaine : le
balisage dans toute catégorie, quel que soit le type déclaré, puisque rien ici ne le nettoie ; des premiers octets qui
contredisent le type déclaré, ou un type déclaré sans signature à vérifier, quand la catégorie vérifie les
signatures ; et un contenu que signale un démon `clamd`, quand la catégorie analyse. L'analyse est éteinte par défaut
(`Files:Scanning:Enabled`), et une catégorie ne peut analyser qu'une fois qu'elle est allumée. Le démon lit au plus
`Files:Scanning:MaxScannableBytes` (25 Mio), et un fichier plus grand ne peut pas être inspecté, donc il est mis en
quarantaine : une catégorie qui analyse ne doit pas accepter plus, et l'application refuse de démarrer quand son
`MaxSizeInBytes` dépasse ce plafond, en nommant les deux clés. La catégorie `document` livrée accepte 50 Mio :
l'analyser demande de relever le plafond, avec le `StreamMaxLength` du démon, ou d'abaisser la taille de la catégorie.
Un fichier dont la catégorie a quitté la configuration est analysé et vérifié malgré tout ; quand l'analyse est
éteinte, rien ne se porte garant de lui et il est mis en quarantaine. Un analyseur injoignable laisse le fichier
`deposited` et réessaie plus tard : l'absence de verdict n'est jamais une acceptation, et une réponse de l'analyseur
qui ne peut pas être comprise n'est pas un verdict non plus. Un fichier déposé sans rien sous sa clé, son dépôt
confirmé contre des octets disparus depuis, est mis en quarantaine à son premier passage, avec un journal d'erreur qui
nomme la clé ; sa ligne reste pour l'enquête. Rien sous sa clé veut dire que S3 répond `NoSuchKey`, ou que le fichier
est absent sous un `RootPath` qui existe ; un bucket que le store ne connaît pas ou une racine qui n'est pas montée ne
sont pas un verdict, donc le fichier attend, et une suppression y échoue au lieu de passer pour faite
(`UnmountedRootInspectionTests`, `FileSystemFileContentStoreTests`, `StoredObjectTests`). Comme tout fichier en
quarantaine, il compte dans le quota du propriétaire, pour un fichier et sa taille, jusqu'à ce que le propriétaire le
supprime. Le refus ne dit pas quel contrôle l'a causé ; le journal le dit. Le verdict est rendu une seule fois, à
l'inspection : un fichier déjà disponible le reste quand ces règles se durcissent.

Le type vient des premiers octets du fichier, jamais de son extension ni du type déclaré, que l'appelant contrôle.
`StoredFileContentPolicy` décide d'après une table de signatures : une signature est une ou plusieurs suites d'octets,
chacune à sa position, qui doivent toutes correspondre, et un type peut en avoir plusieurs. WebP est `RIFF` à la
position 0 avec `WEBP` à la position 8 ; GIF est `GIF87a` ou `GIF89a` ; BMP est `BM` avec quatre octets nuls à la
position 6, donc un CSV qui commence par `BM` n'est pas pris pour un bitmap. Un type `text/*` n'a pas de signature et
est exempté, quel que soit celui que liste une catégorie ; le balisage y est refusé malgré tout. Quand la catégorie
vérifie les signatures, tout autre type déclaré que la table ne connaît pas est mis en quarantaine, et le validateur
des catégories le refuse au démarrage, en le nommant : ajouter sa signature à la table, ou mettre `VerifySignature` à
`false` pour cette catégorie. Un projet qui doit accepter du XML ou du SVG change les tests qui refusent le balisage,
et doit d'abord fournir un nettoyeur. Un fichier refusé garde ses octets pour une enquête : le supprimer est le seul
chemin qui les récupère, donc le balayage des orphelins peut être sûr qu'une clé qu'aucune ligne ne nomme est un
déchet. Allumer l'analyse est la responsabilité d'un déploiement. `StoredFileNameTests`,
`StoredFileContentPolicyTests`, `FilesOptionsValidatorTests`, `FilesCategoriesValidatorTests` et `ClamAvScannerTests`
vérifient ces règles.

L'intervalle d'inspection (`Jobs:Files:InspectDepositedFilesInterval`, une minute) est une latence que les
utilisateurs ressentent : `availableAt` reste `null` jusque-là. Un passage décide d'au plus
`Jobs:Files:InspectDepositedFilesBatchSize` fichiers (20, jusqu'à 500), donc les deux ensemble fixent le débit : 600
envois mettent 30 minutes à devenir lisibles avec les valeurs par défaut. Pour une catégorie qui n'analyse pas, le
passage ne lit que les premiers octets dont la table des signatures a besoin, par un `GET` d'une plage sur S3 et une
lecture bornée sur disque ; l'objet entier n'est lu que pour le transmettre au démon. Le passage prend d'abord les
fichiers dus depuis le plus longtemps, ceux jamais inspectés comme ceux dont l'attente est écoulée, en deux lectures
d'un seul index sur les fichiers déposés. `BackgroundPassStorageTests` vérifie cet ordre, `InspectDepositedFilesTests`
la lecture des premiers octets.

## Quotas

Chaque catégorie borne, par propriétaire, les fichiers gardés (1 000), les octets détenus (10 Gio) et les envois qui
attendent leurs octets (20) ; dépasser l'un d'eux est `409` `storedFile.quotaExceeded`. Un fichier compte comme gardé
dès son dépôt, `deposited`, `available` et `quarantined` sans distinction, donc un fichier en quarantaine ne libère sa
place que lorsqu'il est supprimé. En mode `Strict`, le défaut, le contrôle et l'insertion tournent sous un verrou sur
(propriétaire, catégorie) ; un enregistrement qui l'attend plus de 10 secondes est `409` `storedFile.quotaBusy`. Le
verrou est un verrou consultatif PostgreSQL tenu par la transaction de l'enregistrement, donc la borne tient sur
toutes les instances. `Indicative` ne prend aucun verrou, et N enregistrements simultanés peuvent dépasser de N − 1
fichiers.

## Ce que Haversack doit y ajouter

Les images des documents suivent des règles que cette feature n'applique pas encore. Le reste de la page décrit ce qui
tourne aujourd'hui. La [bibliothèque](bibliotheque/regles.md#images) porte les règles ; voici ce qu'elles demandent
ici.

| Règle | Aujourd'hui | À ajouter |
|---|---|---|
| R-LIB-53 | L'image envoyée par l'API reste `deposited` jusqu'au passage d'inspection | Contrôler une image pendant l'envoi : le droit d'écrire dans l'espace, la taille, le format lu dans les premiers octets. Un refus répond aussitôt et ne garde rien. Une image acceptée est `available` dès la réponse |
| R-LIB-42 | La catégorie `image` est `Authenticated` : tout compte connecté la lit avec son identifiant | Lire l'image d'un document par ce document seulement, avec le droit de le lire. L'adresse par identifiant de fichier ne la sert pas |
| R-LIB-55 | Une image est servie telle quelle | Faire la version réduite sur le serveur. Elle n'entre pas dans la place occupée |
| R-SPA-42 | Les quotas comptent par catégorie | Additionner les fichiers d'un compte, toutes catégories réunies, sous un verrou par compte |
| R-LIB-43, R-LIB-54 | Un fichier part quand son propriétaire le supprime, ou avec son compte | Énumérer les images, et effacer celles qu'aucun document ne cite plus |

L'inspection différée reste la règle des autres fichiers. L'analyse `clamd` tourne dans ce passage différé : l'allumer
pour les images demanderait de la faire pendant l'envoi. La façon de faire la version réduite se choisit avec son
ticket.

## Passages de fond


Trois passages tournent dans le processus des tâches ([Tâches de fond](taches-de-fond.md)), chacun sous le bail de
leader, chacun avec son propre intervalle et son interrupteur sous `Jobs:Files` :

| Passage | Fait | En cas d'échec |
|---|---|---|
| Inspection | passe les fichiers `deposited` à `available` ou `quarantined` | fait le commit de chaque fichier à part ; un fichier sans verdict, parce que le store ou l'analyseur est injoignable, attend une minute, doublée jusqu'à une heure (`RetryBackoff`), derrière ceux qui ont attendu plus longtemps ; un fichier dont les octets ont disparu est mis en quarantaine aussitôt |
| Enregistrements abandonnés | retire les lignes `pending` dont les octets ne sont jamais arrivés | idempotent : le passage suivant sélectionne les mêmes lignes |
| Contenu orphelin | supprime les objets qu'aucune ligne ne référence, en parcourant jusqu'à 250 000 clés par passage depuis un point de reprise enregistré | chaque objet présent au début d'un parcours est visité en un nombre borné de passages, malgré les redémarrages |

Supprimer un fichier exige lui aussi `If-Match`
([ETag et If-Match](../architecture/api-http.md#etag-et-if-match)). La suppression retire la ligne aussitôt et les octets
sur l'événement qui suit ; le balayage des orphelins est la garantie derrière cet événement, donc ne jamais l'éteindre.
Supprimer un compte lève aussi cet événement pour chacun de ses fichiers, marqué `OwnerDeleted`, et récupère leurs
octets en un seul appel une fois les lignes parties : S3 envoie un `DeleteObjects` par tranche de 1 000 clés, chacun
d'eux même quand un précédent est refusé (`S3FileContentStoreTests`,
`DeleteStoredFilesOnAccountDeletedConsumerTests`). Un échec est journalisé et laissé au balayage des orphelins.
Éteindre l'inspection arrête la feature : plus rien ne devient lisible.

## Réglages

| Section | Ce qu'elle règle |
|---|---|
| [`Files`](../reference/configuration.md#files) | les catégories et le plafond d'envoi par l'API |
| [`Files:Storage`](../reference/configuration.md#filesstorage) | le fournisseur |
| [`Files:Storage:S3`](../reference/configuration.md#filesstorages3) | le bucket, les endpoints, les identifiants de connexion, la durée de vie des autorisations |
| [`Files:Storage:FileSystem`](../reference/configuration.md#filesstoragefilesystem) | le répertoire racine |
| [`Files:Scanning`](../reference/configuration.md#filesscanning) | le démon `clamd` |
| [`Jobs:Files`](../reference/configuration.md#jobsfiles) | les trois passages |

## Tests

Les règles du domaine et des use cases ont leurs tests unitaires sous `Features/Files` dans chaque projet de tests. La
suite d'intégration tourne sur la base de données du projet et SeaweedFS : les parcours de l'API, la propriété, les
quotas en concurrence et les passages dans `tests/Integration/H.Api.IntegrationTests/Files/`, et le store lui-même
(autorisations signées, endpoint public, inventaire) dans `tests/Integration/H.Api.IntegrationTests/Storage/`.

## Décisions

- [0002 Événements après le commit, sans outbox](../decisions/0002-les-evenements-apres-le-commit-sans-outbox.md) :
  pourquoi chaque passage énonce sa garantie.
