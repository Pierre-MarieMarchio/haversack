---
type: feature
title: Front web
description: Comment les apps web tournent à côté de l'API, l'appellent et connectent leurs utilisateurs.
---

# Front web

Comment des apps web tournent à côté de l'API dans ce projet, l'appellent et connectent leurs utilisateurs. Comment le
code de l'App est rangé est dans [l'architecture du front](../architecture/front.md), son style dans [le système de
design](../architecture/systeme-de-design.md).

## Ce que cela apporte

`src/Web` est un seul workspace pnpm avec un seul lockfile. Node vient de `src/Web/.node-version`, pnpm du champ
`packageManager` de `src/Web/package.json`, que lit Corepack ; lancer pnpm depuis `src/Web`. Rien dans le build .NET
n'a besoin de Node. L'image de chaque app fait tourner la même version de Node.js, et un nouveau numéro majeur se
passe à la main, comme le dit [la chaîne d'approvisionnement](../guides/build-et-ci.md#chaîne-dapprovisionnement).

| Chemin | Ce que c'est |
|---|---|
| `src/Web/apps/<Name>` | une app : ses sources, `Dockerfile`, `compose.yml`, `README.md`, et `nginx.conf` pour une app monopage |
| `src/Web/packages/api-client` | le client TypeScript généré depuis le document OpenAPI de l'API |
| `src/Web/packages/tsconfig`, `src/Web/packages/eslint-config` | les réglages partagés du compilateur et du lint |
| `src/Web/packages/tokens` | les couleurs, tailles et espacements du [système de design](../architecture/systeme-de-design.md), en variables CSS |
| `src/Web/packages/ui` | les composants Angular partagés, sans lien avec Haversack |
| `src/Web/packages/browser-smoke` | le test de fumée Playwright qui pilote chaque app dans Chromium contre la pile |
| `src/Web/packages/browser-journeys` | les [parcours](../guides/tester.md#les-parcours-dans-un-navigateur) Playwright, chacun avec son compte, contrôlés par axe |

Ce projet en a deux, toutes deux en Angular : `App`, l'outil, est une app monopage ; `Landing`, la page de
présentation, est rendue sur son propre serveur Node. [ADR 1007](../decisions/1007-angular-pour-les-deux-apps.md)
prévoit de livrer `Landing` en fichiers statiques : ce n'est pas encore codé.

Chaque app se déploie seule. Son serveur de développement, et dans Compose son conteneur nginx ou, pour une app rendue
sur le serveur, son serveur Node, relaie `/api/` et `/health` vers l'API, donc le navigateur parle à une seule origine
par app et l'API garde CORS fermé ([la lancer](#la-lancer)).

## Créer l'app

L'app est écrite par la CLI officielle de son framework, à une version figée dans le dossier de l'app : `create-vite`
avec son template `react-ts`, `vue-ts` ou `svelte-ts` pour `vite-react`, `vite-vue` et `vite-svelte` ;
`create-react-router` pour `react-router` ; le `ng new` de la CLI Angular pour `angular`. `bootstrap` lance cette
étape une fois, comme `dotnet cleanarch add web-app`, et a besoin du réseau pour récupérer la CLI. Il écrit le starter
de la CLI, pose le câblage par-dessus (le relais `/api`, le nom du paquet, la dépendance `api-client`, les scripts que
lance le workspace), aligne un `@types/node` que déclare la CLI sur le numéro majeur de `src/Web/.node-version`, fige
chaque dépendance à la version installée, puis lance `pnpm install` et `pnpm api`.

La CLI tourne avec son entrée fermée, depuis le dossier temporaire où elle écrit. Une CLI qui pose une question fait
donc échouer `add web-app`, en laissant le dossier de l'app inchangé, au lieu d'attendre une réponse : le descripteur
dans le dossier de l'app donne à la CLI toutes les réponses dans ses arguments.

Committer l'app avec le lockfile. À partir de là, l'app appartient à ce projet : `add web-app` n'y touche plus, et les
pages restent à écrire.

## La lancer

Avec l'API qui tourne sur la machine hôte (`dotnet cleanarch run`), depuis `src/Web` :

```bash
pnpm --filter <app> dev
```

`<app>` est le nom kebab du dossier. Le serveur de développement relaie vers `API_UPSTREAM`, par défaut l'API sur la
machine hôte. Sous Compose, `docker compose up --build --wait` sert le build de chaque app par nginx, ou une app
rendue sur le serveur par son propre serveur Node, sur `127.0.0.1`, au port que fixe son `WEB_<NAME>_HOST_PORT` dans
`.env`. `pnpm build`, `pnpm lint` et `pnpm test` dans `src/Web` lancent chaque app et chaque paquet ; `pnpm test` les
lance l'un après l'autre, puisque Vitest garde un seul cache de modules pour tout le workspace et que deux exécutions
se le vident l'une à l'autre dès que le lockfile installé change.

L'API ne sert jamais une app, et aucune app de ce workspace n'a besoin d'une entrée dans `Cors:AllowedOrigins`, qui
n'autorise aucune origine par défaut. Le relais garde le navigateur sur une seule origine par app : le client appelle
des chemins relatifs, les cookies et la Content-Security-Policy d'une app ne concernent que son origine, et chaque app
se déploie, monte en charge et revient en arrière à part de l'API, même si un changement de contrat publie toujours
les deux ensemble. Une API qui servirait les apps construites porterait le build de chaque app dans son image, se
redéploierait pour un changement de page, donnerait aux apps ses propres en-têtes de sécurité et ne laisserait à une
app rendue sur le serveur aucun endroit où tourner. Des apps sur des origines à elles listeraient chaque origine dans
les réglages de l'API, passeraient une requête préliminaire (preflight) pour chaque appel qui envoie un en-tête, et
auraient besoin que CORS autorise les identifiants de connexion pour qu'un cookie traverse. Une seule passerelle
devant toutes les apps et l'API est un service de plus que chaque projet fait tourner, dont les routes suivent chaque
app ajoutée ; un déploiement peut toujours en placer une devant les relais. Le relais est un saut de plus par appel,
dont l'app tient les délais et les limites de corps au pas de ceux de l'API.
`WebAppTests.AWebApp_ServesItsPageAndRelaysApiToTheApi` vérifie le relais de chaque app de la pile.

Un client qui n'est pas une app web de ce workspace, une app de bureau ou mobile, un script ou un site que sert une
autre équipe, appelle l'API sur l'origine même de l'API. Une app de navigateur sur une autre origine a besoin de son
origine dans `Cors:AllowedOrigins`, et n'obtient de l'API aucune session par cookie.

## Piloter les apps dans un navigateur

`src/Web/packages/browser-smoke` ouvre dans Chromium chaque app que consigne `cleanarch.json`, au port que lui donne
`WEB_<APP>_HOST_PORT`, et échoue quand la page ne se charge pas, quand le navigateur signale une violation de la
Content-Security-Policy, une erreur de console ou une exception non interceptée, ou quand un appel de la page par
`/api/` n'atteint pas l'API. Il tient aussi le poids de chaque premier chargement dans un budget
([tests](../guides/tester.md#le-smoke-test-du-navigateur)). Une app ajoutée plus tard est pilotée sans aucune modification. Il
a besoin de la pile Compose et de Chromium, donc il ne fait pas partie de `pnpm test` : `dotnet cleanarch end-to-end`
le lance après la suite de bout en bout, et [tests](../guides/tester.md) dit comment installer le navigateur.

## Appeler l'API

Le client est `openapi-fetch` sur les types générés depuis le document même de l'API, donc une route, un corps ou une
réponse qui n'existe pas fait échouer la vérification des types.

```ts
import { ApiError, createApiClient, unwrap } from '@haversack/api-client';

const api = createApiClient();

try {
  const created = await unwrap(api.POST('/api/v1/<resource>', { body }));
} catch (error) {
  if (error instanceof ApiError && error.code === 'request.validationFailed') {
    showErrors(error.fieldErrors);
  }
}
```

`unwrap` renvoie le corps ou lève une `ApiError` qui porte le `code` et les `errors` par champ du document de
problème ; une réponse qui n'est pas un document de problème devient `response.unreadable`. Le schéma généré type le
`code` d'un problème comme une chaîne obligatoire ; `unwrap` vérifie quand même le corps à l'exécution, parce qu'une
réponse venue d'un proxy ou d'un plantage n'est pas un document de problème.

Après tout changement du contrat de l'API, lancer `pnpm api` dans `src/Web`, ou `dotnet cleanarch openapi` : il
construit l'API, écrit sa référence OpenAPI et régénère `src/Web/packages/api-client/src/generated/schema.ts`, qui est
committé pour qu'une app vérifie ses types sans le SDK .NET. `pnpm api --no-build` écrit à la place la référence
depuis le dernier build de l'API. `add feature`, `add field` et `add use-case` lancent `dotnet cleanarch openapi`
après le leur, qui appelle `pnpm api <reference>`.

`openapi-typescript` écrit le schéma depuis le document même de l'API, parce que des types écrits à la main
s'éloignent de ce que l'API renvoie : un changement du contrat est une erreur de type dans chaque app qui s'appuyait
sur l'ancien, trouvée au build. La CI régénère le schéma et échoue à la moindre différence. Chaque framework appelle
l'API par la même enveloppe, au lieu que chacun règle HTTP, les erreurs et les identifiants de connexion dans son
propre style : ces derniers entrent par un fournisseur `accessToken` et la liste `middleware`, et un appelant ne se
décide que sur les codes. Cette enveloppe est la forme à quitter dès qu'une app a besoin du client HTTP de son
framework pour quelque chose qu'elle ne peut pas porter.

## Se connecter

### Comptes locaux

Un navigateur garde le jeton d'accès dans une variable et laisse le jeton de rafraîchissement au cookie `HttpOnly` que
l'API pose en mode cookie ([Authentification](authentification.md#navigateurs--le-cookie-du-jeton-de-rafraîchissement)).
`createBrowserSession` tient le jeton ; `sessionMiddleware` l'envoie, demande le mode cookie sur les routes de
connexion, de rafraîchissement et de déconnexion, et sur un `401` rafraîchit une fois et rejoue l'appel, sauf un `401`
qui [demande une nouvelle connexion](../architecture/api-http.md#erreurs-et-codes), qu'il rend tel qu'il est arrivé.
Un rechargement perd la variable, et `refresh()` ramène le jeton par le cookie. Au démarrage, l'App ne l'appelle que si
le témoin de [R-LOC-03](mode-local/regles.md) dit qu'un compte s'est connecté ici : sans compte, elle n'appelle jamais
l'API.

```ts
import { createApiClient, createBrowserSession, sessionMiddleware, unwrap } from '@haversack/api-client';

export const session = createBrowserSession();
export const api = createApiClient({ middleware: [sessionMiddleware(session)] });

if (accountWasUsedHere()) {
  await session.refresh();
}

const answer = await unwrap(api.POST('/api/v1/auth/login', { body: { email, password } }));

if ('challengeToken' in answer) {
  // demander le code, puis POST /api/v1/auth/login/two-factor avec answer.challengeToken
} else {
  session.signedIn(answer.tokens);
}
```

`session.signOut()` termine la session et efface le cookie ; `session.onChange` signale quand l'état connecté bascule ;
`session.forget()` oublie le jeton sans appeler l'API. `refresh()` rend `refused` sur un `401`, et `unavailable` quand
le serveur ne répond pas, répond `429` ou `5xx` : seul le refus déconnecte la page. Des rafraîchissements simultanés
partagent une seule requête, puisque l'API traite une deuxième présentation d'un cookie comme un vol ; entre onglets,
`createBrowserSession` les sérialise, et la déconnexion avec eux, par `navigator.locks`
([la session](../architecture/front.md#la-session)).

### Une app rendue sur le serveur

Une app rendue sur le serveur garde les deux jetons sur son serveur, et le navigateur ne détient que le cookie
`__Host-session` que pose son serveur (`HttpOnly`, `Secure`, `SameSite=Lax`). La page envoie ses `POST` aux mêmes
routes de connexion par le relais, qui garde les jetons que répond l'API et renvoie la réponse sans eux, et appelle
l'API sans jeton ; `serverSessionMiddleware` ajoute l'en-tête `X-CSRF: 1` que le serveur exige sur chaque appel qui
change l'état, et sans lequel il répond `403` `session.csrfHeaderRequired` :

```ts
import { createApiClient, serverSessionMiddleware, unwrap } from '@haversack/api-client';

export const api = createApiClient({ middleware: [serverSessionMiddleware()] });

const answer = await unwrap(api.POST('/api/v1/auth/login', { body: { email, password } }));

if (answer.status === 'twoFactorRequired') {
  // demander le code, puis POST /api/v1/auth/login/two-factor avec answer.challengeToken
}

await api.POST('/api/v1/auth/logout');
```

Le serveur lit un corps de connexion de 64 Kio au plus, la valeur par défaut du `RequestLimits:MaxRequestBodyBytes` de
l'API, et répond `413` `request.tooLarge` au-delà sans appeler l'API. Il rafraîchit le jeton d'accès avant son
expiration, une fois pour toutes les requêtes d'une session, et un rafraîchissement refusé termine la session. Une
page rendue sur le serveur lit le jeton de la session dans le contexte que son serveur remet au framework avec chaque
requête, le contexte de requête d'Angular ou le contexte de chargement de React Router : `accessToken()`, à côté
d'`apiUpstream`, l'adresse de l'API pour un appel fait depuis le serveur.

Les jetons restent sur le serveur parce qu'une requête de page ne porte ni un jeton tenu dans une variable du
navigateur ni le cookie du jeton de rafraîchissement limité à `/api/v1/auth`, et que le serveur a besoin des données
de la page avant qu'un script tourne ; rendre pour un appelant anonyme à la place rendrait déconnectée chaque page
connectée. Les jetons vivent dans la mémoire du serveur plutôt que dans un cookie chiffré, puisque deux requêtes d'une
même page feraient chacune tourner le jeton de rafraîchissement et que l'API lirait la deuxième comme un rejeu qui
termine toutes les sessions du compte. Le cookie est `SameSite=Lax`, pas `Strict`, donc une personne qui suit un lien
depuis un autre site voit la première page connectée ; l'en-tête `X-CSRF` garde chaque requête qui change l'état.

Le serveur tourne en une seule instance et garde ses sessions dans sa mémoire, donc un redémarrage déconnecte tout le
monde. `serverSessions(apiUpstream, { store })` les garde à la place dans un autre store, qui survit à un
redémarrage ; ce projet n'en livre aucun, puisqu'un store partagé est un service de plus que chaque projet ferait
tourner avant d'en avoir besoin. Un `SessionStore` garde des chaînes sous des clés : `open(id, value, expiresAt)` en
écrit une, en la remplaçant, `find(id)` la lit et `end(id)` la retire et la renvoie. Le store oublie chaque clé à son
`expiresAt`, en millisecondes depuis l'epoch, puisque le serveur ne termine aucune session qu'un navigateur abandonne.
Plusieurs instances auraient besoin d'un tel store et que chaque navigateur reste sur une seule instance : le serveur
rafraîchit une session une fois par instance, et deux instances qui la rafraîchissent en même temps feraient tourner
deux fois son jeton de rafraîchissement, ce que l'API lit comme un rejeu.

## Les pages qu'ouvrent les liens des e-mails

Les e-mails de réinitialisation de mot de passe et de changement d'adresse renvoient à `/reset-password` et
`/confirm-email-change`. L'app de départ n'a aucune des deux pages, donc les liens continuent de nommer l'origine de
l'API. Pour les déplacer vers une app :

1. Ajouter les deux pages, chacune selon le contrat de [Comptes](comptes.md#les-pages-quouvrent-les-liens-des-e-mails) : lire
   le fragment, le retirer, l'envoyer par `POST`.
2. Faire pointer `PasswordReset:ResetPasswordUrl` et `EmailChange:ConfirmEmailChangeUrl` vers l'app : l'origine de son
   serveur de développement dans `appsettings.Development.json`, `RESET_PASSWORD_URL` et `CONFIRM_EMAIL_CHANGE_URL`
   dans `.env` sous Compose, son origine publique dans un déploiement.

L'e-mail d'inscription ne renvoie nulle part : il porte un code, que la page d'inscription de l'app demande une fois
que `register` a répondu, et envoie avec le `registrationId` que contient cette réponse, comme le dit le même contrat.
Le relais de l'app transmet à l'API le `POST /api/...` de chaque page.

## Un back office

Une app générée pour l'audience `admin` est destinée aux administrateurs. Les routes d'administration des comptes
répondent `403` à un compte sans le rôle d'administrateur, donc lire les rôles de l'appelant par `GET /api/v1/auth/me`
avant de montrer ces écrans. Une app d'administration a besoin de comptes : une API publique n'a aucun administrateur
à connecter.

## D'autres apps et paquets

Ajouter une app à la racine du projet ; elle reçoit son propre dossier, son image et son service Compose :

```bash
dotnet new cleanarch-webapp -n BackOffice --framework angular --audience admin --scope haversack --port 8082
```

`--framework` vaut `vite-react`, `vite-vue`, `vite-svelte`, `react-router`, `angular` ou `placeholder` ; `--scope` est
le scope de paquet de `src/Web/package.json` ; `--auth` reprend la valeur de ce projet. Le `README.md` de l'app liste
les lignes qu'elle ajoute hors de son dossier : une entrée `include:` dans `docker-compose.yml` et
`WEB_<NAME>_HOST_PORT` dans `.env.example`.
`dotnet cleanarch add web-app --name BackOffice --framework angular --audience admin`, lancé une fois que le dossier
contient l'app, avec `--rendering ssr` en plus pour une app rendue sur le serveur, les écrit, en laissant celles déjà
en place, consigne l'app dans `cleanarch.json` avec les valeurs reçues et le port que contient son `compose.yml`
(`--port` l'énonce, et est refusé quand il diffère), puis crée l'app s'il s'agit d'une app de framework. Un
placeholder a besoin de `pnpm install` à la place ; committer l'app avec le lockfile. La CI et Dependabot trouvent les
apps par dossier. `--rendering ssr` avec `--framework angular` ou `react-router` rend plutôt l'app sur son propre
serveur Node, comme le décrit [images et en-têtes](#images-et-en-têtes) ; les autres frameworks ne donnent que des
apps monopages, et `--rendering spa` est la valeur par défaut.

`--framework blazor-wasm` ajoute une app Blazor WebAssembly. Il prend aussi `--project-name <Project>`, le `-n` de ce
projet, et ses `--examples`, `--files` et `--agent-files` quand ils ne sont pas ceux par défaut, et apporte le client
.NET de l'API, ou avec `--has-client true` utilise celui que détient ce projet. Son `README.md` liste les lignes qu'il
ajoute hors de ses dossiers, que `dotnet cleanarch add web-app --name BackOffice --framework blazor-wasm` écrit avant
de consigner l'app, et avant de la créer.

Ajouter de la même façon un paquet indépendant de tout framework, une fonction exportée et son test :

```bash
dotnet new cleanarch-webpackage -n tokens --scope haversack
```

Le consigner avec `dotnet cleanarch add web-package --name tokens`, lancer `pnpm install` dans `src/Web` et ajouter
`"@haversack/tokens": "workspace:*"` à chaque app qui l'utilise. Les paquets internes sont privés et exportent leurs
sources TypeScript, que compile le bundler de chaque app. Une app n'importe jamais une autre app. Un paquet pour un
seul framework reste à configurer par le projet : c'est le cas de `ui`, en Angular. Chaque app le nomme sous `paths` dans
son `tsconfig.json`, pour que `ng test` compile ses composants avec elle. Exporter les sources ne laisse aucun ordre de build entre les paquets et
aucune sortie périmée : un changement apparaît aussitôt dans le serveur de développement de chaque app, et le `build`
d'un paquet est une vérification des types. Les réglages partagés du compilateur allument ce qu'allume la CLI de
chaque framework, donc un paquet qui passe son propre build passe dans n'importe quelle app. Un paquet qui doit
quitter le workspace reçoit une étape de build à lui.

Retirer une app, c'est supprimer son dossier, sa ligne `include:` et sa ligne de port, puis lancer `pnpm install`.

Un projet généré sans app web ajoute sa première avec la même commande plus `--workspace`, `--project-name <Project>`
et `--scope`, ce qui crée aussi `src/Web` et `.github/workflows/web.yml` ; le côté API est déjà dans chaque projet.
`add web-app` écrit alors les lignes que `src/Web/README.md` liste pour le workspace avant celles de l'app, et
consigne les deux ; créer l'app comme ci-dessus.

## Images et en-têtes

Chaque app est sa propre image, construite depuis `src/Web` avec le lockfile du workspace ; celle d'une app monopage
est servie par `nginx-unprivileged` (uid 101, port 8080). `API_UPSTREAM` nomme l'API, résolue à chaque requête. En
construire une seule depuis la racine du projet :

```bash
docker build -f src/Web/apps/<Name>/Dockerfile src/Web
```

Le `nginx.conf` d'une app monopage pose les en-têtes de page sur les fichiers qu'il sert : une Content-Security-Policy
stricte, `X-Content-Type-Options`, `Referrer-Policy`, `Cross-Origin-Opener-Policy` et `Cache-Control`. Les réponses
relayées de `/api/` et de `/health` gardent les en-têtes mêmes de l'API. Un fichier dont le nom porte une empreinte de
contenu, les huit caractères base64url après un tiret qu'écrivent Vite et Angular, est mis en cache pour un an ; tout
autre fichier, `index.html` et une icône comme `apple-touch-icon-180x180.png` par exemple, est revalidé, et un chemin
inconnu retombe sur `index.html` pour le routeur de l'app. `WebNginxTests` vérifie le motif contre les deux formes et
ces noms. Son emplacement `/api/` accepte des corps jusqu'à 31 Mio : les 30 Mio que permet au plus
`Files:ApiUploadMaxBytes`, plus les 16 Kio d'enveloppe multipart que l'endpoint d'envoi accepte aussi, arrondis au Mio
supérieur. L'API répond à un envoi qu'elle refuse par son propre document de problème, et nginx ne répond jamais par
un `413` en HTML. La politique de l'app Angular permet les styles en ligne, qu'Angular insère à l'exécution, et jamais
les scripts en ligne.

Une app rendue sur le serveur (`--web-rendering ssr`, ou `--rendering ssr` de `cleanarch-webapp` ; celles d'Angular et
de React Router) n'a pas de `nginx.conf` : son image fait tourner le serveur construit sur Node, sous l'utilisateur
non privilégié `node` au port 8080, et son serveur, le `server.ts` d'Angular ou le `server/app.ts` de React Router,
fait ce que nginx fait pour les autres, par le relais de `@haversack/api-client/server`, sauf qu'il ne compresse rien.
Chaque page est rendue pour sa requête avec un nonce neuf, que sa Content-Security-Policy nomme dans `script-src` et
que le framework écrit sur chaque script qu'il ajoute : Angular par `CSP_NONCE`, React Router par
`<ServerRouter nonce>`. Aucun autre script en ligne ne s'exécute, à l'exception de ceux que le build d'Angular écrit
dans le template de page, son contrat de répartition des événements, qui s'exécutent grâce au SHA-256 que le serveur
calcule depuis ce template à son démarrage. La politique d'Angular permet les styles en ligne, qu'Angular insère à
l'exécution ; celle de React Router ne prend les styles que de l'origine de l'app. La page est
`Cache-Control: no-store`, et chaque route est rendue à chaque requête, puisqu'une page prérendue au build ne peut pas
porter le nonce d'une réponse. Le serveur Node remplace nginx parce que chaque réponse est écrite à neuf et que le
framework ajoute des scripts en ligne pendant le rendu, ce qu'aucune empreinte calculée à la construction de l'image
ne peut connaître ; nginx devant lui ferait de chaque app deux services pour un nonce que le serveur Node écrit de
toute façon, et un prérendu pour nginx ne rend les données d'aucune requête. Le serveur appelle l'API à `API_UPSTREAM`
directement, jamais par son propre relais, un saut dont cet appel n'a jamais besoin. Le relais décide sur le chemin
dont les segments à points sont résolus et transmet ce chemin, donc `/api/../openapi/v1.json` atteint l'app, jamais un
endpoint de l'API hors de `/api`. Il renonce à une API silencieuse depuis cinq minutes et dix secondes, le
`RequestTimeouts:Default` de l'API elle-même et une marge, pour que l'API réponde d'abord son propre dépassement de
délai et que le relais ne coupe jamais une requête que l'API peut encore finir, et répond `504` `relay.apiTimeout` ;
une API qu'il ne peut pas joindre est `502` `relay.apiUnreachable`. Il journalise chacun de ces échecs une fois, sur
la sortie d'erreur ; les options `timeout`, en millisecondes, et `onError` de `relayToApi`, `serverSessions` et
`providerSessions` changent l'un ou l'autre. Le build du serveur embarque ses dépendances, donc l'image ne contient
que la sortie du build. Le serveur d'Angular répond `400` à un hôte que `NG_ALLOWED_HOSTS` ne liste pas : l'image
permet `localhost` et `127.0.0.1`, et un déploiement ajoute l'hôte qu'atteignent ses utilisateurs, puisque cette liste
est la défense d'Angular contre la falsification de requêtes côté serveur. Les limites de débit de l'API voient
l'adresse du navigateur dès que `ReverseProxy` nomme le serveur web, comme pour nginx ; l'API de la pile locale fait
confiance au réseau d'où relaient les apps web ([Derrière un proxy](../guides/deploiement.md#derrière-un-proxy)). Les
tests de serveur du paquet `api-client` vérifient le relais et la session, et `WebAppTests` vérifie, pour chaque app
web de la pile, qu'un script en ligne ne s'exécute que par son empreinte ou par le nonce de sa réponse, et que deux
réponses ne partagent jamais un nonce. Il tourne en une seule instance ; ses sessions vivent dans sa propre mémoire,
donc un redémarrage déconnecte tout le monde, sauf s'il reçoit un `store` ([se connecter](#se-connecter)).

## CI

Le job web installe avec le lockfile gelé, passe le lint, teste et construit chaque app et chaque paquet, lance `pnpm
api` et échoue quand le client généré diffère de celui qui est committé. Un job d'image construit chaque app sous
`src/Web/apps` qui contient un `Dockerfile` et un `package.json`, et vérifie qu'elle tourne sous un autre utilisateur
que root et n'expose que 8080. Les détails sont dans [Build et CI](../guides/build-et-ci.md).
