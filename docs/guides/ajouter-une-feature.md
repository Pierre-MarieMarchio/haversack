---
type: guide
title: Ajouter une feature
description: Comment ajouter une feature propre au projet, dans la forme que ses règles demandent, avec ses tests et sa page.
---

# Ajouter une feature

## Quand

Le produit a besoin d'une capacité à lui : ses enregistrements, ses règles, ses routes. Décider d'abord de sa forme,
avec la seule question que posent [les formes de feature](../architecture/formes-d-une-feature.md) : la feature a-t-elle
des règles qui protègent un état ?

## La générer

```bash
dotnet cleanarch add feature <Features> <Feature> --access owner|shared \
    [--deletion delete|anonymise] [--operations get,list,create,update,delete] \
    [--model record|aggregate] [--concurrency none|etag] [--fields "<Name:type>, ..."] [--dry-run]
```

`<Features>` est le dossier, au pluriel (`Orders`) ; `<Feature>` le type, au singulier (`Order`).

| Option | Par défaut | Sens |
|---|---|---|
| `--access` | obligatoire | `owner` : chaque opération est limitée à l'appelant, et l'enregistrement d'un autre appelant répond comme un enregistrement absent. `shared` : tout appelant authentifié atteint les mêmes enregistrements |
| `--deletion` | obligatoire avec `owner` | le sort des lignes quand le compte de leur propriétaire est supprimé : `delete`, ou `anonymise`, qui les réécrit une fois et n'y laisse aucun identifiant du compte. Refusée avec `shared`, dont les lignes n'appartiennent à aucun compte |
| `--operations` | les cinq | n'importe quel sous-ensemble de `get`, `list`, `create`, `update`, `delete` ; `create` a besoin de `get` |
| `--model` | `record` | `record` : un service sur un store, sans modèle du domaine. `aggregate` : un agrégat du domaine et un use case par opération |
| `--concurrency` | `none` | `none` : la dernière écriture gagne. `etag` : une version persistée, `ETag` sur les lectures, `If-Match` sur les écritures. `aggregate` a besoin de `etag` |
| `--fields` | `Name:string(200), Description:text(2000)` | les champs de la feature, tels que la grammaire ci-dessous les lit |
| `--dry-run` | désactivée | affiche les fichiers, les modifications et les commandes, n'écrit et ne lance rien |

Chaque combinaison refusée l'est avant toute écriture, avec le changement qui la corrige.

