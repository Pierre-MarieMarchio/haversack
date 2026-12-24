---
type: feature
title: "Bibliothèque : domaine"
description: Les objets de la feature bibliothèque, leurs états, les événements et les ports qui la relient aux autres, et ses tables.
---

# Bibliothèque : domaine

Une part est codée : l'agrégat `Folder` avec `Id`, `SpaceId`, `Name`, `Order`, `Origin` et `CreateInitial()`, la table
`Folders` avec les colonnes de ces champs, de l'audit et de la version, la réaction à `SpaceCreated`, la liste des
dossiers d'un espace, et les deux passages qui créent les dossiers manquants et effacent le contenu des espaces
disparus. S'y ajoutent l'agrégat `Document` avec `Id`, `SpaceId`, `FolderId`, `Title`, `Visibility`, dont la seule
valeur est `GM_ONLY`, et `Create(space, folder, title)`, la table `Documents` avec son titre simplifié, `SearchTitle`,
que la base calcule, la création d'un document, dans la limite de documents d'un espace, sa lecture, la liste des
documents d'un dossier par pages et le nombre de documents de chaque dossier. Le contenu est codé pour les blocs `TEXT`
seuls : `ContentFormat`, `ReplaceBlocks`, la grammaire de leurs nœuds, la table `DocumentBlocks`, la lecture, qui les
rend, et la route qui les remplace tous. Le titre se change par `Rename`, avec sa route ; l'App ne le corrige pas encore.
L'App écrit un document et l'enregistre deux secondes après la dernière frappe
et quand on le quitte. Dossiers et documents s'effacent avec les espaces d'un compte supprimé. Le reste, dont les types,
les autres types de bloc, les liens, les tags, la corbeille, l'auteur et `CanBeReadBy`, est prévu : les noms anglais de
cette page fixent le vocabulaire, le code les confirmera. Ce qui est permis ou refusé est dans les [règles](regles.md).

## Le modèle documentaire

Un document a deux couches : des **blocs**, le contenu libre, et des **liens** ordonnés vers d'autres
documents. Le reste est facultatif.

| Élément | Ce que c'est | Ce que ce n'est pas |
|---|---|---|
| Document sans type | Un titre et des blocs. La forme la plus légère | Un document incomplet |
| Type | Une catégorie, avec parfois des propriétés à côté des blocs | Une contrainte sur le contenu |
| Modèle | Un document marqué `isReusable`, dont on part pour en créer un autre | Un lien durable : la copie ne suit pas |
| Tag | Un mot librement posé sur un document | Un dossier, un type, une taxonomie |
| Note | Un document. La note rapide a le type note, une note de session a le type `LIVE_NOTE` | Un objet à part |
| Fiche de PNJ, lieu, faction, objet | Un document, typé ou non | Un objet métier : il n'en faudrait un que pour un comportement propre |

Type et modèle sont indépendants. Un document peut avoir l'un, l'autre, les deux ou aucun.

Quatre façons d'employer le même modèle :

```text
Scénario avec scènes
  SCENARIO « La Crypte Maudite »        blocs : introduction
    1. SCENE « Entrée de la crypte »    blocs : texte
         1. NPC « Le gardien zombie »
         2. LOCATION « Carte de l'entrée »
    2. SCENE « La salle du trône »
    3. SCENE « Le boss final »

Scénario d'un seul tenant
  SCENARIO « One-shot express »         blocs : tout le contenu, aucun lien

Scénario qui en contient d'autres
  SCENARIO « Campagne épique, acte 1 »
    1. SCENARIO « Chapitre 1, la forêt »
    2. SCENARIO « Chapitre 2, la ville »

Scène avec révélations
  SCENE « Entrée de la crypte »         GM_ONLY
    1. REVEAL « Inscription sur la porte »   GM_ONLY, puis PUBLIC au partage
    2. REVEAL « Carte partielle »            GM_ONLY, puis PUBLIC au partage
    3. NPC « Le gardien zombie »             GM_ONLY
```

## Agrégats

Dans la feature, chaque objet a son type d'identifiant : le compilateur refusera un dossier à la place d'un document.
Le dossier a un `FolderId` et le document un `DocumentId`, jamais vides ; leurs lignes et les réponses de l'API portent
des `Guid`. Ce qui vient d'une autre feature reste un `Guid`, car aucune ne référence les types d'une autre.

