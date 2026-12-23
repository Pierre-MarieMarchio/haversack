---
type: reference
title: Outil du projet
description: Ce que l'outil du projet, dotnet cleanarch, offre à ce projet, commande par commande, les options de chacune et les cas où elle est refusée.
---

# Outil du projet

`dotnet cleanarch` est l'outil .NET propre à ce projet, épinglé dans `.config/dotnet-tools.json` à la
version du template dont le projet est issu, et restauré avec les autres outils locaux. Cette page
dit ce que fait chacune de ses commandes, les options qu'elle prend et quand elle est refusée.

La première étape dans un projet généré est `dotnet tool restore`, puis `dotnet cleanarch bootstrap` ;
le lanceur du projet exécute les deux.

## Le lancer

L'outil trouve ce projet par `cleanarch.json`, dans le dossier de travail ou le dossier le plus proche
au-dessus, et exécute chaque commande depuis le dossier qui le contient. Hors d'un projet, il le dit et
échoue ; un `cleanarch.json` qu'il ne peut pas lire est nommé avec la raison.

| Commande | Effet |
|---|---|
| `dotnet cleanarch` | nomme ce projet, le paquet du template et la version dont il est issu, et sa racine |
| `dotnet cleanarch --help`, `dotnet cleanarch help` | liste les commandes de ce projet, intégrées et propres à lui |
| `dotnet cleanarch help --json` | la même chose en JSON : chaque commande avec ses options, et pour une commande propre à ce projet son fichier `local`, avec `replacesBuiltIn` à true quand elle remplace une commande intégrée |
| `dotnet cleanarch --version` | la version de l'outil, qui est celle du template |
| `dotnet cleanarch bootstrap` | prépare le projet une fois, juste après la génération, comme le dit [la section plus bas](#bootstrap) |
| `dotnet cleanarch adopt` | écrit `cleanarch.json` pour un projet généré avant l'outil, comme le dit [la section plus bas](#éjecter-une-commande) |
| `dotnet cleanarch eject <command>` | copie la source d'une commande intégrée dans `tools/`, comme le dit [la section plus bas](#éjecter-une-commande) |
| `dotnet cleanarch templates copy <generator>` | copie les templates de code d'un générateur dans `code-templates/`, comme le dit [la section plus bas](#templates-de-code) |

## Les règles que suit chaque commande

- Une commande qui lance un outil externe affiche la ligne exacte qu'elle exécute, l'exécute à la racine du
  projet et transmet son code de sortie : la ligne affichée donne donc le même résultat sans l'outil.
- Une commande prend le nom que lui donne l'outil que ses utilisateurs connaissent : `add` et `remove` comme
  dans `dotnet add`, `migrations add` et `database update` comme dans `dotnet ef`.
- Une commande qui tient un fichier à jour prend `--check`, qui échoue là où elle écrirait et n'écrit
  rien : `format`, `migrations add` et `openapi`.
- Une commande qui crée des fichiers prend `--dry-run`, qui affiche ce qu'elle écrirait, n'écrit rien et
  ne lance rien : chaque commande `add`, `templates copy`, `eject` et `adopt`. Une commande qui supprime fait
  un rapport par défaut et n'écrit qu'avec `--apply` : `remove feature`.
- Une commande qui parcourt l'arborescence du projet saute toujours les mêmes dossiers, ceux que des outils
  écrivent et que rien ne lit comme appartenant au projet : `bin`, `obj`, `node_modules`, `dist`, `TestResults`,
  `artifacts` et les dossiers d'état de git, des IDE, de NuGet, de SonarQube et des agents de code ; elle ne suit
  aucun lien. Une commande qui en saute davantage le dit : `format` laisse de côté les plans, `code-templates` et
  tout dossier dont le nom commence par un point, sauf `.github`, `.gitlab` et `.template.config` ;
  `remove feature` laisse de côté le code généré, les migrations, les manifestes de features et le dossier racine
  `tools`.
- `help` ne liste que ce que `cleanarch.json` rend vrai. Une commande qui ne s'applique pas à ce projet
  y est cachée, et la lancer affiche la raison et échoue.

## Compiler et tester

| Commande | Effet |
|---|---|
| `build` | `dotnet build` de la solution |
| `test` | `dotnet test` de la solution ; `--no-integration` compile tous les projets de test et ne lance que ceux qui n'ont pas besoin d'un démon Docker, en nommant chacun de ceux qu'elle a compilés sans les lancer |
| `coverage` | les tests avec la couverture sous `TestResults`, puis leurs rapports fusionnés en une union sur (fichier, ligne) et comparés au plancher que fixe `coverage.minimum` ; `--reports-only` juge les rapports déjà présents sans lancer les tests, `--summary <file>` ajoute le tableau de couverture en Markdown, `--json <file>` écrit les totaux fusionnés |
| `check` | pendant le travail, sur ce que `git diff` touche depuis la base de fusion avec `origin/develop`, ou avec la première qui existe parmi `origin/HEAD`, `origin/main`, `origin/master`, `develop`, `main` et `master`, avec les fichiers pas encore suivis : le format des fichiers C# touchés, le build de ce qu'ils atteignent, puis les tests unitaires et d'architecture qui les couvrent ; un projet de test qui a besoin de Docker ou de Windows est compilé et nommé, pas lancé |
| `docs-index` | l'index de chaque dossier sous `docs/`, écrit d'après le frontmatter de chaque page ; `--check` échoue quand un index diffère de ce qu'elle écrirait ou indexe un dossier qui ne contient aucune page, et n'écrit rien |
| `verify` | toute la barrière, décrite plus bas |
| `format` | `dotnet format` de la solution, chaque fichier Markdown enregistré en UTF-8 sans BOM avec des fins de ligne LF, puis chaque nom qui enfreint une règle de nommage (IDE1006), que `dotnet format` ne sait pas renommer ; elle échoue tant qu'il en reste un |
| `format --check` | `dotnet format --verify-no-changes` sur les règles de style que le build n'impose pas (IDE0003, IDE0049), puis chaque fichier Markdown que `format` enregistrerait ; elle n'écrit rien |

`build`, `test`, `coverage` et `verify` prennent `--configuration` (`-c`), Debug par défaut, et
`-m:<N>`, qui limite les nœuds du build et les modules de test lancés en même temps sur une machine à court de
mémoire ; avec cette option, `test` compile d'abord, puis lance les tests compilés. Hors de Windows, `test`,
`coverage` et `verify` laissent de côté un projet de test qui ne vise que Windows, et le disent.

`verify` refuse de démarrer tant qu'un contexte de base de données n'a pas de migration initiale. Elle exécute
ensuite, en s'arrêtant à la première étape qui échoue : le contrôle de l'index de la documentation que fait
`docs-index --check`, la comparaison du client .NET avec ce que Kiota écrit d'après la référence OpenAPI quand le
projet contient le client, le contrôle du schéma de l'espace de travail web, `pnpm audit`,
`pnpm install --frozen-lockfile`, `pnpm lint`, `pnpm test` et
`pnpm build` quand `cleanarch.json` enregistre un espace de travail web, puis la restauration de la solution,
`dotnet format --verify-no-changes` sur IDE0003 et IDE0049, le build, tous les tests, le
contrôle des changements de modèle en attente de chaque contexte et la liste des paquets vulnérables.

## La base de données

Chaque commande vise le contexte métier, ou le contexte d'identité avec `--context auth`.

| Commande | Effet |
|---|---|
| `migrations add <Name>` | `dotnet ef migrations add` ; `--no-build` lit le modèle dans le dernier build du contexte. Une migration vide, parce que le modèle n'a pas changé, est supprimée avec ce qu'elle a écrit, l'instantané du modèle est restauré, et la commande échoue |
| `migrations add --check` | `dotnet ef migrations has-pending-model-changes` : échoue tant que le modèle contient un changement qu'aucune migration ne contient ; elle ne prend aucun nom |
| `migrations bundle` | un bundle autonome par contexte sous `artifacts/migrate`, pour la plateforme de la machine ou celle que nomme `--target-runtime`, comme `linux-x64` ; prend `--configuration` |
| `database update` | `dotnet ef database update` |

Chacune est refusée, sans rien lancer, tant qu'un contexte qu'elle vise n'a pas encore de migration initiale,
et nomme `bootstrap`, qui la crée.

## Bootstrap

`bootstrap` prépare ce projet une fois, juste après la génération.
Elle exécute, dans cet ordre et en s'arrêtant à la première étape qui échoue : les pages de chaque projet de
présentation qui contient encore son fichier d'échafaudage, `dotnet format` des usings et des espaces (IDE0005
et IDE0055), `docs-index`, la référence OpenAPI comme l'écrit `openapi`, `dotnet tool restore`,
la migration initiale de chaque contexte dont le dossier `Migrations` n'en contient aucune, le client .NET comme
l'écrit `openapi` quand le projet contient le client, puis les pages de chaque application web qui contient encore
son fichier d'échafaudage quand `cleanarch.json` enregistre une application web.
Un contexte qui a ses migrations
les garde telles quelles. Quand une étape échoue, la commande nomme cette étape, dit ce qui est fait et ce qui ne
l'est pas, et transmet le code de sortie de l'étape ; ce qui est fait reste fait, et `bootstrap` se relance une fois
la cause corrigée. En cas de succès, elle dit ce qu'elle a fait, à committer avant toute autre chose.

