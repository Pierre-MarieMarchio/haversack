---
type: concept
title: API HTTP
description: Le contrat que chaque endpoint offre à un client, de la gestion des versions et du format d'erreur aux écritures conditionnelles, aux nouvelles tentatives sans risque et aux collections.
---

# API HTTP

Chaque endpoint de cette API offre à un client le même contrat : une seule version dans le chemin, un seul
format d'erreur, des écritures conditionnelles sur les ressources versionnées, des nouvelles tentatives sans
risque pour une création, et une seule forme pour toutes les collections. Un client l'apprend une fois. Les
routes elles-mêmes, et tous les codes d'erreur, sont dans [la référence de l'API](../reference/api.md).

## Versions et document OpenAPI

Chaque route porte sa version dans le chemin, `api/v1/…`, et le chemin est le seul endroit où la version est
lue : une chaîne de requête ou un en-tête qui nomme une autre version est ignoré. Chaque réponse indique
`api-supported-versions`. Aucune réponse ne porte d'en-tête `Deprecation` ou `Sunset` tant qu'une seule
version est livrée, puisque l'un ou l'autre annoncerait un calendrier auquel personne ne s'est engagé ;
`HttpSurfaceTests.NoResponse_AnnouncesItsOwnDeprecation` le tient jusqu'à ce qu'une seconde version existe.

La version vit dans le segment de route, `api/v{version:apiVersion}`, et une seule version est livrée.
Asp.Versioning a un seul mainteneur principal ; le quitter garde les routes sous un préfixe fixe `api/v1` et
confie à un petit middleware l'écriture d'`api-supported-versions`, que fait aujourd'hui `ReportApiVersions`.
Le coût tient aux attributs `[ApiVersion]` et au routage de la seconde version, dont une version unique ne se
sert pas.

L'API se décrit par un document OpenAPI par version, généré par `Microsoft.AspNetCore.OpenApi`. En
Development, le document est servi sur `/openapi/v1.json` et Scalar l'affiche sur `/scalar`. Ses résumés
viennent de la documentation XML des contrôleurs et des contrats, que le générateur ne lit que dans l'assembly
qui appelle `AddOpenApi` : cet appel reste dans l'`ApiComposition.cs` de l'API.

