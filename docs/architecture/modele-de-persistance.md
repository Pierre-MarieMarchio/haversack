---
type: concept
title: Modèle de persistance
description: Comment ce projet stocke ses données, du schéma par feature et des lignes séparées des agrégats à la sauvegarde, à la suppression et à la concurrence.
---

# Modèle de persistance

Ce projet stocke tout dans une seule base PostgreSQL, par EF Core. EF mappe des records de ligne, jamais les
types du domaine ; un use case fait un seul commit par `IUnitOfWork` ; et toute écriture qui nomme une version
est refusée quand la ligne a bougé depuis. Ajouter, vérifier et appliquer des migrations relève [du guide des
migrations](../guides/migrations.md).

## Une seule base, un schéma par feature

Chaque contexte atteint la base par l'unique chaîne de connexion `ConnectionStrings:Default`. Les tables d'une
feature vivent dans son propre schéma : une feature se retire donc avec sa migration plutôt qu'en modifiant un
modèle partagé, et les tables qu'aucune feature ne possède vivent dans `platform`.

Une base par module ferait plusieurs choses à configurer, à sauvegarder et à garder alignées, pour un seul
processus qui se déploie d'un bloc ; un seul schéma pour toutes les tables rendrait impossible de distinguer
celles d'une feature. Aucune clé étrangère ne relie deux schémas et aucune requête ne fait de jointure entre
eux : une feature qui en vient à demander une isolation qu'un schéma ne donne pas, sa propre montée en charge,
sa propre politique de sauvegarde ou son propre périmètre de conformité, passe donc dans une base à elle en
changeant l'endroit où son contexte se connecte. Le prix est qu'une écriture qui couvre deux contextes fait
deux transactions. Une feature déclare son schéma par la constante `Schema` de sa configuration racine, et
`AppDbContext` applique toutes les configurations de son assembly par un balayage : ajouter une table ne
modifie aucun fichier partagé. `PersistenceModelTests` vérifie que le balayage voit toutes les configurations
que déclare le module métier, et `PendingModelChangesTests` que le modèle qu'il construit est celui que
portent les migrations.

| Schéma | Tables | Contexte |
|---|---|---|
| `files` | `StoredFiles`, `StoredFileTags`, `ContentSweepCheckpoints` | `AppDbContext` |
| `spaces` | `Spaces` | `AppDbContext` |
| `library` | `Folders`, `Documents`, `DocumentBlocks` | `AppDbContext` |
| `platform` | `IdempotencyKeys` | `AppDbContext` |
| `public` | `__EFMigrationsHistory` du contexte métier | `AppDbContext` |
| `identity` | `User`, `Role`, `UserRoles`, `UserClaims`, `UserLogins`, `RoleClaims`, `UserTokens`, `RefreshTokens`, `RefreshTokenFamilies`, `UserPasskeys`, `SpentPasskeyCeremonies`, `SpentExternalTokens`, `PendingRegistrations`, `SecurityEvents`, `DataProtectionKeys`, et sa propre `__EFMigrationsHistory` | `AuthDbContext` |

Chaque contexte déclare les noms de ses schémas sous forme de constantes, et chaque table nomme son schéma
dans sa propre configuration : aucun schéma par défaut n'est donc fixé, et un mapping ne peut pas glisser dans
le mauvais par omission.

Les tables d'identité ont un contexte à elles, `AuthDbContext`, avec son propre historique de migrations. La
moitié authentification migre sans la permission de la moitié métier et se retire en supprimant un projet.
Deux contextes sont deux unités de travail : aucune transaction ne couvre donc une écriture d'identité et une
écriture métier ; aucun chemin du code n'en a besoin.

Aucune clé étrangère ne va d'une table métier à un compte. L'`OwnerId` d'un record est une simple colonne
`Guid`, et le propriétaire d'un agrégat est un `UserId` dans un projet qui ne connaît ni EF Core ni aucun
fournisseur d'identité.