Elle ne s'installe pas elle-même : l'outil qui l'exécute est celui que ce projet épingle dans
`.config/dotnet-tools.json` dès la génération, et que `dotnet tool restore` récupère, comme le dit
[le premier lancement](../prise-en-main/premier-lancement.md).

## L'API

| Commande | Effet |
|---|---|
| `openapi` | compile l'API et écrit la référence OpenAPI par laquelle elle se décrit, puis tout ce qui en découle : le dossier `Generated/` du client .NET par Kiota quand le projet contient le client, et le schéma de l'espace de travail web avec `pnpm api <reference>` quand celui-ci contient le paquet `api-client` ; `pnpm api`, lancé à la main dans l'espace de travail, appelle cette commande puis écrit le schéma |
| `openapi --no-build` | la même chose d'après le dernier build de l'API, refusée tant qu'il n'y en a pas |
| `openapi --check` | échoue quand la référence, le client ou le schéma web diffère de ce qu'elle écrirait, et n'écrit rien |
| `openapi --no-web` | laisse de côté le schéma de l'espace de travail web, sur une machine sans Node.js ni pnpm ; le workflow web le contrôle |
| `run` | `dotnet run` de l'API |

## La pile

| Commande | Effet |
|---|---|
| `compose up` | `docker compose up -d --wait` |
| `compose down` | `docker compose down` |
| `end-to-end` | le manifeste Compose comparé à `.env.example`, les images construites et celle de chaque host contrôlée pour s'exécuter sous un autre utilisateur que root et n'exposer que 8080, la pile démarrée sous un nom de projet à elle, ses migrations d'abord, chaque host qui sert du HTTP attendu jusqu'à ce qu'il réponde à `/health`, les tests de bout en bout contre elle, puis avec une application web le test rapide dans le navigateur, les journaux de la pile en cas d'échec, et la pile et ses volumes supprimés ; `--keep-stack` la laisse tourner, `--wait-timeout` borne chaque attente, `--configuration` règle la configuration des tests |
| `sonar` | démarre le service SonarQube du fichier Compose, puis analyse depuis son scanner |