Le contrat relu est ce document, versionné dans le dépôt sous
`tests/Integration/H.Api.IntegrationTests/OpenApi/`. `dotnet cleanarch openapi` l'écrit à partir d'un build,
et `OpenApiDocumentTests` échoue tant que le document que sert l'API en diffère, en nommant chaque différence.
Un changement de route, de contrat ou de résumé arrive donc avec sa nouvelle référence, et la relecture porte
sur ce que lira un client. Chaque opération qui a besoin d'un jeton déclare l'exigence `Bearer` et une
opération anonyme n'en déclare aucune : un client généré et Scalar savent ainsi quels appels portent le
jeton ; `OpenApiDocumentTests` compare chaque opération à la liste des anonymes que lit `HttpSurfaceTests`. Le
document déclare chaque réponse de problème en `application/problem+json`, et ses schémas `ProblemDetails` et
`ValidationProblemDetails` exigent les `type`, `code` et `traceId` que l'API écrit toujours, pour qu'un client
généré les type. Le document porte les deux quels que soient les endpoints qui restent,
`ValidationProblemDetails` compris quand aucun ne déclare de `400` ; `OpenApiDocumentTests` tient les deux. Le
client d'API des apps web est généré depuis le même document, écrit au moment du build ([Front end
web](../features/front-web.md#appeler-lapi)).

## Erreurs et codes

Chaque échec est un document de problème avec un `code` stable en notation pointée. Un client se décide sur
`code`, jamais sur la prose de `detail`, qui ne fait pas partie du contrat. Une même situation répond toujours
le même statut et le même code, sur chaque endpoint.

La ressource d'un autre utilisateur reçoit exactement la même réponse qu'une ressource absente, `404`, jamais `403` :
un `403` confirmerait que l'identifiant existe. Pour le contenu d'un espace, c'est [l'accès à
l'espace](acces-aux-espaces.md#404-ou-403) qui décide : `404` si l'appelant ne voit pas la ressource, `403` s'il la
voit et que seule l'action lui est refusée.

Un `401` demande au client de rafraîchir son jeton d'accès et de réessayer, avec une exception : un `401` dont
le `WWW-Authenticate` porte `error="insufficient_user_authentication"` (RFC 9470) demande une nouvelle
connexion, puisqu'un rafraîchissement garde l'heure de l'ancienne. Seule une opération qui
[réauthentifie](../features/authentification.md#réauthentification) le répond. Un jeton d'accès dont la session a
pris fin, par une déconnexion ou un changement d'identifiants de connexion, répond `401` à sa requête suivante, et le
rafraîchissement qui suit aussi : le client se connecte de nouveau
([sessions](../features/authentification.md#sessions)).

[Pipeline des requêtes](pipeline-des-requetes.md#documents-de-problème) liste les membres que porte chaque document de
problème, et [la référence de l'API](../reference/api.md#error-codes) tous les codes.

## Corps des requêtes

Chaque corps de requête est en JSON, d'au plus `RequestLimits:MaxRequestBodyBytes`, et un client l'envoie en
`application/json`. L'API accepte aussi les autres types JSON : `text/json` et tout `application/*+json`, dont
l'`application/merge-patch+json` de la RFC 7396. Tout autre type de contenu répond `415`
`request.unsupportedMediaType`, et un corps plus grand `413` `request.tooLarge`. La seule exception est
`POST /api/v1/files/uploads`, qui prend du `multipart/form-data` portant les octets d'un fichier dans exactement une
partie nommée `file`, jusqu'à `Files:ApiUploadMaxBytes` plus 16 Kio d'enveloppe.

## Écritures : PUT, opérations nommées, PATCH

Chaque feature choisit comment une ressource s'écrit. `PUT` remplace une représentation complète ; une
opération nommée, comme `POST …/items/{id}/complete`, effectue une seule transition que le domaine connaît par
son nom ; `PATCH` est permis là où les appelants d'une feature le veulent. Chaque écriture passe par les
méthodes et les invariants du domaine, jamais par une copie aveugle de propriétés.

Une feature qui choisit `PATCH` prend un JSON Merge Patch (RFC 7396) : le patch est fusionné sur la
représentation stockée, et le résultat fusionné est validé et écrit. Un membre mis à `null` est retiré et un
membre que le patch omet est inchangé : les invariants sont donc vérifiés sur une ressource entière.

Un membre obligatoire, comme le titre d'un document, ne se retire donc pas : `null` répond `400`, comme un vide. Un
membre inconnu répond `400` aussi : une faute dans son nom répondrait sinon `204` sans rien changer. Un patch vide,
`{}`, ne change rien, mais l'accès, l'existence et la version sont contrôlés. La réponse est `204`, sans corps, avec
l'`ETag` courant, et un patch qui ne change aucune valeur garde la version et la date. `DocumentRenameTests` le tient
sur `PATCH /api/v1/spaces/{spaceId}/documents/{documentId}`, qui change le titre.

Les features de Haversack font toutes le même choix ; le contenu et le titre d'un document sont codés, le reste est à
coder :

| Écriture | Verbe | Raison |
|---|---|---|
| Le contenu d'un document | `PUT` sur ce contenu seul | enregistrer remplace tous les blocs |
| Un nom, une description, un réglage | `PATCH` | renommer n'écrase rien d'autre |
| Archiver, restaurer, partager, et toute autre transition | `POST` nommé, comme `…/archive` | la règle porte un nom |

Le contenu a sa route à lui : un enregistrement automatique ne renvoie donc ni le titre ni les tags.

## Valeurs et identifiants

- Une valeur prise dans une liste fermée voyage en texte, sous le nom du domaine : `DRAFT`, `ACTIVE`, `GM_ONLY`. Un nombre
  ne dirait rien à un client, et changerait de sens avec l'ordre de la liste. La réponse
  l'écrit par une correspondance explicite, comme le fait la feature fichiers, qu'un test de contrat tient. Les fichiers
  viennent du template et gardent leurs minuscules, `pending` par exemple.
- Le serveur crée chaque identifiant, un UUID v7. Un identifiant venu du client ne sert qu'à relier les éléments d'un
  import entre eux ([R-LOC-20](../features/mode-local/regles.md)). Le jeton d'un lien fait exception : il est en v4, car
  un v7 commence par une date (R-SPA-19).

## ETag et If-Match

Une ressource est versionnée quand son stockage garde une version, et une feature y adhère en en gardant une.
Une ressource versionnée publie sa version comme un `ETag` fort et opaque à chaque lecture d'elle et à chaque
écriture qui la renvoie. Une collection n'est jamais versionnée. L'enregistrement du contenu d'un document,
`PUT /api/v1/spaces/{spaceId}/documents/{documentId}/content`, et le changement de son titre ne renvoient pas la
ressource : ils répondent `204`, sans corps, avec l'`ETag`.

| Requête | Réponse |
|---|---|
| `GET` avec un `If-None-Match` qui nomme l'`ETag` courant | `304`, sans corps |
| Une écriture sans `If-Match` | `428` `precondition.required`, sauf si `Concurrency:IfMatch` vaut `Optional` : alors elle s'exécute |
| Une écriture dont l'`If-Match` nomme la version courante | s'exécute |
| Une écriture dont l'`If-Match` est périmé, inconnu ou faible | `412` `precondition.failed` |
| Une écriture avec `If-Match: *` sur une ressource que l'appelant atteint | s'exécute |
| Une écriture avec `If-Match: *` sur une ressource absente ou qui n'est pas à l'appelant | `412` `precondition.failed` |
| Une écriture dont l'`If-Match` n'est pas une liste d'étiquettes entre guillemets | `400` `precondition.malformed` |

Quoi que dise l'en-tête, une écriture qui perd une course entre son chargement et son commit répond `409`
`concurrency.conflict` : recharger, puis réappliquer le changement. Une écriture qui perd une course sur un
index unique répond `409` `uniqueness.conflict` de la même façon, sauf si l'endpoint traduit lui-même cette
clé.

```http
GET /api/v1/{resource}/{id}
ETag: "AAAABw"

PUT /api/v1/{resource}/{id}
If-Match: "AAAABw"
```

Quand nginx compresse une réponse de l'API, il affaiblit son étiquette en `W/"…"`, qu'`If-Match` refuse : un client
renvoie la forme forte, sans le `W/`.

**`Concurrency:IfMatch` vaut `Required`** : une écriture sur une ressource versionnée envoie la version lue, ou `*`.
Sans cette exigence, une écriture de l'App qui oublierait l'en-tête pourrait écraser un texte sans prévenir, contre
[R-LIB-48](../features/bibliotheque/regles.md). Le prix : un script doit lire une ressource avant de l'écrire.

La version voyage dans l'en-tête seul : une représentation ne porte aucun champ de version. Un client envoie dans
`If-Match` la version qu'il a lue, et réagit à `412` et à `409` en relisant. Le serveur ne rejoue
jamais un conflit, puisqu'une nouvelle tentative réappliquerait une décision prise sur un état qui n'existe
plus ; [la concurrence](modele-de-persistance.md#concurrence) dit comment la base tranche. `EntityTagMappingTests`
et `IfMatchPreconditionTests` tiennent le contrat de l'en-tête. À travers la pile, `StoredFilePreconditionTests`
tient, sur les écritures d'un fichier, le `428` sans l'en-tête, le `412` d'une version dépassée ou inconnue et le
passage de la version courante comme de `*`, et `DocumentContentSaveTests` et `DocumentRenameTests` le `428`, le `412`
et le nouvel `ETag` de l'enregistrement d'un document et du changement de son titre ; `ForeignRecordTests` exige le
`428` de chaque `POST`, `PUT`, `PATCH` ou `DELETE` qu'une feature déclare avec sa ligne, quand cette ligne publie un
`ETag`, et refuse une écriture dont le `GET` de la ligne ne répond pas `200`. Seules les écritures d'une liste fermée,
chacune avec sa raison, y échappent.

## Idempotency-Key

Un client qui retente une création sur un réseau instable envoie un en-tête `Idempotency-Key`, une chaîne
opaque d'au plus 128 caractères, sur une action qui en accepte un.

| Action | Accepte une clé |
|---|---|
| `POST /api/v1/files` | oui |
| `POST /api/v1/spaces` | oui : une campagne créée deux fois après une coupure serait un doublon visible |
| `POST /api/v1/spaces/{spaceId}/documents` | oui, pour la même raison |
| toute autre création d'une feature de Haversack, à coder | oui, pour la même raison |
| `POST /api/v1/files/uploads` | non : le corps est le fichier, et un envoi retenté crée un second fichier |
| les endpoints d'authentification | jamais : rejouer une connexion garderait un jeton au repos |

| Situation | Réponse |
|---|---|
| Premier usage de la clé | la requête s'exécute |
| Même clé et même corps, après la fin | le statut, le corps, le `Location` et l'`ETag` d'origine, avec `Idempotency-Replayed: true` ; rien ne s'exécute de nouveau |
| Même clé, autre chaîne de requête, autre `Content-Type` ou autre corps | `409` `idempotency.keyReused` |
| Même clé pendant que la première requête tourne encore | `409` `idempotency.inProgress` |
| Même clé après l'échec de la première tentative | la requête s'exécute : un échec libère sa réservation, même une réservation libérée pendant que la nouvelle tentative réservait |
| Même clé après l'arrêt du processus entre le commit de l'écriture et la réponse stockée | `409` `idempotency.inProgress` jusqu'à ce que `Idempotency:ClaimLease` (15 minutes par défaut) soit passé, puis la requête s'exécute de nouveau : « au plus une fois » ne tient pas dans cette fenêtre |
| Même clé après une fin dont ce serveur ne garde pas le corps (trop grand, un fichier, un texte, un `200` vide) | `409` `idempotency.notReplayable` ; rien ne s'exécute de nouveau |
| Une clé sur une requête sans appelant identifiable | `400` `idempotency.callerNotIdentifiable` |

Les clés sont propres à chaque utilisateur : deux appelants peuvent donc employer la même chaîne. Une clé
terminée reste rejouable pendant `Idempotency:Retention`, et la tâche de maintenance purge celles qui ont
expiré, par lots bornés. La [suppression d'un compte](../features/comptes.md#supprimer-un-compte) efface ses clés sans
attendre.

Côté serveur, une clé est un bail par couple (utilisateur, clé). La première requête la réserve avec une
empreinte de la requête, qui distingue une nouvelle tentative d'une réutilisation ; une réutilisation est une
erreur du client et ne devient jamais récupérable. L'empreinte couvre la méthode, le chemin, la chaîne de
requête telle qu'envoyée, le `Content-Type` en minuscules avec ses paramètres, et le corps : le même client
envoie donc la même empreinte à chaque fois. Passé `Idempotency:ClaimLease`, un seul `UPDATE` conditionnel
récupère une réservation abandonnée : c'est donc la base qui décide laquelle de deux nouvelles tentatives
gagne. Une réservation qui disparaît pendant qu'une nouvelle tentative la lit, libérée par une première
tentative échouée ou purgée, donne droit à une insertion de plus ; un second raté répond
`idempotency.inProgress`, puisqu'une seule reprise ferme la fenêtre et qu'une boucle cacherait un défaut. Le
commit des réservations passe par un contexte à elles, hors de l'unité de travail de la requête : elles
survivent donc, que l'écriture métier fasse son commit ou non, et une fois qu'une réponse a commencé, sa
réservation est gardée. Tout `2xx` termine sa clé, quoi que l'action ait renvoyé ; seuls un statut d'échec ou
une exception libèrent la réservation, y compris une exception levée après le commit métier, que le filtre ne
peut pas distinguer d'une exception levée avant. Une action y adhère par `[Idempotent]`, et seul un `POST` le
peut. `IdempotencyLeaseTests` prouve le bail et la course contre une vraie base,
`IdempotencyVanishedClaimTests` la reprise d'une réservation disparue, `IdempotentActionTests` tient
l'adhésion au seul `POST`, et `IdempotencyFilterTests` tient que tout succès termine sa clé, et ce que couvre
l'empreinte. Un verbe autre que `POST`, ou des clés partagées entre appelants, comme en aurait besoin un
service agissant pour de nombreux utilisateurs, rouvre cette conception.

## Collections

Un endpoint de collection suit un contrat fermé : un appelant ne demande que ce que la feature a déclaré, et
tout le reste est un `400` avec un code qui nomme la règle enfreinte, jamais une valeur ramenée dans les
bornes ni une supposition.

| Paramètre | Sens |
|---|---|
| `sort` | `field[:asc\|:desc]`, séparés par des virgules, pris dans la liste autorisée de la feature |
| `paging` | `offset` (par défaut) ou `cursor` |
| `page`, `pageSize` | la page, comptée à partir de 1, et sa taille dans la borne de la feature |
| `cursor` | le `nextCursor` de la page précédente, en mode curseur |

Une valeur du mauvais type n'atteint jamais la feature : la liaison la refuse avec `request.validationFailed`.
Chaque règle du contrat a son propre code : `paging.invalid`, `sort.invalid`, `filter.invalid`,
`cursor.invalid`.

Les métadonnées vivent dans le corps, que chaque client analyse déjà : `items`, `pageSize`, `page`,
`totalCount`, `totalPages`, `hasNextPage` et `nextCursor`. Aucun en-tête `Link` ne les répète
(`HttpSurfaceTests.NoResponse_CarriesALinkHeader`).

### Tri et filtres

Les champs triables sont une liste autorisée que chaque feature déclare dans son `ICollectionPolicy`, avec son tri par
défaut, ses tailles de page et son nombre de termes. Un nom de champ est ramené à sa forme canonique d'après la liste
autorisée dans l'application, et la persistance le transforme en colonne par la table de tri de la feature, qui lève
une exception sur un champ qu'elle ne contient pas : aucune chaîne de l'appelant n'atteint donc une requête. Chaque
champ triable a un index qui commence par `OwnerId`, ou par l'espace pour le contenu d'un espace ([ADR
1004](../decisions/1004-l-acces-passe-par-l-espace.md)), et qui finit par `Id` ; et `Id` ferme chaque `ORDER BY` : des
lignes de clés égales n'échangent donc jamais leur place entre deux pages.

Les filtres sont des paramètres de requête typés, jamais un langage d'expressions : une grammaire que le
client compose est un planificateur de requêtes, une surface d'injection et une chute de performance que ce
projet aurait alors à sa charge. Un nouveau filtre est un nouveau paramètre et son test. La recherche en texte
libre s'exécute dans la base, avec `%`, `_` et `\` échappés.

Une exception : le texte cherché dans un espace voyage dans le corps de `POST /api/v1/spaces/{spaceId}/search`, et non
dans l'adresse. Il peut révéler une intrigue, et une adresse s'écrit dans les journaux, ceux de nginx compris. La route
n'est pas une collection : elle rend les 20 premiers résultats et leur total, sans page à demander
([la recherche](../features/recherche/domaine.md#confidentialité)).

### Pagination par décalage

`page` et `pageSize` répondent `totalCount` et `totalPages`, dont a besoin une interface à numéros de page. Le
coût : une ligne insérée avant la position du lecteur décale les pages, et une page lointaine est lente parce
que la base parcourt quand même les lignes qu'elle saute.

Le nombre de lignes sautées, `(page - 1) * pageSize`, tient dans un `int` : au-delà, `page` est refusée par un `400`
`paging.invalid`. En deçà, une page située après la dernière répond une liste vide.

### Pagination par curseur

`paging=cursor` reprend après la dernière ligne servie : une insertion ailleurs ne peut donc pas décaler la
position, et la page 500 coûte ce que coûte la page 1. Elle ne répond pas de `totalCount`, qui parcourrait
tout l'ensemble des correspondances, et permet un seul terme de tri, sur un champ que la politique déclare
apte au curseur ; un champ qui peut être nul ne l'est jamais.

Le curseur est opaque mais non signé : il ne porte que des valeurs d'une ligne déjà servie à l'appelant, et la requête
filtre toujours sur le propriétaire, ou sur l'espace. Il est lié en dernier, selon l'ordre pour lequel il a été émis :
un curseur envoyé avec un autre tri, ou avec la pagination par décalage, est refusé, et un curseur falsifié répond
`cursor.invalid`, jamais un `500`.

## En-têtes de cache

Un `GET` ou un `HEAD` répond `Cache-Control: private, no-cache` : une réponse peut être stockée par son
appelant et doit être revalidée, par `If-None-Match`, avant d'être réutilisée. Une action marquée `[NoStore]`
répond `no-store`. Chaque réponse varie selon `Authorization` et `Origin` : un cache partagé ne peut donc
jamais servir à un appelant la réponse d'un autre. Une valeur qu'un endpoint fixe lui-même n'est jamais
écrasée.
