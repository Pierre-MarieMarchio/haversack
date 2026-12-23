---
type: concept
title: Domaine et résultats
description: Comment un agrégat fait respecter ses règles, comment un use case rend un échec attendu sous forme de valeur, et comment un fait devient un événement du domaine.
---

# Domaine et résultats

Un agrégat fait respecter ses propres règles, un use case rend un échec attendu sous forme de valeur, et un
fait atteint le reste du système comme événement du domaine une fois qu'il est vrai. Cette page décrit la
mécanique dont se sert chaque feature riche.

## Agrégats

`AggregateRoot<TId>`, de `Haversack.Domain.Core`, est la frontière de cohérence et de transaction. Un agrégat
dont la ligne porte des colonnes d'audit et une version dérive d'`AuditableAggregateRoot<TId>`, qui détient
ces valeurs et implémente `IAuditable` et `IVersioned` explicitement : le stockage les écrit, et le code
applicatif qui tient l'agrégat ne le peut pas.

Seule une racine a un repository, et les entités qu'elle contient s'atteignent par elle. Un repository charge
l'agrégat complet, parce qu'un invariant ne se vérifie que sur tout ce que la racine possède. La taille d'un
agrégat borne donc le coût de chaque commande, si bien qu'une collection à l'intérieur porte un plafond. La
version ne vit que sur la racine : une modification concurrente de quoi que ce soit à l'intérieur est un
conflit sur la racine.

Le temps est un paramètre, pas une dépendance ambiante : une fabrique ou un comportement prend `now` avec ses
données, et l'agrégat est ainsi reproductible dans un test sans figer une horloge. `DomainModelTests` tient le
reste de la forme : les racines sont scellées, les entités n'exposent aucun état modifiable, les objets valeur
et les événements sont immuables.

Un comportement est une méthode d'instance de l'agrégat qu'il change. Une transition qu'une nouvelle tentative
ou une réaction peut redemander dit si elle a changé l'état : sur un état déjà atteint, elle répond `false`,
et son appelant ne lève rien et n'enregistre rien. Agir sur plusieurs agrégats est de l'orchestration, faite
par le use case ou le consommateur qui les a lus, par `ApplyThenSaveIfChangedAsync` dans
`src/Application/H.Application.Core/Common/Ports/UnitOfWorkExtensions.cs` : elle applique la transition à
chaque agrégat et sauvegarde une fois si l'un d'eux a changé. Ni une méthode statique sur une collection ni
une méthode d'extension ne porte une règle : une méthode statique publique d'une entité ne fait donc que
construire cette entité ; `DomainModelTests` le tient.

Un ensemble de tags appartient à son agrégat : l'agrégat choisit le plafond et possède l'ensemble, tandis que
les règles que partagent tous les agrégats à tags, tenues une seule fois, sont dans `TagSet`, dans
`Common/Tagging/`.

## Événements du domaine après le commit

Une racine lève un événement par `RaiseDomainEvent`, et l'événement attend sur l'agrégat. L'intercepteur de
publication collecte, au début de la sauvegarde, les événements des agrégats préparés sur le contexte en cours
de sauvegarde, les publie une fois que cette sauvegarde a fait son commit, et les rend si la sauvegarde
échoue. Dans une transaction explicite, il les retient jusqu'au commit de cette transaction, les abandonne si
elle est annulée, même quand l'annulation (rollback) elle-même échoue, et les rend si son commit échoue ; un savepoint
qui échoue les laisse retenus pour le commit ou l'annulation qui suit. Un événement n'est donc jamais observé
pour une transaction annulée : une annulation abandonne le travail, et ce qui vient ensuite dans le scope ne
porte pas ses événements. Une transaction seulement libérée, comme le fait `await using` quand une instruction
placée après une sauvegarde lève une exception, est annulée sans qu'un intercepteur voie d'événement, et les
événements que cette sauvegarde retenait ne sont jamais publiés non plus.

