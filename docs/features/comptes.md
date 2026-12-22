---
type: feature
title: Comptes
description: Comment vit un compte dans ce projet, de sa création à sa suppression.
---

# Comptes

Comment vit un compte dans ce projet, de sa création à sa suppression. La façon dont un appelant se connecte est dans
[Authentification](authentification.md) ; chaque route nommée ici est dans la [référence de l'API](../reference/api.md).
Ce que le produit demande à un compte commence par [son besoin](comptes/besoin.md).

## Inscription et confirmation de l'adresse e-mail

L'adresse e-mail est le seul identifiant d'un compte : il n'y a pas de nom d'utilisateur, et le `UserName` d'Identity
reste égal à l'adresse. Un index unique sur l'adresse normalisée le garantit.

Un compte n'existe qu'une fois son adresse prouvée par un code envoyé par e-mail. `POST /api/v1/auth/register` prend
`email` et `password`, ne crée aucun compte, et répond toujours `202` `{"status":"pending","registrationId":"…"}`.
L'inscription attend, avec l'empreinte du mot de passe et la langue de la requête, jusqu'à ce que
`POST /api/v1/auth/register/verify` rapporte son `registrationId` avec le code à huit chiffres envoyé à l'adresse. Le
compte est alors créé avec son adresse confirmée et le mot de passe de cette inscription, toutes les autres
inscriptions de l'adresse prennent fin, et la réponse est celle de `login`. Un code ne prouve l'adresse que pour
l'inscription pour laquelle il a été envoyé : le code d'une inscription n'en vérifie aucune autre, même pour la même
adresse. `POST /api/v1/auth/register/resend` prend le `registrationId`, envoie un nouveau code qui remplace le
précédent, dans la langue que garde l'inscription plutôt que dans celle du renvoi, et répond toujours `202`. L'e-mail
porte le code et aucun lien : le client qui a fait l'inscription garde donc le `registrationId` et demande le code sur
sa propre page. `confirm-email` et `resend-confirmation-email` répondent `410` `auth.emailConfirmation.retired` et ne
font rien.

L'adresse apprend par e-mail ce qui s'est passé : un code pour une adresse libre, un avis avec des indications pour se
connecter ou réinitialiser le mot de passe pour une adresse qu'un compte détient. Tout refus de `register/verify` est
le même `400` `auth.registration.invalid`, quelle que soit la raison : un code faux, expiré ou déjà utilisé, une
inscription inconnue, ou une inscription pour une adresse déjà prise, qu'aucun code ne vérifie. Seul le détenteur de
la boîte aux lettres atteint le `409` `auth.registration.alreadyRegistered`, quand un compte a pris l'adresse après
l'envoi du code ; l'avis part à l'adresse. Un code prouvé dont le nouveau compte ne peut pas se connecter aussitôt,
parce qu'il a été verrouillé entre-temps, répond `403` `auth.registration.signInRequired` plutôt que le `400` : le
compte existe et le code est utilisé, donc le redemander ne mènerait nulle part, et `login` est l'étape suivante. Un
`400` de `register` ne porte jamais que sur les valeurs envoyées (format de l'adresse, politique de mot de passe),
jamais sur le fait que l'adresse soit prise.

La section `Registration` de la [configuration](../reference/configuration.md) borne chaque inscription : par défaut,
un code est accepté pendant quinze minutes et pour cinq essais, une inscription vit une heure depuis son début,
renvois compris, et elle est renvoyée trois fois au plus. Un essai est dépensé avant la comparaison du code, dans une
seule mise à jour conditionnelle : des essais envoyés ensemble n'en dépensent donc pas plus qu'un code n'en permet.
Une même adresse reçoit au plus cinq codes par heure et vingt par jour, toutes inscriptions et tous clients confondus.
Au-delà de ce budget, une inscription répond comme d'habitude et rien n'est envoyé : qui dépense le budget d'une
adresse retarde donc d'un jour au plus l'inscription de son détenteur. Chaque inscription ou renvoi ainsi retenu
enregistre un événement de sécurité `RegistrationCodeWithheld`, sans changer la réponse ; comme tout événement, il ne
nomme aucune adresse, seulement le compte qui détient l'adresse s'il y en a un
([le journal de sécurité](#le-journal-de-sécurité)). L'inscription stockée garde une empreinte du secret de son identifiant
et une de son code, jamais l'un ni l'autre. `PendingRegistrationsServiceTests` vérifie chaque limite, et
`RegistrationFlowTests` le parcours par HTTP.

Toutes les routes anonymes suivent une même règle : leur réponse ne dit jamais si une adresse a un compte ici, car
cette réponse est la première étape du bourrage d'identifiants et de l'hameçonnage ciblé. L'inscription et le
changement d'adresse répondent de la même façon à toute requête bien formée, et l'e-mail prévient le détenteur de
l'adresse, la seule personne en droit de savoir. Une inscription pour une adresse déjà prise prend la même forme et
fait le même travail, dérivation de clé du mot de passe comprise, et ne stocke aucun mot de passe ; l'identifiant est
aléatoire, donc toutes les réponses ont la même forme et la même longueur. Une connexion refusée répond une seule
erreur quelle que soit la raison, jusqu'au message, et dépense aussi une dérivation de clé de mot de passe quelle que
soit la raison : une adresse inconnue, un compte verrouillé ou non confirmé et un compte sans mot de passe, créé par
un fournisseur externe, dérivent chacun une clé leurre là où Identity n'en dériverait aucune (`AccountsServiceTests`).
La réinitialisation répond à l'identique que l'adresse existe ou non, et aussi vite : l'inscription, son renvoi et la
réinitialisation écrivent leur e-mail dans la requête mais l'envoient après la réponse, donc l'aller-retour du relais
n'atteint jamais la réponse ([E-mail](email.md#les-e-mails-de-compte-partent-après-la-réponse)). Un processus qui s'arrête
brutalement perd les e-mails encore en file ; `register/resend` et `forgot-password` permettent à un appelant d'en
obtenir un autre. Les `400` sur les valeurs envoyées sont décidés avant la recherche de l'adresse, donc leur ordre ne
révèle rien non plus, et les routes anonymes ont un débit limité par adresse du client, donc les réponses uniformes
sont lentes à sonder. Un client ne peut donc pas dire « cette adresse est prise » à côté du champ. `RegisterTests`,
`VerifyRegistrationTests` et `RegistrationFlowTests` vérifient l'inscription ; `LoginUniformityTests` et `LoginTests`
comparent chaque refus à un littéral et les refus entre eux, donc un changement qui les déplace tous et un changement
qui les sépare échouent l'un comme l'autre. La règle ne protège rien si le produit rend de toute façon les adresses
publiques.

Un compte dont l'adresse n'est pas confirmée ne peut pas l'être : aucune route ne le fait. Un tel compte ne se
connecte pas plus qu'une adresse inconnue, une réinitialisation de mot de passe l'ignore, et une inscription vérifiée
ou une [connexion externe](authentification.md#se-connecter-avec-google-microsoft-ou-apple) à son adresse le remplace ; le
compte remplacé est enregistré et annoncé comme un compte supprimé. La purge de maintenance supprime ces comptes quel
que soit leur âge, avec la même règle pour celui qui détient une connexion externe, qui ne se connecte par aucune
méthode non plus, et les inscriptions mortes un jour après leur dernier code ([Tâches de fond](taches-de-fond.md)).

Un compte garde une langue : celle de la requête qui l'a inscrit, puis celle de chaque connexion, telle que
`ICurrentLanguage` la lit ([E-mail](email.md#templates-et-langues)). Un e-mail écrit hors d'une requête n'a aucune
requête où la lire, et `IUserAccountDirectory` donne cette langue avec l'adresse. `ConfirmedAccountEnrolmentTests` et
`SessionTokensServiceCommitTests` vérifient les deux écritures.

## Réinitialisation du mot de passe et changement d'adresse

| Action | Route | Ce qu'elle prend | Ce qu'elle termine |
|---|---|---|---|
| Demander une réinitialisation | `POST /api/v1/auth/forgot-password` | l'adresse ; `204` qu'elle existe ou non | rien |
| Réinitialiser | `POST /api/v1/auth/reset-password` | l'adresse, le jeton, le nouveau mot de passe | toutes les sessions |
| Changer le mot de passe | `POST /api/v1/auth/change-password` | le mot de passe actuel et le nouveau | toutes les autres sessions |
| Demander à changer l'adresse | `POST /api/v1/auth/change-email` | la nouvelle adresse ; [réauthentifie](authentification.md#réauthentification) | rien |
| Confirmer la nouvelle adresse | `POST /api/v1/auth/confirm-email-change` | la nouvelle adresse, le jeton ; authentifiée ; envoie un avis à l'adresse précédente | toutes les sessions |

Chaque jeton envoyé par e-mail a son propre fournisseur et sa propre durée de vie : une heure pour une
réinitialisation (`PasswordReset:TokenLifespan`) et pour un changement d'adresse (`EmailChange:TokenLifespan`), donc
le jeton d'un usage n'en ouvre jamais un autre. Un changement d'adresse qui nomme une adresse détenue par un autre
compte répond aussi `204`, et envoie à cette adresse un avis au lieu d'un lien.

La confirmation du changement envoie un avis à l'adresse précédente : l'adresse du compte a changé, à quelle heure, en
UTC, et un détenteur qui n'a pas fait ce changement doit contacter le support du service, puisqu'une réinitialisation
de mot de passe part ensuite à la nouvelle adresse. Un avis dont l'envoi échoue est journalisé, et le changement
demeure. `ConfirmEmailChangeTests` le vérifie.

## Les pages qu'ouvrent les liens des e-mails

Deux e-mails portent un lien vers une page, qui le lit et le renvoie à l'API par un `POST` ; l'e-mail d'inscription
porte à la place un code, que demande la page qui a fait l'inscription. Ce qui sert ces pages, quoi que ce soit, met
en œuvre ce contrat :

- le lien est l'URL configurée suivie de `#email=<address>&token=<token>`, les deux valeurs encodées en pourcentage ;
- la page lit le fragment avec `URLSearchParams` sur `location.hash` et le retire de la barre d'adresse ; un fragment
  n'atteint jamais un serveur, donc le jeton reste hors des journaux d'accès et des en-têtes `Referer` ;
- la page envoie du JSON par `POST`, jamais un GET avec une chaîne de requête.

| Réglage | Route par défaut | Ce que la page envoie ensuite |
|---|---|---|
| `PasswordReset:ResetPasswordUrl` | `/reset-password` | `{ "email", "token", "newPassword" }` à `/api/v1/auth/reset-password`, de façon anonyme, après avoir demandé le nouveau mot de passe ; `204`, ou `400` `auth.resetPassword.invalid` ou un refus de la politique de mot de passe |
| `EmailChange:ConfirmEmailChangeUrl` | `/confirm-email-change` | `{ "newEmail", "token" }` à `/api/v1/auth/confirm-email-change`, l'`email` du fragment étant la nouvelle adresse ; authentifiée, donc la page connecte d'abord son détenteur ; `204`, ou `400` `auth.changeEmail.invalid` |

Les deux réglages sont obligatoires, absolus et sans fragment, et doivent être joignables depuis un navigateur. Leurs
valeurs par défaut nomment l'origine de l'API elle-même (`http://localhost:5187` dans `appsettings.Development.json`,
`http://localhost:8080` sous Compose par `RESET_PASSWORD_URL` et `CONFIRM_EMAIL_CHANGE_URL`), où aucune page ne
répond : les liens y restent jusqu'à ce qu'un front end ait les deux pages. Faire alors pointer les deux réglages vers
l'origine de ce front end. Les noms de route sont libres : les réglages prennent n'importe quelle URL absolue de page.

La page d'inscription n'a besoin d'aucun réglage. Elle envoie `{ "email", "password" }` à `/api/v1/auth/register`,
garde le `registrationId` du `202`, puis demande le code reçu par e-mail et envoie `{ "registrationId", "code" }` à
`/api/v1/auth/register/verify`, de façon anonyme ; `200` connecte le compte comme le fait `login`, `400`
`auth.registration.invalid` fait redemander le code ou en demander un nouveau par `/api/v1/auth/register/resend`.

Pour une app web de ce projet, les étapes sont dans [Front web](front-web.md#les-pages-quouvrent-les-liens-des-e-mails).

## Administration

Un administrateur (la politique `Administrator`, portée par le rôle `Admin`) agit sur les autres comptes sous
`/api/v1/auth/accounts` : les lister et les filtrer par adresse, en verrouiller un ou lever le verrouillage, accorder
ou retirer un rôle, désarmer un second facteur dont le détenteur a perdu à la fois l'application et les codes de
récupération, lire le journal de sécurité d'un compte, le supprimer. Le verrouillage, un changement de rôle et le
désarmement renouvellent le tampon de sécurité du compte, donc ses jetons cessent aussitôt de fonctionner.

Aucune écriture ne peut viser le compte de l'appelant lui-même : chacune refuse avec `403` et un code
`*.cannotTargetSelf`, donc une session d'administrateur volée ne peut ni verrouiller, ni rétrograder, ni dépouiller le
compte sous lequel elle tourne. Les deux lectures incluent l'appelant.

Le verrou d'un administrateur dure jusqu'à ce qu'il soit levé. Le verrouillage propre à Identity, après
`Identity:LockoutMaxFailedAccessAttempts` mots de passe ou codes de second facteur faux, à la connexion comme dans une
réauthentification, dure `Identity:LockoutDurationInMinutes`. Un compte verrouillé est refusé avant la lecture de
toute preuve, donc un verrouillage automatique ne raccourcit jamais le verrou d'un administrateur. `login` et
`login/two-factor` répondent à un compte verrouillé comme à tout autre refus ; une
[réauthentification](authentification.md#réauthentification), dont l'appelant est connecté, répond `403`
`auth.account.lockedOut`.

## Supprimer un compte

Un détenteur supprime son propre compte par `POST /api/v1/auth/delete-account`, qui
[réauthentifie](authentification.md#réauthentification) l'appelant avant son départ : le mot de passe actuel, un code de
second facteur quand le facteur est armé, et pour un compte sans mot de passe une connexion de moins de cinq minutes,
qu'un rafraîchissement ne renouvelle pas (`401` `auth.account.reAuthenticationRequired` quand la connexion est plus
ancienne). Un administrateur supprime tout autre compte par `DELETE /api/v1/auth/accounts/{userId}`. Dans les deux
cas, le compte et ses sessions disparaissent aussitôt.

Une fois la suppression validée par le commit, `UserAccountDeleted` est publié. Chaque feature qui possède des données
d'utilisateur décide du sort de ses lignes, supprimer ou anonymiser, et l'applique deux fois : un consommateur du fait
est le chemin rapide, et un balayage sous bail dans la tâche de maintenance
(`Jobs:Maintenance:SweepOrphanedUserDataEnabled`) est la garantie, puisque la publication dans le processus a lieu au
plus une fois. Les deux vérifient que le compte a vraiment disparu avant d'écrire, et les deux sont idempotents.
Toutes les features que ce projet livre suppriment. Une ligne qu'aucun compte ne possède nomme encore qui l'a écrite
dans `CreatedBy` et `LastModifiedBy`, et seul le balayage efface un compte supprimé de ces colonnes, dans chaque
enregistrement audité sans `OwnerId` (`SharedAuthorErasurePolicy`) : la ligne reste pour les appelants qui la
partagent, et l'heure de sa dernière modification aussi.

Les réponses gardées pour un [`Idempotency-Key`](../architecture/api-http.md#idempotency-key) redisent ce que
l'appelant vient d'écrire : attendre qu'elles expirent le laisserait derrière son compte.
`EraseIdempotentResponsesOnAccountDeletedConsumer` les efface par les deux mêmes chemins, pour toutes les features à
la fois, et aucune n'a rien à déclarer.

Le module des comptes ne supprime rien d'autre que le compte : le reste vit dans des features qu'il ne connaît pas,
dans des transactions qu'il ne partage pas. `UserAccountDeleted` est déclaré dans le cœur de l'application, donc une
feature le consomme sans nommer le module qui a supprimé le compte. Le consommateur demande à
`IUserAccountDirectory` si le compte a vraiment disparu, à quoi le module répond lui-même avec
`AccountUserAccountDirectory`, et fait le commit dans une transaction à lui ; le balayage demande à chaque feature
quels identifiants de propriétaire détiennent encore des données, une page à la fois, demande à l'annuaire une fois
par page lesquels ont disparu, et applique la même politique à chaque propriétaire disparu dans un scope à lui. Un
fait qui n'a jamais atteint un consommateur coûte donc un intervalle, pas le sort des données, et un propriétaire
dont la politique échoue n'en retient aucun autre. Une feature ajoutée plus tard s'y joint avec un consommateur et
une requête de balayage. `SweepOrphanedUserDataTests` vérifie le balayage, et le consommateur de chaque feature a
son propre test. Une feature générée énonce son choix avec `add feature --deletion delete|anonymise` ([Ajouter une
feature](../guides/ajouter-une-feature.md)).

## Le journal de sécurité

Chaque tentative de connexion, verrouillage, déconnexion, révocation ou rejeu de jeton de rafraîchissement,
renouvellement du tampon, changement de second facteur ou de passkey, changement de rôle et suppression, et chaque
code d'inscription retenu à cause du budget de son adresse, est enregistré avec son heure, l'adresse du client et le
user agent. Le détenteur lit les siens par `GET /api/v1/auth/me/security-events`, un administrateur ceux de n'importe
quel compte par `GET /api/v1/auth/accounts/{userId}/security-events`. L'enregistrement d'un événement ne prend aucun
jeton d'annulation, donc il est stocké même quand l'appelant abandonne, et il est attendu sur son propre contexte,
donc une opération qui échoue ne le reprend pas et une base de données en panne ne coûte que la ligne, jamais la
connexion.

Le journal survit au compte qu'il décrit, donc une enquête après une suppression en dispose encore, et il est purgé
après `SecurityEventLog:RetentionInDays` (90 jours par défaut) par la tâche de maintenance, ou par
`DELETE /api/v1/maintenance/security-events/expired`. Un événement ne nomme jamais une adresse e-mail : il parle en
identifiants d'utilisateur, sans aucun pour une tentative contre une adresse qui ne nomme aucun compte. Une ligne du
journal ne peut donc pas laisser fuir ce que les routes anonymes cachent, et le support enquête par identifiant
d'utilisateur, pas par l'adresse qu'une personne saisit.

## Données de départ en développement

`IdentitySeed` crée un administrateur à l'adresse confirmée au démarrage, en Development seulement :

```json
"IdentitySeed": { "Enabled": true, "AdminEmail": "administrator@localhost" }
```

Définir `IdentitySeed:AdminPassword` avec `dotnet user-secrets` ; un mot de passe vide fait échouer le démarrage, et
`Enabled` hors de Development lève une exception au lieu de créer le compte. Un compte confirmé à `AdminEmail` est
gardé tel quel. Un compte non confirmé porte un mot de passe que quelqu'un d'autre a choisi, donc la création ne le
reprend pas : elle le supprime comme le fait la suppression par un administrateur, avec un événement de sécurité
`AccountDeleted` et `UserAccountDeleted` pour les autres features, puis crée l'administrateur avec `AdminPassword`
(`IdentitySeederTests`).

## Décisions

- [0004 La propriété est dans la requête](../decisions/0004-la-propriete-est-dans-la-requete.md)
