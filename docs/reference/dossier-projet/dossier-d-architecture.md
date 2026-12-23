---
type: reference
title: Dossier d'architecture
description: La forme du système en quatre vues, du plus large au plus fin, avec ses échanges, son déploiement et ce qui reste à construire.
---

# Dossier d'architecture

Quatre vues : le système et ce qui l'entoure, ce qui tourne, ce que contient l'API, où tout cela s'exécute. Dans
les schémas, un cadre en pointillés n'est pas encore codé.

## Les choix qui donnent sa forme au système

| Choix | Écarté | État |
|---|---|---|
| Une seule API, découpée en features étanches | Un service par feature : plusieurs déploiements pour une petite équipe | Fait pour le socle |
| Quatre couches, le domaine au centre | Un projet unique, où rien n'empêche une dépendance à l'envers | Fait, tenu par des tests |
| [Angular pour l'application et la page publique](../../decisions/1007-angular-pour-les-deux-apps.md) | Blazor WebAssembly ; deux technologies web | Structure faite, pages à écrire |
| [Sans compte, l'app marche sans serveur, avec des contrôles simples](../../decisions/1000-sans-compte-l-app-marche-sans-serveur.md) | Réécrire tout le domaine en TypeScript ; ou commencer par le compte | Prévu |
| [On passe du local au compte une fois par espace, dans un seul sens](../../decisions/1001-passer-au-compte-est-un-import.md) | Synchroniser en continu, avec des conflits à résoudre | Prévu |
| [Tout contenu est un document](../../decisions/1002-tout-contenu-est-un-document.md) | Une classe et une table par sorte de contenu | Fait pour le titre, le dossier et le texte d'un document, prévu pour le reste |
| [Tout contenu a un espace, personnel ou partagé](../../decisions/1003-un-seul-espace-pour-ranger.md) | Rattacher chaque contenu à une personne | Prévu |
| [L'accès se décide à un seul endroit](../../decisions/1004-l-acces-passe-par-l-espace.md) | Une vérification écrite à la main dans chaque route | Fait pour la lecture d'un espace et de ses dossiers, la création, la lecture, la liste et l'enregistrement du contenu des documents, prévu pour le reste |
| [Le canal en direct n'envoie qu'un signal](../../decisions/1005-le-temps-reel-n-envoie-qu-un-signal.md) | Envoyer le contenu ; relire sans cesse | Prévu |
| [Un invité n'est pas un compte](../../decisions/1006-un-invite-n-est-pas-un-compte.md) | Un compte anonyme créé en silence | Prévu |
| Un événement part après l'enregistrement, et un passage régulier rattrape les pertes | Un bus de messages à exploiter | Fait |

Les choix du socle et leurs raisons sont dans [l'architecture](../../architecture/README.md#la-pile). Les
raisons des choix propres à Haversack sont dans leur page de décision, qui donne aussi son statut.

## Contexte

```mermaid
flowchart TD
    SOLO["MJ sans compte"]
    MJ["MJ avec un compte"]
    JOUEUR["Joueur membre"]
    INVITE["Joueur invité"]

    HAVERSACK(["Haversack"])

    GOOGLE["Google<br/>identité"]
    MAIL["Relais d'e-mail"]
    FACT["Système de facturation<br/>après le MVP"]

    SOLO --> HAVERSACK
    MJ --> HAVERSACK
    JOUEUR --> HAVERSACK
    INVITE --> HAVERSACK
    HAVERSACK -->|"vérifier une identité"| GOOGLE
    HAVERSACK -->|"code, lien, avis"| MAIL
    FACT -.->|"changement d'offre"| HAVERSACK

    classDef prevu stroke-dasharray: 5 5
    class FACT prevu
```

Google est pris en charge par le socle, et reste à régler. Discord viendra après le MVP. Ce que fait chaque
acteur est dans [les cas d'utilisation](cas-d-utilisation.md).

## Conteneurs

```mermaid
flowchart LR
    subgraph NAV["Navigateur"]
        APP["App<br/>Angular"]
        IDB[("Stockage local<br/>IndexedDB")]
        LANDV["Page de présentation"]
    end
    subgraph SRV["Serveur"]
        RELAIS["Relais de l'App<br/>nginx"]
        LAND["Landing<br/>Angular, en fichiers fixes"]
        API["API et tâches de fond<br/>ASP.NET Core"]
        RT["Canal en direct<br/>SignalR"]
        DB[("PostgreSQL")]
        OBJ[("Stockage de fichiers S3")]
    end
    GOOGLE["Google"]
    MAIL["Relais d'e-mail"]

    APP <--> IDB
    APP -->|"même origine"| RELAIS
    LANDV --> LAND
    RELAIS --> API
    RELAIS --> RT
    LAND --> API
    API --> RT
    API --> DB
    API --> OBJ
    API --> GOOGLE
    API --> MAIL

    classDef prevu stroke-dasharray: 5 5
    class IDB,RT prevu
```

| Conteneur | Rôle | État |
|---|---|---|
| App | L'application du MJ et la surface du joueur | Structure faite, écrans à écrire |
| Landing | La page publique | Structure faite, contenu à écrire. Le code la rend encore par Node.js ; les fichiers fixes sont prévus ([décision](../../decisions/1007-angular-pour-les-deux-apps.md)) |
| API | Règles, droits, comptes, fichiers, tâches de fond, dans un seul processus ([tâches](../../features/taches-de-fond.md)) | Socle fait, features à écrire |
| Canal en direct | Prévenir les joueurs et le MJ connectés. Son code sera dans la feature sessions, et il tournera dans l'API | Prévu ([temps réel](../../architecture/temps-reel.md)) |
| PostgreSQL | Toutes les données en ligne | Fait |
| Stockage de fichiers | Les fichiers déposés. L'image d'un document partagé se lira par l'API, qui vérifie d'abord le droit sur le document ([bibliothèque](../../features/bibliotheque/domaine.md)). Une image s'envoie aussi par l'API, qui vérifie pendant l'envoi le droit, la taille et les premiers octets : refusée, rien n'est gardé ; acceptée, elle s'affiche aussitôt (R-LIB-53). Les autres fichiers gardent l'inspection différée. L'App n'emploie pas l'envoi direct par adresse signée que propose [Fichiers](../../features/fichiers.md) | Fait, images des documents prévues |
| Stockage local | Les espaces du mode local | Prévu ([mode local](../../features/mode-local/domaine.md#stockage-du-navigateur)) |

Les frontières de confiance entre ces blocs sont dessinées dans
[la sécurité](securite.md#flux-de-données-et-frontières-de-confiance).

## Dans l'API

Chaque feature traverse les quatre couches. Elle a son dossier dans chacune et ses tables dans son schéma.

```mermaid
flowchart TB
    subgraph P["Présentation"]
        CTRL["Routes HTTP"]
        JOBS["Tâches de fond"]
        HUB["Canal en direct"]
    end
    subgraph A["Application"]
        UC["Cas d'usage"]
        PORTS["Ports"]
        REACT["Réactions aux événements"]
    end
    subgraph D["Domaine"]
        AGG["Agrégats et règles"]
        EVT["Événements"]
    end
    subgraph I["Infrastructure"]
        PERS["Persistance"]
        AUTH["Comptes"]
        STO["Fichiers"]
        MEL["E-mail"]
    end

    CTRL --> UC
    JOBS --> UC
    HUB --> PORTS
    UC --> AGG
    UC --> PORTS
    AGG --> EVT
    EVT -.->|"après l'enregistrement"| REACT
    REACT --> PORTS
    PERS -.->|"réalise"| PORTS
    AUTH -.->|"réalise"| PORTS
    STO -.->|"réalise"| PORTS
    MEL -.->|"réalise"| PORTS

    classDef prevu stroke-dasharray: 5 5
    class HUB prevu
```

Le détail des projets et le trajet d'une requête sont dans
[l'architecture du code](../../architecture/README.md#le-trajet-dune-requête).

## Les features et leurs échanges

La [carte des features](cahier-des-charges.md#carte-des-features) montre qui dépend de qui. Voici le détail. Ce qui
vient des comptes existe ; entre espaces et la bibliothèque, seuls l'accès à un espace, la liste des espaces existants,
sans leur type, et l'effacement de leurs dossiers et de leurs documents sont codés ; le reste est prévu. Le port
appartient à la feature qui possède la donnée.

### Ports

| Feature qui répond | Question ou action | Feature qui demande |
|---|---|---|
| [espaces](../../features/espaces/domaine.md#ports) | Que peut faire cet appelant dans cet espace ? (`ISpaceAccess`) | library, sessions, search, canal en direct |
| spaces | Quels espaces cet appelant peut-il ouvrir ? | Une feature qui lit sur plusieurs espaces |
| spaces | Quels joueurs, membres et invités, ont accès à cette session ? | sessions |
| spaces | Parmi ces documents, lesquels sont la fiche d'un personnage joué ? (R-LIB-51) | library |
| spaces | Quels espaces existent, et de quel type, par petits lots ? | library, pour créer les dossiers manquants et retirer le contenu d'un espace effacé |
| [bibliothèque](../../features/bibliotheque/domaine.md#ports) | Ce document est-il un personnage de cet espace ? | spaces |
| library | Lire les documents visibles d'une liste, d'un dossier ou de tout l'espace ; les dossiers ; vérifier un scénario | sessions |
| library | Créer ou partager un document, avec l'épinglage, en une fois | sessions |
| library | Quels documents et dossiers existent encore ? | sessions et spaces, pour rattraper un événement perdu |
| library | Chercher par titre parmi les documents visibles | search |
| [sessions](../../features/sessions/domaine.md#les-échanges) | Une session est-elle en cours dans cet espace ? Cette session existe-t-elle, et quand s'est-elle terminée ? Parmi ces espaces, lesquels ont une session `LIVE`, et laquelle ? Quelles sont les sessions terminées ou archivées de cet espace ? | spaces |
| sessions | Quels documents sont liés à cette session ? | search |
| sessions | Cette note est-elle figée par une session archivée ? (R-SES-35) | library |
| library, sessions | Lire tout le contenu d'un espace, pour l'export | spaces |
| library, sessions | Écrire le contenu d'un espace importé ([import](../../features/mode-local/domaine.md#import-dun-espace)) | spaces |
| library, sessions | Effacer tout le contenu d'un espace, par un port commun | spaces |
| [profiles](../../features/comptes/domaine.md#la-feature-profiles) | Quels noms affichent ces comptes ? | spaces |
| Comptes, du socle | Quels comptes existent encore ? Quelle adresse et quelle langue a ce compte ? | spaces |
| E-mail, du socle | Prévenir les membres d'un espace effacé (R-SPA-45) | spaces |
| Fichiers, du socle | Recevoir l'image d'un document, la lire, l'effacer avec lui | library |

### Événements

```mermaid
flowchart LR
    ACC["Comptes"]
    PRO["profiles"]
    SPA["spaces"]
    LIB["library"]
    SES["sessions"]
    RT["Canal en direct"]

    ACC -->|"UserAccountDeleted"| PRO
    ACC -->|"UserAccountCreated, UserAccountDeleted"| SPA
    ACC -->|"UserAccountDeleted"| LIB
    SPA -->|"SpaceCreated"| LIB
    LIB -->|"InitialFoldersCreated, FolderDeleted, DocumentsPurged"| SES
    LIB -->|"DocumentVisibilityChanged, DocumentTrashed, DocumentRestored"| SES
    LIB -->|"SharedDocumentChanged, LiveNoteChanged"| SES
    LIB -->|"DocumentsPurged"| SPA
    SES -->|"SessionClosed"| SPA
    SES -->|"SessionClosed"| RT
    SPA -->|"GuestAccessCreated, pour la vue du MJ"| SES
    SPA -->|"accès retiré, expiré ou révoqué, espace en corbeille, personnage associé"| SES
    SES -->|"signal : la vue a changé"| RT
```

Seuls `UserAccountDeleted` et `SpaceCreated` existent dans le code. Un événement sans destinataire n'est pas dessiné. Les
événements de spaces passent par sessions, qui prévient le canal en direct. Ce qui se passe quand un événement se perd
est dans la page de domaine de chaque feature.

## Déploiement

Le guide existe, aucun environnement n'est ouvert. L'hébergement se fait en deux étapes, choisies le 15 décembre 2026 :

| Étape | Où | Pour qui | Ce qu'elle permet |
|---|---|---|---|
| 1 | Un serveur au domicile du porteur du projet | Lui et quelques testeurs prévenus, avec des données d'essai | Essayer le déploiement, mesurer la charge que la machine tient, mesurer l'électricité à la prise |
| 2 | Une machine louée chez OVH | Le public, après l'avis du juriste | Une connexion et une alimentation professionnelles, des sauvegardes ailleurs que sur la machine |

**Le passage de l'une à l'autre ne change pas l'application** : mêmes images, même configuration, une sauvegarde
restaurée. Ce passage est aussi le premier essai de restauration.

Quatre précautions valent pour l'étape 1 :

- **L'adresse de la maison.** Ouvrir un port la rend visible, et expose le réseau du domicile. Le serveur se met à part des
  autres appareils, et seul le HTTPS est ouvert.
- **Les données.** Aucune vraie campagne d'une autre personne tant que les sauvegardes et le chiffrement du disque ne
  sont pas en place. La [cohorte pilote](../../../conception/decouverte/plan-de-recrutement.md#la-cohorte-pilote) joue
  de vraies parties : elle attend ces deux protections et l'avis du juriste.
- **Les comptes.** Le porteur crée et supprime ceux des testeurs, et remet un mot de passe, par l'API. Les codes et les
  liens arrivent dans une boîte interne au serveur ; aucun e-mail ne sort
  ([ticket T22](https://github.com/Pierre-MarieMarchio/haversack/issues/30)).
- **Les pannes.** Une coupure d'électricité ou d'internet arrête le service. C'est acceptable pour un essai, pas pour
  ouvrir au public.

```mermaid
flowchart TB
    NAV["Navigateurs"]
    TLS["Proxy HTTPS"]
    subgraph PROD["Serveur de production"]
        WAPP["Image App"]
        WLAND["Image Landing<br/>une instance"]
        API["Image API<br/>une instance au MVP"]
    end
    subgraph DATA["Services de données"]
        DB[("PostgreSQL")]
        OBJ[("Stockage S3")]
    end
    SECRETS["Coffre de secrets"]
    MIG["Migrations<br/>à chaque version, avant l'API"]
    EXT["Google, relais d'e-mail"]
    SUIVI["Suivi OpenTelemetry"]

    NAV --> TLS
    TLS --> WAPP
    TLS --> WLAND
    WAPP --> API
    WLAND --> API
    API --> DB
    API --> OBJ
    API --> EXT
    API --> SUIVI
    SECRETS --> API
    MIG --> DB
```

- **Les images** viennent d'un même commit. Elles tournent sans droits d'administration
  ([l'image](../../guides/deploiement.md#limage)).
- **Les migrations** s'appliquent avant l'API, avec un compte de base de données à part
  ([détail](../../guides/deploiement.md#les-migrations-à-la-release)).
- **HTTPS** s'arrête au proxy placé devant ([détail](../../guides/deploiement.md#derrière-un-proxy)).
- **Une seule instance de l'API** tourne jusqu'à ce que l'essai de charge montre une limite. Plusieurs demandent des
  réglages ([liste](../../guides/deploiement.md#plusieurs-instances)), et un relais pour le canal en direct, à choisir
  alors ([détail](../../architecture/temps-reel.md#une-ou-plusieurs-instances)).
- **Sur une machine de développement**, `docker-compose.yml` lance tout, avec des services de remplacement. Ce
  n'est pas un modèle de production.

## Ce que ces vues ne disent pas

- La machine de chaque étape et l'outil de sauvegarde sont des [points ouverts](points-ouverts.md).
  Les sauvegardes seront gardées 30 jours.
- La charge attendue : aucun chiffre n'est fixé d'avance. L'essai de charge mesure ce que la machine tient.
