---
type: reference
title: Configuration
description: Tous les réglages que lit ce projet, section par section, avec leur valeur par défaut et la règle qui les contrôle.
---

# Configuration

Tous les réglages que lit l'API, avec un tableau par section ; une section ajoutée par une équipe reçoit le
sien, qu'un test compare aux classes d'options. Chaque section est validée au démarrage : une valeur absente ou
hors limites arrête le host et nomme la clé. « Obligatoire » veut dire que le démarrage échoue sans elle ;
une valeur par défaut s'applique quand la clé est absente. `src/Presentation/H.Api/appsettings.json`
ne contient aucun secret, et une clé `A:B` est la variable d'environnement `A__B`.
[Déploiement](../guides/deploiement.md).

L'`appsettings.json` d'un host contient les blancs qu'un déploiement remplit et les valeurs qui diffèrent du
code, rien d'autre : toute autre clé prend la valeur par défaut de sa classe d'options, celle que montre la
colonne Default. `AppsettingsDefaultsTests` refuse une valeur que le fichier répète de sa classe d'options, si
bien que les deux ne s'écartent jamais.

La colonne Default donne ce que reçoit un déploiement. `appsettings.Development.json` sur le host, et
les valeurs par défaut que `docker-compose.yml` écrit pour une variable que `.env` laisse vide, posent par-dessus
les mêmes valeurs de développement, si bien qu'un host se comporte pareil lancé seul, sous Compose ou sous l'app
host. Par exemple, tous deux verrouillent un compte après 10 échecs pendant 1 minute, alors que la valeur par
défaut est de 5 échecs pendant 15 minutes.

## Base de données

### `ConnectionStrings`

| Key | Type | Default | Notes |
|---|---|---|---|
| `Default` | string | — | **Obligatoire.** La seule chaîne de connexion, au format Npgsql (`Host=…;Database=…;Username=…;Password=…`), utilisée par tous les contextes. Une valeur vide fait échouer l'enregistrement dans la DI. |

### `Database`

| Key | Type | Default | Notes |
|---|---|---|---|
| `MaxPoolSize` | int | `20` | 1–500. Le `Maximum Pool Size` de Npgsql, par instance. La somme sur toutes les instances, plus les connexions réservées de PostgreSQL, doit rester sous `max_connections`. |
| `CommandTimeoutSeconds` | int | `30` | 1–300. Par commande. `RequestTimeouts:Default` doit rester au-dessus de cette valeur multipliée par le nombre de nouvelles tentatives. |

## Identité et jetons

### `Jwt`

