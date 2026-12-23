---
type: concept
title: Pipeline des requêtes
description: Le pipeline que traverse chaque requête, dans son ordre, et pourquoi chaque étape est à sa place.
---

# Pipeline des requêtes

Chaque requête traverse le même pipeline, installé par un seul appel, `UseHttpPipeline()`, dans un seul ordre.
Une feature n'y ajoute rien : un endpoint hérite des limites, des en-têtes, du format d'erreur et de la règle
d'autorisation par le seul fait d'exister.

## L'ordre

| Étape | Pourquoi elle est là |
|---|---|
| En-têtes transmis | en premier, avant que quoi que ce soit lise l'adresse du client ou le schéma d'URL |
| En-têtes de sécurité, en-têtes de cache | écrits depuis `OnStarting`, pour qu'une réponse écrite par le gestionnaire d'exceptions, le limiteur de débit ou un endpoint de santé les porte aussi |
| Log des requêtes (`UseHttpLogging`) | à l'extérieur du gestionnaire d'exceptions, pour que son entrée indique le statut que l'appelant a reçu |
| Limite de taille des requêtes | avant que quoi que ce soit lise le corps ; son `413` est quand même journalisé |
| Gestionnaire d'exceptions, pages de code de statut | transforment une exception ou un statut nu en document de problème |
| CORS | répond aux requêtes préliminaires (preflight) avant tout travail |
| Limiteur de débit | avant la langue et le délai, pour qu'une requête rejetée ne fasse aucun travail et ne lance aucun chronomètre |
| Langue de la requête | fixe la langue de ce que la requête écrit |
| Délai de la requête | avant l'authentification, pour que son échéance la couvre |
| Authentification, autorisation | dans `Program.cs`, juste après `UseHttpPipeline()` |

Un host ne peut pas insérer une étape au milieu. La place de chaque étape protège les étapes qui la suivent : un
middleware placé parmi elles pourrait donc lire un corps avant que sa taille soit limitée, ou répondre hors du format
d'erreur. `RequestPipelineTests` tient l'ordre : les en-têtes transmis d'abord, le journal des requêtes avant la
limite de taille, le pipeline avant tout middleware du host.

