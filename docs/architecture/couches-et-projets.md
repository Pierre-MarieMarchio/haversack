---
type: concept
title: Couches et projets
description: Quels projets composent chaque couche, ce que contient chacun, et comment un projet déclare ce qu'il référence.
---

# Couches et projets

Chaque couche est un dossier sous `src/`, et chaque dossier contient un projet `.Core` pour les mécanismes qui
ne connaissent aucune feature, à côté des projets qui portent le métier. Un projet déclare chaque référence
dont il se sert ; rien ne lui parvient par transitivité comme une faveur : retirer un projet n'emporte donc
jamais un mécanisme en silence.

Les quatre projets `.Core` et `Haversack.Application.Auth` sont marqués `IsSdkProject`. Ils ne se référencent
qu'entre eux (`EverySdkProject_ReferencesOnlySdkProjects`), ne portent pas de version et sont faits pour être
ajustés sur place.

## Domain

| Projet | Contient | Référence |
|---|---|---|
| `Haversack.Domain.Core` | `Entity`, `AggregateRoot`, `AuditableAggregateRoot`, `IDomainEvent`, `DomainException`, `UserId`, et les contrats `IAuditable`, `IVersioned` et `IOwnedAggregate` | rien |
| `Haversack.Domain` | l'agrégat, les objets valeur, les événements et le contrat de repository de chaque feature riche | `Haversack.Domain.Core` |

Le domaine ne prend aucun paquet. Il reste ainsi testable sans host, sans base et sans framework de
simulation ; `TheDomainLayer_DependsOnNothing` le tient.

## Application

| Projet | Contient | Référence |
|---|---|---|
| `Haversack.Application.Core` | `Result` et `Error`, le pipeline des use cases et ses instruments, la validation, la pagination, l'idempotence, la concurrence, la propriété, et les ports transverses dans `Common/Ports/` | `Haversack.Domain.Core` |
| `Haversack.Application` | les features métier : use cases sous forme de messages et de handlers, ports des features, DTO, validateurs, consommateurs d'événements | `Haversack.Domain`, `Haversack.Application.Core` |
| `Haversack.Application.Auth` | les features d'authentification, sous forme de use cases sur leurs propres ports ; il ne nomme aucun agrégat | `Haversack.Application.Core` |

`Haversack.Application.Core` contient aussi les use cases qu'aucune feature métier ne possède : la purge des
clés d'idempotence expirées, et `SweepOrphanedUserData`, le balayage sous bail des données que laissent les
comptes supprimés, dans `src/Application/H.Application.Core/Features/OrphanedUserData/`. Le même dossier porte le
consommateur qui efface les réponses gardées contre les doublons d'un compte supprimé.

Rien dans les deux autres projets d'application ne nomme `Haversack.Application.Auth` : un projet qui en a
besoin le déclare donc, à savoir le module d'identité, les doublures en mémoire et le host.
`TheApplicationLayer_KnowsNothingOfAuthentication` lit les manifestes des assemblies pour le tenir, et un host
composé sans lui en est un que `ContainerCompositionTests` construit sous validation stricte comme n'importe
quel autre.

## Infrastructure

`Haversack.Infrastructure.Core` contient ce dont plusieurs modules ont besoin et qu'aucun ne possède : l'unité
de travail, les trois intercepteurs de sauvegarde, les bases du tracker d'agrégats et du repository,
l'horloge, les modèles d'e-mail, l'adaptateur de cache et les options de la base de données. Il ne référence
que `Haversack.Application.Core`, et ne contient aucun fournisseur de base de données : la base qu'un contexte
atteint est le choix de son module.

