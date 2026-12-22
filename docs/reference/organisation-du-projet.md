---
type: reference
title: Organisation du projet
description: Où va un fichier dans ce projet et comment il s'appelle.
---

# Organisation du projet

Où va un fichier et comment il s'appelle. Chaque règle de cette page est tenue par un test de
`tests/Architecture/H.Architecture.Tests` : un fichier mal placé y fait donc échouer un test. La raison de ce
découpage en couches est dans [l'architecture](../architecture/README.md).

## La carte des dossiers

Le dossier d'un projet est son nom, où le nom de ce projet est remplacé par ses initiales, `<Initials>` dans
les pages : les capitales du nom dans l'ordre, ou la première lettre d'une partie qui n'en a
pas. Un produit nommé Acme.Shop garde ainsi son projet Acme.Shop.Application.Auth dans
src/Application/AS.Application.Auth. Un module promu en projet à part suit la règle, et
un second produit va dans un dossier racine à lui, puisque l'outil trouve un projet par son
`cleanarch.json`.
Un dossier nommé d'après le projet entier allongerait chaque chemin du nom du produit, deux fois pour un
test, et un nom long extrait quelques dossiers plus bas atteint les 260 caractères que Windows autorise
quand les chemins longs ne sont pas activés, ou les 200 au-delà desquels NuGet avertit par NU5123 pour un fichier
empaqueté ; le nom du projet, son assembly et son espace de noms restent entiers.
Les dossiers racine `src`, `tests` et `tools` sont en minuscules, comme tout autre dossier racine ;
[la mise à niveau](../guides/mettre-a-jour-le-template.md#un-projet-dont-les-dossiers-racine-ont-une-majuscule) déplace ceux d'un
projet qui les a avec une majuscule.

Tous les projets ont la même forme : `Common/` pour ce qui ne connaît aucune feature, `Features/<Feature>/` pour
le reste, et une racine qui ne contient que le `.csproj`, sa composition (le `Program.cs` d'un host et le
`<Host>Composition.cs` par lequel il enregistre ses services, ou le
`…Module.cs` du projet) et les dossiers `Common/`, `Features/`, `Migrations/` et `Properties/`.
La racine de `Presentation.Core` contient aussi `Http/`, ce que seuls les hosts qui servent du HTTP y prennent.
L'application d'authentification est la seule exception : son `Common/` contient les règles que ses features
partagent, dont la réauthentification et l'invalidation des identifiants de connexion, et elles ne voient une
feature qu'à travers ses `Ports`, comme le contrôle `FeatureIsolationTests`.

Le dossier de chaque couche sous `src/` contient ses projets, à raison d'un dossier par projet.

Une accolade liste tous les mots qu'un projet autorise à ce niveau ; une feature ne contient que les mots pour
lesquels elle a du contenu.

```
src/Domain/
  H.Domain.Core                        Common/{Abstractions,Events,Exceptions,Primitives,Retries}
                                        pas de Features/
  H.Domain                             Common/{Tagging}
                                        Features/<F>/{Model/{Entities,Events,ValueObjects},Repositories}
src/Application/
  H.Application.Core                   Common/{Collections,Concurrency,Events,Idempotency,Localization,
                                                Policies,Ports,Redaction,Registration,Results,UseCases,
                                                Validation}
                                        Features/<F>/{UseCases/Commands/<Operation>,
                                                      Services/Consumers}
  H.Application                        Common/{Tagging}
                                        Features/<F>/{UseCases/{Commands,Queries}/<Operation>,
                                                      Ports/<Port>,
                                                      Model/{Dtos,Errors,Mapping,Policies},
                                                      Configuration/Options,
                                                      Services/Consumers}
  H.Application.Auth                   Common/{Errors,Policies}
                                        Features/{Accounts,Sessions,TwoFactor,Passkeys,ExternalLogins,
                                                  SecurityEvents}/{UseCases,Ports,Model/{Errors,Policies}}
src/Infrastructure/
  H.Infrastructure.Core                Common/{Caching,Contexts,Options,Registration,Saving,Templating}
                                        pas de Features/
  H.Infrastructure.Persistence
                                        Common/{Contexts,Idempotency,Leases,Queries}
                                        Features/<F>/{Access/{Queries,Repositories,Stores},
                                                      Rows/{Configurations,Mapping,Models,Tracking},
                                                      Adapters/{Checkpoints,Locks,Observability,Policies}}
                                        Migrations/
  H.Infrastructure.Auth                Common/{Contexts,Identity,Options}
                                        Features/<F>/{Access/{Queries,Tables},
                                                      Adapters/{Directories,Providers,Services},
                                                      Configuration/{Options,Seeding},
                                                      Resources/Templates,
                                                      Rows/{Configurations,Models}}
                                        Migrations/
  H.Infrastructure.Email               Common/{Http,Options,Smtp} Features/<F>/, fichiers côte à côte
  H.Infrastructure.Storage             Common/Budgets
                                        Features/Files/{Access/Stores,
                                                        Adapters/{Inventories,Providers,Scanners,
                                                                  Services,Transfers},
                                                        Configuration/Options}
  H.Infrastructure.InMemory            Common/Email             Features/<F>/, fichiers côte à côte
src/Presentation/
  H.Presentation.Core                  Common/{Email,Jobs,Localization,Observability,Outbound,
                                                Security}
                                        Http/{Errors,Security} : ce que partagent les hosts qui servent du HTTP
                                        pas de Features/
  H.Api                                Common/{Caching,Concurrency,Contracts,Controllers,Errors,Hosting,
                                                Idempotency,Jobs,Localization,Observability,OpenApi,
                                                Security}
                                        Features/<F>/{Composition,
                                                      Contracts/{Mapping,Requests,Responses},
                                                      Controllers,Jobs}
src/Web/                                l'espace de travail pnpm : apps/ et packages/
tools/                                  une commande propre au projet par fichier <name>.cs, et sa logique
                                        dans tools/<name>/ quand elle en a
tests/                                  un projet de test par projet source, avec les mêmes dossiers,
                                        plus Architecture/, EndToEnd/, Integration/, Load/ et Tools/,
                                        qui teste les commandes de tools/, et SiteFiles.cs
                                        et PreviewServer.cs de docs-site/
```

## Le fichier du projet

`cleanarch.json`, à la racine, enregistre avec quoi ce projet a été généré et ce qui a été ajouté
depuis. `dotnet cleanarch` trouve la racine par lui et y lit les options ; `add feature`
lit `database` pour écrire le test de la table de la feature, qu'un schéma contient sur PostgreSQL et SQL
Server, et qui porte le schéma dans son nom sur SQLite.

| Clé | Contenu |
|---|---|
| `template` | le `package` et la `version` qui ont généré le projet |
| `name` | le nom du projet, préfixe de chaque projet sous `src` et `tests` |
| `targetFramework` | le .NET pour lequel le projet compile, le `TargetFramework` de `Directory.Build.props`, comme `net10.0` ; un fichier sans cette clé, écrit par une version 1.x, se lit comme `net10.0` |
| `options` | chaque option de génération qui n'ajoute aucune partie : `auth`, `database`, `examples`, `files`, `ci`, `sonar`, `agentFiles`, `agentFilesExample`, `aspire` |
| `client` | `true` quand le projet contient le client .NET de l'API |
| `web` | présente avec l'espace de travail web : son `scope` npm, ses `apps` avec le `framework`, l'`audience`, le `rendering` et le `port` de la machine avec lesquels chacune a été ajoutée, et les `packages` qui y ont été ajoutés |
| `presentation` | chaque projet de présentation sous `src/Presentation` sauf `Presentation.Core` et le client .NET, l'API et le worker compris : son `name`, la partie du nom de son projet qui suit le nom de ce projet, et son `framework` |

Les options sont un fait du jour de la génération, et aucune commande ne les réécrit : retirer une feature d'exemple
laisse `examples` tel quel. Une partie ajoutée plus tard est enregistrée par la commande qui la raccorde, `add
web-app` pour une application, `add web-package` pour un paquet web et `add presentation` pour un projet de
présentation. Une clé que ce tableau ne nomme pas est gardée par chaque commande qui écrit le fichier.
`ProjectFileTests` échoue quand le fichier et l'arborescence ne sont pas d'accord.

La solution, à côté, est `Haversack.slnx`, au format XML qu'écrit `dotnet new sln`, et aucun
`.sln` ne se trouve à côté d'elle ni à sa place ; `ProjectFileTests` tient cela aussi. Un projet est une seule
ligne `<Project Path="…" />` dans le dossier de sa couche, sans GUID ni bloc de configuration : en
ajouter un, c'est une ligne à relire, et deux branches qui en ajoutent chacune un fusionnent sans conflit. Le
prix est un IDE plus ancien que Visual Studio 2022 17.13, qui ne peut pas l'ouvrir ; le SDK épinglé la lit
partout où la ligne de commande compile. Un projet généré avec un `.sln` change de format par
`dotnet sln <Name>.sln migrate`, comme le dit [la mise à niveau](../guides/mettre-a-jour-le-template.md#ce-que-compare-le-rapport).

Le `Features/Auth/` de l'API est une seule feature de host au-dessus des features d'authentification : une seule
arborescence de routes, une seule entrée de composition, `AddAuthFeature`, et un seul dossier à supprimer pour un
host sans comptes locaux.

## Templates de code

`code-templates/`, à la racine, contient les copies que ce projet a des templates de code d'où un générateur tire
ses fichiers, que `dotnet cleanarch templates copy` écrit une fois et que l'équipe modifie :
`code-templates/<generator>/<reference path>.txt`, comme `code-templates/add-use-case/` pour
`add use-case`, et `code-templates/<generator>/report.txt` pour le rapport qu'il affiche.
`code-templates/manifest.json`, à côté, est à l'outil : il enregistre la version et
la source de chaque copie, et personne ne le modifie.
[Changer le code généré](../guides/changer-le-code-genere.md) dit comment une copie se fait et se lit.

## L'exemple détaillé

Le dossier d'application d'une feature riche, `H.Application/Features/<Feature>/` :

```
UseCases/Commands/<Operation>/      <Operation>.cs, la commande et son handler ; son validateur
UseCases/Queries/<Operation>/       la même forme côté lecture
Ports/<Aggregate>Queries/           le port de requêtes, et le filtre qui le traverse
Model/Dtos/                         les modèles de lecture que renvoient plusieurs opérations
Model/Errors/                       les codes d'échec de la feature
Model/Mapping/                      de l'agrégat au DTO
Model/Policies/                     la liste des tris autorisés
Services/                           la garde par laquelle chaque commande charge son agrégat
Services/Consumers/<Event>/         un dossier par événement auquel la feature répond
```

Ce qui sert une seule opération reste dans son dossier, ce qui sert un seul port reste avec le port, et ce qui
en sert plusieurs remonte dans les dossiers de concept.

## Nommage

Le suffixe d'un type nomme sa nature, et la nature nomme son dossier :

| Suffixe | Dossier |
|---|---|
| `…Command` et `…CommandHandler`, `…Query` et `…QueryHandler`, le `…Validator` d'une opération | `UseCases/{Commands,Queries}/<Operation>/`, le message et son handler ensemble dans `<Operation>.cs` |
| l'interface d'un port et les messages qui le traversent, `…Outcome`, `…Status` | `Ports/<Port>/` |
| `…Repository` | `Repositories/` dans le domaine, `Access/Repositories/` pour l'adaptateur |
| `…Event` | `Model/Events/` |
| `…Dto`, le `…Validator` d'un DTO d'entrée | `Model/Dtos/` |
| `…Mapping` (vers un DTO), `…Policy` et la `…Decision` qu'elle renvoie, `…Errors` | `Model/Mapping/`, `Model/Policies/`, `Model/Errors/` |
| `…Service` (application), `…Consumer` | `Services/`, `Services/Consumers/` |
| `…Helpers`, `…Extensions` | `Helpers/` |
| `…Store`, `…Queries` avec son `…Map`, `…Table` avec son `…Grant` | `Access/Stores/`, `Access/Queries/`, `Access/Tables/` |
| `…Record`, `…Configuration`, `…Mapper`, `…Tracker` | `Rows/Models/`, `Rows/Configurations/`, `Rows/Mapping/`, `Rows/Tracking/` |
| `…Service`, `…Factory`, `…Issuer`, `…Log`, `…Verifier` (infrastructure) | `Adapters/Services/` |
| `…Provider`, `…Directory`, `…Scanner`, `…Inventory`, `…Transfer`, `…Lock`, `…Checkpoint` | le dossier correspondant sous `Adapters/` |
| `…Policy` (infrastructure), comme une politique d'effacement | `Adapters/Policies/` |
| `…Diagnostics`, `…Instruments` | `Adapters/Observability/` ; ceux d'une tâche de fond, `Jobs/` |
| `…Options`, `…Seeder` | `Configuration/Options/`, `Configuration/Seeding/` ; les options d'une tâche de fond, `Jobs/` |
| `…Request`, `…Response`, `…Mapping` (format d'échange) | `Contracts/Requests/`, `Contracts/Responses/`, `Contracts/Mapping/` |
| `…Controller` | `Controllers/` |
| `…BackgroundService`, `…Task`, `…Telemetry`, le `…Jobs` d'une feature | `Jobs/` |
| `…Composition`, un `…Directory`, un `…Provider` ou une `…Session` que fournit le host | `Composition/` |

Un port porte le mot de nature et son adaptateur est le port sans son `I` : `IIdempotencyStore` est
implémenté par `IdempotencyStore`. Un préfixe convient quand plusieurs adaptateurs implémentent un même port
(`MailKitEmailSender`, `PostmarkEmailSender`) ou quand la technologie se voit à l'endroit de l'appel
(`EfUnitOfWork`, `LeaderLease`). Le dossier d'un port garde le nom de la capacité,
`Ports/<Capability>/`, jamais celui de l'interface : un espace de noms et un type de même nom rendent chaque
consommateur ambigu (CS0118).

Un mot nomme une seule notion. `Manager`, `Utils`, `Processor`, un `Handler` seul et `Composer` nomment
« du code » plutôt qu'une chose et ne s'emploient pas. `Helpers` contient des classes statiques de fonctions pures,
seulement quand aucune nature plus précise ne convient ; un `Common/` n'en a pas, et un helper partagé vit avec son
sujet, comme `ResultExtensions` vit dans `Common/Results/`. Le vocabulaire d'aucune couche ne contient ce mot tant
qu'une couche n'a pas rangé son premier helper, qui ajoute alors `Helpers` à la liste de cette couche dans
`LayoutConventionTests`.

## Ajouter un projet

Un projet sous `src/` fait échouer `LayoutConventionTests` tant que ce test ne lui donne pas une entrée pour chacun
de ses dossiers, et que la carte des dossiers de cette page ne liste pas ses mots : `Common/` prend une entrée dans
le vocabulaire `Common/`, et `Features/` une dans le vocabulaire `Features/`, sauf si ses features gardent leurs
fichiers côte à côte, comme dans Email et InMemory, que nomme alors la courte liste des projets plats, où un
sous-dossier sous une feature échoue. Un projet sans un tel dossier n'a pas d'entrée ; une entrée de vocabulaire
dont le dossier a disparu échoue.

[Ajouter un projet](../guides/ajouter-un-projet.md) détaille chaque étape.
Un projet `.Core` est marqué `IsSdkProject` ; un projet d'infrastructure est un module que seul un host
référence. Son dossier prend les initiales, comme le dit [la carte des dossiers](#la-carte-des-dossiers), et
`ProjectFolderTests` nomme le dossier où doit aller un projet mal placé.

Chaque projet sous `src/` a un projet de tests unitaires, `<Name>.UnitTests`, dans le même dossier de couche sous
`tests/`, et `TestProjectMirrorTests` nomme celui qui manque. Une application de l'espace de travail web,
produite par une CLI officielle, s'en passe.

## Les règles que tiennent les tests

| Règle | Test |
|---|---|
| `cleanarch.json` enregistre le nom, le framework cible, les options et les parties que contient l'arborescence | `ProjectFileTests` |
| Un dossier même pour un seul fichier ; la racine d'un projet ne contient que son fichier de composition | `LayoutConventionTests.NoProjectRoot_HoldsAnythingButItsModule` |
| Aucun dossier vide | `LayoutConventionTests.NoFolderInTheSourceTree_IsEmpty` |
| Les espaces de noms suivent les dossiers, sans exception | `LayoutConventionTests.EverySourceFile_DeclaresTheNamespaceOfItsFolder` |
| Un seul type public par fichier, au nom du fichier ; le fichier propre à un use case contient son message et le handler de ce message | `LayoutConventionTests.EverySourceFile_DeclaresOnePublicType_NamedForTheFile` |
| Les mots de `Common/` et de `Features/` forment une liste fermée par projet | `LayoutConventionTests.EveryCommonFolder_IsNamedFromItsProjectsVocabulary`, `EveryFeatureFolder_IsNamedFromItsLayersVocabulary` |
| Chaque dossier de projet que lit une règle a un vocabulaire, ou nomme un projet plat | `LayoutConventionTests.EveryProjectFolder_IsEitherListedOrFlat` |
| Un projet se trouve dans le dossier de sa couche, dans `<Initials>.<rest of its name>` | `ProjectFolderTests.EveryProject_SitsInTheFolderItsNameGives` |
| Un fichier porte le suffixe de son dossier, sans exemption | `FeatureFolderVocabularyTests.EveryFileUnderAFeature_CarriesItsFoldersNatureWord` |
| Chaque type sous `Helpers/` est une classe statique | `FeatureFolderVocabularyTests.EveryTypeUnderAHelpersFolder_IsAStaticClass` |
| Un seul use case par dossier d'opération, qui porte son nom | `UseCaseConventionTests.EveryUseCaseFolder_HoldsOneUseCase_AndIsNamedForIt` |
| Chaque message a un seul handler | `MessageRoutingTests.EveryMessage_HasExactlyOneHandler` |
| Chaque message est envoyé par un host ou une tâche de fond, sous un nom court qu'aucun autre message n'a, et traverse le comportement de validation | `MessageRoutingTests.EveryMessage_IsSentByAHostOrAJob`, `NoTwoMessages_ShareAShortName`, `ContainerCompositionTests.EveryMessage_PassesThroughTheValidationBehaviour` |
| Chaque validateur vise un message ou est pris par le service qui le lance | `ValidatorTargetTests.EveryValidator_TargetsAMessageOrIsInjectedWhereItRuns` |
| Chaque projet source a son projet de tests unitaires, sauf les exceptions que nomme le test | `TestProjectMirrorTests.EverySourceProject_HasItsUnitTestProject_ExceptTheOnesNamedHere` |
| MediatR, AutoMapper et Mapperly ne sont dans aucun projet | `BannedPackageTests.NoProject_ReferencesABannedPackage` |
| Le contrat d'un repository vit dans le domaine | `StorageVocabularyTests.EveryRepositoryContract_IsDeclaredInTheDomain` |
| Aucun `Common/` ne nomme une feature | `ModuleDependencyTests.EveryModuleCommon_KnowsNoFeature`, `HttpCommonBoundaryTests.TheCommonHttpCode_NamesNoFeature` |
