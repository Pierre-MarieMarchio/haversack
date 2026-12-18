---
type: concept
title: Mécanismes partagés
description: Les mécanismes qu'une feature compose sans les écrire, comme le cache, le budget HTTP sortant, l'horloge et l'appelant courant.
---

# Mécanismes partagés

Une feature compose ces mécanismes sans les écrire : un cache, un budget HTTP sortant, une horloge, et la
réponse à la question de qui appelle. Chacun est installé une fois, par le host ou un module, et aucun ne peut
être désactivé.

## Cache

`ICacheStore` met en cache une valeur que demande un use case, sous une clé que l'appelant choisit et pour une
durée de vie que l'appelant énonce :

```csharp
var summary = await cache.GetOrCreateAsync(
    $"widget-summary:{ownerId}",
    token => queries.SummariseForOwnerAsync(ownerId, token),
    TimeSpan.FromMinutes(1),
    cancellationToken);
```

`AddCacheStore()` l'appuie sur `HybridCache`, dans le processus. Un déploiement qui veut un second niveau
partagé enregistre un `IDistributedCache` à côté de cet appel, et aucun appelant ne change. Il n'y a pas de
section de configuration : une durée de vie est une décision sur une réponse, pas sur un déploiement.

Seule une réponse dont la péremption est sans danger est mise en cache. Rien de ce qui décide une
autorisation, fait respecter une borne, devient un `ETag` ou dit à autre chose quoi supprimer ne passe par le
cache : une borne mise en cache est multipliée par le nombre de processus qui en tiennent une copie. Une
entrée peut disparaître avant la fin de sa durée de vie : un appelant est donc correct quand cela arrive ; le
port promet d'être plus rapide, jamais de se souvenir. Une clé nomme le propriétaire de ce qu'elle contient.

Les tags qu'un propriétaire a déjà utilisés sont mis en cache ainsi, sous la clé et pour la durée de vie d'une
minute que décide `UsedTagsCache` : une suggestion en retard d'une minute coûte un tag tapé en entier. Un use
case qui ajoute, retire ou remplace les tags d'un propriétaire, ou supprime ce qui en porte, vide l'entrée
après son commit : sinon la liste proposerait, juste après l'action de la personne, un tag qu'aucun de ses
éléments ne porte plus. Une suppression sans appelant, comme une passe de fond, la laisse expirer.