## Ajouter et retirer

| Commande | Effet |
|---|---|
| `add feature <Features> <Feature>` | une feature dans chaque couche, son manifeste sous `.feature-manifest/` et sa page, composée ; `--access owner` avec `--deletion delete` ou `anonymise`, ou `--access shared` ; `--operations`, `--model record` ou `aggregate`, `--concurrency none` ou `etag`, `--fields` |
| `add field <Features> "<fields>"` | des champs ajoutés à une feature écrite par `add feature`, chaque champ qui ne peut pas être nul avec la valeur par défaut que reçoivent les lignes déjà stockées |
| `add use-case <Features> <UseCase>` | une opération sur une feature de forme riche ; `--kind command` ou `query`, `--input` |
| `add setting <Features> <Section>` | la classe d'options d'une feature et son validateur, enregistrés, avec ses clés obligatoires dans l'`appsettings.json` de chaque host et son tableau dans la référence de configuration ; `--keys` |
| `add event <Features> <Event>` | un événement du domaine d'une feature de forme riche, avec `--consumer <Features>:<Reaction>` ou `--unconsumed "<reason>"`, et `--fields` |
| `remove feature <Features>` | dit ce qu'implique le retrait de la feature et n'écrit rien ; avec `--apply`, refusé tant que ce qu'il change n'est pas committé, la retire comme l'enregistre son manifeste |

