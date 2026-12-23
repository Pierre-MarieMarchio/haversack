---
type: concept
title: Ports et adaptateurs
description: Comment l'application n'atteint le stockage et le monde extérieur que par des ports, où chaque port est déclaré et ce qui l'implémente.
---

# Ports et adaptateurs

L'application n'atteint le stockage et le monde extérieur que par des ports : des interfaces qu'elle déclare
et qu'un module d'infrastructure implémente. Elle se lit et se teste sans savoir qu'EF Core, MailKit ou un
framework d'identité existent.

## Les ports portent le nom de l'intention

Le nom d'un port dit ce dont l'appelant a besoin, jamais ce qui le fournit : `IEmailSender`, pas
`ISmtpClient` ; `IUnitOfWork`, pas `IEfCoreRepository`.

L'endroit où un port est déclaré dépend de qui en a besoin :

| Port | Déclaré dans |
|---|---|
| Le repository d'un agrégat | `Haversack.Domain`, sous `Features/<Feature>/Repositories/`, puisqu'il ne parle que des types du domaine |
| Un port dont une seule feature a besoin | `Haversack.Application`, sous `Features/<Feature>/Ports/<Port>/` |
| Un port d'une feature d'authentification | `Haversack.Application.Auth`, sous `Features/<Feature>/Ports/<Port>/` |
| Un port dont toute feature peut avoir besoin | `Haversack.Application.Core`, dans `Common/Ports/` ou à côté de son sujet |

Les ports transverses, et ce qui implémente chacun :

| Port | Adaptateur |
|---|---|
| `IUnitOfWork` | `EfUnitOfWork` sur le contexte métier |
| `IEmailSender` | `MailKitEmailSender` ou `PostmarkEmailSender`, choisi par configuration |
| `IBackgroundEmailSender` | `BackgroundEmailSender`, une file bornée dans le processus, que `EmailDelivery` vide par `IEmailSender` |
| `ICurrentUser` | le host, à partir des claims de la requête |
| `ICurrentLanguage` | le host, à partir de l'`Accept-Language` de la requête là où il en lit un, sinon `Localization:DefaultCulture` |
| `ILeaderLease` | `LeaderLease`, un verrou consultatif au niveau de la session |
| `IIdempotencyStore` | `IdempotencyStore`, sur la table `platform.IdempotencyKeys` |
| `ICacheStore` | `HybridCacheStore` |
| `IDomainEventPublisher` | `DomainEventPublisher` |
| `IIsolatedRegistrationRunner` | `IsolatedRegistrationRunner`, un scope par exécution, tiré de l'`IChildScopeFactory` du host |
| `IUserAccountDirectory` | `AccountUserAccountDirectory`, dans le module des comptes, sur les comptes qu'il détient : si un compte existe, quels identifiants d'une page n'existent plus, et son adresse et sa langue |
| `IUserDataErasurePolicy` | chaque feature qui possède des données d'utilisateur |
| `ISpaceContentErasure` | chaque feature qui a du contenu dans un espace : la bibliothèque, par `LibraryErasureService`, pour les dossiers et les documents |

`ICurrentLanguage` est à côté de son sujet, dans `Common/Localization` près de `CurrentLanguage`, plutôt que
dans `Common/Ports` : c'est un contrat de localisation que des adaptateurs lisent pour rédiger un e-mail, pas un
port qu'un use case appelle, et chaque host l'implémente, comme il implémente `ICurrentUser`.

Un port et un use case répondent différemment. Un port répond par ce que l'adaptateur a observé : un record
`…Outcome`, ou un enum `…Status` qui ferme l'ensemble des issues possibles de l'appel. Un use case répond par
un `Result`, et c'est là que l'une de ces issues devient une erreur avec un `code`. Aucun port ne renvoie un
`Result` : le code que lit un client est donc choisi par la couche qui connaît l'opération.

## Repository, Queries, Store, Table

Quatre mots nomment les quatre façons d'atteindre le stockage, et chacun est vérifié :