Ce qui est rendu va au tracker d'agrégats, qui le donne à la sauvegarde suivante du scope. Après une
sauvegarde échouée, les changements sont encore préparés : cette sauvegarde suivante les écrit et publie les
événements une fois, et une sauvegarde qui rejoue l'opération sur l'agrégat encore suivi lève l'événement une
seconde fois à côté de celui qui a été rendu, donc les deux sont publiés. Après un commit échoué, la
sauvegarde faite dans la transaction a déjà accepté ses changements : la sauvegarde suivante du scope n'écrit
rien et publie quand même les événements rendus. C'est juste quand le commit a eu lieu et que seul son accusé
de réception a été perdu, et faux quand il a vraiment échoué ; l'intercepteur ne peut pas distinguer les deux,
une limite connue. Rejouer un commit échoué ne consiste donc jamais à sauvegarder de nouveau dans le même
scope : la nouvelle tentative repart d'un scope neuf et rejoue tout le travail, si bien que les événements
rendus partent avec l'ancien scope et que la reprise lève les siens. Vider le change tracker seul ne suffit
pas : les trackers d'agrégats continuent de servir les agrégats qu'ils tiennent, dont le contexte ne suit plus
les lignes, et la reprise n'écrit rien. Le vider avec tous les trackers d'agrégats (`IAggregateFlusher.Clear`)
est aussi un nouveau départ, et abandonne les événements rendus. Qui a vérifié auprès de la base que le commit
a eu lieu, comme le fait le verrou de transaction ([modèle de persistance](modele-de-persistance.md)), ne rejoue
rien : il sauvegarde une fois de plus, hors transaction, et publie ainsi les événements rendus.

La publication est attendue : le contexte métier refuse donc le `SaveChanges()` synchrone, et une transaction
qui retient des événements refuse le `Commit()` synchrone.

Un fait qu'aucun agrégat ne porte, comme l'issue propre d'une opération, est publié par
`IDomainEventPublisher` par le use case qui l'a rendu vrai, après son propre commit.

