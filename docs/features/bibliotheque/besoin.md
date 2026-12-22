---
type: feature
title: "Bibliothèque : besoin"
description: Ce que le MJ veut faire de ses documents, de ses scénarios et de ses dossiers, étape par étape, et ce qui attend après le MVP.
---

# Bibliothèque : besoin

Seuls les dossiers de départ et leur liste sont codés ([domaine](domaine.md)). Les règles citées sont dans les
[règles](regles.md), les tests dans l'[acceptation](acceptation.md). Le partage vu depuis la séance (UC-08) est dans
la feature sessions ; ses règles de visibilité sont ici.

| Cas d'utilisation | Stories | Rang |
|---|---|---|
| [UC-03](#uc-03--structurer-un-scénario) | US-03-01 à US-03-07 | [Must](../../../conception/vision/matrice-de-priorites.md#uc-03--structurer-un-scénario) |
| [UC-04](#uc-04--gérer-les-documents-dun-espace) | US-04-01 à US-04-05 | [Must](../../../conception/vision/matrice-de-priorites.md#uc-04--gérer-les-documents-dun-espace) |
| [UC-05](#uc-05--organiser-par-dossiers), dossiers libres | US-05-01, US-05-02, US-05-04, US-05-05 | [Must](../../../conception/vision/matrice-de-priorites.md#uc-05-base--organiser-le-contenu-en-dossiers-must-have) |
| UC-05, types proposés et modèles de dossier | US-05-03 | [Should](../../../conception/vision/matrice-de-priorites.md#uc-05-riche--dossiers-et-types-de-document-élaborés-should-have) |
| [UC-13](#uc-13--utiliser-un-scénario-réutilisable) | US-13-01 à US-13-03 | Should, [hors première livraison](../../../conception/vision/matrice-de-priorites.md#uc-13--utiliser-un-scénario-réutilisable) |

## Ce que chacun attend

| Persona | Attente | Ce qui le gêne |
|---|---|---|
| Émilie | Capturer en deux gestes, écrire d'un seul tenant, ranger après | Toute étape ou structure imposée |
| Antoine | Scènes, PNJ détaillés, liens, dossiers par thème, modèles | Pas de lien, pas d'ordre gardé |
| Nadia | Préparer vite, retrouver ses documents après six semaines | Configurer, chercher longtemps |
| Thomas | Renommer et réorganiser selon son système de jeu | Une structure qu'il ne peut pas changer |
| Sonia | Des scénarios autonomes, rejouables | Un scénario lié à une seule campagne |
| Rémi | Un usage partiel et léger | Reconstruire toute sa campagne |

## UC-03 — Structurer un scénario

**But** : préparer un scénario utilisable en séance, en gardant la liberté d'improviser.

**Acteur** : le MJ. **Préconditions** : un espace existe, campagne, one-shot ou espace personnel, et le MJ
peut y écrire.

**Scénario nominal**

1. Le MJ ouvre un espace, puis le dossier Scénarios. Un espace personnel n'en a pas au départ : le MJ peut
   le créer.
2. Il choisit « Créer un scénario » et saisit un titre dans un petit formulaire. L'éditeur s'ouvre.
3. Il complète, s'il le veut, le résumé, le contexte, l'objectif narratif et le statut.
4. Il ajoute des scènes. Chaque scène est un document lié au scénario, à une place donnée.
5. Dans une scène, il écrit la description, l'objectif et ce qu'il garde en privé MJ. Il lie des PNJ, des lieux ou des
   objets.
6. Il prépare ce qu'il révélera aux joueurs avec « Ajouter une révélation » : un document à part, lié à la
   scène, privé jusqu'au partage.
7. Le scénario est enregistré. Il se retrouve dans son dossier (R-LIB-41) et peut servir dans une session.

**Alternatives**

- **A1, sans scène** : le MJ écrit tout dans les blocs du scénario. Il pourra ajouter des scènes plus tard,
  sans rien perdre.
- **A2, lier l'existant** : le MJ lie au scénario ou à une scène un document déjà présent dans l'espace. Lier
  une scène existante la partage entre plusieurs scénarios.
- **A3, créer depuis le scénario** : le document créé est lié aussitôt au scénario ou à la scène en cours, et le MJ
  reste dans son scénario (R-LIB-44). Une note va dans le dossier de rôle `NOTES` (R-LIB-57).
- **A4, improviser** : un titre et quelques blocs suffisent, juste avant ou pendant une séance.

**Exceptions**

- **E1, titre manquant** : la création est refusée, avec un message sur le champ.
- **E2, réseau coupé ou échec d'enregistrement** : la saisie est gardée et envoyée au retour du réseau
  ([NFR-OFF-05](../../reference/exigences.md#nfr-off-05--perte-de-réseau-pendant-la-préparation-en-ligne)).

**Résultat** : un document de type scénario, dans un dossier de l'espace, avec ses scènes et ses documents
liés.

### Les stories d'UC-03

```mermaid
flowchart LR
    US0301["US-03-01<br/>Créer un scénario"]
    US0302["US-03-02<br/>Ajouter des scènes"]
    US0303["US-03-03<br/>Scénario libre"]
    US0304["US-03-04<br/>Privé et partageable"]
    US0305["US-03-05<br/>Lier des documents"]
    US0306["US-03-06<br/>Statut"]
    US0307["US-03-07<br/>Créer depuis l'éditeur"]
    UC04["UC-04<br/>Documents"]
    UC05["UC-05<br/>Dossiers"]
    US0301 --> US0302
    US0301 --> US0303
    US0301 --> US0304
    US0302 --> US0305
    UC04 --> US0305
    UC05 --> US0305
    UC04 --> US0307
    US0301 --> US0306
```

### Le parcours d'UC-03

```mermaid
journey
    title Structurer un scénario
    section Création
        Ouvrir l'espace: 5: Émilie, Antoine, Nadia
        Accéder à la section Scénarios: 5: Émilie, Antoine, Nadia
        Créer un scénario: 5: Émilie, Antoine, Nadia
        Renseigner le titre: 5: Émilie, Antoine, Nadia
    section Structure
        Rester sans scène: 5: Émilie, Nadia
        Ajouter une première scène: 2: Émilie
        Ajouter une première scène: 5: Antoine
        Ajouter une première scène: 3: Nadia
        Ordonner les scènes: 2: Émilie
        Ordonner les scènes: 5: Antoine
        Ordonner les scènes: 3: Nadia
    section Contenu
        Écrire le contenu des blocs: 5: Émilie, Nadia
        Écrire le contenu des blocs: 4: Antoine
        Lier des PNJ et lieux existants: 3: Émilie
        Lier des PNJ et lieux existants: 5: Antoine
        Lier des PNJ et lieux existants: 2: Nadia
        Définir la visibilité: 3: Émilie, Nadia
        Définir la visibilité: 4: Antoine
    section Sauvegarde
        Définir un statut: 2: Émilie
        Définir un statut: 4: Antoine
        Définir un statut: 3: Nadia
        Enregistrer: 5: Émilie, Antoine, Nadia
        Retrouver le scénario: 5: Émilie, Antoine, Nadia
```

```mermaid
flowchart TD
    A["Le MJ ouvre son espace"] --> B["Section Scénarios"]
    B --> C["Créer un scénario"]
    C --> D["Saisit le titre dans un petit formulaire<br/>seul champ obligatoire"]
    D --> ED["L'éditeur s'ouvre"]
    ED --> E{"Façon de travailler"}
    E -->|"D'un seul tenant"| F["Rédige dans les blocs"]
    E -->|"Structurée"| G["Ajoute une scène<br/>document SCENE et lien"]
    G --> H["Rédige la scène"]
    H --> I{"Liens ?"}
    I -->|"Document existant"| J["Le lie"]
    I -->|"Nouveau document"| K["Le crée depuis l'éditeur"]
    I -->|"Non"| L["Étape suivante"]
    J --> L
    K --> L
    F --> M{"À révéler aux joueurs ?"}
    L --> M
    M -->|"Oui"| N["Ajoute une révélation<br/>document lié, privé jusqu'au partage"]
    M -->|"Non"| P
    N --> P["Choisit le statut<br/>brouillon par défaut"]
    P --> Q["Enregistre"]
    Q --> R["Scénario disponible dans l'espace"]
```

| Friction | Réponse |
|---|---|
| Un formulaire trop long au départ | Un titre suffit, tout le reste vient après |
| Les scènes semblent obligatoires | Rédaction libre par défaut, scènes en option |
| L'ordre des scènes est flou | Numéro visible et déplacement explicite, au clavier aussi |
| Chercher le document à lier est lent | Recherche par titre dans l'espace |
| « Deux documents liés » n'est pas évident | « Ajouter une révélation » crée et lie le document tout seul |
| Le statut paraît superflu | « Brouillon » par défaut, modifiable à tout moment |
| La liste des scénarios est longue | Le plus récemment modifié d'abord (R-LIB-58), et un filtre par statut dans un dossier prévu pour les scénarios (R-LIB-52) |

Le parcours réussit quand le MJ atteint l'éditeur avec un titre enregistré, écrit un premier bloc, puis,
s'il le veut, ajoute une scène et un premier lien.

## UC-04 — Gérer les documents d'un espace

**But** : créer, modifier, relier, ranger, retrouver et partager des documents, avec aussi peu de structure
que le MJ le souhaite.

**Acteur** : le MJ. Les joueurs lisent ce qui est partagé. **Préconditions** : un espace existe et le MJ y a
accès.

**Scénario nominal**

1. Le MJ ouvre un espace, puis la bibliothèque ou un dossier.
2. Il choisit « Nouveau document » ou « Note rapide ».
3. Il saisit un titre dans un petit formulaire, puis l'éditeur s'ouvre. Le type, les propriétés du type, les tags
   et la visibilité sont facultatifs. Le document naît privé ; le partager est un geste de plus.
4. Il ajoute des blocs : texte, liste, image, séparateur, puis checklist et tableau
   ([ce qui vient en premier](domaine.md#blocs)).
5. Il lie le document à d'autres documents de l'espace.
6. Le document est enregistré. On le retrouve par son dossier, la recherche et ses liens.

**Alternatives**

- **A1, note rapide** : le MJ n'a rien à remplir, pas même un titre. L'interface pose la date comme titre, par
  exemple « Note — 15 mai 2026 21:34 », et le type note (R-LIB-07). La note est un document comme un autre, rangé dans
  le dossier Notes (R-LIB-08).
- **A2, document typé** : choisir un type affiche ses propriétés, sans bloquer l'écriture libre.
- **A3, depuis un modèle** : un document créé depuis un dossier qui a un modèle part d'une copie indépendante, et en
  prend le type (R-LIB-56).
- **A4, changer la visibilité** : le MJ partage le document avec les joueurs, ou retire ce partage.
- **A5, pendant une session** : un document se consulte et s'épingle dans la vue session. C'est l'affaire de
  la feature sessions.
- **A6, à la volée** : un document créé depuis la vue session est un document ordinaire. Le geste est décrit
  par UC-07, dans la feature sessions.
- **A7, supprimer et restaurer** : un document supprimé part à la corbeille. Le MJ peut le restaurer pendant
  30 jours ; il est ensuite effacé. S'il est lié à un autre document, le MJ le voit aussi depuis ce lien (R-LIB-20).

**Exceptions**

- **E1, titre vide** : la création est refusée. Un titre sans aucun bloc est un brouillon valide.
- **E2, accès refusé** : un joueur qui demande un document qu'il ne voit pas reçoit la même réponse que pour
  un document qui n'existe pas.
- **E3, réseau coupé** : comme UC-03 E2.
- **E4, document trop lourd** : l'enregistrement est refusé, et le texte reste à l'écran (R-LIB-45).
- **E5, image refusée** : trop lourde, d'un format non permis ou sans place, elle est refusée aussitôt et
  n'est pas gardée (R-LIB-53).

**Résultat** : un document enregistré, dans un seul dossier, avec sa visibilité.

### Les stories d'UC-04

```mermaid
flowchart LR
    US0401["US-04-01<br/>Créer, modifier, supprimer"]
    US0402["US-04-02<br/>Note rapide"]
    US0403["US-04-03<br/>Visibilité"]
    US0404["US-04-04<br/>Tags"]
    US0405["US-04-05<br/>Lier des documents"]
    UC03["UC-03<br/>Scénario"]
    UC05["UC-05<br/>Dossiers"]
    UC14["UC-14<br/>Recherche"]
    US0401 --> US0402
    US0401 --> US0403
    US0401 --> US0404
    US0401 --> US0405
    US0404 -.->|"après le MVP"| UC14
    US0405 --> UC03
    US0401 --> UC05
    UC05 --> US0405
```

### Le parcours d'UC-04

```mermaid
journey
    title Gérer les documents d'un espace
    section Création
        Ouvrir l'espace: 5: Émilie, Antoine, Nadia
        Accéder à la bibliothèque ou à un dossier: 5: Émilie, Antoine, Nadia
        Note rapide sans formulaire: 5: Émilie
        Note rapide sans formulaire: 2: Antoine
        Note rapide sans formulaire: 3: Nadia
        Création complète titre et type: 2: Émilie
        Création complète titre et type: 5: Antoine
        Création complète titre et type: 3: Nadia
    section Configuration
        Choisir un type de document: 2: Émilie, Nadia
        Choisir un type de document: 5: Antoine
        Ajouter des blocs libres: 5: Émilie, Nadia
        Ajouter des blocs libres: 4: Antoine
        Renseigner des propriétés: 1: Émilie, Nadia
        Renseigner des propriétés: 5: Antoine
        Ajouter des tags: 2: Émilie, Nadia
        Ajouter des tags: 4: Antoine
        Lier des documents existants: 2: Émilie, Nadia
        Lier des documents existants: 5: Antoine
    section Visibilité
        Laisser privé par défaut: 5: Émilie, Nadia
        Laisser privé par défaut: 4: Antoine
        Rendre visible par les joueurs: 3: Émilie, Nadia
        Rendre visible par les joueurs: 4: Antoine
    section Retrouver
        Rechercher par titre: 3: Émilie
        Rechercher par titre: 4: Antoine
        Rechercher par titre: 2: Nadia
        Naviguer depuis un lien: 2: Émilie, Nadia
        Naviguer depuis un lien: 5: Antoine
        Retrouver après longue absence: 3: Émilie, Antoine
        Retrouver après longue absence: 2: Nadia
```

```mermaid
flowchart TD
    A["Le MJ ouvre son espace"] --> B["Bibliothèque ou dossier"]
    B --> C{"Mode de création"}
    C -->|"Note rapide"| D["Titre : la date<br/>type note"]
    C -->|"Création complète"| E["Saisit un titre<br/>dans un petit formulaire"]
    E --> ED["L'éditeur s'ouvre"]
    ED --> MD{"Dossier avec modèle ?"}
    MD -->|"Oui"| TP["Copie indépendante du modèle"]
    TP --> F["Rédige les blocs"]
    D --> F
    MD -->|"Non"| G{"Type choisi ?"}
    G -->|"Oui"| G3["Remplit les propriétés<br/>facultatives"]
    G -->|"Non"| F
    G3 --> F
    F --> H{"Compléments facultatifs"}
    H -->|"Tags"| I["Ajoute des tags"]
    H -->|"Liens"| J["Lie des documents existants"]
    H -->|"Aucun"| L{"Visibilité"}
    I --> L
    J --> L
    L -->|"Privé, par défaut"| M["Enregistre"]
    L -->|"Visible par les joueurs"| N["Partage"]
    N --> M
    M --> O["Retrouvable par dossier,<br/>recherche et liens"]
    O --> P{"Plus tard"}
    P -->|"Modifier"| Q["Titre, blocs, type"]
    P -->|"Visibilité"| R["Partage ou retrait"]
    P -->|"Retrouver"| T["Recherche par titre"]
    P -->|"Suppression"| U["Corbeille, 30 jours"]
```

| Friction | Réponse |
|---|---|
| Créer une note demande trop d'étapes | Un bouton « Note rapide » à part, l'éditeur s'ouvre aussitôt |
| Les types sont obscurs | Une icône et une courte description, l'option sans type toujours visible |
| Propriétés et contenu se confondent | Propriétés repliées à côté, contenu toujours au centre |
| Le MJ oublie qu'un document est privé | La visibilité se lit d'un coup d'œil sur le document, et sur chaque ligne de la liste d'un espace partagé (R-LIB-51) |
| La crainte de perdre son travail | Enregistrement automatique, état affiché |
| Retrouver un document après une longue absence | Le plus récemment modifié d'abord (R-LIB-58). La recherche par titre, avec son filtre par type |

## UC-05 — Organiser par dossiers

**But** : ranger son contenu selon sa propre logique, et rendre la création dans un dossier tout de suite
productive.

**Acteur** : le MJ. **Préconditions** : un espace existe et le MJ peut y écrire.

**Créer un dossier**

1. Le MJ choisit « Nouveau dossier » dans la navigation de l'espace.
2. Il saisit un nom et, s'il le veut, un type et un modèle par défaut.
3. Le dossier apparaît en fin de liste. Il est prêt à recevoir des documents.

**Associer un modèle à un dossier**

1. Le MJ ouvre les réglages du dossier.
2. Il choisit, change ou retire le modèle, parmi les documents de l'espace marqués comme modèles.
3. Tout document créé ensuite depuis ce dossier part d'une copie du modèle (R-LIB-56). Les documents déjà présents ne
   changent pas.

**Déplacer des documents**

1. Le MJ sélectionne un ou plusieurs documents.
2. Il choisit « Déplacer vers… » et le dossier cible. Le contenu ne change pas.

**Alternatives**

- **A1** : renommer un dossier, y compris un dossier de départ ou « Non classés ».
- **A2** : changer l'ordre des dossiers, par leur numéro.
- **A3** : créer un document depuis un dossier. Il y est rangé et part du modèle du dossier, s'il y en a un.
- **A4** : un document sans dossier choisi va dans son dossier par défaut (R-LIB-03).
- **A5** : sans modèle, le document est créé vide.
- **A6** : à la création d'une campagne ou d'un one-shot, quatre dossiers de départ existent : Personnages,
  Joueurs, Scénarios et Notes. Un espace personnel n'a que « Non classés ».

**Exceptions**

- **E1, nom vide** : la création ou le renommage est refusé.
- **E2, dossier non vide** : le MJ choisit où vont les documents, un autre dossier ou « Non classés ». Sans
  choix, rien n'est supprimé.
- **E3, dossier de départ** : il se supprime comme un autre.
- **E4, modèle supprimé** : le dossier perd son modèle, sans erreur. Les copies déjà faites restent.

**Résultat** : une arborescence à un seul niveau, propre à l'espace, où chaque document est dans un seul
dossier.

### Les stories d'UC-05

```mermaid
flowchart LR
    US0501["US-05-01<br/>Créer un dossier"]
    US0502["US-05-02<br/>Renommer"]
    US0503["US-05-03<br/>Associer un modèle"]
    US0504["US-05-04<br/>Supprimer"]
    US0505["US-05-05<br/>Réordonner"]
    UC04["UC-04<br/>Documents"]
    UC04 --> US0501
    US0501 --> US0502
    US0501 --> US0503
    US0501 --> US0504
    US0501 --> US0505
    UC04 -->|"un document marqué comme modèle"| US0503
```

Vue d'ensemble de toutes les actions :

```mermaid
flowchart TD
    A["Espace partagé créé"] --> B["Personnages, Joueurs, Scénarios, Notes<br/>et Non classés"]
    B --> C{"Action du MJ"}
    C -->|"Créer"| D["Saisit un nom<br/>type et modèle facultatifs"]
    D --> F["Dossier dans la navigation"]
    C -->|"Renommer"| G["Saisit un nouveau nom"]
    C -->|"Associer un modèle"| I["Choisit un document<br/>marqué comme modèle"]
    I --> J["Modèle associé au dossier"]
    C -->|"Supprimer"| K{"Dossier vide ?"}
    K -->|"Oui"| L["Dossier supprimé"]
    K -->|"Non"| M["Choisit un dossier cible<br/>ou Non classés"]
    M --> L
    C -->|"Réordonner"| N["Change les numéros d'ordre"]
    C -->|"Déplacer"| P["Choisit des documents<br/>et un dossier cible"]
    F --> R["Crée un document dans ce dossier<br/>en donnant son titre"]
    R --> S{"Modèle par défaut ?"}
    S -->|"Oui"| T["Copie indépendante du modèle"]
    S -->|"Non"| U["Document vide"]
```

### Le parcours d'UC-05

```mermaid
journey
    title Organiser le contenu en dossiers
    section Configuration initiale
        Découvrir les dossiers de départ: 5: Antoine, Nadia
        Découvrir les dossiers de départ: 3: Thomas
        Renommer un dossier de départ: 4: Antoine
        Renommer un dossier de départ: 1: Nadia
        Renommer un dossier de départ: 5: Thomas
        Supprimer un dossier inutile: 3: Antoine
        Supprimer un dossier inutile: 1: Nadia
        Supprimer un dossier inutile: 4: Thomas
    section Personnalisation
        Créer un dossier thématique: 5: Antoine
        Créer un dossier thématique: 1: Nadia
        Créer un dossier thématique: 4: Thomas
        Associer un modèle à un dossier: 5: Antoine
        Associer un modèle à un dossier: 1: Nadia
        Associer un modèle à un dossier: 2: Thomas
        Réordonner les dossiers: 4: Antoine
        Réordonner les dossiers: 1: Nadia
        Réordonner les dossiers: 3: Thomas
    section Organisation courante
        Créer dans un dossier avec modèle: 5: Antoine
        Créer dans un dossier avec modèle: 3: Nadia, Thomas
        Déplacer un document: 4: Antoine
        Déplacer un document: 3: Nadia, Thomas
        Retrouver un document au bon endroit: 4: Antoine, Nadia, Thomas
```

Les mêmes actions, selon le profil du MJ :

| MJ | Ce qu'il fait des dossiers |
|---|---|
| Antoine | Crée Factions, Lieux et Indices, associe un modèle à chacun, les ordonne, puis crée ses documents depuis les modèles |
| Nadia | Garde les dossiers de départ, crée sans rien configurer, puis déplace ce qui est mal placé |
| Thomas | Renomme Personnages en Factions et Notes en Rumeurs, puis supprime Joueurs et Scénarios |

| Friction | Réponse |
|---|---|
| Renommer est introuvable | « Renommer » est dans le menu du dossier |
| Aucun modèle à choisir | Un message qui explique comment marquer un document comme modèle |
| Le modèle s'applique sans qu'on le sache | Le signaler à l'ouverture de l'éditeur |
| Déplacer un par un est long | Sélection de plusieurs documents |
| La peur de perdre des documents | Un dialogue qui donne leur nombre et leur destination |
| « Non classés » surgit sans prévenir | Il n'apparaît que s'il contient quelque chose, ou s'il est le seul dossier (R-LIB-22) |

## Après le MVP

Le rang de chaque élément est dans la [matrice](../../../conception/vision/matrice-de-priorites.md).

| Élément | Pourquoi plus tard |
|---|---|
| « Référencé par », US-04-06 et CR-UC04-18, avec sa variante pour un PNJ ou une scène, CR-UC03-16 : « en tant que MJ, je veux voir quels documents citent celui que je lis, afin de retrouver son contexte » ; depuis un document, voir ceux qui le citent et les ouvrir ; section vide sans erreur si personne ne le cite | Arrive avec les [relations entre documents, UC-F06](../../../conception/vision/exclusions.md#uc-f06--relations-et-règles-entre-documents-typés) |
| Créer un scénario réutilisable directement dans l'espace personnel, [UC-F07](../../../conception/vision/exclusions.md) | Suit le rang d'UC-13 |
| Graphe visuel des liens | S'appuie sur « Référencé par » |
| Types personnalisés. Leur validation sera souple : un type défini par le MJ ne bloque pas une valeur inattendue | [Could](../../../conception/vision/matrice-de-priorites.md#types-de-document-personnalisés) |
| Filtrer et chercher par tag, proposer les tags déjà employés | UC-14 A3 |
| Partager avec un seul joueur ou personnage | Le partage au groupe doit d'abord faire ses preuves. À revoir si des tables butent sur les secrets entre joueurs |
| Historique des partages | [Could](../../../conception/vision/matrice-de-priorites.md#historique-des-partages-uc-08) |
| Visibilité par bloc | Deux documents liés répondent au besoin |
| Notes écrites par un joueur | [Could](../../../conception/vision/matrice-de-priorites.md#notes-personnelles-joueur) |
| Sous-dossiers, glisser-déposer des dossiers | Un niveau et un numéro d'ordre suffisent |
| Dupliquer un scénario | Besoin non exprimé dans UC-03 |
| Proposer les documents récents au moment de lier | La recherche par titre existe déjà pour lier |
| Proposer les documents de même titre avant de créer | Deux titres identiques sont permis (R-LIB-59) |

### UC-13 — Utiliser un scénario réutilisable

Tout ce cas d'utilisation attend. Au MVP, un one-shot se crée comme une campagne (UC-02).

**But** : écrire un scénario une fois et le rejouer avec d'autres groupes, sans toucher à l'original. Sonia a
quinze scénarios et joue trois à cinq parties par mois ; Antoine réutilise des structures entre trois
campagnes.

**Acteur** : le MJ. **Préconditions** : son espace personnel existe et contient un scénario marqué
réutilisable.

La bibliothèque personnelle n'est pas un objet : c'est la vue des scénarios réutilisables de l'espace
personnel.

**Scénario nominal**

1. Le MJ ouvre « Mes scénarios » et choisit « Rejouer ».
2. Il choisit « One-shot ce soir », qui crée un one-shot, ou « Ajouter à une campagne » existante.
3. Haversack copie le scénario, ses scènes et les documents liés dans l'espace cible. L'original ne change
   pas.
4. Le MJ adapte la copie et lance la session.

**Alternatives**

- **A1, marquer un scénario** : « Marquer comme réutilisable », depuis un espace partagé, en copie une version
  dans l'espace personnel. L'original reste en place.
- **A2, historique** : le MJ voit les parties passées d'un scénario, avec la date, l'espace et ses notes, et
  relit chaque copie en lecture seule.
- **A3, one-shot léger** : un nom et un scénario, en moins de 30 secondes. Après la séance, le MJ archive
  l'espace lui-même.

**Exceptions**

- **E1, copie interrompue** : rien n'est créé, le MJ peut recommencer.
- **E2, original supprimé** : les copies restent complètes. L'historique affiche le titre gardé à la copie,
  suivi de « (source supprimée) ».
- **E3, espace cible archivé** : la copie est refusée. Le MJ choisit un espace actif ou crée un one-shot.

**Résultat** : une copie autonome dans l'espace cible, un original intact, une ligne d'historique.

- **US-13-01** : en tant que MJ, je veux marquer un scénario comme réutilisable, afin de le garder dans mon espace personnel
  et d'en tirer des copies sans toucher à l'original.
- **US-13-02** : en tant que MJ, je veux créer une copie d'un scénario là où je le choisis, afin de le rejouer avec un
  nouveau groupe sans modifier la source.
- **US-13-03** : en tant que MJ, je veux voir les parties passées d'un scénario, afin de me souvenir de ce qui s'est passé
  et de ne pas resservir les mêmes variantes au même groupe.

| Story | Recette à écrire |
|---|---|
| US-13-01 — Marquer un scénario comme réutilisable | CR-UC13-01 nominal, CR-UC13-02 déjà dans la bibliothèque, CR-UC13-03 invisible aux autres comptes (CR-TRANS-18) |
| US-13-02 — Rejouer un scénario | CR-UC13-04 en one-shot, CR-UC13-05 dans une campagne, CR-UC13-06 la copie ne change pas l'original, CR-UC13-07 archivage manuel |
| US-13-03 — Consulter l'historique des parties | CR-UC13-08 nominal, CR-UC13-09 lecture seule, CR-UC13-10 historique vide |

| Règle | Énoncé, à reprendre avec le cas d'utilisation |
|---|---|
| RB-13-01 | Une copie ne permet pas de modifier le scénario original |
| RB-13-02 | La bibliothèque est propre au compte, sans partage entre MJ |
| RB-13-03 | Un même scénario ne s'y ajoute pas deux fois |
| RB-13-04 | Rejouer copie le scénario, ses scènes et les documents liés |
| RB-13-05 | L'original reste intact après toute copie |
| RB-13-06 | Une copie est toujours dans une campagne ou un one-shot |
| RB-13-07 | Modifier une copie ne change pas l'original |
| RB-13-08 | Après la séance, la session est `CLOSED` et le one-shot reste actif. Le MJ l'archive lui-même |
| RB-13-09 | L'historique est propre au MJ, depuis son espace personnel |
| RB-13-10 | Une copie passée se lit sans se modifier depuis l'historique |
| RB-13-11 | Une ligne d'historique donne la date, l'espace et les notes du MJ |

```mermaid
flowchart LR
    US1301["US-13-01<br/>Marquer comme réutilisable"]
    US1302["US-13-02<br/>Rejouer un scénario"]
    US1303["US-13-03<br/>Consulter l'historique"]
    UC02["UC-02<br/>One-shot, A1"]
    UC03["UC-03<br/>Structurer un scénario"]
    UC06["UC-06<br/>Vue session"]
    UC03 --> US1301
    US1301 --> US1302
    US1302 --> US1303
    UC02 --> US1302
    US1302 --> UC06
```

```mermaid
journey
    title Rejouer un scénario
    section Sonia rejoue ce soir
        Ouvrir le tableau de bord: 5: Sonia
        Accéder à la bibliothèque: 4: Sonia
        Trouver le scénario: 5: Sonia
        Choisir One-shot ce soir: 5: Sonia
        Saisir un nom: 4: Sonia
        Accéder à la copie: 5: Sonia
        Lancer la session: 5: Sonia
    section Sonia marque un scénario
        Ouvrir un scénario: 4: Sonia
        Marquer comme réutilisable: 4: Sonia
        Confirmer: 4: Sonia
        Le retrouver dans la bibliothèque: 5: Sonia
    section Sonia relit ses parties
        Ouvrir la fiche du scénario: 4: Sonia
        Voir les parties passées: 4: Sonia
        Lire les notes d'une partie: 4: Sonia
        Choisir une variante: 5: Sonia
    section Antoine réutilise un module
        Ouvrir la bibliothèque: 4: Antoine
        Choisir Rejouer: 4: Antoine
        Choisir une campagne: 4: Antoine
        Obtenir la copie: 5: Antoine
        Adapter noms et variantes: 4: Antoine
```

```mermaid
flowchart TD
    T["Tableau de bord"] --> Lib["Mes scénarios<br/>dans l'espace personnel"]
    T --> Esp["Scénario d'un espace"]
    Esp --> Marq["US-13-01<br/>Marquer comme réutilisable<br/>copie dans l'espace personnel"]
    Marq --> Lib
    Lib --> Act{"Action"}
    Act --> Hist["US-13-03<br/>Historique des parties<br/>lecture seule"]
    Act --> Rej["US-13-02<br/>Rejouer"]
    Rej --> Cible{"Espace cible"}
    Cible -->|"One-shot ce soir"| Cree["Crée un one-shot<br/>nom seul, en moins de 30 s"]
    Cible -->|"Espace archivé"| Refus["Refusé : choisir un espace actif<br/>ou créer un one-shot"]
    Cible -->|"Campagne"| Camp["Choisit une campagne"]
    Cree --> Copie["Copie du scénario, des scènes<br/>et des documents liés"]
    Camp --> Copie
    Copie --> Adapt["Le MJ adapte la copie<br/>l'original ne change pas"]
    Adapt --> Lance["Lance la session"]
    Lance --> Fin{"Type d'espace"}
    Fin -->|"One-shot"| Arch["Espace toujours actif<br/>archivage manuel"]
    Fin -->|"Campagne"| Run["Partie ajoutée à l'historique"]
    Arch --> Run
```

| Friction | Réponse |
|---|---|
| On ne sait plus si l'on modifie l'original ou une copie | Un repère permanent « Source » ou « Instance » |
| La bibliothèque est vide la première fois | Un message et un accès direct aux espaces |
| La copie surprend par sa taille | Annoncer ce qui est copié, par exemple « 15 documents, 6 scènes » |
| Les one-shots s'accumulent | Rappeler que l'archivage est manuel |
| Un historique sans notes est peu utile | Proposer une note de fin de partie |
| Antoine quitte sa campagne pour la bibliothèque | Un accès depuis la vue campagne |

Restent hors de ce cas d'utilisation : comparer ou
[synchroniser la copie et l'original](../../../conception/vision/matrice-de-priorites.md#synchronisation-source--instance-dun-scénario-réutilisable-uc-13),
versionner un scénario, l'importer ou l'exporter, partager sa bibliothèque.

## À décider

- **Après « Marquer comme réutilisable »** : proposer ou non d'archiver l'original resté dans la campagne. À
  poser en entretien.
- **L'historique des parties** : la question est dans
  [l'annexe du guide d'entretien](../../../conception/decouverte/guide-d-entretien.md#annexe--questions-par-use-case),
  à poser avant US-13-03.