Tout autre projet d'infrastructure est un module, un par capacité. Un module référence les projets
d'application dont il implémente les ports et le `.Core` de la couche, jamais un autre module
(`InfrastructureModules_ReferenceOnlyTheLayersCoreHorizontally`), et seul un host référence un module
(`OnlyAHost_ReferencesInfrastructureModules`). Les modules eux-mêmes sont listés dans [Modules et
frontières](modules-et-frontieres.md#les-modules).

## Presentation.Core : indépendant du host

`Haversack.Presentation.Core` contient ce dont tout host a besoin, quel que soit son transport :

| Sujet | Type |
|---|---|
| Une seule politique HTTP sortante sur les valeurs par défaut d'`IHttpClientFactory` | `AddOutboundHttp()` |
| La langue par défaut de tout ce qu'un host écrit | `LocalizationOptions` |
| Journaux, traces et métriques OTLP, au nom de l'assembly du host | `AddObservability` |
| L'appelant d'un processus qui n'a pas de requête | `NoCallerCurrentUser` |
| La boucle sur laquelle tourne le travail récurrent | `PeriodicJob` |
| Le scope dans lequel tourne un passage, dont les ports répondent que personne n'appelle | `CreateBackgroundScope()` |

Son dossier `Http/` contient les mécanismes que partagent les hosts servant du HTTP, dont aucun autre host n'a
besoin :

| Sujet | Type |
|---|---|
| Les en-têtes transmis, crus seulement s'ils viennent des proxys que nomme `ReverseProxy`, appliqués en premier | `ReverseProxyOptions`, `AddTrustedForwardedHeaders`, `UseTrustedForwardedHeaders` |
| Les documents de problème : un seul rédacteur, un seul entonnoir qui donne à chacun ses `code`, `traceId` et `type`, le gestionnaire d'exceptions et ce que répond chaque exception | `AddProblemDocuments`, `ProblemResponse`, `ExceptionProblems` |
| La limite globale par adresse de client et son `429`, que rejoignent les politiques propres à un host | `RateLimitingOptions`, `AddPerAddressRateLimiting` |
| Les en-têtes de sécurité que porte chaque réponse, à partir d'une politique par défaut que chaque host choisit | `SecurityHeadersOptions`, `AddSecurityHeadersOptions`, `UseSecurityHeaders` |

`Http/` est la raison pour laquelle le projet déclare une `FrameworkReference` vers
`Microsoft.AspNetCore.App` : le dossier et la référence arrivent avec le premier host qui sert du HTTP, et un
projet qui n'en a pas n'a ni l'un ni l'autre. Hors de `Http/`, il ne nomme aucun type d'ASP.NET Core et ne
contient aucun pilote de base de données : un CLI, un client de bureau ou un second host compose donc les
mêmes use cases sur la même boîte à outils. `PortabilityTests` lit les fichiers de projet et la fermeture de
leurs références, et échoue si le domaine, l'application, l'infrastructure ou ce projet atteint le framework
partagé d'ASP.NET Core ; il admet la référence de ce projet tant que `Http/` existe
(`PresentationCore_DeclaresTheSharedFramework_ExactlyWhenItHoldsItsHttpHalf`), et
`OnlyTheHttpHalfOfPresentationCore_NamesAspNet` y refuse un type d'ASP.NET Core partout ailleurs. Une
référence de framework est transitive : tout host qui référence ce projet tourne sur le framework partagé
d'ASP.NET Core. La seule exemption est
`Haversack.Infrastructure.Auth`, qui connecte les appelants avec `SignInManager` pour les mots de passe, les
seconds facteurs et les passkeys : ce type, le gestionnaire de passkeys et `IHttpContextAccessor` ne sont
livrés que dans le framework partagé, que le projet déclare. Le test le nomme avec cette raison et échoue dès
que le projet n'a plus besoin du framework.

Un host garde une mince extension par-dessus l'enregistrement partagé de la télémétrie : l'API ajoute
l'instrumentation d'ASP.NET Core et ses propres instruments de mesure (meters), parce qu'elle seule peut référencer
ces paquets. Celle de Npgsql vient du module de persistance ([observabilité](../features/observabilite.md#traces)).

## Le host de l'API

`Haversack.Api` est le seul projet sur le Web SDK. Il contient les contrôleurs, les tâches de fond, la racine
de composition dans `Program.cs`, qui enregistre ses services par `ApiComposition.cs`, et sous `Common/` les
mécanismes HTTP que partage chaque feature.

Un type échangé sur le réseau appartient à l'API : chaque feature déclare ses requêtes et ses réponses sous
`Contracts/` et les mappe à la main dans `Contracts/Mapping/`, comme le dit [mappings](#mappings). Aucun type
de l'application ni aucun type de port n'est sérialisé tel quel : un champ ajouté dans l'application n'est
donc jamais publié par cette seule modification.

## Mappings

Chaque mapping est une méthode écrite à la main, du côté qui produit le type, et une propriété n'atteint
l'autre côté que par une ligne qui la nomme : un mapping de réponse sous le `Contracts/Mapping/` de l'API, un
mapping de DTO sous le `Model/Mapping/` de l'application, et le mapper de lignes d'une feature riche sous le
`Rows/Mapping/` du module de persistance. Une bibliothèque qui associe les membres par leur nom, AutoMapper à
l'exécution ou Mapperly à la compilation, laisserait une propriété ajoutée des deux côtés atteindre le contrat
publié sans une ligne dans le diff, et un mapper de lignes aurait besoin d'attributs pour construire par la
fabrique de l'agrégat et pour sauter la version et les marques d'audit, la même connaissance que les lignes
écrites à la main sous une seconde forme. `BannedPackageTests` refuse les deux paquets. Les mappings coûtent
des lignes, et un mapper de lignes qui oublie une propriété perd des données sans rien faire échouer : ses
tests parcourent donc le type de l'agrégat. Le choix est revu quand les mappings prennent dans chaque
changement une part que la relecture ne lit plus, ou quand un générateur peut recevoir l'ordre de ne mapper
que les membres qu'un mapping nomme.

## Composition

Chaque projet expose une seule classe d'enregistrement, et chaque host appelle celles des modules qu'il
compose dans son `<Host>Composition.cs` : `Program.cs` n'enregistre que par cette classe, et
`ContainerCompositionTests` construit la même classe sous validation stricte, si bien qu'un module qu'un host
oublie fait échouer un test plutôt que le premier démarrage. Aucune feature n'a de ligne à elle :
`AddApplicationModule` compose toutes les features de la couche application, et chaque module d'infrastructure
enregistre ses propres adaptateurs, les deux par la convention ci-dessous. Aucun projet ne compose un host à
la place d'un autre : supprimer les dossiers d'une feature est tout le retrait, et un module reste optionnel
parce que rien n'enregistre ses ports à sa place.

### Enregistrement par convention

Un module enregistre ce que ses dossiers disent déjà, avec Scrutor, sur son assembly. `AddApplicationModule` parcourt
aussi celui de `Haversack.Application.Core`. L'appel ne peut pas vivre dans `AddUseCasePipeline`, que le module
d'authentification appelle également : chaque consommateur du cœur serait enregistré deux fois.

Dans un module d'infrastructure, chaque classe concrète d'un dossier d'adaptateurs est enregistrée pour les interfaces
qu'elle implémente et que déclarent les couches application ou domaine, ou le module lui-même, avec la durée
de vie que fixe son dossier :

| Dossier | Durée de vie |
|---|---|
| `Rows/Mapping`, `Adapters/Observability` | singleton |
| `Rows/Tracking`, `Access/Repositories`, `Access/Queries`, `Access/Stores`, `Access/Tables` | scoped |
| `Adapters/Directories`, `Adapters/Locks`, `Adapters/Checkpoints`, `Adapters/Services` | scoped |

Un tracker est enregistré une seule fois, et chaque contrat qu'il sert résout cette unique instance dans un
scope (`SharedInstanceRegistrationTests`). Dans la couche application, chaque classe du dossier `Services`
d'une feature est enregistrée, en scoped, pour les interfaces qu'elle implémente, et chaque classe sous
`Services/Consumers` rejoint les consommateurs de son événement. `AddValidatorsFromAssembly` trouve les
validateurs de chaque assembly d'application quel que soit leur dossier, et `AddBackgroundJobs` lance chaque
classe `IFeatureJobs` du host qui exécute les tâches de fond.

Tout autre dossier (`Providers`, `Scanners`, `Inventories`, `Transfers`, `Policies`, `Common/`) reste écrit
dans son module jusqu'à ce qu'un cas montre quelle durée de vie il lui faut, et il en va de même de ce que
décide une valeur de configuration ou un builder : les options et leurs validateurs, `AddHttpClient`,
`AddDbContext`, le choix entre deux transports ou deux stores, les services hébergés.
`RegistrationConventionTests` tient que la convention n'enregistre rien hors du tableau.

Scrutor a un seul mainteneur principal, et c'est la convention que garde ce projet, pas le paquet : la sortie,
ce sont les enregistrements écrits à la main dans chaque module, ou ServiceScan.SourceGenerator, avec les
mêmes dossiers, les mêmes durées de vie et les mêmes tests, qui lisent le conteneur et non l'appel qui l'a
rempli.

La convention n'enregistre un port que là où aucun ne l'est encore, comme le fait `TryAdd` : un enregistrement
écrit avant l'appel du module l'emporte. Une équipe remplace donc un adaptateur en enregistrant le sien avant
`Add<Module>Module`, et la ligne du module pour ce port est sautée. Les contrats qui prennent toutes les
implémentations s'ajoutent au contraire : consommateurs d'événements, politiques d'effacement, flushers
d'agrégats, sources d'événements du domaine et comportements du pipeline, que compte
`SeveralImplementationsTests`. Il compte aussi `ISpaceContentErasure`, qui n'a qu'une implémentation : la
convention ne l'ajoute pas, et le test rougira à la seconde. `PortConventionTests` tient que chaque port
qu'un host consomme s'y résout en une seule implémentation. Le module d'authentification fait exception pour les
ports dont il choisit entre deux implémentations à lui : il les fixe par `Replace`, parce que c'est la composition du host qui fait ce
choix, pas l'ordre des appels. `AddSessionTokens` fixe `IAccessTokenIssuer` et `IFirstAccessTokenIssuer`
par-dessus l'émetteur qui refuse, qu'`AddAccountsCore` donne à un host qui n'ouvre aucune session.
`AddAccountsCore` fixe `IUserAccountDirectory` de la même façon, par-dessus l'annuaire d'identités externes
qu'enregistre le module de persistance. Une équipe remplace l'un de ces ports en enregistrant le sien après
l'appel du module.

L'endroit où tourne un projet de présentation décide de la façon dont il atteint les use cases. Celui qui
tourne sur le serveur référence la couche application et les modules d'infrastructure dont il a besoin, et
appelle les use cases dans son propre processus. Celui qui tourne sur la machine de l'utilisateur, une app web
ou de bureau, appelle l'API par un client généré depuis son document et ne référence aucune des deux couches.
Faire passer toute présentation par l'API ferait porter à un site rendu côté serveur un appel HTTP et un jeton
par utilisateur, pour un processus qui pourrait appeler le use case directement.

Chaque host se compose lui-même : la couche application, ses modules, l'identité de son appelant et son
authentification. Aucun host n'en référence un autre (`NoHost_ReferencesAnotherHost`), et
`OnlyAHost_ReferencesInfrastructureModules` traite de la même façon tout projet qui a un `Program.cs`, sauf un
client, qui ne référence que le client .NET. Un seul projet composant tous les hosts tiendrait les appels aux
modules une seule fois, et ferait de la composition de chaque host un appel à un projet qui sert plusieurs
maîtres : un host qui a besoin d'un module de moins ou d'un adaptateur de plus devrait le contourner. Ce que
deux hosts partagent vraiment et qui n'est pas de la composition, des réglages qui décrivent un fournisseur ou
un mapping qui ne connaît aucun host, va dans `Presentation.Core` tant que cela reste libre d'ASP.NET Core, et
un mécanisme HTTP que partage tout host servant du HTTP va dans son `Http/` ; le reste, chaque host le garde.
Un adaptateur sur les données propres d'un module, comme un annuaire de comptes ou l'acteur d'audit,
n'appartient à aucun host : le module l'enregistre une fois (`HostAdapterTests`). Un réglage que lisent les
use cases est fixé pour chaque host qui les compose, et la connexion et la session d'un host lui
appartiennent, chaque host mappant son principal vers le même `UserId`. Cela tient jusqu'à ce que plusieurs
hosts serveurs aient besoin de la même composition si souvent que la garder alignée coûte plus qu'un projet
partagé.

Les tâches de fond et les migrations restent dans l'API : un second host ne lance aucune tâche de fond et ne
migre rien, puisque les méthodes qui font l'un et l'autre vivent dans l'API, qu'aucun autre host ne peut
référencer. Deux hosts lançant les tâches exécuteraient chaque passage deux fois, avec le bail pour seule
séparation. `TheJobs_RunInOneHost` tient qu'un seul host appelle `AddBackgroundJobs`.

`ApiComposition.AddServices` compose l'API ainsi, hors médiateur, versions, OpenAPI, politique de repli et contrôles
de santé :

```csharp
services.AddOutboundHttp();
services.AddApplicationModule(configuration);
services.AddCacheStore();
services.AddPersistenceModule(configuration);
services.AddEmailModule(configuration);
services.AddStorageModule(configuration);
var controllers = services.AddControllers();
services.AddHttpPipeline(configuration);
services.AddApiObservability(configuration);
services.AddBackgroundJobs(configuration);
services.AddAuthFeature(configuration);
```

`AddAuthFeature` compose les use cases d'authentification, le module d'identité, son contrôle de
disponibilité, la politique `Administrator`, et sa migration et ses données initiales de développement ; un
host sans comptes locaux supprime cette ligne et son dossier.

`TheHostContainer_BuildsUnderStrictValidation` construit le conteneur de l'API avec `ValidateOnBuild` et
`ValidateScopes` : un enregistrement manquant ou de mauvaise durée de vie fait donc échouer un test plutôt
qu'une requête.

## Décisions

- [0003. Les use cases sont des messages Mediator, et les ports sont explicites](../decisions/0003-les-use-cases-sont-des-messages-mediator-et-les-ports-sont-explicites.md)
