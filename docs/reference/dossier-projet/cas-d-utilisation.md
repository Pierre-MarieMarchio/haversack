---
type: reference
title: Diagrammes de cas d'utilisation
description: Qui fait quoi dans Haversack, en quatre vues par acteur, et l'ordre dans lequel les cas d'utilisation dépendent les uns des autres.
---

# Diagrammes de cas d'utilisation

Les schémas vont du plus simple au plus complet. Le texte de chaque cas (étapes, variantes, erreurs) est dans
la page `besoin.md` de sa feature, reprise dans le [tableau des cas](#les-cas). Sont codés : le compte, qui vient du
socle ; la création d'une campagne ou d'un one-shot, avec ses dossiers de départ et la limite d'espaces actifs (UC-02,
sans le mode local) ; en partie, la création, la lecture et l'écriture d'un document (UC-04), et la lecture des dossiers
avec la liste de leurs documents (UC-05). Le reste est prévu.

« MJ » et « joueur » sont des rôles dans un espace, pas des sortes de compte. La même personne peut être MJ
d'une campagne et joueur d'une autre.

## Lire les schémas

| Signe | Sens |
|---|---|
| Rectangle | Un acteur |
| Forme arrondie | Un cas d'utilisation |
| Trait plein | L'acteur lance ce cas |
| `include` | Le cas visé a toujours lieu |
| `extend` | Le cas s'ajoute à celui qu'il vise, sous condition |
| « est un » | Le premier acteur peut tout ce que peut le second, dans les limites du texte |

## Vue simplifiée

```mermaid
flowchart LR
    MJ["MJ"]
    Joueur["Joueur"]
    Invite["Joueur invité"]
    Invite -- "est un" --> Joueur

    subgraph SYS["Haversack, MVP"]
        UC01(["Démarrer sans compte"])
        UC10(["Créer un compte"])
        UC02(["Créer un espace,<br/>campagne ou one-shot"])
        PREP(["Préparer le contenu,<br/>scénarios, notes, dossiers"])
        UC06(["Mener la session"])
        UC07(["Créer à la volée"])
        UC08(["Partager une information"])
        UC09(["Entrer par un lien"])
        UC12(["Consulter ce qui est partagé"])
        UC14(["Rechercher"])
    end

    MJ --> UC01
    MJ --> UC10
    MJ --> UC02
    MJ --> PREP
    MJ --> UC06
    MJ --> UC07
    MJ --> UC08
    MJ --> UC14
    Joueur --> UC09
    Joueur --> UC12
    Joueur --> UC14

    UC07 -.->|"extend"| UC06
    UC08 -.->|"extend"| UC06
```

## Vue globale

Tous les acteurs et tous les cas, ceux d'après le MVP compris.

```mermaid
flowchart LR
    MJ["MJ"]
    Joueur["Joueur"]
    Invite["Joueur invité"]
    Invite -- "est un" --> Joueur
    Facturation["Système de facturation<br/>après le MVP"]

    subgraph ACCES["Accès et compte"]
        UC01(["UC-01<br/>Mode local"])
        UC10(["UC-10<br/>Compte en ligne"])
        UC15(["UC-15<br/>Gel des espaces<br/>après le MVP"])
    end
    subgraph ESPACES["Espaces"]
        UC02(["UC-02<br/>Campagne ou one-shot"])
        UC11(["UC-11<br/>Gérer les membres"])
    end
    subgraph PREPA["Préparation"]
        UC03(["UC-03<br/>Structurer un scénario"])
        UC04(["UC-04<br/>Documents"])
        UC05(["UC-05<br/>Dossiers et types"])
        UC13(["UC-13<br/>Scénario réutilisable<br/>après le MVP"])
        UC14(["UC-14<br/>Rechercher"])
    end
    subgraph SEANCE["Session"]
        UC06(["UC-06<br/>Vue session"])
        UC07(["UC-07<br/>Créer à la volée"])
        UC08(["UC-08<br/>Partager"])
        UC09(["UC-09<br/>Entrer par un lien"])
        UC12(["UC-12<br/>Vue joueur"])
    end

    MJ --> UC01
    MJ --> UC10
    MJ --> UC02
    MJ --> UC11
    MJ --> UC03
    MJ --> UC04
    MJ --> UC05
    MJ --> UC13
    MJ --> UC14
    MJ --> UC06
    MJ --> UC07
    MJ --> UC08
    Joueur --> UC09
    Joueur --> UC12
    Joueur --> UC14
    Joueur --> UC10
    Facturation --> UC15

    UC10 -.->|"extend"| UC01
    UC10 -.->|"extend"| UC09
    UC13 -.->|"extend"| UC02
    UC07 -.->|"extend"| UC06
    UC08 -.->|"extend"| UC06
    UC09 -.->|"extend"| UC06
    UC14 -.->|"extend"| UC06
```

