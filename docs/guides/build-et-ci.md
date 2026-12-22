---
type: guide
title: Build et CI
description: Quelle commande construit, vérifie et teste ce projet, ce que tient la barrière, et ce que lance chaque workflow.
---

# Build et CI

## L'outil du projet

`dotnet cleanarch`, l'outil que ce projet épingle dans `.config/dotnet-tools.json`, enveloppe les commandes
`dotnet` et `docker` de ce projet et affiche chacune avant de la lancer : la ligne affichée donne donc le même
résultat sans l'outil. Aucune commande ne cache une option qui change le sens d'un build.
`dotnet cleanarch help` liste les commandes avec leurs options, et `dotnet cleanarch <command> --help` en montre
une. [L'outil du projet](../reference/cli.md) dit ce que fait chaque commande et quand elle est refusée ;
`check` et `verify`, les deux sur lesquelles s'appuie cette page, sont plus bas.

`build`, `test`, `check`, `coverage`, `migrations bundle` et `verify` construisent en Debug, sauf si
`--configuration Release` demande autre chose.

Une application C# sous `tools/`, un fichier et ceux de `tools/<name>/` qu'il inclut, est une commande propre à ce
projet, comme le dit [l'outil du projet](../reference/cli.md#les-commandes-propres-à-ce-projet) : le SDK qu'exige
`global.json` lui suffit. Le premier lancement d'un fichier le compile, ce qui prend un moment, sous les mêmes
`Directory.Build.props` et `.editorconfig` que la solution, mais sans SonarAnalyzer. Une commande qui a sa logique
dans `tools/<name>/` ne garde donc dans son fichier d'entrée que la ligne qui la lance : `Haversack.Tools.Tests`
compile aussi ce dossier, ses tests l'appellent sans processus, et elle passe par Sonar et par `format --check` comme
la solution. `check-change`, en un seul fichier, n'a pas cette forme : sa logique n'est testée que par processus,
dans `CheckChangeTests`.

`Haversack.Tools.Tests` compile de même deux fichiers de `docs-site`, `docs-site/SiteFiles.cs` et
`docs-site/PreviewServer.cs` : ce que le serveur d'aperçu répond à une adresse se teste ainsi sans que `docs-site`
entre dans la solution.

Les scripts de ce projet sont en C#, sous cette forme : un seul langage, que lisent les mêmes analyseurs et la même
barrière que le reste. `ScriptLanguageTests` refuse tout fichier Python, les skills de `.claude/` compris.

## Vérifier

Pendant le travail, `dotnet cleanarch check` lance la part de la barrière qu'un changement de quelques fichiers
peut casser, sur les fichiers que touche `git diff` : l'arbre de travail, les fichiers pas encore suivis et les
commits de la branche depuis sa base de fusion avec `origin/develop`, ou avec le premier qui existe parmi
`origin/HEAD`, `origin/main`, `origin/master`, `develop`, `main` et `master`, ou avec `HEAD` quand aucun
n'existe. Si rien n'est touché, la commande le dit et passe. Dans cet ordre, elle :

1. vérifie le format des fichiers C# touchés, comme `format --check` le fait pour tout l'arbre ;
2. construit les projets touchés et chaque projet qui les référence, trouvés par le graphe `ProjectReference` de
   la solution, ou toute la solution quand le changement touche un fichier qui règle le build pour tous : un
   fichier de projet ou de solution, `Directory.Build.props`, `Directory.Build.targets`,
   `Directory.Packages.props`, `.editorconfig`, `global.json` ou `nuget.config` ;
3. construit chaque projet de test qui a besoin de Docker, touché ou non, pour qu'une erreur de compilation y
   fasse échouer la commande, et nomme chacun comme construit et non lancé ;
4. lance les tests d'architecture, quoi qu'il ait été touché, et les tests unitaires des projets construits,
   c'est-à-dire les projets qui n'ont pas besoin de Docker et, hors de Windows, pas
   [ceux qui ne tournent que sous Windows](#les-tests-qui-ne-tournent-que-sous-windows).

Le build échoue sur une règle de nommage `IDE1006` comme sur tout avertissement. `check` remplace `verify` pour
un petit changement et pour rien d'autre : la commande construit les projets de test qui ont besoin de Docker et
n'en lance aucun, et laisse de côté `coverage`, la vérification d'écart des migrations, la liste des
vulnérabilités, les barrières de `verify` et, là où le projet en a, la comparaison des clients générés avec la
référence OpenAPI. Lancer `verify` et `coverage` avant de déclarer un changement terminé.

`check` ne lit ni `src/Web` ni les index de `docs/`. `dotnet cleanarch check-change`, une
[commande propre à ce projet](../reference/cli.md#les-commandes-propres-à-ce-projet), lance `check` puis ce qui lui
manque selon ce que le changement touche : c'est elle qui se lance après chaque tranche de travail. Elle ne lance
aucun test qui demande Docker : verte, elle ne dit rien des tests d'intégration, que seule `verify` lance. Ce qu'elle
décide, les contrôles à lancer, le compte des rouges et ses codes de sortie, est tenu par `CheckChangeTests`, dans
`tests/Tools/H.Tools.Tests` : ce test la lance pour de vrai dans un dépôt à lui. Elle lance les tests de
`tests/Tools` dès qu'un fichier C# sous `tools/` change, puisque `check` ne construit pas les commandes.

## Les tests qui ne tournent que sous Windows

Un projet de test dont le propre fichier de projet définit un framework cible Windows, comme
`<TargetFramework>net10.0-windows</TargetFramework>`, ne tourne que sous Windows. Hors de Windows, `test`,
`check`, `coverage` et `verify` le construisent avec le reste et laissent ses tests de côté, par un filtre de
solution écrit dans le dossier ignoré des artefacts, et le nomment avant le passage, puis de nouveau après :

```text
Skipped tests/Presentation/<Folder>: it targets net10.0-windows and runs on Windows alone.
```

Le passage réussit ou échoue alors sur les autres projets ; sous Windows, rien n'est laissé de côté. Les
commandes ne lisent le framework cible que dans le fichier du projet de test lui-même :
`WindowsTestProjectTests` échoue donc quand un projet de test qui cible Windows, ou qui référence un projet qui
le cible, ne le définit pas là, nomme plusieurs frameworks cibles, ou en prend un de Windows dans un fichier
`.props` ou `.targets`.

## La barrière

Un changement est terminé quand ceci passe, sans dérogation :

```bash
dotnet cleanarch verify
```

La commande refuse de démarrer tant qu'un contexte n'a pas de migration, puis s'arrête à la première étape qui
échoue ; [l'outil du projet](../reference/cli.md) donne la liste et l'ordre. Le plancher de couverture est une
commande à part, `coverage`. Quand le projet contient le client .NET, elle le compare à la référence OpenAPI, pour
qu'un changement de contrat sans son client régénéré échoue : la vérification régénère le client dans un dossier
temporaire avec le Kiota qu'épingle le manifeste des outils, et échoue sur toute différence avec le `Generated/`
committé. Avec un espace de travail web, elle compare `src/Web/packages/api-client/src/generated/schema.ts` à ce
qu'écrit `openapi-typescript` depuis la référence OpenAPI, pour qu'un changement de contrat sans `pnpm api` échoue
avec un message qui nomme cette commande. Les étapes du web passent avant la restauration et le build de la solution.
Elles ont besoin de Node.js et de pnpm : sans pnpm, `verify` s'arrête avant elles et dit comment l'installer, et
aucune option ne les saute.

Sur une machine à court de mémoire, `-m:<N>` limite `restore`, `build`, `test`, `coverage` et `verify` à N nœuds
MSBuild et N projets de test en même temps, comme dans `dotnet cleanarch verify -m:4`.

`verify` échoue quand l'index d'un dossier sous `docs/` ne liste plus ses pages comme le dit leur frontmatter.
Une barrière refuse de passer sur rien : un passage de tests qui n'a exécuté aucun test et un total de
couverture sur aucun assembly échouent tous deux. Une règle ajoutée à une barrière vient avec le cas de test qui
échoue sans elle.

`TreatWarningsAsErrors`, défini dans `Directory.Build.props`, fait échouer le build sur l'avertissement d'un
compilateur, et `MSBuildTreatWarningsAsErrors`, défini dans `Directory.Build.targets`, sur un avertissement
qu'émet une tâche de build, comme celui du compilateur XAML d'Avalonia. Le second est laissé hors du build
d'analyse de SonarScanner, qui désactive lui-même le premier : Sonar rapporte ses constats comme des
avertissements que sa quality gate doit juger, et le fichier targets est lu après ceux du scanner, qui
définissent `SonarQubeTempPath`. Un diagnostic n'est réduit au silence que par une ligne du tableau ci-dessous,
quelle qu'en soit la forme : un `#pragma warning disable`, un `[SuppressMessage]`, un `#nullable disable`, un
`<NoWarn>` ou un `<WarningsNotAsErrors>`, une sévérité abaissée à `none`, `silent` ou `suggestion`, une section
`generated_code`, le `Skip` d'un test ou son `Assert.Skip`, ou un build à qui l'on dit de ne pas échouer sur ses
avertissements. Tout le reste se corrige dans le code. Un diagnostic qui a tort pour un fichier reçoit une
section de `.editorconfig` qui nomme ce fichier, et sa ligne ici. `SilencedDiagnosticTests` trouve chacun d'eux
dans l'arbre et échoue sur un silence sans sa ligne, sur une ligne qui ne fait rien taire, et sur une section
qui nomme un fichier que l'arbre ne contient pas. Dans une section `generated_code`, le code est celui de
l'outil et garde les directives que l'outil écrit.

Le front suit la même règle sans tableau, puisqu'il ne garde aucun silence : `FrontDiagnosticTests` échoue sur un
`eslint-disable`, un `stylelint-disable`, un `@ts-ignore`, un `@ts-expect-error` ou un test sauté sous `src/Web`, et
sur un projet Angular dont le compilateur ne ferait qu'avertir d'une erreur de template.

| Diagnostic | Où | Pourquoi |
|---|---|---|
| `CS1591`, `CS1573` | `Directory.Build.props` | Le fichier de documentation est généré pour que le build signale IDE0005 et que le document OpenAPI lise ses résumés, pas pour que chaque membre public d'une application porte un commentaire, que la règle des commentaires obligerait alors à répéter un nom. |
| `CA1848` | `.editorconfig` `*.cs` | Un appel de log reste une phrase à la ligne qu'il décrit ; le générateur `[LoggerMessage]` déclarerait chacun à part, en méthode partielle, pour économiser une allocation qu'aucun chemin d'ici n'a montrée comme valant cette peine. |
| `AV0029`, `AV0030` | `src/Presentation/H.Api/Haversack.Api.csproj` | Les deux demandent `Asp.Versioning.OpenApi`, dont le transformateur rend un `<see cref>` d'une description de schéma comme une chaîne vide et donne au document le titre de l'assembly d'entrée ; `OpenApiDocumentTests` contrôle les deux. Pour tout le projet, car AV0029 se déclenche aussi dans le source que le générateur OpenAPI écrit dans le build. |
| `CA1716` | `.editorconfig` `src/Application/H.Application.Core/Common/Results/Error.cs` | Une API réservée à C#, et `Error` est le nom que le patron Result donne à ce concept ; la règle protège un mot-clé de Visual Basic. |
| `CA1000` | `.editorconfig` `src/Application/H.Application.Core/Common/Results/Result.cs` | `Result<TValue>.Failure` implémente le `IFailable<TSelf>.Failure` statique abstrait qu'appellent les comportements du pipeline, et les `Result.Success` et `Result.Failure` à type inféré servent tous les autres appelants. |
| `S4035` | `.editorconfig` `src/Domain/H.Domain.Core/Common/Primitives/Entity.cs` | La base abstraite de chaque agrégat, dont `Equals` compare d'abord le type à l'exécution. |
| `S6672` | `.editorconfig` `src/Infrastructure/H.Infrastructure.Auth/Features/Accounts/Adapters/Providers/EmailChangeTokenProvider.cs` | L'argument de type du logger est fixé par `DataProtectorTokenProvider<AppUser>`, la classe de base. |
| `S6672` | `.editorconfig` `src/Infrastructure/H.Infrastructure.Auth/Features/Accounts/Adapters/Providers/PasswordResetTokenProvider.cs` | L'argument de type du logger est fixé par `DataProtectorTokenProvider<AppUser>`, la classe de base. |
| `S2068` | `.editorconfig` `src/Infrastructure/H.Infrastructure.Core/Common/Contexts/DefaultConnectionString.cs` | La valeur de repli, à la conception, de la base Compose locale, pas un secret. |
| `S2326` | `.editorconfig` `src/Infrastructure/H.Infrastructure.Core/Common/Saving/IContextUnitOfWork.cs` | `TContext` est un marqueur qui donne un générique fermé par contexte. |
| `S3267` | `.editorconfig` `src/Infrastructure/H.Infrastructure.Persistence/Features/Files/Rows/Mapping/StoredFileMapper.cs` | Une réconciliation avec deux effets de bord, pas un filtre. |
| `S2139` | `.editorconfig` `src/Presentation/H.Api/Common/Hosting/DevelopmentDatabaseExtensions.cs` | L'amorçage de la base de développement écrit une fois une ligne de journal critique, puis fait échouer le démarrage. |
| `S1075` | `.editorconfig` `src/Presentation/H.Presentation.Core/Http/Errors/ProblemTypes.cs` | La base par défaut des types de problème, sur le domaine réservé `.example` ; `ProblemTypesOptions.BaseUri` la remplace. |
| `generated_code`, `IDE0005` | `.editorconfig` `**/Migrations/*.cs` | `dotnet ef` écrit les migrations, et une migration qu'une base a appliquée n'est jamais réécrite. |
| `generated_code` | `.editorconfig` `**/Generated/**.cs` | Kiota écrit le dossier `Generated/` du client .NET, et `openapi` le réécrit en entier. |
| `CA1707` | `.editorconfig` `tests/**/*.cs` | Le nom d'un test se lit comme ce qu'il affirme, ses parties séparées par des tirets bas. |
| `S1144`, `S2094` | `.editorconfig` `tests/**/*.cs` | La sonde de réflexion d'un test est un type vide, ou porte des membres que seule la réflexion lit : la règle testée les voit, aucun code ne les appelle. Le code sous `src/` garde les deux règles. |

Le build tient le style du code : `EnforceCodeStyleInBuild` lance les règles de `.editorconfig` pendant la
compilation, donc un défaut de format (IDE0055), un champ privé sans son tiret bas (IDE1006) ou un `using`
inutilisé (IDE0005) fait échouer `dotnet build` comme tout avertissement. IDE0055 et IDE1006 ont besoin de leur
sévérité `dotnet_diagnostic` dans `.editorconfig`, et IDE0005 a besoin du fichier de documentation que génère
chaque projet ; `CodeStyleEnforcementTests` échoue quand l'un ou l'autre manque. Ce que le build ne peut pas
voir revient à `format --check` : l'ordre des directives using, l'encodage et les fins de ligne, ainsi
qu'IDE0003 et IDE0049, dont le build du SDK ne porte pas les analyseurs. `verify` le lance avant le build.

Les fichiers `.cs` sont en UTF-8 avec BOM : un fichier créé sans BOM fait échouer `format --check`, et `format`
l'ajoute. Les fichiers `.md` sont en UTF-8 sans BOM, avec des fins de ligne LF : `MarkdownEncodingTests` échoue
sur un BOM ou un CR, et `format` retire les deux.

## Workflows

Le rôle de chaque branche, et le trajet d'un changement de l'une à l'autre, sont dans
[les règles de contribution](../../CONTRIBUTING.md#branches).

| Workflow | Quand | Ce qu'il fait |
|---|---|---|
| `.github/workflows/ci.yml` | push et pull request vers `main`, `staging` ou `develop`, et lancement manuel | restauration, format, build, chaque projet de test de la solution, tests avec la couverture et le plancher, et l'analyse Sonar autour d'eux quand elle est configurée ; la vérification de l'index de la documentation que `verify` lance en premier ; le manifeste Compose ; chaque image que Compose construit, celle de chaque host sans privilèges et n'exposant que 8080, puis la pile, la suite de bout en bout contre elle et le smoke test du navigateur avec une application web |
| `.github/workflows/load.yml` | chaque semaine, et lancement manuel | le smoke test de charge contre la pile démarrée depuis `.env.example` |
| `.github/workflows/release.yml` | un tag git `v*.*.*` | de nouveau la vérification du format, le build et les tests, les bundles de migration, et une image par service que Compose construit, celle de chaque host et de chaque application web, poussée vers GHCR |
| `.github/workflows/codeql.yml` | push et pull request vers `main`, `staging` ou `develop`, et chaque semaine | l'analyse de code CodeQL des sources C#, lues sans build, et du TypeScript de `src/Web` ; les alertes arrivent dans l'onglet Security du dépôt |
| `.github/workflows/web.yml` | push et pull request vers `main`, `staging` ou `develop`, et lancement manuel | dans `src/Web` : installation figée, lint, test, build, et un échec quand le client de l'API diffère du document de l'API ; une image par application |
| `.github/workflows/docs-site.yml` | pull request vers `main`, `staging` ou `develop` qui touche une page, et lancement manuel | construit le site de la documentation et contrôle ses liens ; seul le lancement manuel publie |
| `.github/workflows/training-copy.yml` | push vers `main`, `staging` ou `develop` | envoie la branche vers la copie de formation, sans jamais forcer |


CodeQL lit le C# sans le construire : il ne répète donc pas le build que lance `ci.yml`, et ne voit pas non plus
ce qu'un build génère. La sortie d'un générateur de source n'est pas analysée ; le client Kiota committé et les
migrations le sont.

Le smoke test de charge se lance chaque semaine et à la demande, jamais sur un changement : les temps d'une
machine hébergée ne disent rien de ce code, et ses seuils décrivent un système cassé, donc un passage rouge est
une pile cassée et échoue. [Le smoke test de charge](tester.md#le-smoke-test-de-charge) dit ce qu'il lit et comment le
lancer contre votre propre pile.

Chaque action est épinglée à un SHA de commit et chaque image à un digest, `permissions` vaut `contents: read`
sauf si un job a besoin de plus, et un passage plus récent de `ci.yml` ou de `codeql.yml` sur une branche autre
que `main`, `staging` et `develop` annule le plus ancien ; `web.yml` suit la même règle. `WorkflowPinningTests` lit chaque fichier sous `.github/workflows`
et échoue sur une action nommée par autre chose que son SHA de commit de 40 caractères, sauf une action locale
`./`, et sur une image qu'un workflow fait tourner sans son digest, que ce soit un `container:`, un service, une
étape `docker://` ou le pilote BuildKit.

La copie de formation se met à jour avec le secret `TRAINING_COPY_TOKEN`, un jeton GitHub à portée fine limité à ce seul
dépôt, avec les droits d'écriture `Contents` et `Workflows` : sans le second, GitHub refuse un push qui change un
workflow. Le jeton expire : quand le workflow échoue à s'authentifier, créez-en un autre et remplacez le secret.

## Sonar

Le build référence l'analyseur Sonar, `SonarAnalyzer.CSharp`, versionné dans `Directory.Packages.props` : ses
règles font donc échouer `dotnet build` comme tout autre avertissement, et la barrière ci-dessus les lance. Il
couvre les projets de la solution, comme le scanner que lance la CI : un programme en un seul fichier, que
`dotnet run <file>.cs` construit de son côté, n'en est pas un. En local, toutes les règles passent aussi sur les
tests ; la CI n'applique à un projet de test que les règles écrites pour les tests, donc le passage local est le
plus strict. `.editorconfig` relève au rang d'avertissement dix règles que le profil par défaut laisse
inactives : S107 (sept paramètres au plus), S110, S1192, S1479, S2342, S2436, S3776 (une complexité cognitive de
15 au plus), S4462 (aucun `.Result` ni `.Wait()` sur une tâche, même hors d'une méthode `async`, là où S6966 ne
regarde pas), S6664 et S6669. Une règle qui a tort pour un fichier est réduite au silence là où
[la barrière](#la-barrière) la liste, jamais par un `#pragma` ni par une sévérité abaissée.

En CI, le scanner remplace les analyseurs du build par ceux que contient le profil de qualité du serveur : la
version du paquet NuGet et celle du plugin du serveur peuvent donc différer ; une sévérité de `.editorconfig`
s'applique aux deux, puisque le compilateur la lit avant l'un et l'autre.

La quality gate de SonarCloud est la seule partie qui reste hors de la barrière : elle a besoin d'un serveur et
d'un jeton, qu'un clone n'a pas. En CI, elle peut quand même faire échouer une pull request : la quality gate ne
juge que le nouveau code, donc le code déjà présent ne bloque personne. Elle tourne dans le job `Build & test`
de `.github/workflows/ci.yml`, autour du build et des tests que ce job lance déjà : le code n'est donc pas
construit une seconde fois. Le job attend la quality gate et échoue quand elle est rouge ou quand SonarCloud est
injoignable, ce qui en fait une vérification obligatoire partout où `Build & test` en est une. Les étapes sont
sautées tant que les variables de dépôt `SONAR_ORGANIZATION` et `SONAR_PROJECT_KEY` ne sont pas définies, et
pour la pull request d'un fork ou de Dependabot ; elles lisent le secret `SONAR_TOKEN`. La première analyse de
la branche par défaut peut revenir rouge, puisque tout est du nouveau code tant qu'il n'existe pas de référence.

En local :

```bash
docker compose --profile sonar up -d --wait sonarqube   # http://localhost:9111, admin/admin
dotnet cleanarch sonar                         # après avoir défini SONAR_TOKEN dans .env
```

Le scanner a besoin d'un JRE, que fournit `tools/sonar-scanner.Dockerfile` : votre machine n'en a donc pas
besoin. Il construit dans `artifacts/sonar`, sans toucher à vos `bin/` et `obj/`. Il ne lance que les tests sans
Docker, donc il rapporte moins de couverture que la CI, et, comme le scanner tourne sous Linux, il nomme et
laisse de côté [ceux qui ne tournent que sous Windows](#les-tests-qui-ne-tournent-que-sous-windows).

## Release

Pousser un tag git comme `v1.2.3`. La release relance la vérification du format, le build et les tests sur
une restauration neuve, qui relit les avis de sécurité, puis publie vers GHCR une image par service que Compose
construit, celle de chaque host et de chaque application web, du nom du service, chacune en `1.2.3`, `1.2`, `1`
et `latest` (un tag de préversion ne déplace jamais `latest`), multi-architecture, avec un SBOM et une
attestation de provenance signée, et téléverse les bundles de migration construits depuis le même commit. Elle
n'a besoin d'aucun secret hormis `GITHUB_TOKEN`. Appliquer les bundles vous revient :
[le déploiement](deploiement.md#les-migrations-à-la-release).

La release liste les images d'après `docker compose config` et construit chacune avec `docker buildx bake`,
depuis le contexte, le Dockerfile et les arguments que nomme son service : un host ou une application web ajouté
à la pile est donc livré sans changer le pipeline. `ReleaseImageTests` tient que Compose construit une image
pour chaque host sous `src/Presentation` et chaque application web, et pour rien d'autre que les lanceurs de
migration. La release laisse de côté `migrate` et chaque service `migrate-<context>`, qui lancent les migrations
pour la pile locale : elle livre les bundles eux-mêmes. `MigrationRunnerTests` tient que seuls ces services
portent un tel nom.

## Chaîne d'approvisionnement

Chaque dépendance sauf le SDK est à une version exacte, et `.github/dependabot.yml` propose des mises à jour
chaque semaine, par groupes. Il ignore les versions majeures de ce qui suit celles de .NET : les paquets
d'exécution dont la majeure est celle du framework cible, `dotnet-ef`, `CleanArch.Cli` et les images .NET. Un
projet reste sur sa ligne .NET, et passer à une autre est une migration, pas la pull request d'un bot. Il ignore
aussi toute mise à jour de `Microsoft.CodeAnalysis.CSharp`, que `Microsoft.EntityFrameworkCore.Design` épingle
exactement : seule, elle échoue à la restauration, donc elle se fait à la main avec ce paquet. Le SDK est un
plancher : `global.json` nomme `10.0.300` et laisse tourner toute bande de fonctionnalités ultérieure. La bande
3xx est la première de .NET 10 dont une application à fichier unique connaît `#:include`, par lequel `tools/pm.cs` et
`tools/journeys.cs` incluent leurs fichiers ; avant elle, `dotnet cleanarch pm` et `dotnet cleanarch journeys` ne
compilent pas. Le paquet d'une distribution qui ne livre que la bande
1xx, comme Ubuntu, ne suffit donc pas : le SDK s'installe depuis Microsoft. Une telle application active aussi l'AOT
par défaut, ce qui tire `Microsoft.DotNet.ILCompiler`, dont l'audit des paquets refuse la version qu'apportent les SDK
du plancher : chaque commande de `tools/` le coupe par `#:property PublishAot=false`, puisqu'elle se lance par
`dotnet run` et n'est jamais publiée. Chaque Dockerfile épingle l'image du SDK avec laquelle il construit, et
l'écosystème `docker` de Dependabot déplace cette épingle. `SdkBandTests` tient le plancher, et `ToolCommandTests`
la directive de chaque commande ; la CI installe le SDK le plus récent, donc aucun de ses jobs ne construit avec le
plancher. La chaîne d'outils, l'épinglage et Dependabot sont des lignes de
[la pile technique](../architecture/README.md#la-pile).

| Dépendance | Épinglée dans |
|---|---|
| Paquets NuGet | `Directory.Packages.props` |
| Le SDK, comme plancher | `global.json` |
| Les outils .NET | `.config/dotnet-tools.json` |
| Images de conteneur et actions | leur digest ou leur SHA de commit, à côté du tag |
| Node, pnpm et les paquets web | `src/Web/.node-version`, `src/Web/package.json`, `src/Web/pnpm-lock.yaml` |

`NodeVersionTests` tient Node.js à une seule version : l'image `node` du Dockerfile de chaque application web
fait tourner exactement la version de `src/Web/.node-version`, celle de la CI et des développeurs, et
`engines.node` dans `src/Web/package.json` ainsi que chaque `@types/node` de l'espace de travail nomment sa
majeure. `src/Web/packages/api-client/test/pnpm-overrides.test.ts` lit les paquets installés et échoue, en
nommant la ligne de `src/Web/pnpm-workspace.yaml` à retirer, dès qu'un override ne correspond à aucune
dépendance installée ou que le patch de `@redocly/openapi-core` ne sert plus à rien. Un correctif ou une mineure
arrive dans la pull request de Dependabot sur les images ; écrire sa version dans `src/Web/.node-version` au
sein de cette pull request, sur laquelle `NodeVersionTests` échoue jusque-là. Une nouvelle majeure arrive aussi
de Dependabot, et reste rouge, tenue par `NodeVersionTests`, jusqu'à ce qu'elle soit faite à la main :
`src/Web/.node-version`, `engines.node`, `@types/node` et chaque `FROM node:` changent ensemble.

Dependabot met à jour les images de base de chaque Dockerfile que contient le projet : l'écosystème `docker` de
`.github/dependabot.yml` nomme le dossier de chacun, la racine pour celui depuis lequel se construit chaque host
.NET, et aucun dossier qui n'en a pas, ce que tient `DockerfileUpdateTests` : un Dockerfile ajouté dans un autre
dossier fait donc échouer la barrière jusqu'à ce que son dossier rejoigne la liste.

### Un avis de sécurité fait échouer le build

`NuGetAudit` fait échouer le build sur tout avis de sécurité connu, `low` compris, sur un paquet direct comme
sur un paquet transitif : `Directory.Build.props` met `NuGetAuditMode` à `all` et `NuGetAuditLevel` à `low`,
sous `TreatWarningsAsErrors`. Un projet qui naît vulnérable ne se construit pas en silence, donc un build peut
échouer le jour où un avis est publié, sans aucun changement du code.

Le niveau est `low` plutôt que `moderate` ou `high` : un avis faible atteint quand même chaque instance du
projet, et la limite entre faible et modéré est le jugement de l'auteur de l'avis, pas celui de ce projet.
L'audit échoue au lieu d'avertir, parce que personne ne lit un avertissement présent dans la sortie depuis des
semaines, et qu'un projet généré sur une dépendance vulnérable le dirait là où personne ne regarde. Le mode est
`all` parce que la plupart des avis arrivent par un paquet que personne ne référence. Chaque échec se termine
par une décision notée dans `Directory.Packages.props` ou dans un `NuGetAuditSuppress` daté : la liste de ce que
le projet accepte est donc la liste de ces deux-là. La règle est à revoir quand NuGet saura distinguer des
autres les avis qui portent sur le code atteignable d'un paquet, ou quand un build en échec le jour où un avis
est publié coûtera plus qu'un projet né vulnérable.

Quand le build s'arrête sur un `NU1901`, `NU1902`, `NU1903` ou `NU1904` :

1. Lire l'avertissement : il nomme le paquet, sa version et l'adresse de l'avis.
2. Relever le paquet dans `Directory.Packages.props`. La plupart des avis arrivent par un paquet que personne ne
   référence directement ; la réponse est alors d'y épingler le paquet transitif, avec une ligne d'explication
   qui dit quand elle peut partir. Rester sur la majeure avec laquelle le paquet qui le référence a été
   construit.
3. Quand aucune version corrigée n'existe ou ne peut encore être prise, ajouter
   `<NuGetAuditSuppress Include="<advisory URL>" />` à `Directory.Build.props` pour ce seul avis, avec une ligne
   d'explication qui donne la date et la raison, et le retirer quand une version corrigée paraît.

Ne jamais abaisser le niveau, passer l'audit à `direct`, ni mettre le code dans un `<NoWarn>` :
`NuGetAuditPolicyTests` échoue sur chacun. `dotnet list package --vulnerable --include-transitive` se termine
avec zéro quoi qu'elle trouve, donc `verify` lit ce qu'elle affiche. La CI ne lance aucune liste : sa
restauration part d'un cache vide et relit les avis, donc le build échoue déjà sur l'un d'eux, alors qu'une
restauration qui ne change rien, sur la machine d'un développeur, ne les lit pas.

`pnpm audit` tient les paquets web à la même règle : `verify` et le workflow web le lancent, et tout avis fait
échouer, quelle que soit sa gravité. La réponse est la même aussi : relever la dépendance, ou épingler une
version corrigée sous `overrides` dans `src/Web/pnpm-workspace.yaml` avec un commentaire qui dit quand elle peut
partir ; un paquet qui ne peut pas prendre telle quelle la version épinglée reçoit un patch pnpm dans
`src/Web/patches/`. Une application que crée sa CLI apporte ses propres dépendances dans l'espace de travail :
une qui redemande une version qu'un override n'épingle plus fait échouer `pnpm audit` dans ce projet, et la
réponse est le même override, remis en place.
