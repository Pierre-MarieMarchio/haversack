---
type: reference
title: Référence de l'API
description: Toutes les routes de l'API et tous les codes de refus qu'elle répond.
---

# Référence de l'API

Toutes les routes et tous les `code` de refus. Les règles que suivent tous les endpoints sont dans
[API HTTP](../architecture/api-http.md). En Development, le document OpenAPI est à
`/openapi/v1.json` et Scalar à `/scalar/v1`. Une réponse donne chaque instant en UTC ; un instant envoyé
avec un autre décalage (`2026-11-04T10:00:00+02:00`) est accepté, et la réponse donne le même instant
(`2026-11-04T08:00:00Z`).
Une route demande un appelant connecté, sauf si elle est marquée anonyme ; la ressource d'un autre appelant
répond `404`.

## Routes

### Health

| Method | Route | Success | Notes |
|---|---|---|---|
| GET | `/health` | 200 | Anonyme. Vivacité : ne vérifie rien. |
| GET | `/health/ready` | 200 | Anonyme. Disponibilité : la base de données et l'état d'arrêt ; `503` sinon, et `429` au-delà de `RateLimiting:ReadinessPermitLimit`, une limite à part (`/health` n'en a pas). |

### Authentification

Under `/api/v1/auth` ; † marque les routes soumises à `RateLimiting:AuthenticationPermitLimit`. Une route qui
[réauthentifie](../features/authentification.md#réauthentification) prend `currentPassword`, plus
`twoFactorCode` quand le second facteur est armé ; un compte sans mot de passe doit à la place s'être connecté
il y a moins de cinq minutes.

| Method | Route | Success | Notes |
|---|---|---|---|
| POST | `/register` † | 202 | Anonyme. Toujours `{"status":"pending","registrationId":"…"}` ; l'adresse apprend par e-mail ce qui s'est passé, et reçoit un code si elle est libre. Aucun compte n'existe encore. |
| POST | `/register/verify` † | 200 | Anonyme. `registrationId` et le `code` reçu par e-mail ; crée le compte confirmé et répond comme `login`. |
| POST | `/register/resend` † | 202 | Anonyme. `registrationId` ; envoie un nouveau code dans les limites de l'inscription, avec la même réponse dans tous les cas. |
| POST | `/confirm-email` † | 410 | Anonyme. Retirée : répond `auth.emailConfirmation.retired` et ne fait rien. |
| POST | `/resend-confirmation-email` † | 410 | Anonyme. Retirée : répond `auth.emailConfirmation.retired` et ne fait rien. |
| POST | `/login` † | 200 | Anonyme. `status` vaut `authenticated` (avec `tokens`) ou `twoFactorRequired` (avec `challengeToken`). |
| POST | `/login/two-factor` † | 200 | Anonyme. Le défi et un code ou un code de récupération ; répond comme `login`. |
| POST | `/login/external` † | 200 | Anonyme. `provider`, `idToken` et le `nonce` dont le jeton porte le SHA-256, facultatif pour un fournisseur dont `RequireNonce` vaut `false` ; répond comme `login`, plus `accountCreated`. |
| POST | `/passkeys/sign-in/options` † | 200 | Anonyme. Les options de `navigator.credentials.get()` et l'`authenticationState` scellé. |
| POST | `/passkeys/sign-in` † | 200 | Anonyme. L'assertion et l'état ; toujours `authenticated`. |
| POST | `/refresh` † | 200 | Anonyme. Consomme le jeton de rafraîchissement, renvoie une nouvelle paire. |
| POST | `/logout` † | 204 | Anonyme. Met fin à la session du jeton de rafraîchissement ; idempotent. |
| POST | `/forgot-password` † | 204 | Anonyme. Même réponse, que l'adresse existe ou non. |
| POST | `/reset-password` † | 204 | Anonyme. `email`, `token`, `newPassword` ; met fin à toutes les sessions. |
| POST | `/logout-all` | 204 | Met fin à toutes les sessions de l'appelant. |
| GET | `/sessions` | 200 | Les sessions en cours de l'appelant, la session actuelle étant marquée. |
| DELETE | `/sessions/{sessionId}` | 204 | Met fin à une des sessions de l'appelant. |
| GET, HEAD | `/me` | 200 | Le profil et les rôles de l'appelant. |
| GET | `/me/security-events` | 200 | Le journal de sécurité de l'appelant, du plus récent au plus ancien, paginé par décalage. |
| POST | `/change-password` † | 204 | Le mot de passe actuel, vérifié comme le ferait une réauthentification, et le nouveau ; met fin à toutes les autres sessions. |
| POST | `/change-email` † | 204 | La nouvelle adresse ; réauthentifie ; envoie un e-mail à la nouvelle adresse. |
| POST | `/confirm-email-change` † | 204 | `newEmail` et `token`, tirés du lien reçu par e-mail. |
| POST | `/delete-account` † | 204 | Réauthentifie ; le compte et ses sessions disparaissent aussitôt. |
| POST | `/two-factor/setup` † | 200 | Prépare une clé ; change le tampon de sécurité, donc se reconnecter avant de confirmer. |
| POST | `/two-factor/confirm` † | 200 | Le mot de passe actuel, vérifié comme le ferait une réauthentification, et un code ; arme le facteur, renvoie dix codes de récupération, met fin à toutes les autres sessions. |
| POST | `/two-factor/disable` † | 204 | Réauthentifie, code compris ; met fin à toutes les autres sessions. |
| POST | `/passkeys/register/options` † | 200 | Les options de `navigator.credentials.create()` et le `registrationState` scellé. |
| POST | `/passkeys/register` † | 200 | L'identifiant de connexion (credential), l'état, un nom facultatif ; réauthentifie. |
| GET | `/passkeys` | 200 | Les passkeys de l'appelant, de la plus récente à la plus ancienne. |
| POST | `/passkeys/{credentialId}/remove` † | 204 | Réauthentifie ; en retire une, met fin à toutes les autres sessions. |

Les routes de connexion, `refresh` et `logout` acceptent `X-Refresh-Token-Mode: cookie`
([mode cookie](../features/authentification.md#navigateurs--le-cookie-du-jeton-de-rafraîchissement)).

### Administration des comptes

Under `/api/v1/auth/accounts`, politique `Administrator` ; une écriture sur son propre compte répond `403`.

| Method | Route | Success | Notes |
|---|---|---|---|
| GET | `/` | 200 | Les comptes par adresse, paginés par décalage ; `email` filtre par préfixe. |
| POST | `/{userId}/lockout` | 204 | Verrouille le compte sans limite de durée. |
| DELETE | `/{userId}/lockout` | 204 | Lève le verrouillage. |
| PUT | `/{userId}/roles/{role}` | 204 | Accorde un rôle (`Admin`) ; `400` s'il est inconnu ou déjà détenu. |
| DELETE | `/{userId}/roles/{role}` | 204 | Retire un rôle ; `400` s'il est inconnu ou non détenu. |
| DELETE | `/{userId}/two-factor` | 204 | Désarme le second facteur. |
| DELETE | `/{userId}` | 204 | Supprime le compte. |
| GET | `/{userId}/security-events` | 200 | Le journal de sécurité de ce compte ; une page vide, jamais `404`, puisque le journal survit au compte. |

### Files

Under `/api/v1/files` ; les parcours sont dans [Fichiers](../features/fichiers.md).

| Method | Route | Success | Notes |
|---|---|---|---|
| GET | `/` | 200 | Les fichiers de l'appelant, paginés ; tri par `name`, `registeredAt`, `availableAt` (par décalage seulement) ; `search` sur le nom, filtre `state`. |
| GET, HEAD | `/{fileId}` | 200 | Métadonnées et `ETag` ; `304` si `If-None-Match` correspond. |
| GET | `/{fileId}/content` | 302 | Vers une URL signée, `no-store` ; `200` avec les octets sur le store `FileSystem`. |
| POST | `/` | 201 | Enregistre un envoi direct, renvoie l'autorisation. `Idempotency-Key` accepté. |
| POST | `/uploads` | 201 | `multipart/form-data` avec une seule partie nommée `file` (`400` sur `file` s'il n'y en a aucune ou plusieurs) ; enregistre, stocke et confirme. Non idempotent. |
| POST | `/{fileId}/confirm` | 200 | Vérifie le dépôt ; le fichier devient `deposited`. Exige `If-Match`. |
| PUT | `/{fileId}/tags` | 200 | Remplace l'ensemble des tags ; exige `If-Match`. |
| GET | `/tags` | 200 | Les tags que l'appelant a utilisés, à travers un cache d'une minute. |
| DELETE | `/{fileId}` | 204 | Exige `If-Match`. |

### Maintenance

Under `/api/v1/maintenance`, politique `Administrator` ; chacune répond `200` et les lignes supprimées.

| Method | Route | Removes |
|---|---|---|
| DELETE | `/idempotency-keys/expired` | les clés d'idempotence au-delà de `Idempotency:Retention` |
| DELETE | `/refresh-tokens/expired` | les lignes de jetons de rafraîchissement au-delà de `RefreshToken:RetentionInDays` |
| DELETE | `/security-events/expired` | les événements de sécurité au-delà de `SecurityEventLog:RetentionInDays` |
| DELETE | `/pending-registrations/expired` | les inscriptions en attente dont la durée de vie est passée et dont le dernier code a plus d'un jour |
| DELETE | `/accounts/unconfirmed` | les comptes jamais confirmés, avec ou sans connexion externe, comme le fait la suppression par un administrateur |

### Spaces

Under `/api/v1/spaces`.

| Method | Route | Success | Notes |
|---|---|---|---|
| GET | `/` | 200 | Les espaces dont l'appelant est propriétaire, paginés par décalage ; tri par `lastModifiedAt`, le plus récent d'abord par défaut. |
| GET | `/limit` | 200 | `active`, le nombre d'espaces actifs de l'appelant, et `limit`, le nombre permis. |
| GET, HEAD | `/{spaceId}` | 200 | |
| POST | `/` | 201 | `Idempotency-Key` accepté. À la limite d'espaces actifs, `409` `space.limitReached`. |

### Library

Under `/api/v1/spaces/{spaceId}`. Au MVP, pour le propriétaire de l'espace seul.

| Method | Route | Success | Notes |
|---|---|---|---|
| GET | `/folders` | 200 | Les dossiers de l'espace, dans l'ordre gardé, « Non classés » en dernier, sans pagination, chacun avec `documentCount`, son nombre de documents ; `404` `space.notFound` pour un espace absent ou à un autre appelant. |
| GET | `/folders/{folderId}/documents` | 200 | Les documents du dossier, paginés par décalage, 20 par page par défaut et 100 au plus ; tri par `lastModifiedAt`, le plus récent d'abord par défaut ; chacun avec son titre et ses dates ; `404` `folder.notFound` pour un dossier qui n'est pas de l'espace. |
| POST | `/documents` | 201 | `title` et, au choix, `folderId` ; sans lui, le document va dans « Non classés » ; `404` `folder.notFound` pour un dossier qui n'est pas de l'espace. À 2 000 documents dans l'espace, `409` `document.limitReached`. `Idempotency-Key` accepté. Répond comme la lecture d'un document, `blocks` vide. |
| GET, HEAD | `/documents/{documentId}` | 200 | Le titre, le dossier, les dates, `contentFormat` et `blocks`, dans l'ordre, chacun avec son `type` et son `content`, avec l'`ETag` ; `404` `document.notFound` pour un document qui n'est pas de l'espace. |
| PATCH | `/documents/{documentId}` | 204 | `If-Match` requis. `title`, de 500 caractères au plus sans les espaces des bords ; absent, le titre reste, et l'accès et la version sont contrôlés quand même. Répond sans corps, avec l'`ETag` courant. Un titre vide, fait d'espaces, `null` ou trop long, et une propriété inconnue : `400` ; `404` `document.notFound` pour un document qui n'est pas de l'espace. |
| PUT | `/documents/{documentId}/content` | 204 | `If-Match` requis. `contentFormat`, à `1`, et `blocks`, dans l'ordre, chacun avec son `type`, `TEXT`, et son `content` ; la liste remplace tous les blocs, et `[]` vide le document. Répond sans corps, avec le nouvel `ETag`. Une propriété inconnue, un contenu hors de la liste fermée ou plus de 1 000 blocs : `400`, et au-delà de 1 000, aucun bloc n'est contrôlé ; plus de 1 Mio de contenu : `413` `document.tooLarge` ; `404` `document.notFound` pour un document qui n'est pas de l'espace. Le corps a 1 Mio et 64 Kio au plus. |

### Search

Under `/api/v1/spaces/{spaceId}`. Au MVP, pour le propriétaire de l'espace seul.

| Method | Route | Success | Notes |
|---|---|---|---|
| POST | `/search` | 200 | `text`, la partie de titre cherchée, 100 caractères au plus sans les espaces des bords. Rend `results`, les 20 premiers documents par titre, chacun avec `id`, `title` et `lastChangedAt`, et `totalCount`, le nombre de ceux qui correspondent. `400` `request.validationFailed` sur `text` s'il est vide, trop long, contient U+0000, ou s'il n'en reste rien une fois simplifié ; `404` `space.notFound` pour un espace absent ou à un autre appelant. Ni `Idempotency-Key`, ni `If-Match` : rien n'est écrit. |

## Error codes

Brancher sur le `code` d'un refus, jamais sur son `detail`.

### Authentification et autorisation

| `code` | Status | When |
|---|---|---|
| `auth.required` | 401 | Aucun jeton valide, une route qui ne correspondait à rien, ou un compte supprimé depuis |
| `auth.forbidden` | 403 | Authentifié, mais la politique de l'endpoint n'est pas satisfaite |
| `auth.login.invalidCredentials` | 401 | Une seule réponse pour une adresse inconnue, un mauvais mot de passe, une adresse non confirmée et un verrouillage |
| `auth.login.invalidTwoFactorChallenge` | 401 | Le défi est inconnu, consommé ou expiré, le code est faux ou déjà consommé, ou le compte est verrouillé |
| `auth.refreshToken.invalid` | 401 | Inconnu, expiré, révoqué ou rejoué ; en mode cookie, aucun cookie |
| `auth.externalSignIn.refused` | 401 | Un fournisseur inconnu ou un jeton dont la vérification a échoué |
| `auth.passkeySignIn.invalid` | 401 | Tout refus de connexion par passkey |
| `auth.registration.invalid` | 400 | Une seule réponse pour un code faux, expiré ou consommé, une inscription inconnue et une inscription pour une adresse déjà prise |
| `auth.registration.alreadyRegistered` | 409 | Un code prouvé dont l'adresse a été prise par un compte depuis son envoi ; l'adresse est prévenue par e-mail |
| `auth.registration.signInRequired` | 403 | Un code prouvé a créé le compte, mais le compte ne peut pas se connecter maintenant, car verrouillé depuis ; le client envoie son titulaire vers `login` |
| `auth.emailConfirmation.retired` | 410 | `confirm-email` ou `resend-confirmation-email`, retirées au profit du code envoyé par e-mail |
| `auth.resetPassword.invalid`, `auth.changeEmail.invalid` | 400 | Le jeton est inconnu, consommé ou expiré |
| `auth.account.lockedOut` | 403 | Une route qui réauthentifie, `two-factor/confirm` ou `change-password`, appelée par un compte verrouillé par ses échecs ou par un administrateur |
| `auth.account.reAuthenticationRequired` | 401 | Une route qui réauthentifie, appelée par un compte sans mot de passe dont la connexion date de plus de cinq minutes ; la réponse porte `WWW-Authenticate: Bearer error="insufficient_user_authentication", max_age=300`, ce qu'une nouvelle connexion satisfait et qu'un rafraîchissement ne satisfait pas |
| `auth.account.notFound` | 404 | Une action d'administration qui ne désigne aucun compte |
| `auth.session.notFound` | 404 | Une session qui n'est pas celle de l'appelant |
| `auth.passkey.notFound` | 404 | Une passkey qui n'est pas celle de l'appelant |
| `auth.passkey.registrationRejected` | 400 | La cérémonie est vérifiée, mais le store a refusé l'identifiant de connexion |
| `auth.twoFactor.alreadyEnabled` | 409 | Préparer ou confirmer un facteur déjà armé |
| `auth.account.cannotDeleteSelf`, `auth.lockout.cannotTargetSelf`, `auth.roles.cannotTargetSelf`, `auth.twoFactor.cannotTargetSelf` | 403 | Un administrateur qui vise son propre compte |
| `auth.account.deletionRejected`, `auth.lockout.rejected`, `auth.twoFactor.setupRejected`, `auth.twoFactor.enableRejected`, `auth.twoFactor.disableRejected`, `auth.twoFactor.administrativeDisableRejected` | 400 | Le store a refusé le changement ; rien n'a changé |

### Resources

| `code` | Status | When |
|---|---|---|
| `storedFile.notFound` | 404 | Absent, ou à un autre appelant, sauf un fichier disponible d'une catégorie `Authenticated` |
| `storedFile.notAvailable` | 409 | Pas encore de verdict, ou le store ne détient plus le contenu |
| `storedFile.quarantined` | 409 | Inspecté et refusé ; ne devient jamais disponible |
| `storedFile.depositMissing` | 409 | `confirm` n'a trouvé aucun dépôt |
| `storedFile.quotaExceeded` | 409 | Le quota du propriétaire dans la catégorie, en fichiers, en octets ou en envois en attente |
| `storedFile.quotaBusy` | 409 | Le verrou du quota a été tenu plus de 10 secondes ; rien n'est écrit, réessayer |
| `storedFile.directUploadUnavailable` | 409 | Le store ne sait pas signer, ou la catégorie n'autorise que les envois par l'API |
| `storedFile.apiUploadUnavailable` | 409 | La catégorie n'autorise que les envois directs |
| `domain.invariantViolated` | 409 | Une règle du domaine a refusé le changement |
| `concurrency.conflict` | 409 | La ligne a changé entre la lecture faite par l'écriture et son commit ; recharger et réessayer |
| `uniqueness.conflict` | 409 | Une écriture a violé un index unique auquel aucun endpoint ne répond par un code à lui ; l'autre requête a gagné, relire avant d'écrire de nouveau |
| `space.notFound` | 404 | Absent, ou à un autre appelant |
| `space.limitReached` | 409 | Le compte a déjà `Spaces:MaxActiveSpaces` espaces actifs, ou plus ; rien n'est écrit |
| `space.limitBusy` | 409 | Le verrou de la limite du compte a été tenu plus de 10 secondes ; rien n'est écrit, réessayer |
| `folder.notFound` | 404 | Un dossier qui n'est pas de l'espace, à la création d'un document ou à la liste de ses documents |
| `document.notFound` | 404 | Un document qui n'est pas de l'espace |
| `document.tooLarge` | 413 | Les contenus des blocs envoyés dépassent ensemble 1 Mio, en octets UTF-8, tels que reçus ; rien n'est écrit |
| `document.limitReached` | 409 | L'espace a déjà 2 000 documents ; rien n'est écrit |
| `document.limitBusy` | 409 | Le verrou de la limite de documents de l'espace a été attendu plus de 10 secondes ; rien n'est écrit, réessayer |

### La requête elle-même

| `code` | Status | When |
|---|---|---|
| `request.validationFailed` | 400 | Une valeur du corps, de la route ou de la requête (query) refusée à l'entrée ; les champs sont dans `errors` |
| `request.malformed` | 400 | Un refus du framework ou d'un middleware sans code plus précis |
| `paging.invalid`, `sort.invalid`, `filter.invalid`, `cursor.invalid` | 400 | Une borne du contrat des collections |
| `precondition.malformed` | 400 | `If-Match` n'est ni `*` ni une liste d'entity tags entre guillemets |
| `precondition.failed` | 412 | L'`If-Match` est périmé, ou vaut `*` pour une ressource absente |
| `precondition.required` | 428 | Aucun `If-Match` n'a été envoyé, sauf si `Concurrency:IfMatch` vaut `Optional` |
| `idempotency.keyInvalid` | 400 | La clé est vide ou trop longue |
| `idempotency.callerNotIdentifiable` | 400 | Une clé sur une requête sans appelant identifiable |
| `idempotency.keyReused` | 409 | La même clé avec une query string, un `Content-Type` ou un corps différents |
| `idempotency.inProgress` | 409 | La première requête sous cette clé n'est pas terminée |
| `idempotency.notReplayable` | 409 | La requête a abouti, et le corps de sa réponse n'a pas été gardé : trop grand, ou pas un objet |
| `route.notFound` | 404 | Aucune route ne correspond |
| `request.methodNotAllowed` | 405 | Une route qui ne sert aucune action pour cette méthode |
| `request.notAcceptable` | 406 | |
| `request.tooLarge` | 413 | Au-delà de `RequestLimits:MaxRequestBodyBytes` |
| `request.unsupportedMediaType` | 415 | Un corps dont aucune action ne lit le type de média |
| `rateLimit.exceeded` | 429 | Avec `Retry-After` |
| `request.timeout` | 504 | Au-delà de `RequestTimeouts:Default` avant le début de la réponse |
| `request.cancelled` | 499 | Le client est parti |
| `server.unexpected` | 500 | Aucun texte d'exception ; le `traceId` fait le lien avec le journal |
| `request.failed` | any | Un statut qu'aucun autre code ne nomme |

Un enregistrement de passkey dont la vérification échoue répond `request.validationFailed` sur `credential`.
Un appelant anonyme sur une route inconnue reçoit `401` `auth.required`, pas `404`.
Sur `POST /api/v1/files/uploads`, `request.tooLarge` s'applique au-delà de `Files:ApiUploadMaxBytes` plus
16 Kio, et sur `PUT /api/v1/spaces/{spaceId}/documents/{documentId}/content`, au-delà de 1 Mio et 64 Kio.