## Vue du MJ

```mermaid
flowchart LR
    MJ["MJ"]

    subgraph DEMARRAGE["Démarrer"]
        UC01(["UC-01<br/>Mode local"])
        UC10(["UC-10<br/>Compte en ligne"])
    end
    subgraph PREPARER["Préparer"]
        UC02(["UC-02<br/>Campagne ou one-shot"])
        UC03(["UC-03<br/>Structurer un scénario"])
        UC04(["UC-04<br/>Documents"])
        UC05(["UC-05<br/>Dossiers et types"])
        UC13(["UC-13<br/>Scénario réutilisable<br/>après le MVP"])
    end
    subgraph MENER["Mener"]
        UC06(["UC-06<br/>Vue session"])
        UC07(["UC-07<br/>Créer à la volée"])
        UC14(["UC-14<br/>Rechercher"])
    end
    subgraph PARTAGER["Partager : un compte est nécessaire"]
        UC08(["UC-08<br/>Partager"])
        UC11(["UC-11<br/>Gérer les membres"])
    end

    MJ --> UC01
    MJ --> UC10
    MJ --> UC02
    MJ --> UC03
    MJ --> UC04
    MJ --> UC05
    MJ --> UC13
    MJ --> UC06
    MJ --> UC07
    MJ --> UC14
    MJ --> UC08
    MJ --> UC11

    UC10 -.->|"extend"| UC01
    UC13 -.->|"extend"| UC02
    UC07 -.->|"extend"| UC06
    UC08 -.->|"extend"| UC06
    UC14 -.->|"extend"| UC06
```

La recherche sert aussi en préparation. Gérer les membres est réservé au propriétaire de l'espace.

## Vue du joueur

Au MVP, un joueur lit et n'écrit rien.

```mermaid
flowchart LR
    Membre["Joueur membre<br/>avec un compte"]
    Invite["Joueur invité<br/>avec ou sans compte"]

    subgraph ENTRER["Entrer"]
        UC09(["UC-09<br/>Entrer par un lien"])
        UC10(["UC-10<br/>Créer un compte"])
    end
    subgraph LIRE["Lire"]
        UC12(["UC-12<br/>Vue joueur"])
        DIRECT(["Documents partagés,<br/>mis à jour en direct"])
        FICHE(["Fiche de son personnage"])
        HIST(["Historique des sessions"])
        UC14(["UC-14<br/>Rechercher"])
    end

    Membre --> UC09
    Membre --> UC12
    Membre --> UC14
    Membre --> HIST
    Invite --> UC09
    Invite --> UC12
    Invite --> UC14

    UC10 -.->|"extend"| UC09
    UC12 -.->|"include"| DIRECT
    FICHE -.->|"extend"| UC12
    HIST -.->|"extend"| UC12
```

- Le lien d'espace fait un membre, et demande un compte. Le lien de session fait un invité, pour une seule
  session.
- L'historique est réservé aux membres.
- La fiche s'affiche si le propriétaire de l'espace a associé un personnage à ce joueur.