| Mot | Rôle | Déclaré dans |
|---|---|---|
| `Repository` | charge un agrégat entier et prépare son ajout ou son retrait | le domaine |
| `Queries` | projette des lignes sur des DTO, sans matérialiser d'agrégat | l'application |
| `Store` | prépare des lignes derrière lesquelles il n'y a pas d'agrégat | l'application |
| `Table` | accès aux lignes d'une seule table, pour les adaptateurs de ce module ; aucun use case ne la connaît | le module d'infrastructure qui possède les lignes |

Il n'y a pas d'`IRepository<T>`. Un repository générique ne peut offrir que ce qui a du sens pour toute
entité, c'est-à-dire du CRUD, et le CRUD est justement ce qu'un agrégat existe pour cacher. Aucun port
n'expose `IQueryable` : un contrat qui distribue un arbre de requête a publié la base au lieu de l'abstraire.
Et aucun repository n'enregistre en base : il prépare, et le use case fait le commit.

`StorageVocabularyTests` tient les quatre mots : un store ou une table qui nomme un agrégat est devenu un
repository, et un repository déclaré hors du domaine est une promesse qu'il ne peut pas tenir.
`NoApplicationPort_ExposesAQueryable` tient la dernière règle.

## Une capacité, six opérations

Un port est une seule intention qu'un adaptateur peut satisfaire à lui seul, avec six opérations au plus. Une
septième opération signifie une seconde intention, donc une séparation. La forme refusée est la façade : une
seule interface pour tout ce dont une feature a besoin, dont l'implémentation possède alors l'enchaînement qui
revient aux use cases.

`PortConventionTests` tient trois règles : aucun port de plus de six opérations, aucun port de feature dont
dépendent tous les use cases de sa feature, et aucun port que la couche application déclare sans jamais
l'appeler. Une `Table` n'est pas un port et n'est pas comptée.

## Comment un host atteint un use case

Un use case s'atteint par son message : un host dépend d'`ISender` et envoie la commande ou la requête, et le
médiateur généré la remet à son unique handler, à travers le pipeline des use cases. Chaque classe de service
a une interface : le code dépend d'elle et le conteneur fournit l'implémentation.

```csharp
public sealed class WidgetsController(ISender sender) : ApiControllerBase
{
    public async Task<ActionResult<WidgetResponse>> Create(CreateWidgetRequest request, CancellationToken cancellationToken) =>
        CreatedOrProblem(
            WidgetResponseMapping.ToResponse(await sender.Send(new CreateWidgetCommand(request.Name), cancellationToken)),
            nameof(Get),
            widget => new { widgetId = widget.Id });
}
```

## Les adaptateurs restent internes

Un adaptateur d'un port de l'application est `internal` à son module, et un host le compose en appelant la
méthode d'enregistrement du module, jamais en nommant le type.
`AdapterVisibilityTests.Adapters_ImplementingAnApplicationPort_AreInternalToTheirModule` le tient, et c'est ce
qui permet à deux modules de partager un mécanisme sans qu'aucun ne le possède.

Reste public ce qu'un appelant ne peut pas déléguer : les ports, les classes d'options liées à la
configuration, les classes d'enregistrement, et les types de base dont un module dérive, comme
`AggregateTracker` et `AggregateRepository`.

## Le module en mémoire

`Haversack.Infrastructure.InMemory` contient des doublures pour les ports qu'un test ne devrait pas atteindre
pour de vrai : le relais d'e-mail, une horloge qui n'avance que sur ordre, et les ports tournés vers
l'extérieur des features qui en ont. Aucun host ne le compose. Un test appelle `AddInMemoryModule` après les
modules qu'il remplace, et le module retire leurs enregistrements avant d'ajouter les siens : une doublure ne
dépend donc jamais du fait d'être enregistrée en dernier.

Une doublure ne simule jamais un échec ; un test qui a besoin d'un adaptateur en échec en substitue un pour le
seul appel qui l'intéresse. Les doublures qui enregistrent les appels sont publiques, pour qu'un test puisse
relire ce qui a été envoyé.

## Décisions

- [0003. Les use cases sont des messages Mediator, et les ports sont explicites](../decisions/0003-les-use-cases-sont-des-messages-mediator-et-les-ports-sont-explicites.md)
