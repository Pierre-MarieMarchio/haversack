---
type: concept
title: Formes d'une feature
description: Laquelle des deux formes prend une feature, un agrégat avec des use cases ou un service sur un store, et la seule question qui en décide.
---

# Formes d'une feature

Dans ce projet, une feature prend l'une de deux formes : un agrégat avec des use cases, ou un service sur un
store. Les deux se valent, et une seule question choisit entre elles.

## La question

**La feature a-t-elle des règles qui protègent un état ?** Une transition interdite, une unicité dans une
collection, un plafond, une cohérence entre deux champs. Si oui, elle prend la forme riche ; sinon, la forme
simple. La taille et l'importance n'entrent pas en compte.

Une feature sans règle à qui l'on donne un agrégat paie un mapper, un tracker et un repository qui ne
protègent rien. Une feature avec une règle à qui l'on donne un service n'a nulle part où mettre la règle.

L'unicité est tenue par un index unique, jamais par une lecture avant l'écriture : deux requêtes peuvent
toutes deux passer la lecture. Une sauvegarde qui enfreint l'index répond `409` `uniqueness.conflict` par
`EfUnitOfWork` ; une feature qui veut un message à elle pour une clé intercepte la violation dans son store et
répond son propre code.

## La forme simple

La feature n'a pas de dossier dans le domaine. Un seul service applicatif, `I<Feature>Service`, porte une
méthode par opération et travaille sur deux ports : un store qui prépare les écritures et un port de requêtes
qui projette les lectures. Le record de persistance est le seul modèle.

Le reste de l'architecture s'applique quand même. Le propriétaire vient d'`ICurrentUser`, jamais du corps, et
chaque méthode du store et des requêtes le nomme. Le store charge la ligne du propriétaire et prépare le
changement, et `IUnitOfWork` en fait le commit. Quand la feature garde une version, le store compare
l'`If-Match` de l'appelant à la ligne, et la base refuse une écriture dont la version a bougé entre-temps.

Une feature qui ne stocke rien et ne fait que lire prend la même forme, sans store, sans port de stockage ni dossier
de persistance : son service lit les autres features par leurs ports. `Search` est ainsi.

`FeatureIsolationTests.AFeatureWithoutADomainFolder_IsAServiceOverPorts` tient la forme : une feature ne peut se passer
de son dossier du domaine que tant qu'elle est un service, sans use case. Avec un dossier de persistance, elle déclare
son port de stockage, un store ou un port de requêtes ; sans lui, une de ses classes prend le port de requêtes d'une
autre feature.

## La forme riche

L'agrégat vit dans `Haversack.Domain`, avec ses objets valeur, ses événements et son contrat de repository.
L'application porte un use case par opération, chacun dans son dossier : un fichier qui contient sa commande
ou sa requête et le handler de ce message, avec son validateur à côté, plus un port de requêtes pour les
lectures. La persistance mappe l'agrégat sur des records de ligne par un mapper et un tracker : le domaine ne
voit donc jamais EF Core.

`Files` a aussi cette forme : les états et les transitions d'un fichier stocké sont des règles que l'agrégat
protège.

`add use-case` ajoute une opération à une feature de cette forme, comme le montre [ajouter une
feature](../guides/ajouter-une-feature.md#ajouter-un-use-case).

## Côte à côte

| | Simple | Riche |
|---|---|---|
| Domaine | rien | agrégat, objets valeur, événements, contrat de repository |
| Application | un service, une méthode par opération | un message et son handler par opération, envoyé par `ISender` |
| Ports | un store pour les écritures, des requêtes pour les lectures | le repository (domaine), des requêtes pour les lectures |
| Persistance | le record est le modèle ; le store le prépare | record, mapper, tracker |
| Validation | FluentValidation, appelé par le service | FluentValidation dans le pipeline des use cases, puis les invariants de l'agrégat |
| Traces et journaux | aucun : le service est appelé directement, hors du pipeline des use cases ; une équipe ajoute un span ou une ligne de journal quand elle en a besoin, ou promeut la feature | un span, une durée et un log d'échec par use case, fournis par le pipeline |
| Commit | `IUnitOfWork` | `IUnitOfWork`, la même frontière |
| Concurrence | le `xmin` de la ligne | le `xmin` de la racine |

Le générateur écrit les deux formes : `add feature --model record` la simple, et `--model aggregate` la riche,
qui demande `--concurrency etag` et au moins une opération d'écriture. L'agrégat qu'il écrit prend ses champs
en un seul record, `<Feature>Content`, dans son constructeur et ses fabriques, comme le service de la forme
simple prend `<Feature>ContentDto`. [Ajouter une feature](../guides/ajouter-une-feature.md) déroule les deux.

## De la forme simple à la forme riche

Une feature simple qui acquiert une règle a désormais un état à protéger. La promotion est le seul pont entre
les formes, et elle change l'intérieur de la feature, pas sa surface :

1. Extraire l'agrégat dans le domaine, avec une fabrique qui applique les invariants et un chemin de
   réhydratation qui ne vérifie que la structure, et déclarer son contrat de repository à côté.
2. Remplacer le store par un repository. Le record reste ; ajouter le mapper et le tracker. La moitié du store
   qui écrit passe dans le repository, et le port de requêtes reste.
3. Découper le service en use cases, un dossier par opération. Ne garder un service que si les opérations
   partagent un passage obligé, comme le chargement d'un agrégat possédé.
4. Faire pointer le controller vers les messages, envoyés par `ISender`.

Les routes, les contrats et les réponses ne changent pas, ni l'`ETag`, l'`If-Match`, l'`Idempotency-Key` et la
limitation au propriétaire : rien de tout cela n'appartenait à l'agrégat. La migration est vide, sauf si la
nouvelle règle demande une colonne ou un index.

Deux formes restent le bon choix tant que la promotion est rare et qu'aucune feature n'en demande une
troisième : quand plusieurs features veulent des règles sans un agrégat qui mérite son mapper, ou quand la
promotion devient assez fréquente pour que commencer chaque feature en forme riche coûte moins, les formes
sont revues.

## Décisions

- [0001. Le domaine n'est pas mappé par EF](../decisions/0001-le-domaine-n-est-pas-mappe-par-ef.md)