## Campagne et one-shot

Les deux arrivent à la même vue session. Au MVP, ils se créent par le même formulaire.

```mermaid
flowchart LR
    MJ["MJ"]
    Joueur["Joueur"]

    subgraph MVP["Au MVP, campagne ou one-shot"]
        C1(["Créer l'espace"])
        C2(["Préparer le contenu"])
        C3(["Inviter des membres"])
    end
    subgraph APRES["One-shot express, après le MVP"]
        O1(["Choisir un scénario<br/>réutilisable"])
        O2(["Lancer en une action"])
    end
    subgraph COMMUN["Session"]
        S1(["UC-06 Vue session"])
        S2(["UC-07 Créer à la volée"])
        S3(["UC-08 Partager"])
        S4(["UC-14 Rechercher"])
        S5(["Donner un lien de session"])
    end
    subgraph TABLE["Joueurs"]
        UC09(["UC-09 Entrer par un lien"])
        UC12(["UC-12 Vue joueur"])
    end

    MJ --> C1
    C1 --> C2
    C3 -.->|"extend"| C1
    C2 --> S1
    MJ --> O1
    O1 --> O2
    O2 --> S1
    S2 -.->|"extend"| S1
    S3 -.->|"extend"| S1
    S4 -.->|"extend"| S1
    S5 -.->|"extend"| S1
    S5 --> UC09
    C3 --> UC09
    Joueur --> UC09
    UC09 --> UC12
    Joueur --> UC12
```

## Dépendances

Une flèche veut dire « il faut d'abord ». Les priorités viennent de
[la matrice](../../../conception/vision/matrice-de-priorites.md).

```mermaid
flowchart LR
    subgraph Must["Indispensable"]
        UC01["UC-01<br/>Mode local"]
        UC02["UC-02<br/>Espace"]
        UC03["UC-03<br/>Scénario"]
        UC04["UC-04<br/>Documents"]
        UC05["UC-05<br/>Dossiers"]
        UC06["UC-06<br/>Vue session"]
        UC07["UC-07<br/>Création à la volée"]
        UC08["UC-08<br/>Partage"]
        UC09["UC-09<br/>Entrée par un lien"]
        UC10["UC-10<br/>Compte"]
    end
    subgraph Should["Important"]
        UC11["UC-11<br/>Membres"]
        UC12["UC-12<br/>Vue joueur"]
        UC13["UC-13<br/>Scénario réutilisable<br/>après le MVP"]
        UC14["UC-14<br/>Recherche"]
    end

    UC01 --> UC02
    UC01 --> UC04
    UC01 --> UC10
    UC02 --> UC05
    UC02 --> UC13
    UC04 --> UC03
    UC04 --> UC14
    UC05 --> UC06
    UC05 --> UC14
    UC03 --> UC06
    UC06 --> UC07
    UC06 --> UC08
    UC06 --> UC09
    UC10 --> UC08
    UC10 --> UC09
    UC10 --> UC11
    UC11 --> UC12
    UC09 --> UC12
```

UC-04 ne demande pas UC-02 : un document peut naître dans l'espace personnel, qui existe dès l'ouverture, avec ou sans
compte.

UC-15 n'est pas classé : il attend l'offre payante.

## Les cas

| Cas | Où le lire |
|---|---|
| UC-01 | [Mode local](../../features/mode-local/besoin.md) |
| UC-02, UC-11, UC-15 | [Espaces](../../features/espaces/besoin.md) |
| UC-03, UC-04, UC-05, UC-13 | [Bibliothèque](../../features/bibliotheque/besoin.md) |
| UC-06, UC-07, UC-08, UC-09, UC-12 | [Sessions](../../features/sessions/besoin.md) |
| UC-10 | [Comptes](../../features/comptes/besoin.md) |
| UC-14 | [Recherche](../../features/recherche/besoin.md) |