TLS se termine en amont. L'API écoute en HTTP simple sur le port 8080, n'installe aucune redirection HTTPS et
n'envoie aucun en-tête HSTS ; [Déploiement](../guides/deploiement.md#derrière-un-proxy) dit ce que doit faire le
proxy placé devant, et [la pile](README.md#la-pile) consigne le choix.

## Autorisation

L'autorisation refuse par défaut. Une politique de repli exige un utilisateur authentifié : un endpoint est donc
protégé sauf s'il s'en exclut par `[AllowAnonymous]`. Les deux endpoints de santé s'en excluent, de même que, en
Development seulement, le document OpenAPI et sa page de référence. `DefaultDenyAuthorizationTests` lit chaque
endpoint que mappe le host et attend `401` de chacun de ceux qui ne s'excluent pas, sans jeton et avec un faux jeton.
`AdministratorPolicyTests` tient qu'un appelant ordinaire reçoit `403` avec un code, et un anonyme `401`, sur les
routes d'administration.

La connexion, l'inscription et son code, le rafraîchissement, la déconnexion et la réinitialisation du mot de passe
sont anonymes aussi : c'est par chacune que se présente un appelant qui n'a aucun jeton de cette API. `confirm-email`
et `resend-confirmation-email`, retirées, le sont encore pour répondre `410` à tous.

`HttpSurfaceTests.EveryAnonymousEndpoint_IsOnTheList` tient la surface anonyme : une nouvelle action anonyme
est une ligne ajoutée à `AnonymousActions.Names`, et un endpoint minimal exclu par `.AllowAnonymous()` une
ligne ajoutée à `AnonymousActions.FluentEndpoints`, les deux listes que lit ce test.

Le repli s'applique aussi quand aucun endpoint ne correspond : une route inconnue répond donc `401` à un
appelant anonyme plutôt que `404`.

`AuthorizationPolicies.Administrator` est la seule politique nommée : elle exige le rôle `Admin`, et garde les
endpoints de maintenance et d'administration. Une nouvelle politique s'enregistre à côté d'elle. C'est le host qui
vérifie un rôle, jamais le use case.

Un use case connaît l'appelant, pas ses rôles : `ICurrentUser` nomme l'appelant et ne porte aucun rôle, si
bien qu'un handler limite sa requête au propriétaire mais ne peut pas demander si l'appelant est
administrateur. Vérifié dans le use case, un rôle apprendrait à la couche application les noms de rôles du
déploiement et les claims dont ils viennent, demanderait un cas particulier pour une tâche de fond, qui n'a
pas d'appelant, et priverait d'un use case d'administration un host dont la règle est différente.
`RoleCheckTests` tient les deux faces : `ICurrentUser` n'expose ni rôle ni claim, et aucun type de la couche
application ne lit un principal, n'appelle `IsInRole` ni ne nomme une politique. Un second host qui compose un
use case d'administration y remet la politique, puisque rien dans le use case ne refuse un appelant
ordinaire ; une nouvelle politique est une constante à côté d'`Administrator` et un appel à `AddPolicy` dans
chaque host qui compose l'authentification. Le choix est revu quand le projet a besoin de permissions plus
fines qu'un seul rôle d'administrateur, ou quand un use case doit refuser un appelant par son rôle quel que
soit le host qui l'envoie.

## Validation

Une requête est refusée à l'entrée en deux points, avec un seul code. La liaison du modèle refuse une valeur
du mauvais type ou un corps qui n'est pas du JSON valide ; le comportement de validation du pipeline des use
cases lance les validateurs FluentValidation du message et refuse une valeur bien formée qui enfreint une
règle avant que le handler soit atteint. Les deux répondent `400` `request.validationFailed`, avec les champs
fautifs sous `errors`.

Les messages propres au formateur d'entrée JSON sont désactivés : un corps mal formé ne renvoie donc jamais au
client un nom de type CLR. Les validateurs mesurent les chaînes après en avoir retiré les espaces de bord,
comme le domaine.

## Documents de problème

Chaque refus est un document de problème RFC 9457 servi en `application/problem+json`, avec trois membres sur
lesquels un client peut compter :

| Membre | Contient |
|---|---|
| `code` | le nom stable, en notation pointée, de la situation ; un client se décide sur lui, jamais sur `detail` |
| `traceId` | l'identifiant qui relie la réponse à l'entrée du journal et à la trace du serveur |
| `type` | `ProblemTypes:BaseUri` suivi du code |

`ProblemDetailsNormaliser` est l'unique entonnoir : un `400` que le framework a produit avant que le moindre
code de ce projet tourne reçoit quand même les trois membres. Les `413`, `429` et `504` écrits avant MVC les
portent aussi, quoi que dise l'en-tête `Accept` de la requête. Le framework écrit un lien de RFC comme `type`
de ce qu'il répond ; celui du projet prend sa place, et un `type` qu'un rédacteur a choisi est gardé. Le
framework mettrait l'identifiant W3C de la trace active dans `traceId` ; chaque problème porte à la place
l'identifiant de trace de la requête, le `RequestId` du scope de l'entrée du journal des requêtes, à côté de celui
de la trace. Un `500` porte une phrase fixe et le `traceId`, jamais le texte d'une exception.
`ProblemResponse.WriteAsync` écrit, par cet entonnoir, chaque problème que ce projet écrit à la main : les
`401` et `403` du schéma bearer, le `413`, le `429`, le `504` et le `500`. Le rédacteur, l'entonnoir, le
gestionnaire d'exceptions et la table de ce que répond chaque exception vivent dans le `Http/Errors` de
`Presentation.Core`, que chaque host servant du HTTP enregistre par `AddProblemDocuments()` : le `type` par
défaut du framework est reconnu au lien qu'écrit `TypedResults.Problem`, celui qu'écrit aussi MVC, si bien
qu'un host sans MVC répond les mêmes documents. Les codes sont en tableau dans [la référence de
l'API](../reference/api.md#error-codes).

## Log des requêtes

Chaque requête, sauf celles que servent les deux endpoints de santé, écrit une seule entrée, par le journal HTTP
d'ASP.NET Core avec `CombineLogs` : méthode, chemin, statut et durée en millisecondes, sous la catégorie
`Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware`, qu'`appsettings.json` élève à `Information` au-dessus du
`Warning` de `Microsoft.AspNetCore`. `AddApiRequestLog` nomme ces quatre champs un par un, puisque la valeur par
défaut du framework ajoute les en-têtes : l'entrée ne comprend jamais un en-tête, dont l'en-tête `Authorization` et
les cookies, ni la chaîne de requête, ni le corps ; des identifiants de connexion ne peuvent donc pas atteindre un
journal par accident. Les identifiants de trace viennent du scope du journal : `RequestId` est l'identifiant de trace
de la requête, `TraceId` et `SpanId` ceux de la trace. Les endpoints de santé désactivent l'entrée par
`WithHttpLogging(HttpLoggingFields.None)`, endpoint par endpoint, si bien qu'une requête sous `/health` que ni l'un ni
l'autre ne sert, un `404`, est journalisée comme toute autre. `RequestLogRedactionTests` tient les champs, l'entrée
unique, l'identifiant de trace et le silence des sondes. Seule l'API écrit cette entrée ; les autres hosts n'ont pas
de journal des requêtes. Les journaux sont du JSON produit par `AddJsonConsole`, qui échappe les sauts de ligne d'un
chemin ou d'une valeur d'en-tête : un appelant ne peut donc pas forger une ligne de journal (`LogFormatTests` le
tient) ; [Observabilité](../features/observabilite.md) couvre leur export.

## Limitation de débit

Une fenêtre fixe par adresse de client, sans file d'attente :

| Politique | Valeur par défaut | S'applique à |
|---|---|---|
| Globale | 300 requêtes par minute | toute requête sauf les endpoints de santé |
| `authentication` | 10 requêtes par minute | les endpoints d'authentification, en plus de la globale |

Une requête refusée répond `429` avec `Retry-After` et `rateLimit.exceeded`. Le limiteur tourne avant
l'authentification : il découpe donc par adresse, jamais par utilisateur, car valider un bearer sur chaque
requête qu'il s'apprête à rejeter amplifierait la charge qu'il existe pour écarter. Les appelants qui
partagent une adresse partagent un budget, et derrière un proxy l'adresse n'est juste qu'une fois que
`ReverseProxy` nomme le proxy.

Les compteurs vivent dans la mémoire de chaque instance : la limite que rencontre un appelant est donc
multipliée par le nombre de répliques. Les chiffres sont la section `RateLimiting` de [la référence de
configuration](../reference/configuration.md).

## Taille du corps et délais

Un corps fait au plus `RequestLimits:MaxRequestBodyBytes`, 64 Kio par défaut. Un middleware refuse une
longueur déclarée au-delà avec `413` `request.tooLarge` avant que le corps soit lu, et la limite propre à
Kestrel, fixée à partir de la même valeur, arrête un corps en morceaux qui n'en déclare aucune. Deux
endpoints relèvent la limite : l'envoi de fichier, à `Files:ApiUploadMaxBytes` plus 16 Kio d'enveloppe multipart, et
l'enregistrement du contenu d'un document, à 1 Mio de contenu (R-LIB-45) plus 64 Kio d'enveloppe JSON, sans
réglage.

Chaque endpoint tourne sous `RequestTimeouts:Default`, cinq minutes par défaut. Une requête encore sans
réponse à l'échéance reçoit `504` `request.timeout` ; celle que le client abandonne est journalisée comme `499`
`request.cancelled`. La valeur par défaut dépasse le pire cas propre à la base, un délai de commande retenté
par la stratégie d'exécution : la requête n'annule donc jamais une écriture qui est encore en train de
retenter sans risque. Un endpoint dont le travail dure plus longtemps nomme sa propre politique par
`[RequestTimeout]` ; un endpoint de flux utilise `[DisableRequestTimeout]`.

## CORS et en-têtes de sécurité

CORS refuse par défaut : un `Cors:AllowedOrigins` vide n'autorise aucune origine, et une entrée vide est écartée avant
la validation. Une origine listée peut envoyer n'importe quel en-tête et n'importe quelle méthode, peut lire
`Retry-After`, `ETag`, `Location`, `Idempotency-Replayed` et `WWW-Authenticate`, et garde sa requête préliminaire
(preflight) en cache pendant dix minutes. Les identifiants de connexion ne sont jamais autorisés : c'est la
combinaison d'identifiants de connexion et d'une origine permissive qui fait de CORS une faille. Le cookie du jeton de
rafraîchissement en dépend : aucune autre origine ne peut envoyer l'en-tête personnalisé qui le déverrouille avec le
cookie attaché.

Chaque réponse porte `X-Content-Type-Options: nosniff`, `Referrer-Policy: no-referrer`,
`X-Frame-Options: DENY` et une `Content-Security-Policy` qui refuse par défaut, et aucun en-tête `Server` ou
`X-Powered-By`. En Development, la page de référence sous `/scalar` reçoit une politique plus large, avec un
nonce pour son unique script en ligne ; la politique propre à l'API n'est pas affaiblie pour elle.

## Langue de la réponse

L'`Accept-Language` de la requête choisit la langue de ce que la requête écrit, comme un e-mail. ASP.NET Core
analyse l'en-tête ; parmi ses entrées, l'étiquette bien formée au `q` le plus haut gagne, un `q` absent compte
pour 1, `q=0` exclut une étiquette, les égalités gardent l'ordre de l'en-tête, et un joker ou une entrée mal
formée est sauté.

Un rédacteur demande cette langue à `ICurrentLanguage`. La réponse est une étiquette BCP 47, pas une culture :
le projet se compile avec la globalisation invariante, l'étiquette choisit donc quel texte est écrit et rien
d'autre, et chaque valeur s'analyse de la même façon pour chaque appelant. Sans en-tête utilisable, et dans
une tâche de fond, qui n'a pas de requête, la langue est `Localization:DefaultCulture`. Les documents de
problème sont écrits en anglais. `RequestLanguageTests` tient ces règles.

Comme pour `ICurrentUser`, c'est le host qui répond au port. `AddLocalizationOptions`, que chaque host
appelle, enregistre `ConfiguredLanguage`, qui répond toujours `Localization:DefaultCulture`. Lire un en-tête
demande ASP.NET Core, que `Haversack.Presentation.Core` ne peut pas atteindre
(`ThePortableProjects_DoNotReachTheAspNetFramework`) : l'API enregistre donc son propre `RequestLanguage` à sa
place, et un autre host qui écrit un e-mail en servant une requête fait de même. [Ports et
adaptateurs](ports-et-adaptateurs.md) dit pourquoi le port n'est pas sous `Common/Ports`.