Les réponses ne sont pas mises en cache. Chaque lecture est propre à un appelant, derrière une autorisation
qui refuse par défaut : un cache dont la clé serait la requête pourrait donc servir à un appelant les données
d'un autre ; la couche HTTP offre la revalidation à la place ([en-têtes de
cache](api-http.md#en-têtes-de-cache)).

## HTTP sortant

`AddOutboundHttp()` installe une seule politique de résilience sur les valeurs par défaut
d'`IHttpClientFactory` : chaque client qu'enregistre un module en hérite donc dans chaque host :

| | Valeur |
|---|---|
| Délai par tentative | 10 s |
| Délai pour tout l'appel, nouvelles tentatives comprises | 30 s |
| Nouvelles tentatives | jusqu'à 3, exponentielles avec une part d'aléa, sur `GET`, `HEAD`, `OPTIONS` et `TRACE` seulement |
| Disjoncteur, limite de concurrence | les valeurs par défaut du gestionnaire de résilience standard |

Ces valeurs ne sont pas de la configuration. Le total de 30 s est lié aux cinq minutes de
`RequestTimeouts:Default` : un appel sortant tourne à l'intérieur d'une requête entrante, le budget qui
l'entoure doit donc être le plus long. Si l'un des deux chiffres bouge, relire les deux.

Les nouvelles tentatives suivent une liste d'autorisation des verbes sûrs. `PUT` et `DELETE` sont idempotents
par spécification, mais cette promesse appartient au serveur à l'autre bout, et une valeur par défaut
s'applique à des serveurs que personne ici ne maîtrise. L'assouplir pour un client dont le serveur est connu ;
ne jamais élargir la valeur par défaut.

Polly est fixé dans `Directory.Packages.props` au-dessus de la version que demande le paquet de résilience : à
partir de la 8.5.1, il valide les options des stratégies une à la fois. Les versions antérieures laissent deux
clients dont les pipelines se construisent au même moment entrer en course sur la première conversion de
`RangeAttribute` ([Polly#2412](https://github.com/App-vNext/Polly/issues/2412),
[dotnet/runtime#1143](https://github.com/dotnet/runtime/issues/1143)), et la fabrique garde l'exception, ce
qui laisse un client cassé jusqu'au redémarrage du processus.
`PipelinesBuiltAtOnce_ValidateTheirOptionsOneAtATime` tient cette version fixée.

Deux règles ferment les échappatoires : `NoType_ConstructsItsOwnHttpClient`, puisqu'un client construit par
`new` ne rencontre jamais la fabrique, et `EveryHost_InstallsTheOutboundPolicy`. Le transport Postmark du
module d'e-mail est un client de ce budget. L'annuaire qui va chercher les clés de signature d'un fournisseur
externe aussi. Le SDK du stockage d'objets et le socket de l'analyseur de logiciels malveillants sont hors de
portée de la fabrique et énoncent leurs propres budgets. Le stockage d'objets garde les chiffres ci-dessus
pour chaque appel sauf une écriture, dont le corps peut atteindre 30 Mio : une écriture passe par un client
sans délai par tentative à lui et est bornée par 10 s plus une seconde par Mio qu'elle déclare, si bien qu'une
nouvelle tentative ne renvoie le corps que tant que ce budget dure (`BucketBudgetTests`).

## L'horloge

`TimeProvider.GetUtcNow()` est la seule horloge, et aucun code sous `src/` ne lit `DateTime.UtcNow` ni
`DateTimeOffset.UtcNow` : `ClockUsageTests` le tient. Le `TimeProvider` de la BCL est l'horloge, plutôt qu'un
port de ce projet, parce que c'est l'abstraction standard, que `FakeTimeProvider` est sa doublure de test
officielle, et que les minuteurs (`PeriodicTimer`) le prennent aussi : un test fait donc avancer l'intervalle
d'une tâche de fond sans attendre. Il est enregistré une fois, lit l'UTC, et chaque instant stocké est en
UTC : une colonne qui mêle des valeurs locales et UTC rend toute comparaison fausse en silence. Un use case
lit l'horloge et passe `now` à l'agrégat, qui ne lit jamais l'heure lui-même.

Un instant qu'envoie un client est le même instant avec un autre décalage, et il atteint le stockage en UTC : le
`timestamptz` de PostgreSQL refuse un `DateTimeOffset` dont le décalage n'est pas zéro, et les autres fournisseurs
stockeraient une colonne qui mêle les décalages. Un agrégat qui prend un tel instant le garde par `ToUniversalTime()`,
un service sur un store le fait là où il reçoit l'instant, et une requête le fait là où elle analyse un filtre ou
décode une clé de curseur. L'instant n'est jamais altéré, seul son décalage l'est, et une réponse le porte toujours en
UTC.

Dans les tests, le module en mémoire la remplace par un `FakeTimeProvider`, qui n'avance que sur ordre.

## Appelant courant et acteur d'audit

Deux ports répondent à deux questions différentes. Le host répond qui appelle ; les mécanismes de persistance
de `Haversack.Infrastructure.Core` en déduisent qui les marques nomment.

| Port | Question | Dans une requête | Dans une tâche de fond |
|---|---|---|---|
| `ICurrentUser` | qui appelle ? | le principal authentifié, ou personne | `NoCallerCurrentUser`, qui lève une exception quand on l'interroge |
| `IAuditActor` | qui les colonnes d'audit nomment-elles ? | l'appelant | personne : les marques sont nulles |

Un use case qui a besoin d'un propriétaire appelle `RequireUserId()`, qui répond `auth.required` quand la
requête est anonyme. Un passage en tâche de fond n'a aucune requête : faire comme si son appelant était
simplement anonyme laisserait donc un use case qui a besoin d'un propriétaire avancer comme s'il en existait
un ; l'`ICurrentUser` de fond lève une exception à la place. L'acteur d'audit, lui, peut répondre : personne.
Une écriture d'une tâche de fond est donc marquée sans auteur plutôt que d'échouer.

`AddSavingInterceptors` enregistre `CurrentUserAuditActor`, qui nomme celui que nomme `ICurrentUser` ;
`BackgroundAuditActor` ne nomme personne, puisqu'un `ICurrentUser` de fond lève une exception plutôt que de
répondre. Une tâche de fond ouvre chaque passage par `CreateBackgroundScope()`, qui marque le scope pour que
les deux ports répondent à la manière du fond : l'API choisit l'acteur d'après cette marque.
`EveryBackgroundService_OpensItsScopeAsABackgroundScope` le tient. Un processus sans aucune requête compose
`AddNoCallerIdentity()` de `Haversack.Presentation.Core` et `AddBackgroundAuditActor()` de
`Haversack.Infrastructure.Core`.

Un consommateur d'événement du domaine tourne dans un scope à lui, ouvert par `IChildScopeFactory`, qui tourne
au nom de l'appelant du scope qui a levé l'événement : le consommateur d'une requête lit cette requête, qui
suit l'appel, et le consommateur d'une tâche de fond tourne sans appelant, comme la tâche. Un host dont
l'appelant ne suit pas l'appel compose une fabrique qui le transporte dans le scope du consommateur. L'API,
dont les scopes sont de l'une ou l'autre sorte, compose une fabrique qui transporte la marque de fond ;
`ApiChildScopeFactoryTests` tient les deux cas.

## Pagination

Une requête de liste pagine par `ToPageAsync`, dans
`src/Infrastructure/H.Infrastructure.Persistence/Common/Queries/Pages.cs`. La pagination par décalage compte
les correspondances et saute jusqu'à la page. La pagination par curseur reprend après le curseur, lit une
ligne de plus que la page pour savoir si une autre suit, et émet le curseur suivant à partir de la dernière
ligne servie.

La feature n'écrit que sa table de tri, une `SortTable` dans `Access/Queries/<Feature>SortMap.cs`. Pour chaque
champ triable, elle donne la colonne selon laquelle trier et, pour un champ apte au curseur, la comparaison
qui reprend après un curseur dans chaque sens, écrite en LINQ dans une méthode à elle : l'initialiseur de la
table ne contient alors aucune condition, que S3776 compterait contre la propriété quel que soit le nombre de
champs. Construire cette comparaison à partir de la colonne demanderait de réécrire des arbres d'expression,
ce qui coûte plus à lire que les quelques lignes économisées. La table ferme chaque ordre par `Id` dans le
sens du dernier terme et refuse un champ qu'elle ne contient pas. `PagesTests` tient la pagination,
`SortTableTests` la table, et les `…SortMapTests` de chaque feature le SQL que produit sa propre table.
