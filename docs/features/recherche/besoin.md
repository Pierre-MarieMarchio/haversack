---
type: feature
title: "Recherche : besoin"
description: Qui cherche un document dans un espace, dans quelle situation, et comment la recherche se déroule (UC-14).
---

# Recherche : besoin

L'API cherche un document par son titre, pour le propriétaire de l'espace, et la vue campagne comme l'écran d'un document
portent sa barre. Le filtre de type, la recherche en session et celle d'un joueur ne sont pas codés. Cette page décrit UC-14, ses stories (US-UC-14) et
son parcours UJ-UC-14.

## UC-14 — Rechercher rapidement une information

**But** : retrouver un document de l'espace sans se souvenir de son dossier.

**Acteurs** : le MJ. Un joueur, membre ou invité, dans ce qui lui est visible.

| Persona | Situation | Ce qui compte |
|---|---|---|
| Nadia | Revient après des semaines et cherche une ancienne note | La recherche est sa porte d'entrée dans le contenu |
| Émilie | Cherche un PNJ en pleine partie | Deux secondes, sans quitter la vue session |
| Thomas | Cherche une note par son titre en préparation | Réduire vite une longue liste |

**Préconditions** : un espace existe et l'appelant y a accès. Le contenu vient d'UC-04 et UC-05. Tout
espace convient : campagne, one-shot ou espace personnel.

**Scénario nominal**

1. Le MJ ouvre la barre de recherche, en préparation ou en session.
2. Il tape une partie du titre. Les résultats suivent la frappe.
3. Le système cherche dans les titres des documents de l'espace, et seulement là.
4. Il affiche les résultats regroupés par type. Un document sans type va dans « Sans type ».
5. Le MJ choisit un résultat.
6. En préparation, le document s'ouvre dans l'éditeur. En session, il s'ouvre dans le panneau latéral
   et la vue session reste en place.

**Alternatives**

- **A1, aucun résultat** : l'écran le dit et propose de modifier la recherche, de retirer le filtre ou,
  pour le MJ, de créer un document.