Les consommateurs tournent dans le processus, après le commit et hors de sa transaction, chacun dans un scope à lui
avec son propre contexte : un consommateur qui sauvegarde fait le commit d'une transaction à lui, et un consommateur
qui échoue ne laisse rien de préparé pour le suivant. Un consommateur implémente `IDomainEventConsumer<TEvent>` dans
le dossier `Services/Consumers` de sa feature, ce qui l'enregistre à côté des autres consommateurs de l'événement
([enregistrement par convention](couches-et-projets.md#enregistrement-par-convention)) ; celui qui lève une exception
est journalisé et sauté, donc la livraison a lieu au plus une fois. Chaque consommateur revérifie donc sa précondition
quand il tourne et est idempotent par sa forme, et c'est un balayage, pas une nouvelle tentative, qui garantit un fait
à ne pas perdre. Il lit dans l'événement pour qui il agit, jamais dans `ICurrentUser`, puisqu'une tâche de fond n'a
pas d'appelant et que l'appelant d'une requête est celui qui a levé l'événement. `DomainEventTests` échoue quand un
événement n'est ni consommé ni listé avec la raison pour laquelle il ne l'est pas, et quand le constructeur d'un
consommateur prend l'appelant, `ICurrentUser` ou la session courante là où il y en a une, ou ce qui y mène :
`IServiceProvider`, `IServiceScopeFactory`, ou l'`ISender` ou l'`IMediator` du médiateur, dont le use case le lit.
[Atteindre une autre feature](../guides/appeler-une-autre-feature.md#un-événement-du-domaine) montre comment en lever
un, le consommer et tester les deux.

## Result pour les échecs attendus, exceptions pour les bugs

Une issue attendue est une valeur ; seul un bug est une exception.

| Situation | Mécanisme | Réponse |
|---|---|---|
| Introuvable, conflit, échec de validation, non authentifié | `Result` ou `Result<T>` portant une `Error` | le statut de son `ErrorType`, avec son `code` |
| Un invariant que le use case s'attend à voir refusé par l'agrégat | l'appel enveloppé dans `DomainGuard.Try` | `409` `domain.invariantViolated` |
| Un invariant enfreint là où rien ne l'attendait | `DomainException`, non interceptée | `409` `domain.invariantViolated` avec un message fixe |
| Une mise à jour perdue au commit | `ConcurrencyConflictException` | `409` `concurrency.conflict` |
| Une sauvegarde qui enfreint un index unique que personne n'a traduit | `UniquenessConflictException` | `409` `uniqueness.conflict` |
| Une erreur de programmation, une panne d'infrastructure | toute autre exception | `500` avec un `traceId` et aucun détail |

« Introuvable » est l'une des deux réponses normales à une recherche. Sous forme de `Result`, elle est visible
dans la signature du use case ; levée, elle apparaîtrait comme une erreur non gérée et laisserait fuir un
message vers le client.

Une `Error` porte un `Code` stable en notation pointée, un message et un `ErrorType`. Chaque feature déclare
ses codes dans une seule classe `…Errors`, pour qu'une situation n'acquière jamais deux codes, et un code
qu'aucune feature ne possède vit dans `CommonErrors`. `ErrorStatuses` est le seul endroit où un type devient
un statut HTTP : une situation répond donc le même statut sur chaque endpoint ; les codes eux-mêmes sont en
tableau dans [la référence de l'API](../reference/api.md#error-codes).

Un use case n'intercepte que ce que son appelant n'aurait pas pu éviter. Le validateur est la première ligne :
une `DomainException` pour une chose que le validateur a déjà refusée signifie donc que les deux sont en
désaccord, un bug à faire apparaître, pas une issue à traduire.

## Les use cases sont des messages

Un use case est un message et son handler : un record scellé `<UseCase>Command` ou `<UseCase>Query` et la
classe scellée qui le traite, dans un seul fichier, avec le validateur du message à côté. Un host envoie le
message par `ISender` ; le médiateur généré de chaque host le répartit, et le build s'arrête quand un message
n'a aucun handler ou en a deux. `MessageRoutingTests` tient que chaque message a un seul handler et est envoyé
par un host ou une tâche de fond, `ValidatorTargetTests` que chaque validateur est lancé par le pipeline ou
par le service qui le prend, et `BannedPackageTests` refuse MediatR dans chaque projet.

Chaque message traverse le même pipeline, qu'`AddUseCasePipeline` enregistre une fois, dans cet ordre :

| Comportement | Rôle |
|---|---|
| `TracingBehaviour` | ouvre une activité au nom du message sur `UseCaseInstruments` et enregistre `haversack.use_cases.duration`, étiquetée par use case et par issue |
| `LoggingBehaviour` | journalise un use case échoué avec son code d'erreur, jamais son message |
| `ValidationBehaviour` | lance les validateurs du message et répond `request.validationFailed` sans atteindre le handler |

Le comportement de validation rend un échec du type `Result` propre au handler, par `IFailable<TSelf>` : un
handler part donc d'un message que ses validateurs ont accepté. Dans le handler, les journaux passent par
`ILogger`, et la frontière de transaction est `IUnitOfWork`. [Ajouter un comportement au
pipeline](../guides/ajouter-un-behaviour-au-pipeline.md) dit comment en ajouter un.

Un handler de commande lit l'appelant, charge ou crée, change l'agrégat, fait le commit et mappe :

```csharp
public sealed record CreateWidgetCommand(string Name) : ICommand<Result<Versioned<WidgetDto>>>;

public sealed class CreateWidgetCommandHandler(
    IWidgetRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider clock) : ICommandHandler<CreateWidgetCommand, Result<Versioned<WidgetDto>>>
{
    public async ValueTask<Result<Versioned<WidgetDto>>> Handle(
        CreateWidgetCommand command,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();
        if (userId.IsFailure)
        {
            return userId.To<Versioned<WidgetDto>>();
        }

        var widget = Widget.Create(userId.Value, command.Name, clock.GetUtcNow());
        repository.Add(widget);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return WidgetDtoMapping.Detail(widget);
    }
}
```

Les lectures et les écritures passent par des ports différents : un repository charge des agrégats pour les
changer, et un port de requêtes projette les lignes directement sur des DTO, puisqu'une vue en liste n'a aucun
invariant à faire respecter.

## Décisions

- [0002. Les événements après le commit, sans outbox](../decisions/0002-les-evenements-apres-le-commit-sans-outbox.md)
- [0003. Les use cases sont des messages Mediator, et les ports sont explicites](../decisions/0003-les-use-cases-sont-des-messages-mediator-et-les-ports-sont-explicites.md)