Chacune écrit tous les fichiers et toutes les modifications, ou rien, et `--dry-run` les affiche, n'écrit rien et
ne lance rien. Les modifications qui composent une feature sont des lignes placées à côté d'une ligne que contient
chaque fichier partagé. L'autre choix, des features découvertes par réflexion, ne laisserait aucune composition à
lire dans `<Host>Composition.cs` ; et des modifications faites en partie laisseraient une arborescence qui ne
compile pas et ne dit pas ce qui manque.
[Ajouter une feature](../guides/ajouter-une-feature.md) et [retirer des features](../guides/retirer-une-feature.md)
donnent les étapes autour d'elles.

| Commande | Effet |
|---|---|
| `add web-app` | installe le paquet de templates à la version qu'enregistre `cleanarch.json`, lance `dotnet new cleanarch-webapp`, fait les modifications que son `README.md` liste hors de ses dossiers quand le framework les demande, enregistre l'application dans `cleanarch.json`, puis crée l'application avec la CLI officielle de son framework |
| `add web-package` | la même chose avec `cleanarch-webpackage`, qui n'a rien à créer ; elle existe une fois que `cleanarch.json` enregistre un espace de travail web |
| `add presentation` | la même chose avec `cleanarch-presentation` : les modifications que liste son `README.md`, l'enregistrement dans `cleanarch.json`, puis ses pages ; dans ce projet, elle s'arrête avant et laisse ces lignes à [placer à la main](#ce-que-loutil-lit-mot-pour-mot) |

Elles posent les questions du template d'élément et répondent à celles qui portent sur ce projet d'après
`cleanarch.json`. Chacune prend `--name` (`-n`), `--yes` (`-y`) pour la valeur par défaut de chaque option non
donnée, `--template-source` pour une copie de travail du template ou un `.nupkg`, `--hive` pour le dossier de
réglages du moteur de templates, `--dry-run`, et une `--<option>` par option de son template, comme `--framework`,
`--audience`, `--rendering` et `--port` pour une application web. Lancées là où le
dossier de l'élément existe déjà, comme après `dotnet new` ou une copie, elles le complètent au lieu de le créer :
les mêmes modifications, le même enregistrement et la même création, chacun sauté s'il est déjà fait. Une exécution
qui n'a plus rien à faire est refusée et le dit.

## Les commandes propres à ce projet

Une application à fichier unique `tools/<name>.cs` se lance par `dotnet cleanarch <name>`, à travers
`dotnet run tools/<name>.cs -- <arguments>`, que l'outil affiche et exécute depuis le dossier de
travail ; l'application reçoit chaque argument placé après son nom et l'outil transmet son code de sortie. Une
commande peut inclure par `#:include` les fichiers de `tools/<name>/`, qui tiennent sa logique ; son fichier commence
alors par `#!/usr/bin/env dotnet`, sans quoi `CA2266` refuse de le compiler. Chaque commande déclare
`#:property PublishAot=false` parmi ses directives, comme le dit [le build](../guides/build-et-ci.md#chaîne-dapprovisionnement). Un nom
nouveau ajoute une commande, et un nom intégré remplace la commande intégrée, même une que `cleanarch.json`
refuse ; `help` dit laquelle est laquelle.

Seul un fichier nommé comme une commande en est une : des mots en minuscules joints par des traits d'union, comme
`end-to-end`. Un fichier nommé en PascalCase reste un script lancé par `dotnet run`, et un
fichier nommé `help` n'est pas une commande : `help` reste à l'outil, puisqu'elle dit quelles commandes sont
propres à ce projet.

| Commande | Effet |
|---|---|
| `check-change` | lance, sur les fichiers qui diffèrent de `origin/develop`, `docs-index --check` quand une page sous `docs/` a changé, les tests sous `tests/Tools` quand un fichier C# sous `tools/`, un fichier sous `tests/Tools/` ou `.claude/`, une page sous `docs/`, un `AGENTS.md` ou `CONTRIBUTING.md` a changé, puisqu'ils lisent aussi les consignes qui citent `pm`, `check` dans tous les cas, `migrations add --check` et `openapi --check` quand un fichier de `src/` hors de `src/Web` a changé, `openapi --check` aussi quand c'est le client de l'API du front, et `pnpm check` dans `src/Web` quand un fichier du front a changé. Elle ne lance rien qui demande Docker, et le dit quand le changement atteint les tests d'intégration ou de bout en bout : ceux-là, la couverture et les audits restent à `verify`. Elle garde la sortie entière de chaque contrôle sous `artifacts/check-change/` et n'en affiche que la fin. `--unattended` sert à l'outil qui la lance de lui-même en fin de tour : elle ne fait rien quand les fichiers sont ceux qu'elle a déjà jugés, et sort avec 3 sur un rouge qu'elle n'a pas encore dit, le seul code sur lequel retenir le tour ; après trois états rouges de suite, elle sort avec 1 et le tour n'est plus retenu |
| `journeys` | lance `end-to-end --keep-stack`, les limites de connexions et de requêtes relevées par `RATE_LIMITING_AUTHENTICATION_PERMIT_LIMIT` et `RATE_LIMITING_GLOBAL_PERMIT_LIMIT`, et [les ports et le sous-réseau déplacés](../guides/tester.md#les-parcours-dans-un-navigateur) pour sa seule pile, qui tourne ainsi à côté de la pile de développement, puis [les parcours](../guides/tester.md#les-parcours-dans-un-navigateur) de `src/Web/packages/browser-journeys` contre cette pile, avec ses journaux quand un parcours échoue, puis la supprime avec ses volumes, même après un échec ; elle transmet ses options à `end-to-end` et sort avec le code de la première étape qui échoue |
| `pm` | lit et déplace les tickets sur GitHub, à travers `gh`, pour la skill `pm`. `check` vérifie que chaque scénario et chaque règle ont un ticket et que le tableau respecte ses règles ; `next` dit quoi faire ensuite ; `status --days <n>` dit ce qui est fini, commencé et bloqué, puis le temps de cycle. Les autres écrivent sur le tableau, et chacune prend `--dry-run`, qui dit ce qui changerait sans rien changer, après la commande ou devant elle, comme `dotnet cleanarch pm --dry-run create …` ; écrit devant, l'aperçu ne répond à aucune des règles par lesquelles `.claude/settings.json` fait demander un accord avant une écriture : `start <ticket> [<mots>] [--type <type>]` crée la branche, assigne le ticket et le passe en In progress ; relancé avec les mêmes mots après un échec, il ne refait pas ce qui est fait : il passe sur la branche qu'il a créée, ou la laisse au worktree qui l'a extraite, n'assigne pas un ticket qui a déjà un assigné, et un échec dit les étapes faites et celles qui restent ; `create --title --type --epic --priority --body-file [--label] [--blocked-by]` crée un ticket dans Backlog ; `set <ticket> [--status] [--priority] [--size]` change sa colonne, sa priorité ou sa taille ; `note --state --body-file` publie un point d'avancement ; `view <epic>` montre une autre epic dans la vue « En ce moment ». Trois autres servent [le travail avec des agents](../guides/travailler-avec-des-agents.md) : `show <ticket>` imprime un ticket tel que GitHub le tient ; `brief <ticket>` écrit, sur la branche du ticket, le squelette de son brief, `docs/plans/T<n>/brief.md`, que git ignore, et n'en écrase jamais un ; ce dossier est toujours celui de l'arbre de travail principal, même quand la commande part d'un worktree, et `gate` y lit aussi ; `gate code [<ticket>]` dit ce qui manque au brief avant la première ligne de production, dont, dans « Conception existante », une phrase sur les pages lues et l'état de chaque élément prévu (`suivi`, `reporté` avec son ticket, `écart` avec sa date), et, pour un ticket risqué, aux rapports `second-regard.md` et `mesures.md` ; `gate pr [<ticket>] [--small-fix]` dit ce qui manque au brief, aux rapports `garanties-<sha court>.md` et `relecture-<sha court>.md` et aux messages de commit avant la pull request, `--small-fix` disant un petit correctif, qui n'a pas de brief ni de rapport : si le ticket a un brief, la commande refuse. Chaque rapport demandé commence par une ligne `Modèle, effort : <identifiant du modèle> (déclaré : <modèle>), <effort>`, où l'identifiant est celui du modèle qui a tourné et l'effort est celui que déclare le fichier de l'agent, et chaque constat du second regard (`S<n>`), des garanties (`G<n>`) et de la relecture (`R<n>`) a sa ligne dans le brief. `gate` ne lit que le brief, les rapports du dossier du ticket et git, jamais GitHub, et prend le ticket dans le nom de la branche quand on ne le nomme pas. Elle sort avec 0 ; avec 1 sur un refus, qu'elle écrit `pm: <raison>` sur la sortie d'erreur, ou quand `check` ou `gate` trouve un problème ; avec 2 sur des arguments qu'elle ne lit pas, puisqu'elle ne reconnaît une option que par son nom entier. `dotnet cleanarch pm --help` liste les commandes, `dotnet cleanarch pm <commande> --help` en donne une |

## Templates de code

`dotnet cleanarch templates copy <generator> [<template>...]` copie les templates de code d'où un générateur
tire ses fichiers dans `code-templates/<generator>/`, chacun au chemin du fichier qu'il écrit pour
la référence du générateur, suivi de `.txt` ; un `<template>` en nomme un par ce chemin ou par sa fin
après un `/`, comme son nom de fichier, et sans aucun nom tous sont copiés. Le générateur écrit ensuite d'après la
copie de ce projet, et une copie laissée telle quelle écrit ce qu'écrit l'outil. Un template déjà présent n'est
jamais écrasé, et une exécution où tous ceux qui sont nommés existent est refusée : en mettre un de côté pour le
copier de nouveau. `--dry-run` liste ce qu'elle copierait et n'écrit rien ; elle ne prend pas `--check`, puisqu'elle
crée des fichiers une fois au lieu de les tenir à jour. `<generator>` est l'un de ceux-ci :

- `add-feature`, les templates d'où `add feature` et `add field` tirent les fichiers d'une feature, aux
  chemins de la feature de référence `Placeholders`, et le rapport de `add feature` ;
- `add-field`, le rapport de `add field`, son seul template ;
- `add-use-case`, ceux de `add use-case`, aux chemins de la commande de référence
  `ApprovePlaceholder` et de la requête de référence `GetPlaceholderTotals`, et son rapport ;
- `add-event`, ceux d'où `add event` tire un événement, son consommateur et leurs tests, et son rapport ;
- `add-setting`, les deux d'où `add setting` tire une classe d'options et ses tests, et son rapport.

Le rapport de chaque générateur est `report.txt`, à la racine de son dossier : une copie change ce que le
générateur affiche après une exécution, et [les rapports](../guides/changer-le-code-genere.md#rapports) dit ce
qu'il contient.

`code-templates/manifest.json` enregistre le chemin de chaque copie, la version de l'outil et l'empreinte du
texte de l'outil au moment de la copie : c'est à l'outil de l'écrire, alors que les copies `.txt` sont à l'équipe,
qui les modifie. Un manifeste que l'outil ne peut pas lire refuse la copie tant qu'il n'est pas réparé ou mis de
côté.

Quand un outil plus récent change le texte d'un template dont ce projet a une copie, le générateur écrit toujours
d'après la copie et avertit sur la sortie d'erreur, sous `--dry-run` aussi, sans changer son code de
sortie ; [changer le code généré](../guides/changer-le-code-genere.md#quand-loutil-change-un-template)
dit comment reprendre le changement. Le rapport de chaque générateur liste les copies d'où il a tiré ses fichiers,
sauf quand il refuse.

## Éjecter une commande

`dotnet cleanarch eject <command>` copie la source d'une commande intégrée dans `tools/<command>.cs`, une
application à fichier unique qui appartient alors à ce projet et s'exécute à la place de la commande intégrée ;
cette commande cesse de suivre les versions de l'outil. `--dry-run` dit ce qu'elle écrirait et n'écrit rien.

`help`, `eject`, `adopt`, `add`, `remove` et `templates` restent à l'outil : `help` dit quelles commandes
sont propres à ce projet, `eject` les crée, `adopt` s'exécute avant que l'outil connaisse le projet, et `add`,
`remove` et `templates` reposent sur des bibliothèques et des templates qu'une application à fichier unique ne porte
pas. Une commande que `cleanarch.json` refuse n'a rien à éjecter, et un `tools/<command>.cs` déjà présent n'est
jamais écrasé.

`dotnet cleanarch adopt` écrit `cleanarch.json` pour un projet généré avant l'outil, d'après ses fichiers, et est
refusée s'il en existe un ; `--dry-run` l'affiche, et `--template-version` donne la version, que la commande cherche
sinon dans la page getting-started/overview du template, absente ici sous ce nom. Elle lit `targetFramework` dans
`Directory.Build.props`, et n'écrit rien quand ce fichier n'en fixe aucun. Elle enregistre `agentFilesExample` à
`false` : les lignes qu'écrit cette option sont à remplacer par l'équipe, donc aucun fichier ne dit qu'elle a été
donnée.

## Prendre une version plus récente

| Commande | Effet |
|---|---|
| `upgrade-report` | génère les options du projet à la version qu'enregistre `cleanarch.json` et à la version cible, puis classe chaque fichier entre les deux et ce projet, nomme chaque réglage qu'un fichier appsettings d'ici définit encore et que la cible ne livre plus et, d'après `.feature-manifest/`, chaque fichier d'une feature générée qui contient encore du code que le générateur n'écrit plus, sans écrire dans le projet ; `--to` nomme la cible, par défaut la dernière version stable qui génère encore le `targetFramework` enregistré, et une version qui ne le génère plus est refusée ; `--source` lit un `.nupkg` ou un dossier qui en contient à la place des sources NuGet, `--json` écrit le rapport hors du projet, `--keep <folder>` garde les deux générations dans ce dossier |

[Mettre à jour le template](../guides/mettre-a-jour-le-template.md) dit comment lire le rapport et prendre la version.

## Ce que lancent les commandes

Une commande qui écrit des fichiers appelle les autres quand son résultat en a besoin, et affiche chaque appel :

- `add feature` et `remove feature --apply` lancent `migrations add --check` avant d'écrire, puis
  `docs-index`, `build`, `migrations add <Name> --no-build` d'après ce build, et `openapi`. `add field`
  lance `build` et `migrations add <Name> --no-build`, puis `openapi`, et `add use-case` lance
  `openapi` seule.
- `openapi` écrit la référence OpenAPI, le client .NET quand le projet le contient, et appelle
  `pnpm api <reference>` quand l'espace de travail web contient le paquet `api-client`.

`test --summary <file>` écrit un rapport TRX de chaque module de test sous `TestResults`, en fait le total et
ajoute les totaux en Markdown au fichier, et `test --reports-only` fait le total des rapports déjà
présents ; une exécution qui n'a lancé aucun test échoue. `coverage --reports-only`, `--summary` et `--json` font
de même pour le plancher de couverture. `verify` lance `docs-index --check` et la restauration comme des étapes à
part.

## Ce que l'outil lit mot pour mot

`docs/` et `conception/` sont en français, mais `dotnet cleanarch` et ses générateurs écrivent en anglais. Ces textes
restent donc tels quels, sinon une commande échoue ou écrit au mauvais endroit :

| Page | Texte gardé | Qui le lit |
|---|---|---|
| [API](api.md) | les titres `Routes`, `Error codes`, `Files` et `Resources`, l'amorce `Under` devant un préfixe, la valeur `any`, les en-têtes de tableau, et le titre qui porte le nom de code d'une feature générée, comme `Gadgets` | `add feature`, `add use-case`, les tests d'architecture |
| [Configuration](configuration.md) | les titres `Files` et `Beyond the sections`, le titre de chaque section, les en-têtes de tableau qui commencent par `Key`, et le titre qui porte le nom de code d'une feature générée | `add setting`, les tests d'architecture |

Une ligne qu'un générateur ajoute arrive en anglais : la traduire dans le même changement. Il écrit la page d'une
feature sous le nom du code, qui est en anglais : la renommer en français, puis lancer `dotnet cleanarch docs-index`.

`add presentation` place ses lignes dans la documentation en cherchant des phrases anglaises qui n'y sont plus. Il
s'arrête alors avant de modifier un fichier existant, rend quand même le code 0, laisse les fichiers du nouveau projet
et liste les lignes à placer : les placer à la main, en français dans `docs/`.

## Les pages que l'outil cite sous un autre nom

Les messages de l'outil et `upgrade-report` nomment les pages comme le template les nomme :

| L'outil dit | La page est |
|---|---|
| getting-started/overview | [vue d'ensemble](../prise-en-main/vue-d-ensemble.md) |
| architecture/feature-shapes | [formes d'une feature](../architecture/formes-d-une-feature.md) |
| architecture/http-api | [API HTTP](../architecture/api-http.md) |
| architecture/layers-and-projects | [couches et projets](../architecture/couches-et-projets.md) |
| architecture/request-pipeline | [pipeline des requêtes](../architecture/pipeline-des-requetes.md) |
| decisions/0004, avec un titre anglais | [ADR 0004](../decisions/0004-la-propriete-est-dans-la-requete.md) |
| features/accounts, files, web-frontend | [comptes](../features/comptes.md), [fichiers](../features/fichiers.md), [front web](../features/front-web.md) |
| guides/adding-a-feature | [ajouter une feature](../guides/ajouter-une-feature.md) |
| guides/adding-a-setting | [ajouter un réglage](../guides/ajouter-un-reglage.md) |
| guides/removing-features | [retirer une feature](../guides/retirer-une-feature.md) |
| guides/rotating-the-signing-key | [remplacer la clé de signature](../guides/remplacer-la-cle-de-signature.md) |
| guides/testing | [tester](../guides/tester.md) |
| guides/upgrading | [mettre à jour le template](../guides/mettre-a-jour-le-template.md) |
| reference/project-layout | [organisation du projet](organisation-du-projet.md) |