Tous les contextes bâtis sur l'unique chaîne de connexion partagent un seul pool Npgsql, borné par
`Database:MaxPoolSize` ; [la référence de configuration](../reference/configuration.md) dit comment le
dimensionner selon le nombre de répliques. Seul `ILeaderLease` tient des connexions hors de ce pool, une par
passage de tâche de fond en cours, comme le dit [tâches de fond](../features/taches-de-fond.md#baux). Le
verrou de quota des fichiers, celui de la limite d'espaces et celui de la limite de documents d'un espace n'ouvrent
aucune connexion à eux : ce sont des verrous de transaction, pris sur la connexion du pool de la transaction qui vérifie
le quota ou la limite et qui insère. La stratégie d'exécution retente cette transaction en entier : une première
tentative fait le commit de tout ce que la requête avait préparé, et une nouvelle tentative part d'un change tracker
vide et de trackers d'agrégats vides (`OwnerQuotaLockTransactionTests`).

Quand l'accusé de réception du commit se perd, la transaction demande à la base ce qu'est devenue la
tentative, dont elle a noté le numéro, par `pg_xact_status`. Validée, le travail n'est pas rejoué : son
résultat est rendu, puis une sauvegarde hors transaction publie ses événements. Annulée, le travail est
retenté. Tant qu'elle est en cours, la transaction attend derrière le verrou puis relit : une attente dépassée
n'est pas ici un refus, puisque l'écriture peut être acquise. Une tentative finie se lit sans verrou, et
n'attend donc pas le porteur suivant. `UnacknowledgedCommitTests` tient ces cas. Si la base ne répond à aucune
de ces questions, ou si la requête est annulée pendant qu'elles se posent, l'appelant reçoit une erreur alors
que l'écriture est peut-être acquise.

## Les lignes ne sont pas les agrégats

L'agrégat d'une feature riche est mappé sur des lignes `…Record` par un mapper, et un tracker retient quels
agrégats une requête a chargés ou ajoutés. L'agrégat ne répond qu'à ses propres règles et la ligne qu'au
schéma ; le prix se paie à un seul endroit, le mapper.

Le tracker tient une seule instance de chaque agrégat pour le scope, et un repository l'interroge avant de
mapper une ligne. Un agrégat déjà suivi est rendu tel quel, avec ce que le scope y a changé et les événements
qu'il a levés, jamais remplacé par une copie fraîche de sa ligne, qu'il soit rencontré par une lecture par
identifiant ou par la lecture d'une liste. Un agrégat que le scope a retiré reste retiré pour le scope : une
lecture par identifiant ne répond rien et la lecture d'une liste l'omet, bien que sa ligne reste dans la table
jusqu'à ce que la sauvegarde la supprime.

La feature n'écrit à la main ni la carte d'identité des agrégats ni leur flush sur les lignes. Son repository
dérive d'`AggregateRepository`, dont `LoadOrTrack` interroge d'abord le tracker et ne mappe une ligne que pour
un agrégat que le scope n'a pas rencontré. Son tracker dérive d'`AggregateTracker`, à qui sont donnés la
colonne de version du record et le `WriteTo` du mapper, et sert le repository et les intercepteurs de
sauvegarde comme une seule instance par scope, par `IAggregateTracker<TAggregate, TRecord>`. À la sauvegarde,
le tracker écrit chaque agrégat vivant sur sa ligne, saute celui que le scope a retiré, et nomme la version à
laquelle l'agrégat a été lu : une écriture concurrente est donc un conflit. `AggregateTrackerFlushTests` tient
ce flush, et `SharedInstanceRegistrationTests` l'instance unique.

`AggregateTracker` sert un agrégat identifié par un `Guid`. Quand l'identifiant de l'agrégat a son propre type, comme
`FolderId`, le tracker dérive de `KeyedAggregateTracker`, à qui est aussi donnée la façon de lire cet identifiant en
`Guid` : la ligne, elle, garde un `Guid`. `KeyedAggregateTrackerTests` le tient.

Le mapper est total dans un sens : tout ce qui est stocké devient donc de l'état du domaine. Sur une ligne
suivie, il écrit les colonnes du domaine et laisse la version et les marques d'audit tranquilles : c'est donc
le diff d'EF lui-même qui décide quoi écrire. Un mapper qui oublie une propriété perd des données sans rien
faire échouer : un test d'aller-retour qui parcourt le type de l'agrégat est donc le garde-fou.

Les lignes enfants sont des entités à clés composites, pas des collections possédées : un tag a pour clé son
propriétaire et sa valeur, un doublon est donc impossible dans la base, et la réconciliation est une
différence d'ensembles.

## Le pipeline de sauvegarde

Trois intercepteurs de `SaveChanges` s'exécutent, dans l'ordre où le contexte les attache :

| Intercepteur | Rôle |
|---|---|
| Flush des agrégats | écrit chaque agrégat suivi sur ses lignes, avant qu'EF calcule son diff |
| Marques d'audit | pose `CreatedAt`, `CreatedBy`, `LastModifiedAt`, `LastModifiedBy` sur ce qui a changé |
| Publication des événements du domaine | collecte les événements des agrégats préparés, et les publie après le commit, celui d'une transaction explicite quand il y en a une |

Ce sont des intercepteurs plutôt que des étapes de l'unité de travail : un `SaveChangesAsync()` isolé écrit les
agrégats et publie donc aussi, tandis que le `SaveChanges()` synchrone est refusé ([ADR
0002](../decisions/0002-les-evenements-apres-le-commit-sans-outbox.md)). Le contexte métier attache les trois par
`UseAggregateFlushing`, `UseAuditStamping` et `UseDomainEventDispatch`. Aucun code sous `src` n'appelle le
`SaveChanges()` synchrone sur aucun contexte, et un test d'architecture le tient. Le contexte d'identité n'en attache
aucun : il n'a ni agrégat ni ligne auditée.

Les événements d'une transaction explicite partent une fois celle-ci validée et libérée : sa connexion retourne au
pool avant que les consommateurs demandent la leur, sans quoi des requêtes simultanées tiendraient chacune une
connexion en en attendant une seconde, jusqu'à épuiser le pool. Une connexion que l'appelant avait ouverte lui-même
reste ouverte, avec sa session. La publication suspend aussi la stratégie d'exécution qui fait tourner la
transaction : une stratégie lancée dans une autre ne retente rien, et un consommateur garde ainsi sa propre nouvelle
tentative sur une panne passagère. `EventsOfAnExplicitTransactionTests` tient les trois.

Les marques notent l'acteur que nomme `IAuditActor` : l'appelant dans une requête, personne dans une tâche de
fond ([Mécanismes partagés](mecanismes-partages.md#appelant-courant-et-acteur-daudit) dit qui répond). Une écriture
sans auteur stocke null, jamais `Guid.Empty`. Une ligne modifiée qui se déclare `IAuthorless` perd son
créateur et ne note personne comme modificateur, quel que soit l'appelant : une ligne anonymisée ne garde
aucun identifiant de son auteur supprimé, même quand ce compte s'est supprimé lui-même dans la même requête.
Une ligne modifiée dont les seuls changements mettent `CreatedBy` ou `LastModifiedBy` à null garde sa marque
de modification : effacer d'une ligne un compte supprimé n'est pas une modification de ce que dit la ligne, et
la marquer remplacerait un auteur par le « personne » du balayage. `AuditingSaveChangesInterceptorTests` tient
les deux règles.

Le balayage des données d'utilisateur orphelines efface un compte supprimé des auteurs de chaque ligne auditée
qu'aucun compte ne possède, par `SharedAuthorErasurePolicy`. Un record compte comme possédé quand le modèle
lui donne une propriété nommée `OwnerId`, le nom qu'emploient toutes les features à propriétaire et le
générateur ; l'`IOwnedAggregate` du domaine marque l'agrégat, pas le record que tient le modèle. Un record qui
garde son propriétaire sous un autre nom est balayé comme partagé : une colonne de propriétaire se nomme donc
`OwnerId`. La politique saute les types possédés et les types sans clé, lit à travers tous les filtres de
requête, et charge les lignes qui nomment le compte par nombre borné à la fois, met à null chaque colonne qui
le porte et sauvegarde chaque lot par l'unité de travail, plutôt que par `ExecuteUpdate`, même générique : la
sauvegarde met la version chargée dans sa clause `WHERE`, si bien qu'un appelant qui a modifié la ligne
entre-temps transforme l'effacement en conflit, ce qui garde les lots déjà sauvegardés et laisse le reste au
passage suivant, et elle fait monter la version, si bien qu'un appelant qui avait chargé la ligne avant ne
peut pas écraser l'effacement sans le voir. `SharedAuthorErasurePolicyTests` tient ces règles, dont la version
qui monte, sur un contexte d'essai dont la base fait monter la version elle-même, et les
`<Feature>AuthorErasureTests` d'un agrégat partagé généré les tiennent contre la base.

## L'unité de travail et la frontière du commit

Le use case possède le commit, et rien d'autre ne peut en faire un. Un repository ou un store prépare ;
`IUnitOfWork.SaveChangesAsync` fait le commit ; EF enveloppe cette unique sauvegarde dans une transaction : ce
que le use case a préparé arrive donc en entier ou pas du tout.

La frontière du commit est une seule sauvegarde d'un seul contexte nommé. Un module qui possède un contexte
enregistre `IContextUnitOfWork<TContext>` pour lui, et le module métier enregistre l'`IUnitOfWork` sans nom
sur le sien. Une frontière non typée pourrait faire le commit des écritures d'un contexte par un autre et
annoncer un succès avec zéro ligne.

Certaines écritures n'appartiennent pas à la requête, et font leur commit sur un contexte à elles : une réservation
d'idempotence doit survivre quoi que fasse le use case qui suit. Les stores d'ASP.NET Core Identity font leur commit
en rendant la main, et émettre, remplacer par rotation ou révoquer un jeton de rafraîchissement fait le commit de
l'unité de travail de la requête, parce qu'un droit accordé doit être durable avant que sa valeur quitte le processus.
La rotation d'un jeton de rafraîchissement est une transaction à lui seul, rejouée en entier sur une panne passagère.

## Supprimer retire les lignes

`DELETE` retire des lignes ; il n'y a pas d'indicateur de suppression. Un indicateur fait porter à chaque
requête un prédicat qu'un seul filtre oublié transforme en fuite de données, et la conservation est l'affaire
d'une piste d'audit. `NoPersistenceRecord_CarriesADeletedFlag` le tient.

Ce qui doit survivre à une suppression s'écrit ailleurs, dans une piste d'audit ou une table d'historique que
les lectures de la feature n'interrogent jamais ; une annulation ou une restauration est une feature avec son
propre état. Des tables temporelles ou des triggers garderaient un historique sans indicateur, liés à un seul
fournisseur et invisibles au code qui raisonne dessus. Un état métier qui cache un record, archivé, annulé ou
terminé, n'est pas une suppression : c'est un état de l'agrégat, nommé pour ce qu'il signifie, et les listes
le filtrent comme elles filtrent tout autre état.

## Concurrence

La version d'une ligne est le `xmin` de PostgreSQL : jamais écrite par ce processus, lue par la même requête
qui lit la valeur, et publiée comme `ETag` de la ressource. Deux appelants qui lisent la même ligne puis
l'écrivent s'écraseraient l'un l'autre, et un verrou tenu entre une lecture et une écriture ne peut pas
couvrir deux requêtes HTTP. La version va donc jusqu'au client, pour qu'il puisse dire sur quel état il a
décidé, et la base a le dernier mot : une écriture met la version qu'elle a chargée dans sa clause `WHERE`, si
bien qu'un écrivain qui perd une course entre son chargement et son commit ne trouve aucune ligne.
`EfUnitOfWork` transforme le conflit d'EF en `ConcurrencyConflictException`, et l'API répond `409`
`concurrency.conflict`. Rien ne le retente : réappliquer une décision prise sur un état qui n'existe plus est
justement la mise à jour perdue que la version empêche.

**La version est celle de la racine.** Un changement qui ne touche que des lignes enfants, un tag par exemple, change
aussi la version : quand un enfant direct est ajouté, modifié, retiré ou déplacé et que la ligne de la racine est restée
intacte, le flush marque son `LastModifiedAt` modifié. La sauvegarde écrit donc la racine, `xmin` bouge, et un second
appelant resté à l'ancienne version est refusé. Un déplacement entre deux racines chargées change la version des deux.
Remplacer les enfants par les mêmes ne change rien. `AggregateTrackerFlushTests` tient la règle, et
`StoredFilePreconditionTests` la tient contre la base pour les tags d'un fichier. Elle ne couvre que les enfants directs,
ceux que la racine porte par une navigation : un petit-enfant ne change pas la version de la racine.

Une mise à jour en masse écrit sans passer par le pipeline de sauvegarde : `ExecuteUpdate` ne met aucune version dans
sa clause `WHERE`, elle écrase donc tout ce dont un autre appelant a fait le commit depuis. `VersionedBulkUpdateTests`
refuse `ExecuteUpdate` et `ExecuteUpdateAsync` sur un record dont la configuration appelle `IsVersion()`, quelle que
soit la base, pour que le code d'une feature passe de l'une à l'autre sans changement ; une table sans version garde
ses mises à jour en masse. Il lit le record que nomme chaque appel et les configurations qui appellent elles-mêmes
`IsVersion()` : il laisse donc passer une mise à jour en masse dont la cible est un paramètre générique laissé ouvert,
et une version fixée par une extension que partagent les configurations.

Une sauvegarde qui enfreint un index unique est transformée de la même façon en `UniquenessConflictException`,
à laquelle répond `409` `uniqueness.conflict`. Un store qui a un message à lui pour une clé donnée (un nom
déjà pris) intercepte la violation d'abord et répond son propre code ; la traduction centrale couvre le reste.

Une sauvegarde rejouée après un commit dont l'accusé de réception s'est perdu rencontre ses propres lignes :
la stratégie d'exécution retente une panne passagère, et ne peut pas distinguer un commit qui n'a jamais eu
lieu d'un commit dont elle n'a pas eu de nouvelles. Une insertion répond alors `uniqueness.conflict`, et une
mise à jour ou une suppression `concurrency.conflict`, bien que l'écriture soit acquise ; un client qui relit
après le `409` la voit. C'est une limite connue, pas un comportement voulu : distinguer les deux demanderait
une ligne écrite par chaque transaction et recherchée en cas de doute, ce qu'une unité de travail générique ne
peut pas se permettre pour un cas si rare. Une opération qui doit savoir porte sa propre vérification, avec le
`verifySucceeded` d'EF, comme le font la rotation du jeton de rafraîchissement et le travail fait sous le
verrou de quota, de la limite d'espaces ou de la limite de documents.
`LostCommitAcknowledgementTests` tient la limite : une correction le change donc en même temps que ce
paragraphe.

Quand l'appelant envoie `If-Match`, le use case le compare à la version qu'il vient de charger, et répond
`412` quand ils diffèrent. [API HTTP](api-http.md#etag-et-if-match) décrit le côté du client. Les mises à
jour perdues sont refusées pour chaque feature versionnée, que le client envoie l'en-tête ou non. Une feature
adhère à cette chaîne à sa génération, et la forme riche y adhère toujours, comme le dit [ajouter une
feature](../guides/ajouter-une-feature.md#la-générer) ; dans une feature qui n'y adhère pas, la dernière
écriture gagne. Un conflit est refusé plutôt que fusionné, ce qui reste juste jusqu'à ce qu'un client ait
besoin de changements fusionnés, comme quand plusieurs personnes modifient un même document à la fois.

La propriété fait partie de la lecture : une requête nomme le propriétaire dans son prédicat, si bien que la ligne
d'un autre utilisateur ne quitte jamais la base et reçoit exactement la même réponse qu'une ligne absente. Une
commande charge un agrégat possédé par son propriétaire et son identifiant ensemble, par le `GetAsync(ownerId, id,
cancellationToken)` de son repository, et répond le même `404` quand rien ne revient ; un agrégat que tient déjà
l'unité de travail est rendu sous le même prédicat. `OwnedAggregateLoadTests` refuse un port qui charge un agrégat
possédé sans le propriétaire. Le contenu d'un espace suit la même idée avec l'espace à la place du propriétaire
([accès aux espaces](acces-aux-espaces.md)).

## Texte et temps

Une recherche par nom met les deux côtés en minuscules et les compare par `LIKE` : ce qu'elle ignore au-delà
de la casse relève donc de la collation propre à la base. Avant la comparaison, `LikePattern.Contains` échappe
les jokers du terme et le caractère d'échappement `\`, pour qu'ils correspondent à la lettre ;
`DatabaseProvider.IsLikeWildcard` nomme les jokers de cette base. Ce sont `%` et `_` ; `[` reste tel quel,
puisque cette base ne promet pas de lire `\[` comme un `[` littéral. Compose initialise le cluster avec
`--locale=C` : la base compare donc le texte octet par octet, un index unique distingue `a` de `A`, et un
accent compte.

**Les titres se comparent dans la base.** La recherche doit trouver « Forêt » pour « foret » (R-SEA-02). La fonction
`library.simplify_title`, créée par la migration `AddSearchTitle`, met un titre en minuscules sous la collation
`pg_c_utf8`, en retire les accents et les caractères invisibles et écrit certaines lettres en lettres simples ; la
colonne calculée `SearchTitle` de `Documents` la garde à jour. [La recherche](../features/recherche/domaine.md#ce-que-la-base-doit-offrir)
dit quels caractères, avec des exemples. PostgreSQL ne recalcule pas une colonne quand sa fonction change : la
migration qui change la fonction doit aussi recalculer la colonne.

L'API reste sans ICU. Simplifier en C# aurait demandé l'image `chiseled-extra`, qui contient ICU et pèse 69 Mio
compressés au lieu de 54, mesurés le 17 décembre 2026, et une tâche pour remplir les documents existants. Le prix de
la base : la règle est écrite en SQL, et ses tests demandent Docker.

Un titre se garde tel qu'il est saisi. Seule la copie qui sert à chercher est simplifiée.

## Décisions

- [0001. Le domaine n'est pas mappé par EF](../decisions/0001-le-domaine-n-est-pas-mappe-par-ef.md)
- [0004. La propriété est dans la requête](../decisions/0004-la-propriete-est-dans-la-requete.md)
