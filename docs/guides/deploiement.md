---
type: guide
title: Déploiement
description: Comment livrer ce projet dans un environnement autre que votre machine, de ses images et migrations à ses secrets et instances.
---

# Déploiement

## Quand

L'API part dans un environnement autre que votre machine. Son image sert du HTTP et lance les tâches
périodiques ; le schéma change dans une étape à part, avant son démarrage. Chaque host et chaque application web
est livré comme une image à lui, depuis un même commit, construite comme le service que `docker-compose.yml`
déclare pour lui. Une release publie une image par service que Compose construit, du nom de ce service.

## La pile locale n'est pas un modèle

`docker-compose.yml` et `.env.example` font tourner tout le projet sur une machine, pour un seul développeur, et
chacune de leurs valeurs échange de la sûreté contre un démarrage qui ne demande rien. Un déploiement n'en copie
aucune :

| La pile locale | Un déploiement |
|---|---|
| `ASPNETCORE_ENVIRONMENT=Development`, sous lequel l'API applique au démarrage les migrations en attente, aucune une fois les services `migrate` passés, et sert à tous son document OpenAPI et sa référence | `Production`, la valeur par défaut quand la variable n'est pas définie |
| une base dans un conteneur, son mot de passe lisible par tous dans `.env.example`, un seul compte pour tout | une base que vous exploitez ou louez, son mot de passe venu d'un coffre de secrets, et un compte de migration distinct de celui de l'exécution, comme le dit [les migrations à la release](#les-migrations-à-la-release) |
| Mailpit, qui attrape tous les e-mails, atteint sans TLS (`EMAIL_SECURITY=None`, `EMAIL_ALLOW_INSECURE_TRANSPORT=true`, que les hosts refusent hors de Development) | un relais en `StartTls` ou `SslOnConnect`, avec `Email:Smtp:AllowInsecureTransport` à false |
| du HTTP en clair sur des ports liés à `127.0.0.1` | TLS au proxy placé devant, comme le dit [derrière un proxy](#derrière-un-proxy) |
| `Cors:AllowedOrigins` vide, `AllowedHosts` à `*` | une origine seulement pour un navigateur qui appelle l'API depuis une autre origine, et vos propres noms d'hôte |
| la clé de signature publique de développement, que les hosts refusent hors de Development | une clé à vous, venue du coffre de secrets ; [remplacer la clé de signature](remplacer-la-cle-de-signature.md) la change plus tard |
| des mots de passe de 8 caractères sans classe exigée, un verrouillage de 1 minute après 10 échecs, des jetons d'accès de 60 minutes | les valeurs par défaut de [la référence de configuration](../reference/configuration.md#identité-et-jetons), que `.env.example` remplace |
| des liens envoyés par e-mail qui ouvrent `http://localhost:8080` ; les hosts refusent un lien `http` hors de Development | les pages `https` de votre propre front |
| un trousseau Data Protection stocké en clair dans la base | des clés chiffrées avec un certificat à vous, comme le dit [le trousseau au repos](#le-trousseau-au-repos) |
| un stockage d'objets avec une clé d'accès fixe, atteint sans TLS (`STORAGE_ALLOW_INSECURE_TRANSPORT=true`, que les hosts refusent hors de Development) | un bucket atteint en TLS, avec un rôle d'instance et aucune clé dans la configuration |

## L'image

Chaque host .NET se construit depuis le `Dockerfile` à la racine du dépôt, qui prend le dossier du host dans
`PROJECT` :

```bash
docker build --build-arg PROJECT=src/Presentation/H.Api -t haversack-api:local .
```

Le contexte de build est la racine du dépôt. L'étape de restauration copie `global.json`, le manifeste des
outils et chaque fichier de projet, `Directory.Build.props`, `Directory.Build.targets` et
`Directory.Packages.props` avec `COPY --parents` : un projet qu'un host référence plus tard n'y demande donc
aucune ligne à lui. L'étape du SDK restaure et publie le host pour l'architecture cible sur la plateforme du
constructeur, et nomme son exécutable `host`, que l'image démarre. L'image d'exécution est l'image « chiseled »
d'ASP.NET Core, sans shell ni gestionnaire de paquets. Les deux images sont épinglées par digest, et tous les
hosts tournent sur la même image d'exécution : un host sans HTTP déclare quand même le port 8080. L'image tourne
sous l'utilisateur non root que définit l'image chiseled, `$APP_UID`, et ne parle HTTP que sur 8080. Elle ne
porte aucun `HEALTHCHECK`, qui demanderait un shell et un client, et auquel un host sans HTTP ne pourrait pas
répondre : ce qui fait tourner les conteneurs interroge `/health`. `.dockerignore` garde
`appsettings.Development.json`, `.git`, `tests/` et les clés hors des couches.

Chaque application web a sa propre image, construite depuis `src/Web` : nginx sert une application monopage, et
une application rendue sur le serveur tourne sur son propre serveur Node, en une seule instance ;
[le front web](../features/front-web.md#images-et-en-têtes) les décrit.

Le schéma est prêt avant le démarrage de tout host : l'étape `migrate` du `Dockerfile` construit une image qui
l'applique. Elle reçoit dans `PROJECT` le projet d'un contexte de persistance, met les migrations de ce contexte
en bundle avec `dotnet ef migrations bundle` et lance le bundle sur l'image d'exécution des hosts, sous le même
utilisateur, avec le `ConnectionStrings__Default` que lisent les hosts. Compose lance `migrate-identity`, pour
le schéma d'identité, puis `migrate`, pour le schéma métier, une fois chacun, et démarre tous les hosts une fois
`migrate` terminé. Une release n'en publie aucune image : elle livre les bundles eux-mêmes, qu'un déploiement
lance avant les hosts, comme le dit [les migrations à la release](#les-migrations-à-la-release). L'API, en
Development, applique toujours au démarrage les migrations en attente, pour `dotnet run` ; après les services
`migrate`, elle n'en trouve aucune. `MigrationRunnerTests` tient que chaque host, API comprise, les attend, et
que la release laisse de côté chaque service ainsi nommé.

## Les migrations à la release

Hors de Development, l'API ne touche jamais à son schéma. Appliquer les migrations avant de démarrer une version
qui les attend, avec un compte de base de données qui détient les droits DDL ; l'utilisateur d'exécution de
l'API n'en détient aucun.

La base est un PostgreSQL 17 ou plus : la fonction qui
[simplifie les titres](../architecture/modele-de-persistance.md#texte-et-temps) s'appuie sur la collation intégrée
`pg_c_utf8`, qu'une version antérieure n'a pas.

```bash
dotnet cleanarch migrations bundle
```

La commande écrit deux bundles autonomes sous `artifacts/migrate` : `efbundle-identity` pour le schéma
`identity` et `efbundle` pour le schéma métier. Lancer les deux, l'authentification d'abord ; en appliquer un
seul laisse la moitié du schéma absente. Un bundle contient les migrations que porte le commit, à partir de
l'initiale que bootstrap a créée. Chacun ne porte aucune chaîne de connexion et n'a besoin d'aucun SDK sur la
cible, et tourne sur la plateforme où il a été construit, sauf si `--target-runtime` en nomme une autre, comme
le fait `--target-runtime linux-x64` :

```bash
./efbundle --connection "Host=…;Database=…;Username=<migration user>;Password=…"
```

Le workflow de release construit les bundles depuis le commit étiqueté avec
`dotnet cleanarch migrations bundle --configuration Release --target-runtime linux-x64` et les téléverse comme
artefacts ; les lancer est l'étape du déploiement.

Lancer les migrations à la release est une ligne de [la pile technique](../architecture/README.md#la-pile).
Les déplacer dans le processus donnerait à l'utilisateur d'exécution des droits DDL et mettrait toutes les
répliques en course sur la table d'historique.

## Configuration et secrets

La configuration charge `appsettings.json`, puis `appsettings.Development.json` en Development seulement, puis les
secrets utilisateur, puis les variables d'environnement. Un déploiement fournit chaque valeur laissée vide dans
`appsettings.json` par une variable d'environnement, les sections jointes par `__` : `ConnectionStrings__Default`,
`Cors__AllowedOrigins__0`. `Jwt__Key` en fait partie, sur les seuls hosts qui émettent des sessions : ne pas la mettre
dans le déploiement d'un host qui ne fait que vérifier un identifiant de connexion qu'il n'a pas émis ou que lancer
les tâches de fond ([les hosts qui détiennent la clé de
signature](../features/authentification.md#les-hosts-qui-détiennent-la-clé-de-signature)).

Chaque section est validée au démarrage : une valeur absente ou hors limites arrête le host avant qu'il n'ouvre
un port, en nommant chaque clé en échec. Prendre les secrets dans un gestionnaire de secrets, jamais dans un
fichier suivi par git. Restreindre `AllowedHosts` de `*` aux hôtes que vous servez, et ne définir
`Cors:AllowedOrigins` que si un navigateur appelle l'API depuis une autre origine.
[La référence de configuration](../reference/configuration.md) liste toutes les clés.
[Remplacer la clé de signature](remplacer-la-cle-de-signature.md) change `Jwt:Key` sans déconnecter personne.

### Un coffre de secrets

Un coffre que la plateforme ne transforme pas en variables d'environnement s'ajoute comme une source de
configuration de plus, un `IConfigurationSource` venu du paquet de son éditeur : celui d'Azure Key Vault, celui
d'AWS Systems Manager ou un fournisseur HashiCorp Vault, par exemple. Ce projet n'en livre aucun.

1. Épingler le paquet dans `Directory.Packages.props` et le référencer depuis chaque host qui lit un secret que
   contient le coffre ; la barrière des avis de sécurité le couvre comme tout autre paquet.
2. Dans le `Program.cs` de chacun de ces hosts, ajouter la source juste après la création du builder, avant le
   premier appel à `builder.Services` : un module lit certaines valeurs pendant son enregistrement, dont la
   chaîne de connexion, et une source ajoutée après lui arrive trop tard pour cette valeur.
3. Faire attention à l'ordre : une source ajoutée là vient après les variables d'environnement et la ligne de
   commande, donc la valeur du coffre l'emporte. Rappeler `builder.Configuration.AddEnvironmentVariables()`
   après elle quand une variable d'environnement doit encore prendre le pas sur le coffre.
4. Stocker chaque secret sous la clé que nomme la référence de configuration : le fournisseur convertit son
   propre séparateur en `:`, et sa documentation l'indique.
5. Donner au processus l'adresse du coffre et son identité depuis la plateforme, une identité managée ou un rôle
   d'instance, jamais un identifiant de connexion dans un fichier ; l'adresse est la seule valeur que le coffre ne
   peut pas contenir.

Les validateurs jugent ensuite au démarrage la configuration fusionnée : un secret obligatoire que seul le
coffre contient passe donc, et un secret qui lui manque arrête le host et nomme sa clé. Un fournisseur qui ne
peut pas atteindre son coffre lève une exception au chargement de la configuration, avant tout validateur, sauf
s'il est marqué optionnel. Chaque classe d'options est lue une fois, au démarrage : un secret changé dans le
coffre atteint un host quand il redémarre. Aucune valeur n'est écrite dans les journaux : ne jamais journaliser un
objet d'options ni un vidage de la configuration.

## Derrière un proxy

TLS se termine en amont, à l'ingress ou au répartiteur de charge. L'API n'a pas de redirection HTTPS et n'envoie
pas de HSTS : les deux reviennent au composant qui possède le domaine, et une redirection répondrait `307` à la
sonde de santé de l'orchestrateur. Imposer HTTPS et envoyer HSTS à cet endroit.

Les en-têtes transférés ne sont crus que s'ils viennent de proxys que vous nommez, par chaque host qui sert du
HTTP : chacun lit la section `ReverseProxy` et l'applique avant tout autre middleware. Tant que la section n'est
pas configurée, un host prend l'adresse du proxy pour celle du client et le schéma du proxy pour celui de la
requête : une limite de débit compte tous les appelants comme un seul, le journal de sécurité enregistre le
proxy, et une connexion par un fournisseur nomme une adresse `http` où le fournisseur doit renvoyer le
navigateur. Définir `ReverseProxy:Enabled`, lister les relais dans `KnownProxies` ou `KnownNetworks`, et donner
à `ForwardLimit` leur nombre, sur chaque host placé derrière eux. La liste de confiance est livrée vide, et le
validateur refuse `Enabled` sans rien de confiance, qu'ASP.NET Core lirait comme une confiance accordée à tous.

La pile locale la définit pour l'API seule, le host vers lequel relaient les applications web : Compose donne à
son réseau `backend` le sous-réseau fixe que nomme `STACK_BACKEND_SUBNET`, `172.30.0.0/24` sauf si `.env` le
change, et l'API fait confiance à ce bloc. Le proxy en espace utilisateur de Docker fait arriver un appel vers
un port publié depuis la passerelle du réseau, qui se trouve dans ce bloc : un appelant de cette machine qui
appelle directement le port de l'API peut donc lui aussi écrire les en-têtes transférés ; la pile publie sur
`127.0.0.1`, et personne d'autre ne l'atteint. En production, lister l'adresse propre du proxy dans
`KnownProxies`, ou un bloc qui ne contient que les proxys, jamais un réseau que d'autres appelants partagent.

## Plusieurs instances

| Sujet | Que faire |
|---|---|
| Tâches de fond | `Jobs:Enabled` est à `true` sur une instance et à `false` sur les autres ; une passe qui ne doit pas tourner deux fois prend aussi un bail |
| Limitation de débit | chaque instance compte sa propre fenêtre, donc la limite réelle est la limite multipliée par le nombre d'instances |
| Cache | `HybridCache` est dans le processus ; un niveau partagé est un enregistrement `IDistributedCache` |
| Instances web | n'en faire tourner qu'une d'une application rendue sur le serveur : ses sessions vivent dans sa mémoire ; plusieurs demanderaient un `store` partagé et que chaque navigateur reste sur une même instance, puisque chacune rafraîchit une session de son côté ([le front web](../features/front-web.md#se-connecter)) |
| Pool de connexions | garder instances × `Database:MaxPoolSize` sous le `max_connections` du serveur |
| Jetons envoyés par e-mail | le trousseau Data Protection est persisté avec les tables d'identité, donc chaque instance lit les mêmes clés ; chacune porte le même certificat, comme le dit [le trousseau au repos](#le-trousseau-au-repos) |

[Les tâches de fond](../features/taches-de-fond.md#plusieurs-instances) traitent des baux.

## Le trousseau au repos

Le trousseau Data Protection signe les jetons de réinitialisation du mot de passe et de changement d'e-mail,
ainsi que les états des cérémonies de passkey. Il vit dans la table `DataProtectionKeys`, et chaque host qui
compose le module d'identité le lit et l'écrit. Sans `DataProtection:CertificatePath`, chaque clé est stockée en
clair, et ASP.NET Core écrit `No XML encryptor configured` dans les journaux quand il en crée une : quiconque lit
cette table, depuis une sauvegarde ou un compte en lecture seule, forge ces jetons pour n'importe quel compte
jusqu'à l'expiration de la clé, 90 jours après sa création.

Avec lui, chaque nouvelle clé est chiffrée avec la clé RSA du certificat, et la table ne contient qu'un
`encryptedSecret`. Chaque host qui compose le module, worker compris, porte les mêmes valeurs `DataProtection` :
un host sans le certificat écrit ses clés en clair et ne peut pas lire celles des autres.

1. Créer un certificat pour ce seul usage, autosigné suffit, dans un fichier PKCS#12 avec sa clé privée RSA.
   Depuis une paire PEM : `openssl pkcs12 -export -in <certificate>.pem -inkey <key>.pem -out <file>.pfx`.
2. Monter le fichier dans chaque conteneur depuis le coffre de secrets de la plateforme, jamais dans l'image, et
   donner à `DataProtection__CertificatePath` son chemin absolu et à `DataProtection__CertificatePassword` sa
   valeur depuis le coffre de secrets.
3. Démarrer les hosts. Un fichier absent, qui ne s'ouvre pas avec son mot de passe ou qui ne contient aucune clé
   privée RSA arrête chacun d'eux au démarrage, en nommant la clé.

Les clés écrites en clair auparavant restent lisibles, et restent en clair jusqu'à leur expiration. Supprimer
leurs lignes, puis redémarrer les hosts, leur en fait créer une chiffrée, au prix des jetons envoyés par e-mail et
des cérémonies de passkey encore en cours.

La date d'expiration du certificat n'affaiblit pas le chiffrement : une fois passée, les hosts démarrent
toujours et écrivent dans les journaux un avertissement qui nomme la clé et la date. Pour remplacer le certificat,
mettre le nouveau dans `CertificatePath` et celui qu'il remplace dans `PreviousCertificatePath` et
`PreviousCertificatePassword`, qui ne sert qu'à déchiffrer. Un changement de certificat ne crée aucune clé : la
clé en service reste celle par défaut jusqu'à son expiration. Garder donc le certificat précédent 90 jours,
jusqu'à l'expiration de toutes les clés qu'il protégeait. Le retirer alors.

### Un service de clés dans le cloud

Une clé détenue dans Azure Key Vault ou AWS KMS remplace le fichier du certificat ; ce projet ne livre ni l'un
ni l'autre. Dans `AddDataProtection` du module d'identité, remplacer `ProtectKeysWithCertificate` par l'appel de
l'éditeur : `ProtectKeysWithAzureKeyVault` de `Azure.Extensions.AspNetCore.DataProtection.Keys`, ou, pour AWS
KMS, un `IXmlEncryptor` écrit par vous ou venu d'un paquet de la communauté, défini comme
`KeyManagementOptions.XmlEncryptor` par `AddKeyManagementOptions`. Épingler le paquet comme le dit
[un coffre de secrets](#un-coffre-de-secrets), donner aux hosts l'adresse de la clé dans la configuration et leur
identité depuis la plateforme, et continuer à déchiffrer avec le certificat, `UnprotectKeysWithAnyCertificate`,
jusqu'à l'expiration des clés qu'il protégeait.

## L'arrêt

Sur `SIGTERM`, `/health/ready` passe aussitôt en mauvaise santé, pour que l'orchestrateur cesse de router, et le
host attend jusqu'à `Shutdown:Timeout` (30 secondes par défaut) les requêtes en cours. `/health`, la sonde de
vie, reste en bonne santé pendant que le processus se vide. Donner à l'orchestrateur un délai de grâce plus long
que ce délai.

## Vérifier une image

Le workflow de release atteste la provenance de chaque image qu'il pousse vers GHCR, signée avec l'identité du
passage de workflow qui l'a construite, et attache à l'image elle-même le SBOM et la provenance de BuildKit.
Avant de déployer une image, vérifier que la release de ce dépôt l'a construite :

```bash
gh attestation verify oci://ghcr.io/<owner>/<repository>/<service>@<digest> --repo <owner>/<repository>
```

`<service>` est le service de `docker-compose.yml` qui construit l'image, et `<digest>` le digest qu'affiche le
résumé de la release, avec la commande exacte. La vérification répond avec le workflow et le commit qui ont
construit l'image, et échoue pour une image que le workflow de ce dépôt n'a pas attestée. Un paquet privé
demande d'abord `docker login ghcr.io`. Déployer par digest, qu'un tag déplacé plus tard ne peut pas
changer.

## Avant la mise en service

[`SECURITY.md`](../../SECURITY.md) liste ce qu'un déploiement doit encore faire, et ce que ce projet ne protège
pas.