```mermaid
classDiagram
    class Document {
        <<agrégat>>
        +DocumentId Id
        +Guid SpaceId
        +FolderId FolderId
        +string Title
        +DocumentTypeId? TypeId
        +DocumentProperties? Properties
        +Visibility Visibility
        +DocumentState State
        +TagSet Tags
        +int ContentFormat
        +bool IsReusable
        +DateTimeOffset? TrashedAt
        +UserId? AuthorId
        +Create(space, folder, title, type)$
        +CreateFromTemplate(template, folder, title)$
        +Rename(title)
        +ChangeType(type)
        +SetProperties(properties)
        +ReplaceBlocks(blocks)
        +MoveTo(folder)
        +Link(target, order)
        +Unlink(target)
        +Share()
        +Unshare()
        +SetReusable(reusable)
        +Trash(now)
        +Restore()
        +CanBeReadBy(reader)
    }
    class DocumentBlock {
        <<objet valeur>>
        +BlockType Type
        +BlockContent Content
    }
    class DocumentLink {
        <<objet valeur>>
        +DocumentId TargetId
        +int Order
    }
    class DocumentProperties {
        <<objet valeur>>
        +Create(type, values)$
    }
    class Folder {
        <<agrégat>>
        +FolderId Id
        +Guid SpaceId
        +string Name
        +int? Order
        +FolderOrigin? Origin
        +DocumentTypeId? DefaultTypeId
        +DocumentId? TemplateId
        +Create(space, name, order)$
        +CreateInitial(space, starter)$
        +Rename(name)
        +SetDefaultType(type)
        +SetTemplate(template)
        +ClearTemplate()
        +MoveTo(order)
        +EnsureCanBeDeleted()
    }
    class DocumentType {
        <<référence>>
        +DocumentTypeId Id
        +string Slug
        +string Name
        +PropertiesSchema? Schema
    }
    class FolderOrigin {
        <<énumération>>
        CHARACTERS
        PLAYERS
        SCENARIOS
        NOTES
        UNSORTED
    }
    class Visibility {
        <<énumération>>
        GM_ONLY
        PUBLIC
        PLAYER_PRIVATE
    }
    class DocumentState {
        <<énumération>>
        ACTIVE
        TRASHED
    }
    class BlockType {
        <<énumération>>
        TEXT
        TABLE
        IMAGE
        DIVIDER
    }
    Document "1" *-- "0..*" DocumentBlock : contenu
    Document "1" *-- "0..*" DocumentLink : liens sortants
    Document *-- "0..1" DocumentProperties
    Document "0..*" --> "1" Folder : rangé dans
    Document "0..*" --> "0..1" DocumentType : typé par
    Folder --> "0..1" FolderOrigin
    Folder "0..*" --> "0..1" DocumentType : type par défaut
    Folder "0..*" --> "0..1" Document : modèle
    Document --> Visibility
    Document --> DocumentState
    DocumentBlock --> BlockType
```

Les objets se citent par identifiant. Une règle qui touche plusieurs agrégats vit dans le use case, qui les
enregistre en une fois : supprimer un dossier et ranger ses documents, créer une scène et la lier, vider le
réglage des dossiers quand un modèle est supprimé, ranger un document de l'espace personnel dans une campagne
(R-LIB-37). Ce dernier cas touche deux espaces : il demande l'accès aux deux.

- **`Document`** porte la visibilité, la corbeille, les liens, les tags et le contenu. Un scénario et une
  scène n'ont pas de classe à eux. La place d'un bloc est son rang dans la liste des blocs, et `ReplaceBlocks` la
  remplace en entier, dans la limite de R-LIB-45 et de R-LIB-63.
- **`Folder`** porte le nom, l'ordre, l'origine et les réglages par défaut. L'origine dit de quel dossier de départ il
  s'agit ; un dossier créé par le MJ n'en a pas. `UNSORTED` désigne « Non classés » : c'est lui qui permet à un document
  d'avoir toujours un dossier. Il n'a pas de numéro d'ordre et vient en dernier. Le dossier de rôle `NOTES` est celui
  d'origine `NOTES`. Une seule donnée, pour que le dossier de départ, le repli et le rôle ne puissent pas se
  contredire.
- **Un document n'a pas de slug** : son adresse porte son identifiant seul. Un titre dans une adresse partagée, ou dans
  les journaux d'un serveur, pourrait révéler une intrigue.
- **`AuthorId`** sert à décider qui lit un document `PLAYER_PRIVATE`. Il est distinct de l'audit du template,
  qui dit qui a écrit la ligne. Il est vide quand le compte n'existe plus.

Aucun bloc ne se verrouille : le MVP n'en a pas l'usage.

## Blocs

Le contenu d'un bloc est un arbre de nœuds typés. Il n'a pas de schéma propre, à la différence des
propriétés : seule la liste des nœuds permis est fermée.

