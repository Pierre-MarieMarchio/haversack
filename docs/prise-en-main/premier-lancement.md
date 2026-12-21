---
type: guide
title: Premier lancement
description: Comment passer d'un clone neuf à une pile qui tourne, avec un seul bootstrap, et voir ses hosts répondre.
---

# Premier lancement

D'un clone neuf à une pile qui tourne, un appel authentifié et une première feature à vous.
Lancer chaque commande depuis la racine du dépôt.

## Prérequis

| Outil | Version | Sert à |
|---|---|---|
| SDK .NET | tout SDK .NET 10 à partir de 10.0.300 ; le paquet d'une distribution qui ne livre que la série 1xx, comme Ubuntu, ne suffit pas ([pourquoi](../guides/build-et-ci.md#chaîne-dapprovisionnement)) | compiler, lancer, toutes les commandes |
| Docker avec Compose v2 | toute version récente | la pile locale et les tests d'intégration |
| Node.js | la version de `src/Web/.node-version` | l'espace de travail web |
| pnpm | la version qu'épingle `src/Web/package.json`, lancée par Corepack | l'espace de travail web |

```bash
dotnet --version
```

Sous Windows, un chemin de plus de 260 caractères échoue (`Filename too long` de git, un fichier manquant
d'un build) sauf si les chemins longs sont activés. Le fichier le plus profond de ce projet est à environ 170
caractères sous sa racine : le cloner donc dans un dossier de moins d'environ 90 caractères, comme `C:\src\`, ou
activer les chemins longs une fois par machine : définir `LongPathsEnabled` dans le registre, comme le dit
[la page de Microsoft sur la limite des chemins](https://learn.microsoft.com/windows/win32/fileio/maximum-file-path-limitation),
et lancer `git config --global core.longpaths true`.

Lancer `npm install --global corepack`, puis `corepack enable`, une fois par machine, pour que le pnpm épinglé soit
celui qui s'exécute.

## Faire le bootstrap une fois

Le lancer une fois par clone : il restaure les outils et prépare le poste. Le projet épingle son propre outil,
`dotnet cleanarch`, dans `.config/dotnet-tools.json` à la version du template dont il est issu : restaurer donc
d'abord les outils locaux. Il faut le réseau, pour restaurer les paquets et les outils locaux, mais
pas Docker.

```bash
dotnet tool restore
dotnet cleanarch bootstrap
```

Sur un clone, il ne change aucun fichier suivi par git : il n'y a rien à committer.
Il met la solution en forme, écrit l'index de chaque dossier sous `docs/` d'après ses pages, écrit la
référence OpenAPI que lit le test de contrat
([API HTTP](../architecture/api-http.md#versions-et-document-openapi)), restaure les outils
locaux (dont `dotnet-ef`), puis vérifie que chaque contexte de base de données a sa migration initiale.
[L'outil du projet](../reference/cli.md) liste les commandes qu'offre ensuite `dotnet cleanarch`.
Les deux migrations initiales, `InitialCreate`, sont dans le dépôt
([migrations](../guides/migrations.md#la-migration-initiale)) : il les garde telles quelles.

Il installe enfin l'espace de travail web et génère son client d'API TypeScript, ce qui demande Node.js et
pnpm.

Ce qu'il crée dans un projet tout neuf est décrit dans [l'outil du projet](../reference/cli.md#bootstrap).


Quand le bootstrap s'arrête, son dernier message dit quelle étape a échoué et ce qui n'est pas fait, et ce qu'il
a déjà fait reste fait. Relancer le bootstrap une fois la cause corrigée. Si
`dotnet tool restore` échoue sur `cleanarch.cli`, la version du template dont ce projet est issu n'est
sur aucune source NuGet que la machine utilise : nuget.org ne contient que les versions publiées, donc une version
pas encore publiée, ou un template empaqueté en local, n'y a pas de paquet. Mettre le paquet
`CleanArch.Cli.<version>.nupkg`, créé par `dotnet pack` depuis le dépôt du template, dans un
dossier, restaurer depuis celui-ci avec `dotnet tool restore --add-source <folder>`, puis relancer le
bootstrap.

## Lancer avec Compose

```bash
cp .env.example .env
docker compose up -d --build --wait
```

`.env` est ignoré par git ; les valeurs par défaut de `.env.example` marchent sur localhost. Compose s'arrête
aussitôt sur une variable absente au lieu d'en mettre une vide, et `--wait` rend la main une fois que chaque service
tourne, et qu'il est sain s'il déclare un healthcheck, comme la base de données ; les migrations font exception,
puisqu'elles sont terminées. Les hosts .NET n'en déclarent pas, donc l'API répond à `/health` un instant plus tard.

Compose lance `migrate-identity`, puis `migrate`, avant les hosts : chacun applique les migrations d'un contexte
depuis un bundle que construit le `Dockerfile`, puis se termine, et les hosts démarrent une fois les deux
achevés. `docker compose ps --all` les montre terminés avec le code 0. L'API, qui tourne en
Development, applique au démarrage les migrations en attente, et sous Compose n'en trouve plus.

| Service | Adresse |
|---|---|
| API | <http://localhost:8080> |
| Scalar, l'interface d'OpenAPI (Development seulement) | <http://localhost:8080/scalar/v1> |
| Mailpit, où arrivent les e-mails | <http://localhost:8025> |
| PostgreSQL | `127.0.0.1:5432` |
| Store d'objets (SeaweedFS, API S3) | <http://localhost:9000> |
| Application web, App | <http://localhost:4200> |
| Site public, Landing | <http://localhost:8082> |

Chaque port est lié à `127.0.0.1`. L'API parle HTTP non chiffré sur 8080 : TLS se termine en amont, comme le
décrit [le déploiement](../guides/deploiement.md#derrière-un-proxy).
L'application web relaie `/api` vers l'API, donc un navigateur parle à une seule origine.
`STACK_PUBLISH_ADDRESS`, quand elle est définie, lie à la place chaque port à cette adresse, pour une pile dont le
démon Docker tourne dans un autre conteneur.

```bash
docker compose logs -f api    # suivre l'API
docker compose down           # arrêter, garder les données
docker compose down -v        # arrêter et supprimer les données
```

PostgreSQL n'ouvre pas un volume écrit par une version majeure antérieure : quand l'image passe à une autre version
majeure, supprimer les données avec `docker compose down -v`, ou les déplacer d'abord avec `pg_upgrade`.

## Lancer sur la machine

Pour un débogueur, ne démarrer que les dépendances et lancer l'API soi-même :

```bash
docker compose up -d --wait db mailpit objectstore
dotnet cleanarch run
```

L'API répond alors sur <http://localhost:5187>.
`appsettings.Development.json` vise déjà la base de données et la boîte e-mail de Compose, donc rien d'autre
n'est à régler.
[Migrations](../guides/migrations.md#votre-propre-base) traite le cas de votre propre base de données.

## Appeler l'API

La sonde de disponibilité répond sans jeton, quelle que soit la façon dont les appelants se connectent, et dit que
l'API et sa base de données sont debout :

```bash
curl -s http://localhost:8080/health/ready    # http://localhost:5187 sur la machine
```

Ensuite, s'inscrire, prouver l'adresse avec le code reçu par e-mail, ce qui connecte, et lire son propre
profil. Les commandes lisent l'inscription et le jeton avec `jq` ; sans lui, copier à la main
`registrationId` dans `REGISTRATION` et `tokens.accessToken` dans `TOKEN`.

```bash
API=http://localhost:8080    # http://localhost:5187 sur la machine

REGISTRATION=$(curl -s -X POST "$API/api/v1/auth/register" \
  -H 'Content-Type: application/json' \
  -d '{"email":"alice@example.com","password":"Passw0rd!x"}' | jq -r .registrationId)   # 202
```

Ouvrir Mailpit sur <http://localhost:8025> et l'e-mail d'inscription : il contient un code à huit chiffres. Le
compte est créé, confirmé et connecté quand ce code revient avec l'identifiant de
l'inscription :

```bash
TOKEN=$(curl -s -X POST "$API/api/v1/auth/register/verify" \
  -H 'Content-Type: application/json' \
  -d "{\"registrationId\":\"$REGISTRATION\",\"code\":\"<the code>\"}" | jq -r .tokens.accessToken)  # 200

curl -s -H "Authorization: Bearer $TOKEN" "$API/api/v1/auth/me"            # 200
```

Tant que le code n'est pas vérifié, aucun compte n'existe : une connexion échoue donc avec
`auth.login.invalidCredentials`, exactement comme un mauvais mot de passe. `Haversack.Api.http` contient la même
suite d'appels et les requêtes qui la suivent, pour le REST Client de VS Code ou Visual Studio.

## Explorer avec Scalar

<http://localhost:8080/scalar/v1> liste chaque route avec son schéma et permet d'envoyer des requêtes. Cette page et
le document qui est derrière, `/openapi/v1.json`, n'existent qu'en Development.
Coller un jeton d'accès dans son champ d'authentification pour appeler les routes protégées.

## Lancer les tests

```bash
dotnet cleanarch test                    # les suites de la solution, Docker nécessaire
dotnet cleanarch test --no-integration   # sans Docker
dotnet cleanarch end-to-end              # la suite de bout en bout, contre une pile à elle
```

Les suites d'intégration démarrent leur propre PostgreSQL dans un conteneur.
La suite de bout en bout démarre une pile entière à elle sur les mêmes ports : arrêter donc d'abord la vôtre avec
`docker compose down`, ou lancer à la place `dotnet cleanarch journeys`, qui fait tourner toute la suite, parcours
compris, sur une pile déplacée à côté de la vôtre.
Elle pilote ensuite chaque application web dans Chromium ; [les tests](../guides/tester.md#le-smoke-test-du-navigateur)
montrent comment l'installer.
[Les tests](../guides/tester.md) disent ce que prouve chaque suite.

## Ajouter une feature

Générer le squelette d'une feature qui appartient à son appelant :

```bash
dotnet cleanarch add feature Gadgets Gadget --access owner --deletion delete
```

La commande écrit les fichiers, un manifeste sous `.feature-manifest`, et la page de la feature dans
`docs/features/` ; elle fait les modifications qui composent la feature et ajoute ses lignes à
`docs/reference/api.md` ; puis elle liste la page dans l'index de la documentation, compile, ajoute la
migration `AddGadgets` pour les nouvelles tables et réécrit la référence OpenAPI.

La page et les lignes écrites sont en anglais, et un test refuse une page de `docs/` dans cette langue. Avant les
tests, les traduire, renommer la page en français, puis lancer `docs-index`, comme le dit [la
documenter](../guides/ajouter-une-feature.md#la-documenter) :

```bash
dotnet cleanarch docs-index
```

Reconstruire la pile et lancer les tests :

```bash
docker compose up -d --build --wait
dotnet cleanarch test --no-integration
```

`/api/v1/gadgets` répond maintenant dans Scalar. [Ajouter une feature](../guides/ajouter-une-feature.md) dit quoi
écrire ensuite. Si ce n'était qu'un essai, rien n'est committé : `git status` montre ce que la commande a écrit, à
défaire avec git. Une feature déjà committée se retire avec [`remove feature`](../guides/retirer-une-feature.md).

## Ajouter une partie

Pour ajouter plus tard une application web, un paquet web partagé ou un projet de présentation, lancer `dotnet
cleanarch add web-app`, `dotnet cleanarch add web-package` ou `dotnet cleanarch add presentation` à la racine du
projet. [La vue d'ensemble](vue-d-ensemble.md#comment-ce-projet-a-été-généré) dit ce qu'est chaque partie. `add
presentation` laisse des lignes à placer à la main : voir [ce que l'outil lit mot pour
mot](../reference/cli.md#ce-que-loutil-lit-mot-pour-mot).

## Ensuite

- [Vue d'ensemble](vue-d-ensemble.md) : avec quoi ce projet a été généré.
- [Architecture](../architecture/README.md) : les règles que suit le code.
- [Build et CI](../guides/build-et-ci.md) : la barrière que passe un changement.
