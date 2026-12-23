---
type: feature
title: Tâches de fond
description: Ce que ce projet lance à intervalle régulier, dans quel processus, et comment deux instances évitent de faire deux fois le même travail.
---

# Tâches de fond

Ce que ce projet lance à intervalle régulier, dans quel processus, et comment deux instances évitent de faire deux
fois le même travail.

## Les tâches

| Tâche | Passage | Intervalle par défaut |
|---|---|---|
| Maintenance | purge les clés d'idempotence expirées | 1 heure |
| Maintenance | purge les jetons de rafraîchissement expirés, et les événements de sécurité au-delà de leur durée de conservation | 1 heure |
| Maintenance | purge les inscriptions en attente mortes, et supprime les comptes jamais confirmés | 1 heure |
| Maintenance | balaie les données que possèdent encore des comptes supprimés ([Comptes](comptes.md#supprimer-un-compte)) | 1 heure |
| Maintenance | donne leurs dossiers de départ aux espaces qui n'ont pas « Non classés », et efface les dossiers et les documents des espaces disparus ([Bibliothèque](bibliotheque.md#utilisation)) | 1 heure |
| Fichiers | inspecte les fichiers déposés, purge les enregistrements abandonnés, récupère les objets orphelins ([Fichiers](fichiers.md#passages-de-fond)) | 1 minute, 1 heure, 12 heures |

Chaque passage envoie le message d'un use case de l'application par `ISender`, exactement comme le fait un
contrôleur ; une tâche ajoute un déclencheur, pas de la logique. Les tâches tournent dans l'API seule : tout autre
host compose les mêmes use cases et n'en lance aucun à intervalle régulier. Un passage qui lève une exception est
journalisé et réessayé au prochain déclenchement, n'arrête jamais le host, et n'arrête jamais les tâches voisines du
même déclenchement. Les purges de maintenance sont aussi des routes sous `/api/v1/maintenance`, pour un planificateur
extérieur, derrière la politique `Administrator`.

## Un seul processus : HTTP et les tâches

`Haversack.Api` sert HTTP et lance les tâches, composées par le seul appel `AddBackgroundJobs` dans
`src/Presentation/H.Api/Features/BackgroundJobs/Jobs/BackgroundJobsModule.cs`. Chaque boucle tourne sur
`PeriodicJob.RunAsync` (`src/Presentation/H.Presentation.Core/Common/Jobs/PeriodicJob.cs`) : un passage tout de suite,
puis un par intervalle, les déclenchements survenus pendant un passage lent étant fondus en un seul, et un retour
immédiat à l'arrêt.

Les tâches partagent le processus de l'API parce qu'un processus à elles est une deuxième image, un deuxième
déploiement et une deuxième composition à tenir au pas de celle de l'API ; une seule image lance les deux, et
[Plusieurs instances](#plusieurs-instances) dit comment garder les passages hors des instances HTTP. Un planificateur
comme Quartz.NET ou Hangfire n'est pas utilisé : il apporte des calendriers, des reprises et un tableau de bord dont
des passages à intervalle n'ont pas besoin, avec des tables à lui à migrer. Le worker ci-dessous devient la meilleure
forme dès que les tâches disputent à HTTP les mêmes ressources sous charge.

Chaque passage envoie sa commande et enregistre ce qu'il en est advenu par un seul `JobPass`, dans le `Common/Jobs/`
du host des tâches : un span de la source d'activité de sa feature, un décompte `iterations` étiqueté par sa `task` et
son `outcome`, le nombre que renvoie son handler, et une ligne de journal. Un échec ou une exception est journalisé et
compté, jamais levé ; un arrêt qui tombe au milieu d'un passage n'est pas un échec. Un passage qui a son propre
intervalle tourne dans `IntervalPassBackgroundService<TCommand>` à côté ; les tâches de maintenance tournent l'une
après l'autre dans `MaintenanceBackgroundService`, sur un seul minuteur et dans un seul scope, et quand toutes sont
désactivées, il se termine après l'avoir dit au démarrage.

Un passage ouvre son propre scope avec `CreateBackgroundScope()`. Dans ce scope, `ICurrentUser.UserId` lève une
exception, puisque personne n'appelle, et l'acteur d'audit n'enregistre personne, puisque personne n'a fait
l'écriture. Un use case qui a besoin d'un appelant y échoue bruyamment au lieu d'agir pour personne.

Un passage dont les éléments ne doivent pas partager un contexte lance chacun par `IIsolatedRegistrationRunner`, qui
résout l'enregistrement d'un service à une position donnée dans un scope à lui, sans appelant puisque le passage n'en
a pas, donc un élément qui échoue ne laisse rien en attente pour le suivant. `IsolatedRegistrationRunnerTests` le
vérifie. Le rattrapage des dossiers de départ lance ainsi chaque espace : un espace en échec est journalisé, et les
suivants reçoivent leurs dossiers. L'effacement du contenu des espaces disparus lance lui aussi chaque espace : un
espace refusé est journalisé et n'est pas compté, les suivants sont tentés, et `FolderRepairPassTests` vérifie qu'il ne
laisse rien en attente dans le scope de maintenance.

Le balayage des données d'utilisateur orphelines parcourt chaque `IUserDataErasurePolicy` une page à la
fois : `ListDataOwnerIdsAsync(after, limit)` liste jusqu'à 500 identifiants de propriétaire après le dernier de la
page précédente, et `IUserAccountDirectory.FindMissingAsync` répond en une requête lesquels n'ont plus de compte, donc
un passage coûte deux requêtes par page au lieu d'une par propriétaire. La base de données trie et compare les
identifiants, puisque SQL Server trie un `uniqueidentifier` autrement que `System.Guid` et que SQLite compare du
texte : une page triée ou fusionnée en mémoire sauterait des propriétaires. `Pages.ToOwnerIdPageAsync`, dans le
`Common/Queries` de Persistence, écrit cette requête une fois pour toutes les features. Seuls les propriétaires
trouvés manquants passent par la politique, chacun de cette façon : une politique qui échoue pour un propriétaire ne
touche ni le propriétaire suivant ni la politique suivante. Une politique dont la liste échoue, ou dont l'annuaire ne
peut pas traiter la page, est journalisée et réessayée au passage suivant, sans qu'aucun propriétaire soit tenu pour
disparu, et la politique suivante est balayée malgré tout. `SweepOrphanedUserDataTests` vérifie les deux.
`SharedAuthorErasurePolicy` liste, comme propriétaires, les identifiants tenus dans `CreatedBy` et `LastModifiedBy` de
chaque ligne auditée sans `OwnerId`, en une seule requête sur tous, et efface un compte supprimé de ces
colonnes, donc une ligne qu'aucun compte ne possède ne garde aucun auteur disparu. Un passage converge : une politique
qui supprime ne laisse aucune ligne du propriétaire, une politique qui anonymise remet les lignes à
`UserId.DeletedAccount`, qu'aucune feature ne liste parmi ses propriétaires, et la politique des auteurs laisse null à
la place de l'identifiant, donc le passage suivant ne balaie rien. La purge des inscriptions en attente supprime une
inscription une fois sa durée de vie dépassée et son dernier code envoyé depuis plus d'un jour, pas à son expiration :
les codes envoyés à une adresse sont comptés sur le dernier jour d'après les lignes qui restent, donc une ligne
supprimée plus tôt rendrait à son adresse les codes qu'elle a dépensés. La purge des comptes non confirmés supprime
chaque compte dont l'adresse n'a jamais été confirmée, quel que soit son âge, puisque plus rien ne peut la confirmer.
Un compte avec une connexion externe part aussi : aucun chemin ne crée plus un tel compte, et celui qui reste d'avant
ne se connecte par aucune méthode, celle du fournisseur comprise, et n'est lié à aucune identité. Le supprimer libère
cette identité : sa connexion suivante crée un compte confirmé, comme le fait une connexion externe à l'adresse d'un
compte non confirmé. Chacun part comme dans une suppression par un administrateur : un événement de sécurité
`AccountDeleted`, puis `UserAccountDeleted` publié une fois le compte disparu, pour que les autres features effacent
leurs données. La purge relit chaque compte avant de le supprimer, donc un passage lancé deux fois, ou sur deux
instances à la fois, supprime et annonce chaque compte une seule fois.

## Baux

Un passage qui ne doit pas tourner deux fois à la fois prend `ILeaderLease` dans son use case : un verrou consultatif
PostgreSQL tenu sur une connexion dédiée, hors du pool, pendant la durée du passage. Un processus qui plante libère le
bail avec sa connexion, donc rien n'attend un délai. Le passage d'une deuxième instance se tient en retrait et
rapporte zéro ; c'est le bail, pas le passage, qui journalise ce refus une fois, en se nommant, donc le use case ne
garde que son appel visible à `TryRunExclusivelyAsync`. Un comportement de pipeline qui prendrait le bail cacherait
cet appel, et c'est pourquoi le bail reste hors des trois comportements de
l'[ADR 0003](../decisions/0003-les-use-cases-sont-des-messages-mediator-et-les-ports-sont-explicites.md).

Le bail est dans le use case, jamais dans la boucle, pour que tout appelant de l'opération soit exclu : un minuteur,
une requête HTTP ou un autre host, sans distinction. Un service de fond ne fait que déclencher son passage.
`BackgroundWorkTests` vérifie qu'aucun service de fond ne prend le bail et qu'un use case le prend ;
`LeaderLeaseTests` prouve l'exclusion sur un vrai PostgreSQL. Le nom d'un bail fait partie du déploiement : deux
versions qui tournent côte à côte pendant un déploiement progressif doivent l'écrire de la même façon, sinon les deux
lancent le passage.

| Bail | Pris par |
|---|---|
| `haversack.user-data.sweep-orphaned` | le balayage des données d'utilisateur orphelines |
| `haversack.files.inspect-deposited`, `haversack.files.purge-abandoned`, `haversack.files.reclaim-orphans` | les trois passages des fichiers |
| `haversack.library.create-missing-starter-folders`, `haversack.library.erase-content-of-vanished-spaces` | les deux passages de la bibliothèque |

Un bail n'est pas un jeton de clôture (*fencing token*) : le rôle de leader peut se perdre au milieu d'un passage sans
que le passage le sache. Chaque passage sous bail énonce donc ce que coûte une répétition, et les autres passages sont
idempotents. Un passage qui fait le commit d'une ligne à la fois sauvegarde par `TrySaveAsync`, dans
`src/Application/H.Application.Core/Common/Ports/UnitOfWorkExtensions.cs` : une ligne changée entre-temps termine le
passage avec un avertissement, et le passage suivant la relit à neuf.

Chaque passage sous bail tient une connexion en plus de `Database:MaxPoolSize`. Un pooler en mode transaction
(pgBouncer) casse en silence le verrou consultatif ; donner au bail une route en mode session ou directe.

## Plusieurs instances

`Jobs:Enabled` est le rôle d'une instance, pas un réglage de tâche. Le laisser à `true` sur exactement une instance et
mettre `Jobs__Enabled=false` sur les autres : elles servent toutes les routes, ne démarrent aucune boucle et ne lient
aucune section de tâche. Les baux et les passages idempotents couvrent ce qui se chevauche encore, un déploiement
progressif ou une double activation par erreur, mais ils ne remplacent pas ce choix.

`/health/ready` ne dit rien des tâches. Le compteur `iterations` de chaque boucle, étiqueté par son `outcome`, le dit
([Observabilité](observabilite.md#métriques)) : une série plate est une boucle arrêtée.

Un processus à elles pour les tâches est le worker, un host à côté de l'API qui compose les mêmes features et modules,
ne donne d'appelant à aucun scope et appelle `AddBackgroundJobs`. Sur un arbre sans changement en attente de commit,
`dotnet new cleanarch-presentation -n Worker --framework worker --project-name Haversack` l'écrit, puis
`dotnet cleanarch add presentation --name Worker` y déplace les dossiers `Common/Jobs` et `Features/*/Jobs` de l'API
et leurs tests, leurs namespaces avec eux, avec les réglages `Jobs`, et l'API cesse d'appeler `AddBackgroundJobs`. Un
projet généré avec `--presentation worker` commence ainsi, et le `README.md` que le template d'élément écrit dans le
dossier du worker liste toutes les autres lignes que change ce rattachement.

## Ajouter une tâche

**Une purge, un balayage ou un rattrapage rejoint le minuteur de maintenance** : une commande, sans aucune entrée, dont
le handler renvoie le nombre d'éléments qu'il a traités, enregistrée avec `AddMaintenanceTask`, qui l'envoie à chaque
passage,
par la classe `IFeatureJobs` du dossier `Features/<Feature>/Jobs/` propre à la feature dans le host qui lance les
tâches, avec son propre interrupteur :

```csharp
services.AddMaintenanceTask<PurgeExpiredExportsCommand>(
    "expired exports",
    "Expired exports will accumulate: nothing else removes them.",
    provider => provider.GetRequiredService<IOptions<JobsExportsOptions>>().Value.PurgeEnabled);
```

`src/Presentation/H.Api/Features/Maintenance/Jobs/MaintenanceJobs.cs` enregistre ainsi la purge d'idempotence.

**Un passage qui a son propre intervalle rejoint `AddIntervalPass`** : une commande de la même forme, et un
`IntervalPass` lu dans des options sous `Jobs:<Feature>`, liées et validées seulement quand `Jobs:Enabled` vaut true,
qui donne son intervalle, son interrupteur et son `JobPass` : un libellé, ce qu'un passage éteint laisse en plan, et
la source d'activité et les compteurs de la feature. La classe `IFeatureJobs` de la feature l'enregistre, et
`AddBackgroundJobs` trouve cette classe par son type, dans le host qui lance les tâches ; aucune feature n'écrit un
`BackgroundService` à elle.

```csharp
services.AddIntervalPass<SendDueDigestsCommand>(provider =>
{
    var settings = provider.GetRequiredService<IOptions<JobsDigestsOptions>>().Value;

    return new IntervalPass(_dueDigests, settings.Interval, settings.Enabled);
});
```

`Features/Files/Jobs/FileJobs.cs`, dans le host qui lance les tâches, enregistre ainsi les trois passages des
fichiers.

Dans les deux cas, un passage qui doit tourner sur une seule instance prend `ILeaderLease` dans son use case, pas dans
la boucle.

## Réglages

| Section | Ce qu'elle règle |
|---|---|
| [`Jobs`](../reference/configuration.md#jobs) | `Enabled` : si cette instance lance des tâches, tout simplement |
| [`Jobs:Maintenance`](../reference/configuration.md#jobsmaintenance) | l'intervalle de maintenance et l'interrupteur de chaque tâche |
| [`Jobs:Files`](../reference/configuration.md#jobsfiles) | l'intervalle et l'interrupteur de chaque passage des fichiers |
| [`IdempotencyPurge`](../reference/configuration.md#idempotencypurge) | les lignes supprimées par aller-retour par la purge d'idempotence |

Un intervalle invalide fait échouer le démarrage sur une instance qui lance des tâches ; il n'est jamais lu comme
« désactivé ». Un passage éteint le dit une fois, au démarrage, dans un avertissement qui nomme ce qu'il laisse en
plan, puis ne tourne jamais : il ne compte aucune itération, puisqu'un compteur qui avance pour un passage qui ne fait
rien n'apprend rien de plus à un exploitant que cette ligne et la configuration. Le service hébergé reste enregistré
malgré tout, pour que cette ligne soit là à lire.

## Décisions

- [0002 Événements après le commit, sans outbox](../decisions/0002-les-evenements-apres-le-commit-sans-outbox.md) :
  pourquoi un balayage rattrape chaque événement perdu.