`--concurrency etag` donne à la feature toute la chaîne de
[la concurrence](../architecture/modele-de-persistance.md#concurrence) : la version stockée, publiée en `ETag`, comparée
à `If-Match` et, en dernier, dans le `WHERE` de l'écriture, si bien qu'une mise à jour perdue est refusée.
`--concurrency none` laisse la dernière écriture gagner dans une feature simple, ce qui convient à une feature que
deux appelants ne modifient jamais en même temps. La forme riche garde un état, donc elle prend toujours `etag`.

### Champs

```bash
dotnet cleanarch add feature Projects Project --access owner --deletion delete \
    --fields "Title:string(120), Notes:text?, Budget:decimal(12,2)>=0, Due:DateOnly"
```

`--fields` liste les champs sous la forme `Name:type`, séparés par des virgules. Un nom est en PascalCase ; un type
vient de cet ensemble fermé, et tout le reste est refusé, avec le caractère où la lecture s'est arrêtée et ce qu'elle
attendait :

| Type | Contient | Colonne |
|---|---|---|
| `string(n)` | une ligne de 1 à `n` caractères une fois les espaces de bord retirés, `n` de 1 à 400 | `n` caractères |
| `text`, `text(n)` | un texte libre, qui peut être vide, jusqu'à `n` caractères : 2 000 par défaut, 65 536 au plus | `n` caractères |
| `int`, `long` | un nombre entier | l'entier du fournisseur |
| `decimal`, `decimal(p,s)` | un nombre exact de `p` chiffres, dont `s` après la virgule : (18,2) par défaut, 28 chiffres au plus | précision `p`, échelle `s` |
| `bool` | vrai ou faux | le booléen du fournisseur |
| `DateOnly` | une date, envoyée sous la forme `yyyy-MM-dd` | une date |
| `DateTimeOffset` | un instant, gardé en UTC quel que soit le décalage avec lequel il a été envoyé | l'instant du fournisseur |
| `Guid` | un identifiant, jamais l'identifiant vide quand il est obligatoire | l'identifiant du fournisseur |

`?` après le type rend le champ nullable : il ajoute `null` à ce que le champ accepte, et rien d'autre.
`>=`, `<=`, `>` ou `<` suivi d'un nombre borne un `int`, un `long` ou un `decimal`, avec au plus une borne basse et
une borne haute : `Count:int>=1<=10`. Une date ne prend pas de borne, sa règle habituelle dépendant de l'horloge, ce
qui relève du domaine. Un `enum`, un `DateTime`, un `double` et leurs semblables sont refusés, avec le type à
utiliser à la place.

Chaque champ est vérifié deux fois, par le validateur et par l'invariant de l'agrégat, ou par le validateur que le
service exécute pour `--model record`, avec le même message ; un `string` ou un `text` est borné dans les deux et
dans sa colonne, donc aucune colonne n'est sans borne. Est refusé un nom qui devient un mot-clé C# une fois en
minuscules, un membre que la feature déclare déjà (`Id`, `OwnerId`, `Version`, les marques d'audit), un type que le
code généré appelle par son nom, ou le nom d'un autre champ à la casse près ou avec un suffixe généré.

La liste se trie par `createdAt` et par chaque champ obligatoire `string(n)`, `int`, `long`, `DateOnly` et
`DateTimeOffset`, chacun avec son index ; un `text` est long, SQLite n'ordonne aucun `decimal`, un `bool` ou un `Guid`
ne trie rien d'utile, et un champ nullable range ses valeurs nulles différemment selon le fournisseur. Un curseur
porte une chaîne ou un instant ; un nombre ou une date ne se trie que par page. `--deletion anonymise` écrit
`[deleted account]` dans chaque `string(n)` obligatoire, un texte vide dans chaque `text` obligatoire et `null` dans
chaque champ nullable, et garde les autres, que la commande nomme. Elle remet chaque ligne à `UserId.DeletedAccount`,
l'identifiant vide qu'aucun appelant ne peut avoir : le balayage ne liste donc plus ce propriétaire, et sa passe
suivante ne trouve rien à faire. La forme `aggregate` efface aussi `CreatedBy` et `LastModifiedBy`, et l'intercepteur
d'audit ne nomme aucun acteur sur une ligne ainsi possédée, même quand le compte supprimé est l'appelant de la
requête qui le supprime ; la forme `record` ne garde aucun auteur.

Les lignes d'une feature `shared` n'appartiennent à aucun compte, donc elle ne prend pas `--deletion`, mais sa forme
`aggregate` garde qui a créé et qui a modifié en dernier chaque ligne, dans `CreatedBy` et `LastModifiedBy`. Une fois
un compte supprimé, le balayage des données d'utilisateur orphelines met à null chacune de ces colonnes qui contient
son identifiant, par `SharedAuthorErasurePolicy`, qui trouve dans le modèle chaque enregistrement audité sans
`OwnerId` : un agrégat partagé écrit à la main est donc couvert sans être listé. La ligne reste, l'heure de sa
dernière modification et son autre auteur restent, et sa version monte, comme le dit
[le pipeline de sauvegarde](../architecture/modele-de-persistance.md#le-pipeline-de-sauvegarde). La forme `record` ne garde aucun
auteur, donc un enregistrement partagé ne contient aucun identifiant de compte.

La commande écrit :

- les dossiers de la feature dans chaque couche, et les tests des règles de chaque champ dans le validateur,
  l'agrégat et le mapper ;
- `.feature-manifest/<Features>.json` : les options, le SHA-256 de chaque fichier écrit, et chaque modification
  faite, avec la ligne à côté de laquelle elle est placée, pour qu'elle puisse être défaite exactement ;
- la page de la feature `docs/features/<features>.md`, à partir de `docs/_page-templates/feature.md`.

Elle écrit chaque fichier de code à partir d'un template de code : la copie de ce projet sous
`code-templates/add-feature/` là où il en a une, le texte de l'outil sinon, et son rapport liste les copies utilisées
sous `Written from this project's code templates:`.
[Changer le code généré](changer-le-code-genere.md) dit comment en copier un et le modifier. Les modifications
ci-dessous restent celles de l'outil, quoi que contiennent les copies.

Elle ne modifie aucun module ni aucun host pour composer la feature : la
[convention](../architecture/couches-et-projets.md#enregistrement-par-convention) enregistre ce que contiennent ses
dossiers, ses adaptateurs partout où le module de persistance est composé, et son service, son consommateur et ses
validateurs partout où la couche application l'est ; `AppDbContext` applique sa configuration en parcourant son
assembly, la configuration portant le schéma de la feature. Elle refuse un projet dont le `ApplicationModule` ou le
`PersistenceModule` n'enregistre pas par convention. Elle lance ensuite `docs-index`, qui liste la page de la feature
dans l'index de `docs/features/` d'après son frontmatter.
Sa section du tableau des routes et la ligne de son refus vont dans `docs/reference/api.md`. Elle écrit aussi un test
d'intégration qui crée une ressource avec tous ses champs et voit une ressource invalide recevoir `400`, et ajoute le
schéma de la feature à ceux que `TestDatabase` vide entre les tests. Avec `--deletion anonymise`, elle en écrit un
second, `<Feature>AnonymisationTests` : un compte supprimé par l'API ne laisse aucune ligne qui le nomme, et deux
passes du balayage sur les lignes d'un compte supprimé sans son événement les anonymisent une seule fois, la seconde
passe ne balayant rien. Avec `--access shared --model aggregate`, elle écrit `<Feature>AuthorErasureTests` : une passe
du balayage après la suppression du compte d'un auteur ne laisse aucune colonne qui le nomme et une seconde passe ne
change rien, et effacer le créateur garde qui a modifié la ligne en dernier et quand, et fait monter sa version.
La première feature du projet qui porte l'identifiant d'un compte, une feature à propriétaire ou un agrégat partagé,
apporte avec elle le balayage de suppression de compte, dont la convention enregistre l'annuaire et la tâche, et fait
une modification, la politique d'effacement des auteurs dans `PersistenceModule` ; une arborescence sans comptes
locaux ni correspondance avec une identité externe la refuse, n'ayant aucun annuaire à qui demander si un compte a
disparu.
Chaque modification est placée à côté d'une ligne que la commande trouve, et toutes sont vérifiées avant toute
écriture : quand une ligne manque parce que le fichier a changé, elle n'écrit rien, affiche les modifications à faire
à la main et nomme celle qui a échoué. Une modification déjà en place compte comme faite, et n'est jamais répétée.

Avant d'écrire, elle refuse tant qu'un contexte n'a pas de migration initiale, ou tant que
`dotnet cleanarch migrations add --check` trouve un changement de modèle qu'aucune migration ne contient, et que la
migration de la feature emporterait sinon. Après avoir écrit, elle lance ce qui suit, dans cet ordre, et s'arrête à
la première étape qui échoue, en nommant ce qui est fait et les commandes qui restent :

1. `dotnet cleanarch build`, le seul build de l'exécution
2. `dotnet cleanarch migrations add Add<Features> --no-build`, sur le contexte métier
3. `dotnet cleanarch openapi`, qui écrit aussi le client .NET quand le projet en a un et lance
   `pnpm api <reference>` dans l'espace de travail web quand il en a un

L'étape de migration part de ce build, donc le modèle n'est lu qu'une fois. Quand la correction qui suit une étape en
échec change le code, refaire le build avant les étapes qui restent.

Relancée avec les mêmes options, elle n'écrit rien et reprend ces étapes ; la migration qu'elle a ajoutée ne l'est
pas deux fois.
Elle fait les modifications au lieu de les afficher : une douzaine de lignes copiées à la main, dans l'ordre, c'est là
qu'une feature déraille, et faire les modifications possibles en affichant le reste laisserait une arborescence
composée à moitié, qui ne compile pas et ne dit pas quelle moitié manque. Découvrir les features par réflexion ou par
un générateur de source ne demanderait aucune modification, au prix d'une composition que personne ne lit dans
`<Host>Composition.cs`, que chaque host énonce ligne par ligne.

## Ce qui s'écrit à la main

Le générateur écrit la forme ; les règles restent à écrire. Chaque étape ci-dessous a un test qui la lit : lancer donc
`dotnet test --project tests/Architecture/H.Architecture.Tests` avant de pousser.

### Domaine

Pour `aggregate` seulement : les invariants, dans la fabrique et dans chaque opération qui change l'état, les objets
valeur, et les événements du domaine que la feature lève. Le chemin de réhydratation ne vérifie que la structure,
comme les identifiants et les enfants qui appartiennent à la racine : une règle qui garde une entrée ne s'exécute
jamais au chargement, donc la durcir ne rend jamais illisibles des lignes stockées.
[Le domaine et les résultats](../architecture/domaine-et-resultats.md) dit comment une règle échoue.

L'agrégat qu'écrit `add feature` prend ses champs en un seul record, `<Feature>Content`, à côté de lui dans
`Model/Entities` : son constructeur, `Create`, `Update` et `Rehydrate` prennent chacun ce record, quel que soit le
nombre de champs, donc aucune signature ne dépasse les sept paramètres qu'autorise la règle S107 de Sonar. Le record
porte les valeurs et l'agrégat garde les règles : `Create` et `Update` passent le record par `Checked`, qui exécute le
`Require<Field>` de chaque champ, et `Rehydrate` l'affecte tel qu'il est stocké.

### Application

Les règles du validateur, les erreurs que la feature peut répondre, et tout use case au-delà des cinq opérations, que
[`add use-case`](#ajouter-un-use-case) commence. Un use case n'atteint une autre feature que par les ports et les
événements de celle-ci, comme le montre [appeler une autre feature](appeler-une-autre-feature.md).

### Persistance

Les colonnes, les index et les contraintes de l'enregistrement dans sa configuration EF, et, pour `aggregate`, le
mapper entre l'agrégat et ses lignes.
Une liste ajoute une ligne à sa table de tri pour chaque champ par lequel elle trie ; la pagination, l'écriture du
tracker et l'identity map du repository sont partagées, comme le disent
[les mécanismes partagés](../architecture/mecanismes-partages.md#pagination) et
[le modèle de persistance](../architecture/modele-de-persistance.md).
Le store ou le repository reste une seule capacité ;
[les ports et les adaptateurs](../architecture/ports-et-adaptateurs.md) nomment les formes.

### API

Les contrats de requête et de réponse, et toute autorisation au-delà du refus par défaut. Les conventions de
[l'API HTTP](../architecture/api-http.md) s'appliquent à chaque route.

### Tests

Les règles que la feature protège, chacune avec un test vu en échec, et les tests d'intégration contre la base de
données du projet sous `tests/Integration/H.Api.IntegrationTests` ; [les
tests](tester.md#où-vont-les-tests-dune-nouvelle-feature) disent quel type contient quoi. Pour une feature écrite à la
main, ajouter son schéma à ceux que `TestDatabase` vide entre les tests : `add feature` l'a déjà fait pour les
siennes.

### Migration

`add feature` a ajouté `Add<Features>` au contexte métier ; celui de l'authentification est intact. Chaque colonne,
index ou contrainte ajouté ensuite à la configuration de l'enregistrement demande une migration à lui :

```bash
dotnet cleanarch migrations add <Name>
```

Une migration qu'une base a appliquée n'est jamais réécrite, comme le disent
[les migrations](migrations.md#ajouter-une-migration).
Un champ d'une feature générée par `add feature` relève de [`add field`](#ajouter-un-champ), qui ajoute sa migration
lui-même.

## Ajouter un champ

```bash
dotnet cleanarch add field <Features> "<Name:type>=<default>, ..." [--dry-run]
dotnet cleanarch add field Projects "Budget:decimal(12,2)>=0=0, Code:string(20)='none', Notes:text?"
```

`add field` ajoute un ou plusieurs champs à une feature générée par `add feature`, dans chaque membre où `--fields`
écrit un champ, et laisse la feature telle que `add feature --fields` l'aurait écrite avec les nouveaux champs en
dernier. Les champs se lisent comme [`--fields`](#champs) les lit, avec un ajout : un champ qui ne peut pas être nul
prend une valeur par défaut après `=`, celle que reçoivent les lignes que la table contient déjà, et que ses règles
doivent accepter. Un nombre, `true` ou `false` s'écrit nu ; un `string`, un `text`, un `DateOnly` (`'2026-01-31'`), un
`DateTimeOffset` avec son décalage (`'2026-01-31T09:00:00Z'`) ou un `Guid` se met entre apostrophes, une apostrophe
intérieure étant doublée. Un champ nullable n'en prend pas, et les lignes contiennent `null`.

La commande trouve chaque membre par l'arbre syntaxique du fichier, quelle que soit sa mise en forme, et laisse à leur
place les membres qu'une personne a ajoutés. Elle refuse, et n'écrit rien, quand la feature n'a pas de manifeste,
étant écrite à la main comme les features d'exemple, ou quand son manifeste ne consigne aucun champ, étant écrite sans
`--fields` par une version antérieure de `add feature` ; quand un membre que le champ change a été changé à la main ou
a disparu, en nommant le fichier et le membre avec les lignes à ajouter et à retirer ; et quand un champ est déjà là
ou enfreint une règle que vérifie `--fields`. Tous les changements sont faits, ou aucun.

Un champ qui ne peut pas être nul est un changement cassant du contrat HTTP : une fois l'API livrée, une création ou
une mise à jour sans lui répond `400` ; la commande le nomme donc, et les clients qu'il casse sont livrés avec l'API.
Un champ nullable ne casse aucun client, mais une mise à jour remplace toute la ressource, donc celle qui l'omet
stocke `null` : un client qui ne connaît pas encore le champ l'efface.

Avant d'écrire, elle refuse comme `add feature` tant qu'un contexte n'a pas de migration initiale ou qu'un changement
de modèle en attend une. Après avoir écrit, elle compile une fois, ajoute la migration `Add<Field>To<Features>`
(`Add<Field>And<Field>To<Features>` pour deux champs, `Add<Field>And<N>MoreFieldsTo<Features>` au-delà), pose chaque
valeur par défaut comme `defaultValue` du `AddColumn` de la migration, que `dotnet ef` écrit avec la valeur vide du
type, puis réécrit la référence OpenAPI et les clients qui en sont tirés, et s'arrête à la première étape qui échoue ;
la même commande reprend une fois l'échec corrigé. Le manifeste consigne chaque champ avec sa valeur par défaut, le
nouveau SHA-256 de chaque fichier, et sous `addedFields` la déclaration, la migration et le changement de chaque
fichier, pour que `remove feature` lise les fichiers comme intacts.

Elle rend la feature à partir des mêmes templates de code que `add feature`, avant et après les nouveaux champs, et
avertit, tout en écrivant, quand une copie n'est pas le texte dont le manifeste consigne que la feature est issue :
[ce que la feature consigne](changer-le-code-genere.md#ce-que-la-feature-consigne) dit ce que signifie
l'avertissement.
Un champ s'écrit par l'arbre syntaxique, alors que les modifications de la feature sont des lignes placées à côté
d'une ancre : les modifications de composition vont à côté d'une ligne qu'un lecteur voit, en C# comme en Markdown,
tandis qu'un champ réécrit des membres que le générateur a écrits et qu'aucune ligne ne marque ; placées à côté
d'ancres, les lignes d'un champ tomberaient au mauvais endroit dans un fichier remis en forme, au lieu d'être
refusées. La valeur par défaut d'un champ va dans sa migration et jamais dans le modèle, ce qui ferait omettre à
EF Core, dans une insertion, la valeur qu'un appelant a posée quand elle est égale à la valeur vide du type.

### À la main

Une feature écrite à la main prend un champ à la main, à chaque endroit qu'atteint `add field` :

- l'agrégat : sa propriété, ses constantes, son invariant dans la fabrique et dans la mise à jour, avec son message,
  la valeur stockée affectée telle quelle dans la réhydratation, et sa valeur dans le record de contenu de l'agrégat
  quand il en a un ; ou, pour une feature `record`, les constantes de la politique d'entrée ;
- les commandes ou le DTO de contenu, les DTO, le résumé quand il contient le champ, la règle du validateur avec le
  même message, et la correspondance depuis l'agrégat ou l'enregistrement ;
- la propriété de l'enregistrement, sa colonne dans la configuration EF avec sa longueur ou sa précision, et l'index
  de tri, le champ de la politique de collection et la ligne de la table de tri quand il trie ; le mapper dans les
  deux sens, les écritures du store et les projections des requêtes ;
- les contrats de requête, avec `[property: JsonRequired]` sur un type valeur et la documentation de chaque paramètre,
  les réponses, leur correspondance et l'appel du contrôleur ;
- les tests du validateur, de l'agrégat, du mapper et de la configuration, et le test d'intégration qui crée une
  ressource avec le champ ;
- une migration, `dotnet cleanarch migrations add Add<Field>To<Features>`, dont le `AddColumn` donne aux lignes déjà
  stockées le `defaultValue` qu'acceptent les règles du champ.

## Ajouter un use case

Une feature de forme riche grandit d'une opération à la fois :

```bash
dotnet cleanarch add use-case <Features> <UseCase> --kind command|query [--input id|none|"<Inputs>"]
```

`<UseCase>` nomme l'opération, un verbe et son sujet : `Approve<Feature>`, `Get<Feature>Totals`.

| Option | Par défaut | Sens |
|---|---|---|
| `--kind` | obligatoire | `command` : change l'état et répond un `Result`, sous `UseCases/Commands/`. `query` : lit et répond un `Result` d'un DTO qui porte son nom, sous `UseCases/Queries/` |
| `--input` | `id` | Ce que porte le message, séparé par des virgules. `id` : l'identifiant de l'agrégat que nomme le repository de la feature, que porte la route, en premier quand des entrées le suivent. `Name:Type` : une entrée en PascalCase, de n'importe quel type C#, écrite telle quelle. `none` : un message sans entrée |

```bash
dotnet cleanarch add use-case <Features> Find<Features>ByName --kind query --input "Name:string, MaxCount:int"
dotnet cleanarch add use-case <Features> Retag<Feature> --kind command --input "id, Tags:IReadOnlyList<string>"
```

Un type peut être générique, nullable, un tableau ou un tuple : `Dictionary<string, int>`, `DateOnly?`, `Guid[]`. Une
entrée d'un type connu (`string`, `int`, `long`, `decimal`, `bool`, `Guid`, `DateTimeOffset`, `DateOnly`) reçoit une
règle, `NotEmpty`, qui refuse la valeur par défaut de son type, et une valeur de test ; une entrée nullable et un
`bool` acceptent toute valeur, donc ils reçoivent une valeur de test et aucune règle. Tout autre type est écrit tel
quel, sans règle, et ses tests passent `default!` à sa place : la commande le liste, et sa règle, sa valeur de test et
le `using` de son espace de noms restent à écrire.

La commande écrit dans la couche application :

- le dossier du use case : `<UseCase>.cs`, qui contient sa commande ou sa requête et le handler de ce message, et,
  quand une entrée a une règle, le validateur du message ;
- pour une requête, son DTO sous `Model/Dtos/`, sauf si la feature en déclare déjà un de ce nom.
  Il contient un membre provisoire, `Guid Id`, l'enregistrement dont parle la réponse, à réécrire avec les membres que
  la requête répond ;
- avec le validateur, ses tests, où `AWellFormed<Command|Query>()` construit l'unique message valide et où chaque
  règle a son refus ; et le test du handler, qui prouve qu'un message mal formé n'atteint jamais le handler.

Elle les écrit à partir de templates de code, les copies de ce projet là où il en a, comme le disent
[les templates de add use-case](changer-le-code-genere.md#les-templates-de-add-use-case).

Le test du handler construit le handler à un seul endroit, `UseCase()`, derrière son validateur, comme les tests
écrits à la main. Une dépendance que gagne le handler est un champ de substitution du test, passé là, et aucun test ne
change :

```csharp
private readonly I<Feature>Repository _repository = Substitute.For<I<Feature>Repository>();

private ValidatedHandler<<UseCase>Command, Result> UseCase() =>
    new(new <UseCase>CommandHandler(_repository).Handle, new <UseCase>CommandValidator());
```

Rien ne s'enregistre à la main : `AddApplicationModule` enregistre chaque validateur de l'assembly, et le médiateur
généré de chaque host enregistre le handler, derrière le pipeline des use cases qui exécute d'abord le validateur.
Quand la feature a un manifeste, les fichiers le rejoignent, donc `remove feature --apply` les supprime avec la
feature, modifiés ou non.

Le handler lève `NotImplementedException` tant que son corps n'est pas écrit : la règle dans l'agrégat, le chargement,
l'appel et le commit, chaque décision avec son test. Tant qu'aucun host n'envoie son message, `MessageRoutingTests`
le nomme.
Là où l'API sert la feature, la commande ajoute aussi au contrôleur de la feature l'action qui envoie le message par
HTTP, avec ses `using` et le `ISender` qui manque au contrôleur : l'identifiant voyage dans la route, les autres
entrées dans un contrat de requête qu'elle écrit, lu dans la chaîne de requête pour une requête et dans le corps pour
une commande. Une entrée de type valeur est obligatoire dans l'échange : `[property: JsonRequired]` dans un corps,
`[property: BindRequired]` dans une chaîne de requête, pour qu'une entrée absente réponde `400` au lieu de sa valeur
par défaut. Pour une requête, elle écrit le contrat de réponse, qui reprend les membres du DTO qu'elle écrit,
`Guid Id`, que l'action fait correspondre ; sur un DTO que la feature déclare déjà, il contient un membre provisoire,
`int Count`, que l'action remplit avec `0`, à réécrire avec les membres de ce DTO. Elle ajoute la ligne de la route au
tableau de la feature dans `docs/reference/api.md`, toutes les modifications ou aucune comme le fait `add feature`,
puis lance `openapi`, qui compile l'API, écrit la référence, le client .NET là où le projet en a un et le schéma web
qui en est tiré. `--dry-run` les affiche et n'écrit rien. La route suit le contrôleur : sous un `[Route]` qui contient
la ressource, l'action est routée à partir de l'identifiant, et sous un contrôleur routé à la racine de l'API,
l'action reprend le chemin de ressource des actions du contrôleur qui portent l'identifiant, sa ligne étant alors
écrite en entier ; un contrôleur routé à la racine sans une telle action est refusé. Les contrats rejoignent le
manifeste, et l'empreinte consignée du contrôleur suit l'action quand le contrôleur était intact.

Elle refuse, sans rien écrire, une feature qui n'existe pas, une feature de forme simple, dont les opérations sont des
méthodes de son service, un use case que la feature a déjà, une entrée qui n'est pas `Name:Type` ou dont le type ne se
lit pas comme du C#, un nom donné deux fois, et `id` là où les repositories de la feature ne nomment pas un seul
agrégat.

## Ajouter un événement du domaine

Une feature de forme riche annonce un fait par un événement du domaine, auquel d'autres features réagissent
([ADR 0002](../decisions/0002-les-evenements-apres-le-commit-sans-outbox.md)) :

```bash
dotnet cleanarch add event <Features> <Event> --consumer <Features>:<Reaction> [--fields "<Name>:<Type>, ..."]
dotnet cleanarch add event <Features> <Event> --unconsumed "<reason>"
```

Le nom de l'événement finit par `DomainEvent`. `--fields` liste ce qu'il porte en plus de `OccurredOn`, par lequel il
finit toujours, avec la grammaire et les règles de nom des [champs](#champs) d'une feature, chacun d'un type parmi
`Guid`, `string`, `int`, `long`, `bool`, `decimal`, `DateOnly` et `DateTimeOffset`, et sans longueur, précision, borne
ni `?` : aucune colonne ne contient un événement, et l'agrégat vérifie une valeur avant de lever l'événement avec
elle. Sans cette option, l'événement porte l'identifiant de l'agrégat de la feature quand son repository est le seul.
Un événement est consommé, ou listé comme non consommé avec sa raison : l'une des options `--consumer` et
`--unconsumed` est donc obligatoire, jamais les deux.

La commande écrit tout, ou rien : chaque fichier est calculé en mémoire et chaque ancre vérifiée avant la première
écriture, une ancre absente nomme la modification et arrête avec un code de sortie non nul, et un événement qui existe
est refusé, donc la lancer deux fois ne duplique rien. `--dry-run` affiche ce qu'elle écrirait.

- l'événement, un record scellé sous `Model/Events/` du dossier de domaine de la feature, avec son test ;
- avec `--consumer <Features>:<Reaction>`, `<Reaction>On<Event>Consumer` dans `Services/Consumers/` de la feature qui
  réagit, que la convention enregistre parmi les consommateurs de l'événement, et un test qu'il est enregistré pour
  l'événement ;
- avec `--unconsumed`, le nom de l'événement et la raison dans `_deliberatelyUnconsumed` de `DomainEventTests`.

Elle écrit l'événement, le consommateur et leurs tests à partir de templates de code, les copies de ce projet là où il
en a, comme le disent
[les templates de add event](changer-le-code-genere.md#les-templates-de-add-event).

Ce qui reste à écrire à la main : la méthode de l'agrégat qui lève l'événement avec `RaiseDomainEvent`, et son test ;
le corps du consommateur, qui lève `NotImplementedException` tant qu'il n'est pas écrit et, comme l'ADR le demande,
rétablit sa précondition pour que l'exécuter deux fois revienne à l'exécuter une fois. Le répartiteur journalise un
consommateur qui lève une exception et abandonne l'événement, donc le test généré du consommateur,
`TheReaction_IsWritten`, échoue jusqu'à son remplacement par les tests de la réaction : `verify` et la CI restent au
rouge d'ici là, si bien qu'une réaction que personne n'a écrite ne passe pas la barrière ; et, quand un consommateur
rejoint plus tard un événement listé comme non consommé, la suppression de son entrée, qu'exige `DomainEventTests`.
[Appeler une autre feature](appeler-une-autre-feature.md#un-événement-du-domaine) montre comment lever l'événement, écrire le
consommateur, tester les deux, et ce qui arrive quand un consommateur échoue.

## Les listes fermées qu'une feature rejoint

Certaines listes ne changent que volontairement, et un test échoue tant qu'elles ne nomment pas ce qui a été ajouté :

| Ajout | Ce qui doit le dire |
|---|---|
| Une classe hors des dossiers que lit la convention | son enregistrement dans son module ou dans le `<Host>Composition.cs` du host, que construit `ContainerCompositionTests` ; [l'enregistrement par convention](../architecture/couches-et-projets.md#enregistrement-par-convention) liste ces dossiers |
| Une route ou un contrat | la référence OpenAPI, réécrite par `dotnet cleanarch openapi` et lue dans la revue ; la ligne de la route sous `## Routes` de [la référence de l'API](../reference/api.md#routes), vérifiée dans les deux sens par `ApiRouteTableTests` |
| Un code d'erreur | sa ligne et son statut dans [la référence de l'API](../reference/api.md#error-codes), vérifiés dans les deux sens par `ErrorCodeTableTests` et contre le statut par `ErrorCodeStatusTests` |
| Un nouveau mot de dossier sous `Common/` ou `Features/<F>/` | les vocabulaires de `LayoutConventionTests` |
| Une route qui nomme une ligne | sa déclaration dans la classe de tests de sa feature, par `IDeclaresForeignRecords` : comment donner une ligne à un propriétaire, pour qu'un autre compte la vise, ou la route ouverte d'un compte à l'autre par conception ; vérifiée par `ForeignRecordTests`. Le template `code-templates/add-feature/tests/Integration/AT.Api.IntegrationTests/Features/Placeholders/PlaceholderFieldTests.cs.txt` l'écrit dans `<Feature>FieldTests`, pour une feature `owner` qui crée ses lignes et pour une feature `shared` |
| Une écriture sur une ligne qui n'a pas de version à nommer, par exemple un `POST` qui crée sous un parent versionné | son entrée et sa raison dans `ForeignRecordTests._writesNamingNoVersion` ; le même test refuse une entrée qui ne sert plus |
| Un événement du domaine | un consommateur, ou son nom et sa raison dans `DomainEventTests._deliberatelyUnconsumed` ; `add event` écrit l'un ou l'autre |
| Une interface publique sous `Common/` qui n'est pas un port | `ApplicationPorts.NotPorts`, avec sa raison |
| La première classe qui prend un port que rien ne prenait | le nom du port retiré de `PortConventionTests._awaitingTheirFirstConsumer`, ce que demande `EveryAwaitedPort_IsStillUnconsumed` ; `add feature`, `add use-case` et `add event` retirent le nom de chaque port que prend le code qu'ils écrivent, et `remove feature` le remet |
| Un use case | un host ou une tâche qui envoie son message, vérifié par `MessageRoutingTests` |
| Un endpoint anonyme | le nom de son action dans `Names` de `tests/Architecture/H.Architecture.Tests/Fixtures/AnonymousActions.cs`, ou, pour un endpoint minimal ouvert par `.AllowAnonymous()`, son fichier et son appel dans `FluentEndpoints` ; vérifié par `HttpSurfaceTests` et, pour les actions, contre l'exigence de jeton bearer du document OpenAPI, par `OpenApiDocumentTests` |
| Un réglage | sa section et ses lignes dans [la référence de la configuration](../reference/configuration.md), vérifiées par `ConfigurationSurfaceTests` ; `add setting` les écrit, et [ajouter un réglage](ajouter-un-reglage.md) donne les étapes |
| Un service d'arrière-plan | le plancher de `BackgroundWorkTests` ; un instrument dans `ObservabilityRegistrationTests` |
| Un nouveau projet | `Haversack.slnx`, un miroir sous `tests/`, ses vocabulaires dans `LayoutConventionTests` ; [ajouter un projet](ajouter-un-projet.md) donne les étapes |
| N'importe quoi, à terme | `coverage.minimum`, remesuré comme le disent [les tests](tester.md#couverture) |

## La documenter

1. Remplacer chaque ligne d'invite de la page de la feature par ce que fait la feature : ce qu'obtient un appelant,
   les règles, les routes, les réglages, les tests ; et la `description` de son frontmatter par la question à laquelle
   la page répond, en une phrase.
2. Traduire ce que le générateur a écrit en anglais, dans cette page et dans les tableaux de `docs/reference/`, sauf
   le titre qui porte le nom de code de la feature, que l'outil relit ([ce qu'il lit mot pour
   mot](../reference/cli.md#ce-que-loutil-lit-mot-pour-mot)) ; renommer la page en français, puis lancer `dotnet
   cleanarch docs-index`, pour que l'index des features la montre.
3. Un choix que fait la feature va sur sa page, avec sa raison. Un ADR, dans `docs/decisions/`, numéroté à partir de
   1000 et lié depuis le `## Décisions` de la page, est un dernier recours, comme le dit
   [quand en écrire un](../decisions/README.md#quand-en-écrire-un).

## Les modèles à suivre dans les exemples

| Quand la feature | Lire |
|---|---|
| garde une partie de son état hors de la base de données | Files, dont les octets vivent derrière un port de stockage |

## Promouvoir une feature simple

Une feature `record` qui gagne une règle passe à la forme riche ; les routes, les contrats, l'`ETag` et la limitation
au propriétaire ne changent pas :

1. Extraire l'agrégat, sa fabrique et sa réhydratation, et le port de son repository.
2. Remplacer le store par le repository : garder l'enregistrement, ajouter le mapper et le tracker ; le port des
   requêtes reste.
3. Découper le service en un use case par opération : un message, son handler et son validateur.
4. Brancher le contrôleur sur les use cases : il envoie leurs messages par `ISender`.

La migration est vide, sauf si la règle a besoin d'une colonne ou d'un index.

## Ses pages web

`add feature` et `add use-case` lancent `openapi`, qui lance `pnpm api <reference>`, une fois que l'API sert les
routes ; le lancer soi-même après une route changée à la main. Le client généré contient alors leurs types, et une app
les appelle par lui. [Le front web](../features/front-web.md#appeler-lapi) montre l'appel.

## Annuler

`dotnet cleanarch remove feature <Features>` fait le rapport de ce que sa suppression implique ;
[retirer une feature](retirer-une-feature.md#supprimer-une-feature-générée) dit ce que `--apply` supprime et quand il
refuse.