| `BlockType` | Ce que le MJ ajoute | Contenu |
|---|---|---|
| `TEXT` | Texte, liste, puis checklist | Paragraphes, titres, listes, texte gras et italique ; puis cases à cocher |
| `TABLE` | Tableau, dans un second temps | Lignes et cellules |
| `IMAGE` | Image | L'identifiant d'un fichier de la feature [fichiers](../fichiers.md), et un texte de remplacement |
| `DIVIDER` | Séparateur | Rien |

La liste de départ des nœuds est paragraphe, titre à deux niveaux, liste à puces, liste numérotée, texte gras et texte
italique. Les cases à cocher et la table viennent ensuite, dans le MVP. Allonger la liste ne casse aucun
document déjà écrit (R-LIB-12).

Le contenu d'un bloc `TEXT` est un tableau de nœuds, sans enveloppe autour, que `TextBlockPolicy` contrôle en entier, dans
l'application : le domaine ne lit pas de JSON. Il n'admet que ce que l'éditeur sait produire :

| Nœud | Ce qu'il porte |
|---|---|
| `paragraph` | Des nœuds `text`, ou rien |
| `heading` | `attrs.level`, 1 ou 2, puis des nœuds `text`, ou rien |
| `bulletList` | Un `listItem` au moins |
| `orderedList` | `attrs.start`, entier à partir de 1, et un `listItem` au moins |
| `listItem` | Un `paragraph`, puis des paragraphes ou des listes, jamais un titre |
| `text` | `text`, jamais vide, et au choix `marks` : `bold` et `italic`, une fois chacune |

Un tableau de nœuds vide, une autre propriété, une clé écrite deux fois et une sixième liste imbriquée sont refusés, comme
un texte que la base ne sait pas garder, U+0000 ou une moitié de paire (`StorableText`). Les exemples acceptés et refusés
sont dans `src/Web/apps/App/src/testing/document-contents.json`, que lisent les tests du serveur et ceux de l'App.

### De l'éditeur aux blocs

Le MJ voit une seule page et ne choisit jamais un bloc pour écrire. L'App découpe cette page à l'enregistrement, et la
recolle à l'ouverture ([décision 1009](../../decisions/1009-un-editeur-tiptap-decoupe-en-blocs.md)).

```text
Titre, paragraphe  →  TEXT
Image              →  IMAGE
Paragraphe, liste  →  TEXT
```

- Le texte qui se suit forme un seul bloc `TEXT`. Chaque élément spécial, comme une image ou un séparateur, a le sien
  (R-LIB-60).
- Un élément spécial est toujours au premier niveau, jamais dans une liste ni un paragraphe : il serait impossible à
  découper.
- Un document vide s'enregistre sans aucun bloc (R-LIB-01), et s'ouvre prêt à écrire.
- Le document porte le numéro de version du format de son contenu, pour qu'un changement de format sache quoi convertir.
- Un bloc n'a pas d'identifiant stable : rien ne pointe vers lui.

**Ajouter un type de bloc** demande quatre choses, et aucune migration de table : une extension de l'éditeur, son
affichage en lecture, le contrôle de son contenu par le serveur, et un test d'aller-retour.

## Types de document

Huit types sont fournis, créés par une migration et les mêmes pour tous les espaces.

| Type | Slug | À l'écran | Propriétés au MVP |
|---|---|---|---|
| `SCENARIO` | `scenario` | Scénario | Résumé, contexte, objectif narratif, statut |
| `SCENE` | `scene` | Scène | Aucune ; l'ordre est porté par le lien |
| `NPC` | `npc` | PNJ | Aucune |
| `LOCATION` | `location` | Lieu | Aucune |
| `NOTE` | `note` | Note | Aucune |
| `PLAYER_CHARACTER` | `player_character` | Personnage joueur | Aucune |
| `LIVE_NOTE` | `live_note` | Note de session | Aucune |
| `REVEAL` | `reveal` | Révélation | Aucune |

Le statut s'appelle `scenarioStatus` : `DRAFT` (brouillon, au départ), `READY` (prêt), `PLAYED` (joué),
`ARCHIVED` (archivé). Il est distinct du statut de l'espace et de celui de la session.

`DocumentProperties` est le seul chemin d'écriture des propriétés : il les vérifie contre le schéma du type.
Une propriété sert à afficher et à filtrer. Ce que le MJ écrit librement va dans les blocs.

Un document sans propriétés se résume donc à son titre et à son type. Au MVP, la vue session ne montre pas le rôle
d'un PNJ sans l'ouvrir, et aucune liste ne filtre les PNJ par faction (R-LIB-38).

## États