Lue seulement par les hosts qui émettent des sessions, ceux qui appellent `AddSessionTokens`
([les hosts qui détiennent la clé de signature](../features/authentification.md#les-hosts-qui-détiennent-la-clé-de-signature)).
Un host qui vérifie un identifiant de connexion qu'il n'a pas émis, ou qui ne fait que lancer les tâches de fond,
n'a pas de section `Jwt` dans ses réglages, et son déploiement n'a pas de clé.

| Key | Type | Default | Notes |
|---|---|---|---|
| `Key` | string | `""` | **Obligatoire, secret.** Clé HS256, 32 octets au moins. Hors Development, une clé qui commence par `dev-only` est refusée. |
| `PreviousKeys:<n>` | string[] | `[]` | **Secret.** Les clés qui signaient les jetons avant que `Key` les remplace : un jeton qu'elles ont signé est encore accepté, et aucun jeton n'est signé avec elles. Chacune suit les règles de `Key` et diffère d'elle et des autres. Vide hors d'une rotation : [changer la clé de signature](../guides/remplacer-la-cle-de-signature.md). |
| `Issuer` | string | `""` | **Obligatoire.** |
| `Audience` | string | `""` | **Obligatoire.** |
| `AccessTokenLifetimeInMinutes` | int | `15` | 1–1440. Un jeton d'accès ne peut pas être révoqué avant son expiration. |

### `RefreshToken`

| Key | Type | Default | Notes |
|---|---|---|---|
| `LifetimeInDays` | int | `7` | 1–90. Comptée depuis chaque rotation, pas depuis la connexion : la durée de vie glisse, donc une session rafraîchie à temps ne se termine jamais d'elle-même, sauf si `MaximumSessionLifetimeInDays` la borne. |
| `MaximumSessionLifetimeInDays` | int | — | De `LifetimeInDays` à 365 ; sans valeur, aucune borne. La durée maximale d'une session depuis sa connexion : au-delà, un rafraîchissement est refusé comme l'est un jeton expiré et l'appelant se reconnecte, et une rotation n'émet jamais un jeton qui dépasse cette durée. |
| `RetentionInDays` | int | `7` | 1–90. Combien de temps la ligne d'une autorisation expirée est gardée, pour qu'un rejeu tardif soit encore reconnu, avant que la tâche de maintenance la purge. |

### `Identity`

| Key | Type | Default | Notes |
|---|---|---|---|
| `PasswordRequiredLength` | int | `12` | 8–256 ; 8 est un plancher que la configuration ne peut pas abaisser. La seule politique de mot de passe. |
| `PasswordRequiredUniqueChars` | int | `4` | Au moins 1. |
| `PasswordRequireDigit` | bool | `true` | |
| `PasswordRequireLowercase` | bool | `true` | |
| `PasswordRequireUppercase` | bool | `true` | |
| `PasswordRequireNonAlphanumeric` | bool | `true` | |
| `LockoutEnabled` | bool | `true` | Ce qui limite les essais pour deviner un mot de passe ou un code de second facteur. |
| `LockoutMaxFailedAccessAttempts` | int | `5` | 1–20. |
| `LockoutDurationInMinutes` | int | `15` | Au moins 1. |
| `RequireConfirmedEmail` | bool | `true` | `false` est refusé. |
| `RequireUniqueEmail` | bool | `true` | `false` est refusé : l'adresse est l'identifiant. |

### `Registration`

Une inscription attend, sans compte, que le code envoyé à son adresse revienne.

| Key | Type | Default | Notes |
|---|---|---|---|
| `CodeLifetime` | timespan | `00:15:00` | 1 minute–1 heure. Combien de temps un code envoyé est accepté ; un code renvoyé ne survit jamais à son inscription. |
| `AttemptLifetime` | timespan | `01:00:00` | 5 minutes–1 jour, au moins `CodeLifetime`. Combien de temps vit une inscription depuis son début, renvois compris. |
| `MaxFailedAttempts` | int | `5` | 1–10. Essais par code ; une inscription dont le code les a tous utilisés est terminée. |
| `MaxResends` | int | `3` | 0–10. Nouveaux codes par inscription. |
| `MaxCodesPerHour` | int | `5` | 1–20. Codes émis pour une adresse dans la dernière heure, toutes inscriptions confondues ; au-delà, une inscription reçoit la réponse habituelle et aucun code n'est émis. |
| `MaxCodesPerDay` | int | `20` | 1–100, au moins `MaxCodesPerHour`. La même chose sur le dernier jour. |

### `TwoFactor`

| Key | Type | Default | Notes |
|---|---|---|---|
| `ChallengeLifetime` | timespan | `00:05:00` | 1–30 minutes. |
| `RecoveryCodeCount` | int | `10` | 1–20. |
| `Issuer` | string | `Haversack` | Non vide. Le libellé qu'affiche une application d'authentification. |

### `Passkey`

| Key | Type | Default | Notes |
|---|---|---|---|
| `ServerDomain` | string | l'hôte de la requête | L'identifiant de la partie de confiance (relying party) WebAuthn : un domaine nu. Le changer invalide toutes les passkeys. |
| `CeremonyLifetime` | timespan | `00:05:00` | 1–30 minutes. Combien de temps l'état d'un appel d'options peut être utilisé. |

### `ExternalIdentity`

| Key | Type | Default | Notes |
|---|---|---|---|
| `KeySetLifetime` | timespan | `00:15:00` | 1 minute–24 heures. Combien de temps les clés de signature d'un fournisseur restent en cache. |
| `Providers:<n>:Name` | string | — | Le nom qu'un client envoie dans `provider`. Sans fournisseur dans la liste, toute connexion externe est refusée ; aucun secret n'a sa place ici. |
| `Providers:<n>:Issuers:<m>` | string | — | Au moins un. |
| `Providers:<n>:Audiences:<m>` | string | — | Au moins une : le client id de ce projet chez le fournisseur. |
| `Providers:<n>:JwksUri` | string | — | `https` absolue. Exactement l'une des deux : celle-ci ou `MetadataAddress`. |
| `Providers:<n>:MetadataAddress` | string | — | `https` absolue. Découverte OpenID Connect ; un `jwks_uri` qu'elle nomme et qui n'est pas en `https` absolue est refusé, et aucune clé n'est récupérée. |
| `Providers:<n>:EmailVerifiedClaim` | string | `email_verified` | Le claim qui prouve l'adresse, `true` ou `"true"`. `xms_edov` pour Entra ID, que l'inscription de l'application ajoute comme claim facultatif. |
| `Providers:<n>:RequireNonce` | bool | `true` | `false` laisse une connexion par ce fournisseur omettre `nonce`, pour un SDK qui ne sait pas le définir ; un jeton n'est toujours utilisable qu'une fois, mais un jeton pris avant que son titulaire l'utilise connecte quiconque le présente. |

### `SecurityEventLog`

| Key | Type | Default | Notes |
|---|---|---|---|
| `RetentionInDays` | int | `90` | 1–3650. Ensuite, la tâche de maintenance purge l'événement, ceux des comptes supprimés compris. |
| `PurgeBatchSize` | int | `1000` | 1–100000. Lignes par instruction de suppression. |

### `IdentitySeed`

| Key | Type | Default | Notes |
|---|---|---|---|
| `Enabled` | bool | `false` | Crée un administrateur au démarrage. Lève une exception hors Development. |
| `AdminEmail` | string | `""` | Obligatoire si activé. |
| `AdminPassword` | string | `""` | **Obligatoire si activé, secret.** Aucune valeur par défaut. |

### `DataProtection`

Lue par chaque host qui compose le module d'identité ; ils partagent un même trousseau de clés en base et
portent les mêmes valeurs. Sans valeur, les clés sont stockées en clair, comme le dit
[Déploiement](../guides/deploiement.md#le-trousseau-au-repos). Un fichier absent, qui ne s'ouvre pas avec son mot
de passe ou qui ne contient pas de clé privée RSA arrête le host au démarrage et nomme la clé.

| Key | Type | Default | Notes |
|---|---|---|---|
| `CertificatePath` | string | `""` | Le chemin absolu d'un fichier PKCS#12 (`.pfx`) contenant un certificat et sa clé privée RSA, qui chiffre chaque nouvelle clé du trousseau. Passé sa date d'expiration, il chiffre encore, et le host journalise un avertissement au démarrage. |
| `CertificatePassword` | string | — | **Secret.** Le mot de passe du fichier ; vide pour un fichier qui n'en a pas. Demande `CertificatePath`. |
| `PreviousCertificatePath` | string | `""` | Le certificat que `CertificatePath` a remplacé ; il ne fait que déchiffrer les clés qu'il protégeait. Demande `CertificatePath`. |
| `PreviousCertificatePassword` | string | — | **Secret.** Le mot de passe de ce fichier. Demande `PreviousCertificatePath`. |

## Files

### `Files`

| Key | Type | Default | Notes |
|---|---|---|---|
| `ApiUploadMaxBytes` | long | `10485760` | 1 Kio–30 Mio. Le plus gros fichier envoyé par `POST /api/v1/files/uploads`. |
| `UploadWindow` | timespan | `00:30:00` | 1 minute–1 jour. Combien de temps dure l'autorisation d'un envoi direct. Avec le fournisseur `S3`, au plus `Files:Storage:S3:MaxGrantLifetime`, sinon l'application refuse de démarrer. |
| `DownloadWindow` | timespan | `00:05:00` | 1 minute–1 jour. Combien de temps dure une URL de téléchargement signée. Avec le fournisseur `S3`, au plus `Files:Storage:S3:MaxGrantLifetime`, sinon l'application refuse de démarrer. |
| `Categories:<name>:AllowedMediaTypes` | string[] | — | Au moins un `type/subtype` exact. Au moins une catégorie ; `<name>` est un slug en minuscules de 1 à 64 caractères. |
| `Categories:<name>:MaxSizeInBytes` | long | — | **Obligatoire.** 1 octet–5 Gio. |
| `Categories:<name>:Scan` | bool | `false` | Refusé tant que `Files:Scanning:Enabled` vaut false, et sur une catégorie dont `MaxSizeInBytes` dépasse `Files:Scanning:MaxScannableBytes`. |
| `Categories:<name>:VerifySignature` | bool | `true` | Les premiers octets doivent correspondre au type déclaré. Tant que la valeur est `true`, chaque type autorisé autre que `text/*` doit avoir une signature dans `StoredFileContentPolicy`, sinon l'application refuse de démarrer. Le balisage est refusé dans les deux cas. |
| `Categories:<name>:Visibility` | string | `Private` | `Private` ou `Authenticated` (tout appelant connecté lit le contenu d'un fichier disponible). |
| `Categories:<name>:UploadModes` | string[] | — | Au moins un de `Direct` et `Api`. `Direct` seul est refusé avec le fournisseur `FileSystem`. |
| `Categories:<name>:Quota:Mode` | string | `Strict` | `Strict` (un verrou sur le propriétaire et la catégorie) ou `Indicative`. |
| `Categories:<name>:Quota:MaxFiles` | int | `1000` | Par propriétaire. |
| `Categories:<name>:Quota:MaxBytes` | long | `10737418240` | Par propriétaire, les fichiers en attente comptant pour leur taille déclarée. |
| `Categories:<name>:Quota:MaxPendingUploads` | int | `20` | Par propriétaire. |

### `Files:OrphanSweep`

| Key | Type | Default | Notes |
|---|---|---|---|
| `PageSize` | int | `500` | 1–1000. Clés que le balayage des orphelins liste dans le store par page. |
| `MaxPagesPerPass` | int | `500` | 1–10000. Pages que parcourt un passage de `ReclaimOrphanedContent` avant de noter sa position et de s'arrêter ; le passage suivant reprend là. |

### `Files:Storage`

| Key | Type | Default | Notes |
|---|---|---|---|
| `Provider` | string | `S3` | `S3` ou `FileSystem`. Seule la section du fournisseur choisi est liée. |

### `Files:Storage:S3`

| Key | Type | Default | Notes |
|---|---|---|---|
| `BucketName` | string | `""` | **Obligatoire.** Réservé à cette feature : le balayage des orphelins supprime ce qu'aucune ligne ne nomme. |
| `Region` | string | `us-east-1` | |
| `Endpoint` | string | `""` | Vide pour AWS S3 ; à définir pour SeaweedFS ou un autre store qui remplit [la condition de compatibilité S3](../features/fichiers.md#stockage). |
| `PublicEndpoint` | string | `Endpoint` | Le nom qu'un client résout, signé dans chaque URL. |
| `ForcePathStyle` | bool | `false` | `true` pour un store joint par hôte et port. |
| `AccessKeyId` | string | `""` | Vide en production : le SDK résout un rôle d'instance. |
| `SecretAccessKey` | string | `""` | Secret. N'en définir qu'une des deux est refusé. |
| `AllowInsecureTransport` | bool | `false` | Pour un endpoint local en HTTP non chiffré seulement ; `true` est refusé hors Development. |
| `MaxGrantLifetime` | timespan | `00:30:00` | Combien de temps une URL signée donne un droit à son porteur : au moins `Files:UploadWindow` et `Files:DownloadWindow`, au plus 7 jours. |

### `Files:Storage:FileSystem`

| Key | Type | Default | Notes |
|---|---|---|---|
| `RootPath` | string | `""` | **Obligatoire** pour ce fournisseur, absolu, réservé à cette feature. |

### `Files:Scanning`

| Key | Type | Default | Notes |
|---|---|---|---|
| `Enabled` | bool | `false` | `false` enregistre un scanner qui ne trouve rien. |
| `Host` | string | `""` | **Obligatoire si activé.** Le démon `clamd`. |
| `Port` | int | `3310` | |
| `MaxScannableBytes` | long | `26214400` | Au moins 1 Mio, au plus le `StreamMaxLength` du démon ; un contenu plus gros est refusé. Au moins le `MaxSizeInBytes` de chaque catégorie qui scanne, sinon l'application refuse de démarrer. |

## E-mail

### `Email:Transport`

| Valeur | Adaptateur | Lit |
|---|---|---|
| `Smtp` (par défaut) | MailKit en SMTP | `Email:Smtp` |
| `Postmark` | l'API HTTP de Postmark | `Email:Postmark` |
| `None` | aucun : le démarrage ne demande ni relais ni expéditeur, et le premier e-mail envoyé lève une exception qui nomme `Email:Transport` | rien |
| toute autre valeur | aucun : le démarrage s'arrête et nomme les transports qui existent | |

### `Email`

Ce que lit chaque transport.

| Key | Type | Default | Notes |
|---|---|---|---|
| `FromAddress` | string | `""` | **Obligatoire** sauf si `Email:Transport` vaut `None`. Une adresse de boîte e-mail. |
| `FromName` | string | `""` | |

### `Email:Smtp`

| Key | Type | Default | Notes |
|---|---|---|---|
| `Host` | string | `""` | **Obligatoire** quand `Email:Transport` vaut `Smtp`. |
| `Port` | int | `587` | 1–65535. |
| `Security` | enum | `StartTls` | `None`, `Auto`, `SslOnConnect`, `StartTls`, `StartTlsWhenAvailable`. Vers un hôte autre que la boucle locale, `None`, `Auto` et `StartTlsWhenAvailable` demandent `AllowInsecureTransport`. |
| `AllowInsecureTransport` | bool | `false` | Accord explicite pour un relais non chiffré, comme Mailpit sous Compose ; `true` est refusé hors Development. |
| `UserName` | string | `null` | |
| `Password` | string | `null` | Secret. |

### `Email:Postmark`

| Key | Type | Default | Notes |
|---|---|---|---|
| `ServerToken` | string | `""` | **Secret.** Lu quand `Email:Transport` vaut `Postmark`. |
| `ApiBaseUrl` | string | `https://api.postmarkapp.com/` | Absolue ; `http` non chiffré vers la boucle locale seulement. |
| `MessageStream` | string | `outbound` | Non vide. |

### Clés d'e-mail renommées

Un host qui définit une des anciennes clés d'e-mail que liste
[la mise à niveau](../guides/mettre-a-jour-le-template.md#un-projet-qui-définit-les-anciennes-clés-de-mail), dans un fichier ou dans
l'environnement, s'arrête au démarrage et nomme la clé qui la remplace, plutôt que de ne rien lire
et d'envoyer nulle part.

### `Localization`

| Key | Type | Default | Notes |
|---|---|---|---|
| `DefaultCulture` | string | `en` | Une étiquette de langue : la langue d'un e-mail quand aucune requête n'en nomme une, et de chaque e-mail qu'envoie une tâche de fond. Lue par chaque host. |

### `PasswordReset`

| Key | Type | Default | Notes |
|---|---|---|---|
| `ResetPasswordUrl` | URI | — | **Obligatoire.** La page de réinitialisation : absolue, sans fragment, joignable depuis un navigateur, en `https` hors Development. |
| `TokenLifespan` | timespan | `01:00:00` | 5 minutes–1 jour. |

### `EmailChange`

| Key | Type | Default | Notes |
|---|---|---|---|
| `ConfirmEmailChangeUrl` | URI | — | **Obligatoire.** La page qui confirme une nouvelle adresse, mêmes règles. |
| `TokenLifespan` | timespan | `01:00:00` | 5 minutes–1 jour. |

Les deux pages suivent le contrat décrit dans [Comptes](../features/comptes.md#les-pages-quouvrent-les-liens-des-e-mails).

## La frontière HTTP

### `Cors`

| Key | Type | Default | Notes |
|---|---|---|---|
| `AllowedOrigins` | string[] | `[]` | Des origines exactes, ou `*`. Vide, aucun appel entre origines n'est autorisé. Une entrée vide est retirée avant la validation, si bien que la pile locale, qui laisse `CORS_ALLOWED_ORIGIN_0` sans valeur, n'en autorise aucune. Les identifiants de connexion (credentials) ne sont jamais autorisés. |

### `ReverseProxy`

Lue par chaque host qui sert du HTTP, et appliquée avant tout autre middleware ; chaque host placé derrière
un proxy la définit ([Derrière un proxy](../guides/deploiement.md#derrière-un-proxy)).

| Key | Type | Default | Notes |
|---|---|---|---|
| `Enabled` | bool | `false` | Désactivé, aucun en-tête de transfert n'est cru. Activé avec les deux listes vides, il est refusé. |
| `KnownProxies` | string[] | `[]` | Les adresses littérales des relais placés devant. |
| `KnownNetworks` | string[] | `[]` | Des blocs CIDR, donnés par leur adresse de réseau. |
| `ForwardLimit` | int | `1` | Exactement le nombre de proxys placés devant. |

### `SecurityHeaders`

| Key | Type | Default | Notes |
|---|---|---|---|
| `ContentSecurityPolicy` | string | `default-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'` | Envoyée dans chaque réponse de l'API. |

### `RequestLimits`

| Key | Type | Default | Notes |
|---|---|---|---|
| `MaxRequestBodyBytes` | long | `65536` | 1024–31457280. Au-delà, `413`. `POST /api/v1/files/uploads` prend à la place `Files:ApiUploadMaxBytes` plus 16 Kio, et `PUT /api/v1/spaces/{spaceId}/documents/{documentId}/content` 1 Mio et 64 Kio, sans réglage. |

### `RequestTimeouts`

| Key | Type | Default | Notes |
|---|---|---|---|
| `Default` | timespan | `00:05:00` | 1 seconde–1 heure. Plus long que le pire cas d'un appel à la base avec ses nouvelles tentatives. |

### `RateLimiting`

| Key | Type | Default | Notes |
|---|---|---|---|
| `Window` | timespan | `00:01:00` | 1 seconde–1 jour. |
| `AuthenticationPermitLimit` | int | `10` | Par fenêtre et par adresse cliente, sur les routes de connexion. Par instance. La pile Compose le lit dans `RATE_LIMITING_AUTHENTICATION_PERMIT_LIMIT`, que `dotnet cleanarch journeys` relève pour sa seule pile. |
| `GlobalPermitLimit` | int | `300` | Par fenêtre et par adresse cliente, sur toute requête sauf `/health` et `/health/ready`. Par instance. La pile Compose le lit dans `RATE_LIMITING_GLOBAL_PERMIT_LIMIT`, que `dotnet cleanarch journeys` relève pour sa seule pile. |
| `ReadinessPermitLimit` | int | `60` | Par fenêtre et par adresse cliente, sur `/health/ready`, dans un compteur à part que `GlobalPermitLimit` ne compte jamais. Par instance. |

### `ProblemTypes`

| Key | Type | Default | Notes |
|---|---|---|---|
| `BaseUri` | string | `https://haversack.example/problems` | Absolue. Préfixe le `type` de chaque document de problème ; lui donner un domaine que l'on possède. |

## Mécanismes d'exactitude

### `Concurrency`

| Key | Type | Default | Notes |
|---|---|---|---|
| `IfMatch` | `Optional` ou `Required` | `Required` | `Required` refuse par `428` une écriture sans `If-Match`. |

### `Idempotency`

| Key | Type | Default | Notes |
|---|---|---|---|
| `Enabled` | bool | `true` | `false` rend `Idempotency-Key` sans effet. |
| `Retention` | timespan | `1.00:00:00` | Plus de 0, au plus 30 jours. Combien de temps une réponse terminée peut être rejouée ; la purge l'applique. |
| `ClaimLease` | timespan | `00:15:00` | Plus de 0, au plus `Retention`. Combien de temps une réservation non terminée bloque une nouvelle tentative. La garder au-dessus de `RequestTimeouts:Default`. |
| `MaxKeyLength` | int | `128` | 1–512. |
| `MaxStoredResponseBytes` | int | `8192` | Au moins 1. Une réponse plus grande est stockée sans son corps et ne peut pas être rejouée. |

### `IdempotencyPurge`

| Key | Type | Default | Notes |
|---|---|---|---|
| `BatchSize` | int | `1000` | 1–100000. Lignes par aller-retour de la purge des clés expirées. |

## Cycle de vie et observabilité

### `Shutdown`

| Key | Type | Default | Notes |
|---|---|---|---|
| `Timeout` | timespan | `00:00:30` | Plus de 0, au plus 10 minutes. Le temps laissé aux requêtes en cours pour se terminer. |

### `OpenTelemetry`

| Key | Type | Default | Notes |
|---|---|---|---|
| `Enabled` | bool | `false` | Le seul interrupteur. Désactivé, aucune instrumentation ni aucun exportateur n'est enregistré, quoi que disent les variables `OTEL_*`. Activé, les journaux, les traces et les métriques sont exportés en OTLP, réglé par [les variables standard](#variables-standard-dopentelemetry) ; les journaux restent aussi sur la console JSON. Un journal exporté porte son message mis en forme, ses scopes et ses valeurs structurées, comme le fait la console. |

Le démarrage refuse `OtlpEndpoint`, `OtlpProtocol`, `ServiceName` et `TracesSamplingRatio` dans cette
section, chacun avec la variable qui le remplace, activé ou non, si bien qu'un export ne se tait jamais sans
prévenir.

## Tâches de fond

### `Jobs`

| Key | Type | Default | Notes |
|---|---|---|---|
| `Enabled` | bool | `true` | Si cette instance lance les tâches de fond. `false` ne lie aucune section de tâche. |

### `Jobs:Maintenance`

| Key | Type | Default | Notes |
|---|---|---|---|
| `Interval` | timespan | `01:00:00` | 1 seconde–1 jour. Un seul minuteur pour toutes les tâches de maintenance. |
| `PurgeExpiredIdempotencyKeysEnabled` | bool | `true` | |

### `Jobs:Maintenance:PurgeExpiredRefreshTokensEnabled`

| Key | Type | Default | Notes |
|---|---|---|---|
| `PurgeExpiredRefreshTokensEnabled` | bool | `true` | Une clé de `Jobs:Maintenance`, lue par les options propres à l'authentification. |

### `Jobs:Maintenance:PurgeExpiredSecurityEventsEnabled`

| Key | Type | Default | Notes |
|---|---|---|---|
| `PurgeExpiredSecurityEventsEnabled` | bool | `true` | Une clé de `Jobs:Maintenance`, lue par les options propres à l'authentification. |

### `Jobs:Maintenance:PurgeExpiredPendingRegistrationsEnabled`

| Key | Type | Default | Notes |
|---|---|---|---|
| `PurgeExpiredPendingRegistrationsEnabled` | bool | `true` | Une clé de `Jobs:Maintenance`, lue par les options propres à l'authentification. |

### `Jobs:Maintenance:PurgeUnconfirmedAccountsEnabled`

| Key | Type | Default | Notes |
|---|---|---|---|
| `PurgeUnconfirmedAccountsEnabled` | bool | `true` | Une clé de `Jobs:Maintenance`, lue par les options propres à l'authentification. Supprime les comptes que plus personne ne peut confirmer. |

### `Jobs:Maintenance:SweepOrphanedUserDataEnabled`

| Key | Type | Default | Notes |
|---|---|---|---|
| `SweepOrphanedUserDataEnabled` | bool | `true` | Une clé de `Jobs:Maintenance`. La garantie derrière la suppression de compte : la garder activée. |

### `Jobs:Maintenance:CreateMissingStarterFoldersEnabled`

| Key | Type | Default | Notes |
|---|---|---|---|
| `CreateMissingStarterFoldersEnabled` | bool | `true` | Une clé de `Jobs:Maintenance`, lue par les options propres à la bibliothèque. Désactivé, un espace resté sans dossiers de départ n'en reçoit pas. |

### `Jobs:Maintenance:EraseContentOfVanishedSpacesEnabled`

| Key | Type | Default | Notes |
|---|---|---|---|
| `EraseContentOfVanishedSpacesEnabled` | bool | `true` | Une clé de `Jobs:Maintenance`, lue par les options propres à la bibliothèque. Désactivé, les dossiers et les documents d'un espace disparu restent. |

### `Jobs:Files`

| Key | Type | Default | Notes |
|---|---|---|---|
| `InspectDepositedFilesInterval` | timespan | `00:01:00` | 10 secondes–1 heure. Une latence que les utilisateurs ressentent. |
| `InspectDepositedFilesEnabled` | bool | `true` | Désactivé, aucun envoi ne devient jamais lisible. |
| `InspectDepositedFilesBatchSize` | int | `20` | 1–500. Fichiers que décide un passage d'inspection ; avec l'intervalle, les envois qui deviennent lisibles par minute. |
| `PurgeAbandonedRegistrationsInterval` | timespan | `01:00:00` | |
| `PurgeAbandonedRegistrationsEnabled` | bool | `true` | |
| `ReclaimOrphanedContentInterval` | timespan | `12:00:00` | |
| `ReclaimOrphanedContentEnabled` | bool | `true` | La garder activée : sans elle, les octets des fichiers supprimés restent. |

## Spaces

### `Spaces`

| Key | Type | Default | Notes |
|---|---|---|---|
| `MaxActiveSpaces` | int | `3` | 2–1000. Le nombre d'espaces actifs qu'un compte peut avoir ; à ce nombre ou au-delà, une création est refusée. Les espaces déjà là restent. |

## Beyond the sections

### Non configurable

Des constantes dans le code ; pour en faire varier une selon l'environnement, la promouvoir en classe d'options
avec un validateur.

| Comportement | Valeur | Où |
|---|---|---|
| HTTP sortant | 10 s par tentative, 30 s en tout, 3 nouvelles tentatives pour les verbes sûrs | `AddOutboundHttp`, [Mécanismes partagés](../architecture/mecanismes-partages.md#http-sortant) |
| `Cache-Control` sur les lectures | `private, no-cache` | `CacheHeaderExtensions` |
| Contrôles de disponibilité | la base de données, l'état d'arrêt | `HealthEndpoints` |
| Plus long `search`, et plus long `text` de la recherche dans un espace | 100 caractères | `SearchTerm.MaxLength` |
| Plus long curseur | 512 caractères | `Cursor.MaxEncodedLength` |
| Taille de page, champs de tri | par feature | l'`ICollectionPolicy` de chaque feature |
| Jeton de rafraîchissement | 32 octets aléatoires, empreinte SHA-256 | `RefreshTokenIssuer` |
| Plus gros fichier | 5 Gio | `FileSize.MaxBytes` |
| Cache de la liste des tags utilisés | 1 minute | `UsedTagsCache.Lifetime` |

### Clés standard d'ASP.NET Core

| Key | Notes |
|---|---|
| `Logging:LogLevel:*` | Les niveaux par catégorie ; la sortie est en JSON sur la console. |
| `AllowedHosts` | Filtrage des hôtes ; `*` par défaut. |
| `ASPNETCORE_ENVIRONMENT` | `Development` charge `appsettings.Development.json`, sert OpenAPI et Scalar, applique les migrations au démarrage et autorise la création du compte administrateur initial. |
| `ASPNETCORE_HTTP_PORTS` | `8080` dans le conteneur. Ne pas définir aussi `ASPNETCORE_URLS`, qui l'emporte. |

### Variables standard d'OpenTelemetry

Lues par le SDK une fois `OpenTelemetry:Enabled` activé ; [l'observabilité](../features/observabilite.md#export)
dit ce que règle chacune et ce qu'il ne faut jamais définir.

| Variable | Notes |
|---|---|
| `OTEL_EXPORTER_OTLP_ENDPOINT` | Le collecteur des journaux, des traces et des métriques ; `http://localhost:4317` sans valeur. |
| `OTEL_EXPORTER_OTLP_PROTOCOL` | `grpc`, la valeur par défaut, ou `http/protobuf`. |
| `OTEL_EXPORTER_OTLP_HEADERS` | Les en-têtes qu'envoie chaque export, comme la clé d'un collecteur. |
| `OTEL_SERVICE_NAME` | Le nom du service ; sans valeur, le nom de l'assembly du host. |
| `OTEL_RESOURCE_ATTRIBUTES` | D'autres attributs de ressource ; un `service.instance.id` ici remplace le nom de la machine. |
| `OTEL_TRACES_SAMPLER`, `OTEL_TRACES_SAMPLER_ARG` | L'échantillonneur ; sans valeur, toutes les traces, un enfant suivant son parent. |