- **A2, trop de résultats** : pour le MJ, un filtre ne garde qu'un type.
- **A3, filtre par tag** : [après le MVP](#après-le-mvp).
- **A4, joueur** : la recherche ne rend que ce qui lui est visible. Sa fiche de personnage en fait
  partie (RB-12-01).
- **A5, pendant une session** : pour le MJ, les documents épinglés, les notes de la session, le scénario
  associé et les documents qu'il relie viennent en tête (RB-14-08).

**Exceptions**

- **E1, document caché** : il n'apparaît pas, et rien ne signale qu'il existe.
- **E2, échec de la recherche** : un message le dit et propose de passer par les dossiers.

**Résultat** : la personne lit le document cherché. Aucune règle de visibilité n'a été contournée.

Exigences liées : NFR-PERF-04, NFR-CONF-01, NFR-I18N-03, NFR-ACC-01, NFR-ACC-02, et NFR-ACC-03 et
NFR-ACC-04 en session ([exigences](../../reference/exigences.md)).

## Déroulement

```mermaid
flowchart TD
    A[Le MJ ou un joueur ouvre la recherche] --> B{Depuis où ?}
    B -->|Préparation| C[Barre de recherche]
    B -->|Vue session| D[Barre de recherche<br/>dans la session]
    C --> E[Tape une partie du titre]
    D --> E
    E --> F{Filtre de type,<br/>pour le MJ seulement ?}
    F -->|Non| G[Titres de l'espace]
    F -->|Oui| H[Titres de l'espace,<br/>ce type seulement]
    G --> I{Qui cherche ?}
    H --> I
    I -->|MJ| J["Documents GM_ONLY et PUBLIC,<br/>et PLAYER_PRIVATE dont il est l'auteur"]
    I -->|Joueur| K["Documents PUBLIC, sa fiche,<br/>et PLAYER_PRIVATE dont il est l'auteur"]
    J --> L{Résultat ?}
    K --> L
    L -->|Aucun| M[État vide :<br/>modifier, retirer le filtre,<br/>créer pour le MJ]
    L -->|Oui, préparation ou joueur| N[Résultats par type]
    L -->|Oui, MJ en session| O[« Dans cette session » en tête,<br/>puis résultats par type]
    N --> P[Le document s'ouvre]
    O --> Q[Le document s'ouvre<br/>dans le panneau latéral]
    Q --> R{Fermer le panneau ?}
    R -->|Oui| S[Vue session intacte]
    R -->|Non| T[Lecture à côté de la session]
```

## Séquence de recherche

```mermaid
sequenceDiagram
    actor U as MJ ou joueur
    participant E as Écran
    participant R as Service (recherche)
    participant S as Port de spaces
    participant C as Port de sessions
    participant L as Port de library

    U->>E: Tape une partie du titre
    E->>E: Attend une courte pause de frappe
    E->>R: Chercher (espace, texte, type ?, session ?)
    R->>S: Accès de l'appelant à l'espace
    alt Aucun accès, ou espace absent
        S-->>R: rien
        R-->>E: 404
    else Accès trouvé
        S-->>R: rôle ou session, personnages associés
        break Un invité désigne une autre session que la sienne
            R-->>E: 404
        end
        opt Le MJ désigne une session
            R->>C: Documents liés à la session, dans cet espace
            C-->>R: épinglés, notes, scénario, ou rien
            break Session absente de cet espace
                R-->>E: 404
            end
        end
        R->>L: Titres visibles, liés en tête, une page
        L-->>R: résultats et total
        R-->>E: page de résultats
        E-->>U: Groupes par type, nombre annoncé
    end
    Note over R: Pour un joueur, désigner une session ne change pas l'ordre
    Note over E: Une réponse plus ancienne que la dernière frappe est ignorée
```

## Carte d'expérience

```mermaid
journey
    title Rechercher rapidement une information
    section Déclencher la recherche
        Ouvrir la barre depuis la bibliothèque: 5: Thomas
        Ouvrir la barre après une longue absence: 4: Nadia
        Ouvrir la barre depuis la vue session: 4: Émilie
    section Saisir
        Taper une partie du titre: 5: Thomas, Émilie
        Taper un titre mal retenu: 4: Nadia
        Appliquer un filtre de type: 4: Thomas
        Appliquer un filtre en pleine partie: 2: Émilie
    section Lire les résultats
        Voir les documents de la session en tête: 5: Émilie
        Voir les résultats regroupés par type: 5: Thomas
        Constater un état vide et recommencer: 2: Thomas, Nadia
        Constater un état vide en pleine partie: 1: Émilie
    section Ouvrir le document
        Ouvrir depuis la bibliothèque: 5: Thomas, Nadia
        Ouvrir dans le panneau latéral: 5: Émilie
        Fermer le panneau sans perdre la session: 5: Émilie
```

**Frictions**

- Une recherche lente, ou qui change d'écran, casse le rythme de la partie d'Émilie.
- Sans filtre visible, Thomas et Nadia font défiler une longue liste.
- Si les documents de la session ne se distinguent pas, Émilie relit toute la liste.
- Un état vide sans proposition bloque Nadia, qui a oublié le titre exact.
- Un joueur qui ne trouve rien doit le comprendre, sans apprendre qu'un document caché existe.

**Opportunités**

- Une section « Dans cette session » précède les autres résultats.
- Les types s'affichent en pastilles sous la barre, en un geste.
- Le résultat montre le type et la date de modification, pour reconnaître le bon document.

## Stories

| Story | Titre | Couvre |
|---|---|---|
| US-14-01 | Rechercher un document par titre | Nominal, A1, A4, E1, E2 |
| US-14-02 | Filtrer les résultats par type | A1, A2 |
| US-14-03 | Rechercher depuis la vue session | A4, A5, E1 |

```mermaid
flowchart LR
    UC05[UC-05<br/>Organiser les dossiers] --> US1401[US-14-01<br/>Rechercher par titre]
    UC08[UC-08<br/>Partager une information] --> US1401
    US1401 --> US1402[US-14-02<br/>Filtrer par type]
    US1401 --> US1403[US-14-03<br/>Rechercher en session]
    UC06[UC-06<br/>Vue session] --> US1403
```

La priorité est dans la [matrice](../../../conception/vision/matrice-de-priorites.md).

## Après le MVP

- Filtrer par tag (A3).
- Proposer les recherches récentes.
- Chercher dans le texte des documents, et montrer un extrait.
- Chercher dans plusieurs espaces à la fois.
- Chercher par date de création ou de modification.
- Regrouper par type personnalisé.
- Ouvrir la barre par un raccourci clavier, depuis toute surface.
- Barre ouverte et vide, en session : proposer les documents de la session.