```mermaid
stateDiagram-v2
    state "Actif" as Actif {
        state "GM_ONLY, privé MJ" as GmOnly
        state "PUBLIC, visible par les joueurs" as Public
        state "PLAYER_PRIVATE, auteur seul" as PlayerPrivate
        [*] --> GmOnly : création
        GmOnly --> Public : partager
        Public --> GmOnly : retirer le partage
        [*] --> PlayerPrivate : note de joueur, après le MVP
    }
    state "En corbeille" as Corbeille
    [*] --> Actif
    Actif --> Corbeille : supprimer
    Corbeille --> Actif : restaurer avant 30 jours, même visibilité
    Corbeille --> [*] : effacer après 30 jours
    Actif --> [*] : espace effacé, ou PLAYER_PRIVATE d'un compte supprimé
```

La visibilité et la corbeille sont deux dimensions séparées : un document en corbeille garde sa visibilité.
`TRASHED` est un état du domaine, que chaque requête filtre, et non un drapeau de suppression
([supprimer retire les lignes](../../architecture/modele-de-persistance.md#supprimer-retire-les-lignes)). L'effacement,
lui, retire vraiment les lignes.

## Qui peut lire

`ISpaceAccess` rend l'accès de l'appelant dans l'espace. La feature en tire un lecteur : MJ ou joueur, son
compte s'il en a un, et les personnages qui lui sont associés. La décision tient en un tableau :

| Visibilité | MJ | Joueur ou invité |
|---|---|---|
| `PUBLIC` | oui | oui |
| `GM_ONLY` | oui | seulement si c'est la fiche d'un de ses personnages |
| `PLAYER_PRIVATE` | s'il en est l'auteur | s'il en est l'auteur |

Les dossiers n'ont pas de visibilité : seul le MJ les lit (R-LIB-36). Un joueur reçoit des documents, jamais
leur rangement. La réponse d'un document porte `folderId`, qu'un joueur ne devra jamais voir (R-LIB-36).

Cette règle de lecture existe à deux endroits, pour deux usages : un filtre dans la requête SQL, pour ne jamais charger
ce qui est caché, et `Document.CanBeReadBy`, pour un document déjà chargé. Un test compare les deux sur toutes
les combinaisons, pour qu'ils ne divergent pas.

## Ports

Les signatures exactes se fixeront avec le code. Chaque port appartient à la feature qui possède la donnée
([features et ports](../../architecture/modules-et-frontieres.md#les-features-se-rencontrent-par-des-ports-et-des-événements)).

**Demandés**

| Port | Feature | Usage |
|---|---|---|
| `ISpaceAccess` | [espaces](../espaces/domaine.md) | Accès, type d'espace, personnages associés et lecture seule, à chaque use case. Le type sert à refuser un partage dans l'espace personnel (R-LIB-27) |
| Espaces existants | [espaces](../espaces/domaine.md) | Énumérer les espaces et leur type, par petits lots, pour créer les dossiers manquants. Parmi une liste d'identifiants, dire ceux qui existent encore, pour effacer le contenu d'espaces disparus |
| Contenu et effacement d'un fichier | [fichiers](../fichiers.md) | Recevoir une image par l'API, contrôlée pendant l'envoi (R-LIB-53). En faire la version réduite (R-LIB-55). Envoyer l'image d'un document que l'appelant peut lire (R-LIB-42). Énumérer les images et effacer celles qui ne servent plus, avec leur version réduite (R-LIB-43, R-LIB-54). [Ce que la feature fichiers doit apprendre](../fichiers.md#ce-que-haversack-doit-y-ajouter) |
| Place occupée par les fichiers d'un compte | [fichiers](../fichiers.md) | Refuser une image de trop, sans compter les versions réduites (R-SPA-42, R-LIB-55). À ajouter aussi : la feature fichiers compte par catégorie |
| Note d'une session archivée | [sessions](../sessions/domaine.md) | Cette note est-elle rattachée à une session `ARCHIVED` ? Si oui, refuser d'en changer le titre, le texte, le type, les tags, les liens ou le partage, et de la supprimer. Seul son dossier peut changer, pour qu'un dossier reste supprimable. Une note déjà en corbeille à l'archivage se restaure encore pendant 30 jours (R-SES-35) |
| Fiches associées | [espaces](../espaces/domaine.md) | Parmi une liste de fiches, celles qui sont associées à un joueur, membre ou invité. Le MJ les voit marquées « lu par son joueur » (R-LIB-51) |

Un espace archivé n'a besoin d'aucun événement ici : `ISpaceAccess` dit si l'espace est en lecture seule.

La limite de 2 000 documents d'un espace (R-LIB-62) se vérifie à la création, sous un verrou par espace que la
bibliothèque demande à son propre port, `ISpaceDocumentLock` : compter puis enregistrer s'y font ensemble, et deux
créations simultanées ne peuvent pas passer toutes les deux.

La limite de 500 Mo se vérifie au dépôt d'une image, pour le compte propriétaire de l'espace. La feature fichiers
additionne les tailles de ses fichiers et enregistre le nouveau sous un même verrou par compte, comme le font déjà
[ses quotas](../fichiers.md#quotas) : deux dépôts simultanés ne peuvent pas passer ensemble.

L'image acceptée est lisible dès la réponse : l'éditeur l'affiche sans attendre (R-LIB-53). La façon de faire la
version réduite se choisit avec son ticket.

Le navigateur n'envoie jamais une image droit au stockage : `connect-src 'self'` reste tel quel
(`src/Web/apps/App/nginx.conf`). La lire ne demande rien de plus : elle vient de l'adresse de l'application
(R-LIB-42), et `img-src 'self'` suffit.

**Offerts**

| Besoin | Pour | Réponse |
|---|---|---|
| Vérifier une fiche de personnage | espaces, pour associer un personnage à un joueur | Ce document est-il un `PLAYER_CHARACTER` de cet espace, hors corbeille ? |
| Lire les documents visibles parmi une liste | sessions, pour les épinglés | Ceux que ce lecteur voit, avec leur type, sans dire combien manquent. Le type permet de refuser d'épingler une note de session (RB-06-17) |
| Lire tous les documents de l'espace que ce lecteur voit, et ses fiches associées | sessions, pour la vue joueur | Ces documents, sans dire combien manquent |
| Créer ou partager un document | sessions, pour UC-07 et UC-08 | Le document, préparé dans la même transaction que l'épinglage |
| Lister et vérifier les dossiers | sessions, pour la vue du MJ | Les dossiers de l'espace, et les documents de l'un d'eux. Réservé au MJ |
| Vérifier un scénario | sessions, pour en associer un à une session | Ce document est-il un `SCENARIO` de cet espace, hors corbeille ? |
| Documents et dossiers existants | sessions et espaces, pour leur passage de rattrapage | Parmi une liste d'identifiants, ceux qui existent encore, corbeille comprise |
| Chercher par titre, `IDocumentTitleQueries` | recherche | Les documents d'un espace dont le titre contient un texte : les premiers par titre et leur total. Seul le MJ cherche aujourd'hui ; la visibilité entrera dans la requête avec les autres lecteurs |
| Lire tout le contenu d'un espace | espaces, pour l'export (RB-01-16) | Dossiers, documents, blocs et liens, sans les `PLAYER_PRIVATE` d'autrui ni la corbeille. L'export est un ZIP, avec les images jointes (R-LOC-14) |
| Importer le contenu d'un espace local | espaces, pour la [migration](../mode-local/domaine.md#import-dun-espace) | La correspondance entre les identifiants locaux et les nouveaux, ou toutes les raisons du refus |
| Effacer le contenu d'espaces | espaces, à la suppression d'un compte et, à coder, quand sa corbeille arrive à échéance. Le port `ISpaceContentErasure` est commun à toutes les features qui ont du contenu | Les dossiers et les documents sont effacés ; les liens et les fichiers image ne le sont pas encore |
| Effacer les données d'un compte | le passage d'effacement du template, par `IUserDataErasurePolicy` | Les documents `PLAYER_PRIVATE` sont effacés, les autres perdent leur auteur |

## Événements

Un événement part après le commit, en mémoire et au plus une fois
([événements du domaine](../../architecture/domaine-et-resultats.md#événements-du-domaine-après-le-commit)). Seuls
existent ceux que quelqu'un écoute.

**Émis**

| Événement | Quand | Qui réagit |
|---|---|---|
| `DocumentVisibilityChanged` | partage, retrait du partage | sessions : signal aux joueurs connectés ; un retrait compte comme action du MJ (R-SES-32) |
| `DocumentTrashed` | suppression | sessions : signal aux joueurs, document absent des épinglés |
| `DocumentRestored` | restauration | sessions : signal aux joueurs |
| `DocumentsPurged` | effacement définitif | sessions : retire ses références (R-SES-29) ; espaces : retire l'association à un personnage |
| `SharedDocumentChanged` | modification d'un document que des joueurs peuvent lire, fiche associée comprise | sessions : signal aux joueurs concernés |
| `LiveNoteChanged` | écriture ou modification d'une note de type `LIVE_NOTE` | sessions : compte comme action du MJ, si la note est celle d'une session `LIVE` (R-SES-32) |
| `InitialFoldersCreated` | dossiers de départ d'un espace partagé créés | sessions : crée la configuration de la vue avec ces dossiers (RB-06-07) |
| `FolderDeleted` | suppression d'un dossier | sessions : retire le dossier de la configuration de la vue |

Créer un document privé, le lier ou ajouter un dossier n'émet rien : personne n'en a besoin. Une création à la volée
passe par un port, pas par un événement.

**Reçus**

| Événement | De | Réaction | Si l'événement se perd |
|---|---|---|---|
| `SpaceCreated` | espaces | Crée les dossiers de départ, sauf si l'espace a déjà « Non classés » | Le passage de rattrapage crée ceux d'un espace qui n'a pas de « Non classés » |
| `UserAccountDeleted` | comptes | Efface les `PLAYER_PRIVATE` | Le passage d'effacement du template |

Chaque réaction vérifie d'abord ce qui reste à faire : la rejouer ne change rien.

Un import crée l'espace et ses dossiers dans une seule transaction. Quand `SpaceCreated` arrive, l'espace a donc déjà son
« Non classés », et la réaction n'ajoute rien.

**Passages réguliers**, dans [les tâches de fond](../taches-de-fond.md). Deux sont codés : créer les dossiers
manquants, et effacer le contenu des espaces disparus, leurs dossiers et leurs documents. Chacun parcourt tout
à chaque passage, par lots de 500 espaces, sous un bail : ce qui est déjà fait n'est pas refait. Chaque espace à
rattraper ou à effacer a son propre contexte : un échec est journalisé et n'arrête pas les autres. Deux
passages sont à coder : effacer la corbeille de plus de 30 jours, et effacer les images que plus rien ne cite. Ce
dernier note d'abord la date où il trouve une image sans document, puis l'efface s'il la trouve encore ainsi 24 heures
plus tard ; une image citée de nouveau perd cette date (R-LIB-54).

## Flux

### Créer les dossiers d'un espace

```mermaid
sequenceDiagram
    participant S as Feature spaces
    participant L as Réaction de library
    participant DB as Schéma library

    S->>S: Créer l'espace, puis commit
    S--)L: SpaceCreated
    L->>DB: « Non classés » existe-t-il déjà ?
    alt Déjà créé
        L->>L: Ne rien faire
    else Campagne ou one-shot
        L->>DB: Personnages, Joueurs, Scénarios, Notes, Non classés, chacun avec son origine
    else Espace personnel
        L->>DB: Non classés seul
    end
    Note over L,DB: Une seule transaction. Le passage de rattrapage fait de même si l'événement s'est perdu
```

L'espace personnel n'existe pas encore : tout espace reçoit les cinq dossiers, et l'événement ne porte pas son type.

Les dossiers nommés supposent une table de jeu : « Joueurs » n'a pas de sens pour une personne seule.

### Cycle de vie d'un document

```mermaid
sequenceDiagram
    actor MJ
    participant L as Use cases de library
    participant A as Port ISpaceAccess
    participant DB as Schéma library

    Note over MJ: Un petit formulaire demande le titre
    MJ->>L: Créer un document (titre, dossier ?, type ?)
    L->>A: Accès du MJ à l'espace ?
    A-->>L: MJ, espace modifiable
    opt Créé depuis un dossier qui a un modèle (R-LIB-56)
        L->>DB: Lire le modèle
        L->>L: Copier blocs, type, propriétés et liens
    end
    L->>DB: Document GM_ONLY, dossier choisi ou dossier par défaut (R-LIB-03)
    L-->>MJ: Document créé, éditeur ouvert
    MJ->>L: Modifier les blocs, les tags, les liens
    alt Plus de 1 Mio
        L-->>MJ: Refusé, le texte reste à l'écran
    else Taille permise
        L->>DB: Enregistrer, si la version lue est toujours la bonne
    end
    MJ->>L: Supprimer
    L->>DB: État TRASHED, réglage des dossiers vidé si c'était un modèle
    alt Restauré avant 30 jours
        MJ->>L: Restaurer
        L->>DB: État Active, même dossier, même visibilité
    else Après 30 jours
        L->>DB: Le passage de fond efface le document, ses liens et ses images
    end
```

Un document modifié dans deux onglets ne s'écrase pas en silence : la seconde écriture est refusée
([ETag et If-Match](../../architecture/api-http.md#etag-et-if-match)). L'éditeur relit alors la version enregistrée, et
le MJ choisit laquelle garder (R-LIB-48). « Garder ma version » renvoie sa saisie avec l'ETag relu.

Le titre et le texte partagent cette version sans se disputer : après le refus, l'éditeur compare chacun à part. Il n'y
a de choix à faire que si le même a changé des deux côtés ; sinon, ce qui attend repart sous la version relue. Cette
comparaison, le titre à l'écran et le choix sont à coder.

L'éditeur enregistre deux secondes après la dernière frappe, et quand on quitte le document ; le titre part aussi quand
on sort de son champ (R-LIB-49). Hors ligne, la
saisie non envoyée n'est que dans l'onglet : le navigateur avertit avant de le fermer (R-LIB-50).

Enregistrer remplace tous les blocs. La route accepte donc 1 Mio de contenu (R-LIB-45) et 64 Kio d'enveloppe, et non
les 64 Kio [par défaut](../../architecture/pipeline-des-requetes.md#taille-du-corps-et-délais).

### Créer un scénario et ses scènes

```mermaid
sequenceDiagram
    actor MJ
    participant L as Use cases de library
    participant DB as Schéma library

    MJ->>L: Créer un scénario (titre, saisi dans un petit formulaire)
    L->>DB: Document SCENARIO, statut brouillon
    L-->>MJ: Scénario créé, éditeur ouvert
    loop Pour chaque scène
        MJ->>L: Ajouter une scène (titre, place)
        L->>DB: Document SCENE et lien ordonné, en un seul commit
        L-->>MJ: Scène ajoutée
    end
```

### Citer un PNJ depuis une scène

```mermaid
sequenceDiagram
    actor MJ
    participant L as Use case de library
    participant DB as Schéma library

    Note over MJ: Le PNJ existe déjà dans l'espace
    MJ->>L: Lier le PNJ à la scène
    L->>DB: Charger la scène, vérifier le PNJ dans le même espace et hors corbeille
    alt PNJ introuvable dans cet espace
        L-->>MJ: Refusé
    else PNJ trouvé
        L->>DB: Ajouter le lien à sa place
        L-->>MJ: PNJ cité par la scène
    end
```

### Partager un document avec les joueurs

```mermaid
sequenceDiagram
    actor MJ
    participant L as Use case de library
    participant A as Port ISpaceAccess
    participant DB as Schéma library
    participant S as Feature sessions
    actor J as Joueurs connectés

    MJ->>L: Partager le document
    L->>A: Accès du MJ à l'espace ?
    A-->>L: MJ, espace partagé et modifiable
    alt Déjà PUBLIC
        L-->>MJ: Rien à changer, déjà visible
    else GM_ONLY
        L->>DB: Visibilité PUBLIC, puis commit
        L-->>MJ: Document partagé
        L--)S: DocumentVisibilityChanged
        S--)J: Signal sans contenu : la vue a changé
        J->>S: Relire la vue joueur
        S->>L: Documents visibles de ce joueur
        L-->>S: Le document partagé, entre autres
        S-->>J: La vue à jour
    end
    Note over L,J: Le partage dure. Un joueur absent le lira plus tard, sans le signal
```

Retirer le partage suit le même chemin dans l'autre sens. Le signal et ses garanties sont dans
[le temps réel](../../architecture/temps-reel.md).

## Données

Schéma `library`. Ni clé étrangère ni jointure vers une autre feature ou vers un compte : `SpaceId` et
`AuthorId` sont de simples identifiants
([modèle de persistance](../../architecture/modele-de-persistance.md#une-seule-base-un-schéma-par-feature)).

```mermaid
erDiagram
    Folders ||--o{ Documents : "range"
    DocumentTypes |o--o{ Documents : "type"
    DocumentTypes |o--o{ Folders : "type par défaut"
    Documents |o--o{ Folders : "sert de modèle à"
    Documents ||--o{ DocumentBlocks : "contient"
    Documents ||--o{ DocumentLinks : "cite"
    Documents ||--o{ DocumentLinks : "est cité par"
    Documents ||--o{ DocumentTags : "porte"

    Folders {
        uuid Id PK
        uuid SpaceId "sans clé étrangère"
        varchar Name "200"
        int Order "vide pour Non classés"
        varchar Origin "20, vide si créé par le MJ"
        uuid DefaultTypeId FK "nullable"
        uuid TemplateId FK "nullable"
    }
    DocumentTypes {
        uuid Id PK
        varchar Slug UK "50"
        varchar Name "100"
        jsonb PropertiesSchema "nullable"
    }
    Documents {
        uuid Id PK
        uuid SpaceId "sans clé étrangère"
        uuid FolderId FK
        uuid TypeId FK "nullable"
        varchar Title "500"
        text SearchTitle "calculé du titre"
        int ContentFormat "version du format des blocs"
        jsonb Properties "nullable"
        varchar Visibility "GM_ONLY par défaut"
        varchar State "ACTIVE ou TRASHED"
        timestamptz TrashedAt "nullable"
        bool IsReusable
        uuid AuthorId "nullable, sans clé étrangère"
    }
    DocumentBlocks {
        uuid DocumentId PK, FK
        int Order PK "à partir de 0"
        varchar Type "20"
        jsonb Content
    }
    DocumentLinks {
        uuid SourceId PK, FK
        uuid TargetId PK, FK
        int Order
    }
    UncitedImages {
        uuid FileId PK "sans clé étrangère"
        timestamptz Since "première fois vue sans document"
    }
    DocumentTags {
        uuid DocumentId PK, FK
        varchar Value PK "50"
    }
```

La date d'un partage n'est pas gardée. Un futur [historique des
partages](../../../conception/vision/matrice-de-priorites.md#historique-des-partages-uc-08) ne retrouvera donc pas
les partages déjà faits.

`Folders` et `Documents` portent aussi les dates et auteurs d'audit, et la version de la ligne, fournis par le
template.

`SearchTitle` n'a pas d'index : [la recherche](../recherche/domaine.md#ce-que-la-base-doit-offrir) dit pourquoi.

| Index | Sert à |
|---|---|
| `Documents` : `SpaceId`, `FolderId`, date de modification, `Id` | Ouvrir un dossier, le plus récemment modifié d'abord (R-LIB-58), et compter les documents d'un dossier et de l'espace |
| `Documents` : `SpaceId`, `TypeId`, lignes `ACTIVE` | Lister les scénarios ou les fiches de personnage d'un espace |
| `Documents` : `TrashedAt`, lignes `TRASHED` | Vider la corbeille |
| `Documents` : `AuthorId`, lignes `PLAYER_PRIVATE` | Effacer les données d'un compte |
| `DocumentBlocks` : la clé, `DocumentId` et `Order` | Lire un document, et R-LIB-47 |
| `DocumentLinks` : `TargetId` | Effacer les liens vers un document, puis « Référencé par » |
| `Folders` : unique sur `SpaceId`, `Origin` | R-LIB-21 et R-LIB-23 : un seul dossier de chaque origine, même si la réaction et le rattrapage se croisent. Les dossiers sans origine ne sont pas limités |

`Documents` et `Folders` se citent mutuellement, par le dossier et par le modèle. `TemplateId` est donc vidé
avant d'effacer les documents d'un espace, puis ses dossiers.

L'index derrière un champ triable de `Documents` commence par l'espace, et non par un propriétaire : un document
appartient à un espace, pas à un compte.

## Après le MVP

### Instancier un scénario réutilisable

```mermaid
sequenceDiagram
    actor MJ
    participant L as Use case de library
    participant A as Port ISpaceAccess
    participant DB as Schéma library

    MJ->>L: Rejouer ce scénario dans un espace cible
    L->>A: Accès à l'espace personnel et à l'espace cible ?
    break Espace cible archivé, ou scénario non réutilisable
        L-->>MJ: Refusé
    end
    L->>DB: Lire le scénario, ses scènes et les documents liés
    L->>L: Copier, et refaire les liens entre les copies
    L->>DB: Enregistrer toutes les copies en un seul commit
    L-->>MJ: Copie prête dans l'espace cible
    Note over L,DB: L'original reste intact dans l'espace personnel
```

- Les liens internes à la copie mènent aux documents copiés. Ceux qui en sortent sont abandonnés, car un lien
  ne relie jamais deux espaces.
- « Marquer comme réutilisable » est aussi une copie, vers l'espace personnel : un document ne change pas
  d'espace.
- Une copie n'est pas réutilisable à sa naissance. Le MJ peut la marquer ensuite.
- La copie garde `sourceDocumentId`, pour information. Il est vidé quand l'original est effacé.
  Les copies faites au MVP depuis un modèle de dossier ne gardent pas cette origine.
- L'historique s'appuie sur ce qui est noté au moment de la copie : titre de l'original, date, nom de l'espace.
  Il survit à la suppression de l'original, pas à celle de l'espace cible.

Il n'y a pas d'objet « bibliothèque » : la vue « Mes scénarios » liste les documents réutilisables de l'espace
personnel. Un modèle de dossier, lui, est au MVP et reste dans son espace.

### Consulter « Référencé par »

```mermaid
sequenceDiagram
    actor MJ
    participant L as Use case de library
    participant DB as Schéma library

    MJ->>L: Quels documents citent ce PNJ ?
    L->>DB: Liens qui mènent au PNJ, dont la source est visible par l'appelant
    DB-->>L: Documents sources
    L-->>MJ: « Cité par 3 scènes »
```

La liste est calculée à la lecture, jamais enregistrée. Elle ne compte ni ne nomme un document que l'appelant
ne voit pas : sinon, elle révélerait qu'un document `PLAYER_PRIVATE` existe.

### Notes de joueur

Elles ajouteront à `Documents` le personnage rattaché et l'accès invité auteur, en vraies colonnes et non dans
les propriétés, car elles servent à décider d'un droit. L'auteur décide seul de la lecture : le personnage
n'ouvre rien, donc un nouveau joueur du même personnage n'hérite d'aucune note.
