---
type: reference
title: Conception détaillée
description: Où lire la conception de chaque feature, et une partie suivie de bout en bout à travers elles.
---

# Conception détaillée

La conception de chaque feature vit avec elle. Cette page sert d'entrée : elle dit où lire quoi et suit une partie
entière à travers les features.

Parmi ces features, seuls sont codés les comptes, la création, la lecture et la liste des espaces et, dans la
bibliothèque, les dossiers de départ, leur liste, et la création, la liste, la lecture et l'écriture du texte d'un
document ; le reste est prévu.

## Feature par feature

| Feature | Ce qu'elle protège | Conception |
|---|---|---|
| spaces | Les espaces, leurs membres, les invitations, l'accès des invités | [Domaine](../../features/espaces/domaine.md) |
| library | Les documents, leur visibilité, les dossiers, la corbeille | [Domaine](../../features/bibliotheque/domaine.md) |
| sessions | Le déroulement d'une séance, les épinglés, la vue du MJ | [Domaine](../../features/sessions/domaine.md) |
| search | Rien : elle interroge les autres | [Domaine](../../features/recherche/domaine.md) |
| accounts et profiles | Le compte, la connexion, le nom d'affichage | [Domaine](../../features/comptes/domaine.md) |
| local-mode | Le stockage du navigateur et l'import d'un espace | [Domaine](../../features/mode-local/domaine.md) |

Les ports et les événements qui les relient sont réunis dans
[le dossier d'architecture](dossier-d-architecture.md#les-features-et-leurs-échanges).

## Ce qui traverse plusieurs features

| Sujet | Page |
|---|---|
| Décider qui lit et qui écrit | [Accès aux espaces](../../architecture/acces-aux-espaces.md) |
| Prévenir les joueurs et le MJ en direct | [Temps réel](../../architecture/temps-reel.md) |
| Effacer un espace après sa corbeille | [Espaces](../../features/espaces/domaine.md#supprimer-puis-effacer-un-espace) |
| Effacer un compte | [Comptes](../../features/comptes/domaine.md#supprimer-le-compte) |
| Passer du mode local au compte | [Mode local](../../features/mode-local/domaine.md#import-dun-espace) |

## Une partie, de bout en bout

Le MJ a préparé sa campagne. Il lance la session, une personne sans compte la rejoint, il lui montre un document,
puis il termine.

```mermaid
sequenceDiagram
    actor MJ
    actor J as Joueur invité
    participant SE as sessions
    participant SP as spaces
    participant LI as library
    participant RT as Canal en direct

    MJ->>SE: Lancer la session
    SE->>SP: Accès à l'espace ?
    SP-->>SE: MJ, espace modifiable
    SE->>SE: Créer la session LIVE
    SE-->>MJ: Vue session
    MJ->>RT: Ouvrir le canal

    MJ->>SP: Créer un lien de session
    SP->>SE: Cette session est-elle dans cet espace ?
    SE-->>SP: Oui
    SP-->>MJ: Lien à envoyer
    MJ-->>J: Envoie le lien

    J->>SP: Ouvrir le lien, donner son nom
    SP->>SP: Créer un accès invité personnel
    SP-->>J: Entrée dans la session
    SP--)SE: GuestAccessCreated
    SE--)RT: Prévenir le MJ
    RT--)MJ: Signal : la vue a changé
    J->>SE: Lire la vue joueur
    SE->>SP: Accès ?
    SP-->>SE: Invité de cette session
    SE->>LI: Documents visibles pour cet accès
    LI-->>SE: Documents partagés
    SE-->>J: Vue joueur
    J->>RT: Ouvrir le canal

    MJ->>SE: Partager un document
    SE->>LI: Partager, par le port d'écriture
    LI-->>SE: Visibilité PUBLIC
    SE->>SE: Épingler, puis enregistrer le tout
    SE-->>MJ: Document partagé et épinglé
    LI--)SE: DocumentVisibilityChanged
    SE--)RT: Prévenir les joueurs de la session
    RT->>SP: Accès toujours valide ?
    SP-->>RT: Oui
    RT--)J: Signal : la vue a changé
    J->>SE: Relire la vue joueur
    SE-->>J: Le document apparaît

    MJ->>SE: Terminer
    SE->>SE: Session CLOSED
    SE--)SP: SessionClosed
    SP->>SP: Fin de l'accès dans 24 heures
    SE--)RT: Fermer les connexions
    Note over J,SP: Pendant 24 heures, l'invité relit encore la session
```

- Chaque lecture redemande l'accès. Le signal ne porte aucun contenu.
- Si un événement se perd, la vue du joueur se relit seule à intervalle régulier, ou au retour sur l'onglet, et un
  passage de fond fixe la fin de l'accès.
- Les refus et les cas limites sont dans la page de domaine de chaque feature.

## Les schémas du projet

La liste complète est dans [la carte des schémas](schemas.md).
