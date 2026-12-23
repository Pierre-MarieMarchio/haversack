---
type: reference
title: Interface
description: Comment les écrans s'enchaînent, ce qu'ils partagent, et où vit chaque arbitrage d'interface AR.
---

# Interface

Ce que tous les écrans ont en commun. Le détail d'un écran est dans sa feature ; le pourquoi est dans le
[raisonnement UX](../../conception/ux/raisonnement-ux.md).

## Principe directeur

Passer d'une vue à l'autre est instantané : les données restent à l'écran et l'état du travail est gardé.
Une vue change de mode, elle ne se recharge pas. Ce principe sert NFR-PERF-01, NFR-PERF-02 et NFR-PERF-03.

Un écart, tant qu'une mesure ne demande pas mieux : le [tableau de bord](../features/espaces/ecrans.md#tableau-de-bord)
relit sa liste à chaque ouverture, avec son message d'attente, et la
[vue campagne](../features/espaces/ecrans.md#vue-campagne) la liste d'un dossier à chaque ouverture d'un dossier ou d'une
page, et tout ce qu'elle montre au retour d'un document, dont la
[lecture](../features/bibliotheque/ecrans.md#lecture-dun-document) le relit à chaque ouverture.
Le [ticket T7](https://github.com/Pierre-MarieMarchio/haversack/issues/15) mesure ce parcours.

## Ossature

**Tableau de bord → Espace → Préparation ou Vue session.**

Un espace est une campagne (`CAMPAIGN`), un one-shot (`ONE_SHOT`) ou l'espace personnel (`PERSONAL`).
L'espace personnel mène seulement à la préparation : il n'a ni session ni joueurs. Le joueur entre à part,
par un lien ; devenu membre, il retrouve aussi ses espaces au tableau de bord. Le mode local n'est pas un
écran : c'est un état de toutes les surfaces du MJ, tant qu'il n'a pas de compte.

| Déterminant | Ce qu'il impose | Source |
|---|---|---|
| Le contenu appartient à un espace | L'espace est le passage obligé vers le contenu | UC-01, UC-02 |
| Le MJ retrouve tous ses espaces au même endroit | Un tableau de bord de plusieurs espaces, espace personnel compris | UC-02 |
| Le MJ lance depuis sa campagne, le joueur entre par un lien la première fois | Deux entrées séparées | UC-06, UC-09 |
| Un MJ peut mener plusieurs campagnes à la fois | Le tableau de bord est nécessaire, pas un confort | [Parcours d'Antoine](../../conception/parcours/parcours-05-antoine.md) |

La surface joueur est construite à part. Ce n'est pas la vue du MJ avec des éléments cachés (NFR-CONF-01).

## Navigation

Les libellés des flèches sont ceux des maquettes. L'accès au compte et le retour à l'écran appelant, présents partout,
ne sont pas dessinés. La recherche est un composant posé sur d'autres écrans : le schéma montre d'où elle s'ouvre, sauf
dans la vue session, où elle est toujours là.

```mermaid
flowchart TD
    Presentation["Page de présentation<br/>site public"]
    Accueil["Accueil"]
    Inscription["Inscription"]
    Code["Code à huit chiffres<br/>reçu par e-mail"]
    ChoixNom["Choix du nom<br/>avec Google : attestation des 16 ans"]
    Connexion["Connexion"]
    LienMdp["Lien de réinitialisation<br/>reçu par e-mail"]
    NouveauMdp["Nouveau mot de passe"]
    Gate["Confirmation de migration"]
    Profil["Profil"]
    Suppression["Suppression de compte"]

    subgraph MJ["Surface MJ"]
        Tableau["Tableau de bord"]
        Creation["Création d'un espace"]
        Perso["Espace personnel"]
        Corbeille["Corbeille<br/>espaces et documents"]

        subgraph Preparation["Préparation"]
            Campagne["Vue campagne"]
            Dossiers["Navigation par dossiers"]
            EditeurDoc["Éditeur de document"]
            EditeurScenario["Éditeur de scénario"]
            Recherche["Recherche"]
            Parametres["Paramètres de campagne"]
            Membres["Membres d'un espace"]
        end

        subgraph Session["Vue session MJ : un écran, trois modes"]
            Config["Configuration"]
            Live["LIVE"]
            Closed["Consultation CLOSED"]
            Rapide["Création rapide"]
            Archivee["Session ARCHIVED<br/>lecture seule"]
        end
    end

    subgraph Joueur["Surface joueur"]
        LienSession["Lien de session reçu"]
        LienEspace["Lien d'espace reçu"]
        Nom["Accès par lien<br/>nom de l'espace et du MJ"]
        VueJoueur["Vue joueur"]
        RechercheJoueur["Recherche du joueur"]
        Erreur["Erreur d'accès"]
    end

    Presentation -->|"Ouvrir Haversack"| Accueil
    Accueil -->|"Commencer sans compte"| Perso
    Accueil -->|"Reprendre mon travail"| Tableau
    Accueil -->|"Déjà connecté"| Tableau
    Accueil -->|"Créer un compte"| Inscription
    Accueil -->|"Se connecter"| Connexion
    Inscription <--> Connexion
    Connexion -.->|"Mot de passe oublié ?"| LienMdp
    LienMdp --> NouveauMdp
    NouveauMdp -->|"Mot de passe changé"| Connexion

    Inscription -->|"Adresse et mot de passe"| Code
    Code --> ChoixNom
    Inscription -->|"Google"| ChoixNom
    Connexion --> Tableau
    Connexion -->|"Google, premier accès"| ChoixNom
    ChoixNom -->|"Aucune donnée locale"| Creation
    ChoixNom -->|"Données locales"| Gate
    Gate -->|"Migrer"| Tableau
    Gate -->|"Plus tard"| Tableau
    Tableau -->|"Migration remise à plus tard"| Gate
    Profil -->|"Migration remise à plus tard"| Gate
    Gate <-->|"Terminer une session locale"| Live
    ChoixNom -->|"Venu d'un accès invité<br/>ou d'un lien de session"| VueJoueur

    Tableau <--> Profil
    Profil <-->|"Supprimer"| Suppression
    Suppression -->|"Gérer un espace"| Parametres
    Suppression -->|"Compte supprimé"| Accueil
    Profil -->|"Se déconnecter"| Accueil

    Tableau -->|"+ Nouvelle campagne"| Creation
    Creation -->|"Espace créé"| Campagne
    Tableau <-->|"Ouvrir"| Perso
    Tableau <-->|"Ouvrir"| Campagne
    Tableau <-->|"Ouvrir un espace où l'on joue,<br/>ou sa session d'invité"| VueJoueur
    Tableau -->|"Reprendre la session"| Live
    Tableau <-->|"Espaces supprimés"| Corbeille

    Perso --> Dossiers
    Perso --> EditeurDoc
    Perso --> EditeurScenario
    Perso --> Recherche
    Campagne <--> Dossiers
    Campagne --> EditeurDoc
    Campagne --> EditeurScenario
    Campagne --> Recherche
    Dossiers --> EditeurDoc
    Dossiers <-->|"Documents supprimés"| Corbeille
    Recherche --> EditeurDoc
    Campagne <-->|"Paramètres"| Parametres
    Campagne -->|"Inviter des joueurs"| Parametres
    Parametres <--> Membres

    Campagne <-->|"Configurer la vue"| Config
    Parametres -->|"Configurer dans la vue session"| Config
    Campagne <-->|"Lancer ou reprendre la session"| Live
    Config -->|"Lancer la session"| Live
    Live -->|"Terminer"| Closed
    Closed --> Campagne
    Campagne -->|"Sessions passées"| Closed
    Campagne <-->|"Sessions passées"| Archivee
    Closed -.->|"Archiver"| Archivee
    Live -->|"Créer à la volée"| Rapide
    Closed -->|"Ajouter après coup"| Rapide

    Live -.->|"Génère"| LienSession
    Parametres -.->|"Génère"| LienEspace
    LienSession -->|"Non connecté"| Nom
    LienSession -->|"Connecté"| VueJoueur
    LienSession -->|"Connecté, session complète"| Erreur
    LienSession -->|"Lien inutilisable"| Erreur
    LienEspace -->|"Connecté, devient membre"| VueJoueur
    LienEspace -->|"Non connecté"| Nom
    LienEspace -->|"Connecté, table complète"| Erreur
    LienEspace -->|"Lien inutilisable"| Erreur
    Inscription -->|"Venu d'un lien d'espace"| VueJoueur
    Connexion -->|"Venu d'un lien d'espace ou de session"| VueJoueur
    Inscription -->|"Venu d'un lien, table complète"| Erreur
    Connexion -->|"Venu d'un lien, table complète"| Erreur
    Nom -->|"Lien de session, nom saisi"| VueJoueur
    Nom -->|"Session complète"| Erreur
    Live -.->|"Partage en direct"| VueJoueur
    VueJoueur <--> RechercheJoueur
    Nom -->|"Créer un compte"| Inscription
    Nom -->|"Se connecter"| Connexion
    VueJoueur -->|"Créer un compte"| Inscription

    classDef mj fill:#dbeafe,stroke:#3b82f6,color:#111
    classDef joueur fill:#dcfce7,stroke:#22c55e,color:#111
    classDef commun fill:#fef9c3,stroke:#eab308,color:#111
    class Tableau,Creation,Perso,Campagne,Dossiers,EditeurDoc,EditeurScenario,Recherche,Parametres,Membres,Corbeille,Config,Live,Closed,Rapide,Archivee mj
    class LienSession,LienEspace,Nom,VueJoueur,RechercheJoueur,Erreur joueur
    class Presentation,Accueil,Inscription,Code,ChoixNom,Connexion,LienMdp,NouveauMdp,Gate,Profil,Suppression commun
```

Bleu : surface du MJ. Vert : surface du joueur. Jaune : écrans communs, hors d'un espace.

- **Page de présentation.** Elle vit sur une autre adresse que l'App, et ne sait rien de la personne. C'est l'accueil,
  dans l'App, qui reprend un travail ou mène au tableau de bord ([accueil](../features/mode-local/ecrans.md#accueil)).
- **Invite de compte.** En mode local, une fonction qui demande un compte mène à l'inscription (AR-13). Elle
  peut partir de toute surface du MJ, donc elle n'est pas dessinée.
- **Suppression de compte.** On y arrive par le profil, jamais directement du tableau de bord.
- **Dossiers.** La vue campagne montre déjà les dossiers. L'écran de navigation par dossiers sert à les
  organiser : renommer, réordonner, supprimer, déplacer un document.
- **Du joueur vers le compte.** Un invité ne sort de la surface joueur que pour créer un compte ou, sur l'écran du
  lien, pour se connecter. Un joueur membre revient au tableau de bord, d'où il ouvre son profil. Un ancien invité
  devenu titulaire d'un compte y retrouve sa session par une carte, jusqu'à l'échéance de son accès.
- **Liens.** Un lien de session crée un accès propre à chaque joueur, que le MJ peut révoquer sans toucher
  aux autres. Un lien d'espace fait de la personne un membre : il demande un compte (RB-09-11).
- **Inscription depuis un lien d'espace.** Le code reçu par e-mail et le choix du nom s'y
  intercalent aussi ; la flèche est abrégée.
- **Accès déjà ouvert.** Une personne dont l'accès est encore valide, membre ou invitée, entre même si le lien est
  expiré, épuisé, révoqué ou d'un espace archivé : son accès se vérifie avant l'état du lien (RB-11-06, RB-09-03).
- **« Créer un compte ».** Depuis la vue joueur, ce geste envoie aussi une demande au MJ pour devenir membre. Depuis
  l'écran du lien, il n'en envoie pas (R-SPA-53).

Un nouveau compte sans donnée locale arrive sur la création d'une campagne (UC-10) ; s'il s'est inscrit
depuis un lien d'espace, il arrive dans cet espace. La capture immédiate d'AR-15 vaut pour l'entrée sans
compte.

## Écrans

Tous visent le grand écran et la tablette (AR-07). Pour les parcourir, ouvrir
[les maquettes](../../conception/ux/maquettes/README.md) : les liens du tableau mènent au HTML de chacune, que GitHub
affiche en code et non en image.

| Écran | Pour | Espaces | Feature |
|---|---|---|---|
| [Accueil](../../conception/ux/maquettes/sv1-transversaux/accueil/accueil.dc.html) | Tous | — | [mode local](../features/mode-local/ecrans.md) |
| [Inscription](../../conception/ux/maquettes/sv1-transversaux/inscription/inscription.dc.html) | Tous | — | [comptes](../features/comptes/ecrans.md) |
| [Saisie du code](../../conception/ux/maquettes/sv1-transversaux/saisie-code/saisie-code.dc.html) | Tous | — | [comptes](../features/comptes/ecrans.md) |
| [Connexion](../../conception/ux/maquettes/sv1-transversaux/connexion/connexion.dc.html) | Tous | — | [comptes](../features/comptes/ecrans.md) |
| [Nouveau mot de passe](../../conception/ux/maquettes/sv1-transversaux/nouveau-mot-de-passe/nouveau-mot-de-passe.dc.html) | Tous | — | [comptes](../features/comptes/ecrans.md) |
| [Profil](../../conception/ux/maquettes/sv1-transversaux/profil/profil.dc.html) | Tous | — | [comptes](../features/comptes/ecrans.md) |
| [Suppression de compte](../../conception/ux/maquettes/sv1-transversaux/suppression-compte-rgpd/suppression-compte-rgpd.dc.html) | Tous | — | [comptes](../features/comptes/ecrans.md) |
| [Confirmation de migration](../../conception/ux/maquettes/sv1-transversaux/gate-migration/gate-migration.dc.html) | MJ | Tous | [mode local](../features/mode-local/ecrans.md) |
| [Tableau de bord](../../conception/ux/maquettes/sv2-entree-espace/tableau-de-bord/tableau-de-bord.dc.html) | MJ, joueur membre, ancien invité avec un compte | Tous | [espaces](../features/espaces/ecrans.md) |
| [Création d'un espace](../../conception/ux/maquettes/sv2-entree-espace/creation-espace/creation-espace.dc.html) | MJ | Partagés | [espaces](../features/espaces/ecrans.md) |
| [Vue campagne](../../conception/ux/maquettes/sv3-preparation/vue-campagne/vue-campagne.dc.html) | MJ | Partagés | [espaces](../features/espaces/ecrans.md) |
| [Paramètres de campagne](../../conception/ux/maquettes/sv3-preparation/parametres-campagne/parametres-campagne.dc.html) | MJ | Partagés | [espaces](../features/espaces/ecrans.md) |
| [Membres d'un espace](../../conception/ux/maquettes/sv3-preparation/membres/membres.dc.html) | MJ | Partagés | [espaces](../features/espaces/ecrans.md) |
| [Espace personnel](../../conception/ux/maquettes/sv4-espace-personnel/vue-espace-personnel/vue-espace-personnel.dc.html) | MJ | `PERSONAL` | [espaces](../features/espaces/ecrans.md) |
| [Navigation par dossiers](../../conception/ux/maquettes/sv3-preparation/navigation-dossiers/navigation-dossiers.dc.html) | MJ | Tous | [bibliothèque](../features/bibliotheque/ecrans.md) |
| [Corbeille](../../conception/ux/maquettes/sv3-preparation/corbeille/corbeille.dc.html) | MJ, avec un compte | Tous | [espaces](../features/espaces/ecrans.md), [bibliothèque](../features/bibliotheque/ecrans.md) |
| [Éditeur de document](../../conception/ux/maquettes/sv3-preparation/editeur-document/editeur-document.dc.html) | MJ | Tous | [bibliothèque](../features/bibliotheque/ecrans.md) |
| [Éditeur de scénario](../../conception/ux/maquettes/sv3-preparation/editeur-scenario/editeur-scenario.dc.html) | MJ | Tous | [bibliothèque](../features/bibliotheque/ecrans.md) |
| [Recherche en préparation](../../conception/ux/maquettes/sv3-preparation/recherche-preparation/recherche-preparation.dc.html) | MJ | Tous | [recherche](../features/recherche/ecrans.md) |
| [Vue session MJ](../../conception/ux/maquettes/sv-session/vue-session-mj/vue-session-mj.dc.html) | MJ | Partagés | [sessions](../features/sessions/ecrans.md) |
| [Création rapide](../../conception/ux/maquettes/sv-session/panneau-creation-rapide/panneau-creation-rapide.dc.html) | MJ | Partagés | [sessions](../features/sessions/ecrans.md) |
| [Accès par lien](../../conception/ux/maquettes/sv5-joueur/acces-lien-saisie-nom/acces-lien-saisie-nom.dc.html) | Joueur | Partagés | [sessions](../features/sessions/ecrans.md) |
| [Vue joueur](../../conception/ux/maquettes/sv5-joueur/vue-joueur-base/vue-joueur-base.dc.html) | Joueur | Partagés | [sessions](../features/sessions/ecrans.md) |
| [Recherche du joueur](../../conception/ux/maquettes/sv5-joueur/recherche-joueur/recherche-joueur.dc.html) | Joueur | Partagés | [recherche](../features/recherche/ecrans.md) |
| [Erreur d'accès](../../conception/ux/maquettes/sv5-joueur/erreur-acces/erreur-acces.dc.html) | Joueur | Partagés | [sessions](../features/sessions/ecrans.md) |

La vue session MJ est l'écran prioritaire : elle porte l'hypothèse H2. Sans maquette à ce jour : le
choix du nom et la présentation de l'offre Pro.

## Arbitrages

Un arbitrage qui touche un seul domaine vit avec lui. Les autres sont ici.

| Arbitrage | Sujet | Où il vit |
|---|---|---|
| AR-01 | Ossature de navigation | [Ici](#ar-01--ossature-de-navigation) |
| AR-02 | Préparation et vue session séparées | [Ici](#ar-02--préparation-et-vue-session-séparées) |
| AR-03 | Surface joueur à part | [Ici](#ar-03--surface-joueur-à-part) |
| AR-04 | Vue session épurée par défaut | [Ici](#ar-04--vue-session-épurée-par-défaut) |
| AR-05 | Mots « campagne » et « Espace personnel » | [Ici](#ar-05--mots-campagne-et-espace-personnel) |
| AR-06 | Partage en direct côté joueur | La feature sessions |
| AR-07 | Forme cible des écrans | [Ici](#ar-07--forme-cible-des-écrans) |
| AR-08 | Place des scénarios réutilisables | La feature bibliothèque |
| AR-09 | Trois modes de la vue session | [Ici](#ar-09--trois-modes-de-la-vue-session) |
| AR-10 | Place du lien d'invitation | La feature espaces |
| AR-11 | Navigation dans le contenu | [Ici](#ar-11--navigation-dans-le-contenu) |
| AR-12 | Partager n'est pas épingler | La feature sessions |
| AR-13 | Invite à créer un compte | La feature mode local |
| AR-14 | Surface réduite de l'espace personnel | La feature espaces |
| AR-15 | Capture immédiate à la première ouverture | La feature espaces |
| AR-16 | Dossiers de l'espace personnel | La feature bibliothèque |
| AR-17 | Espace personnel hors du compteur | La feature espaces |
| AR-18 | Configuration dans la vue session seule | La feature sessions |
| AR-19 | Densité d'un écran | [Ici](#ar-19--densité-dun-écran) |
| AR-20 | Dossiers par défaut modifiables | La feature bibliothèque |
| AR-21 | Libellé « Pro » | La feature espaces |
| AR-22 | Espaces archivés | La feature espaces |

### AR-01 — Ossature de navigation

**Décision** : tableau de bord, puis espace, puis préparation ou vue session. L'espace personnel mène
seulement à la préparation, et figure au tableau de bord hors quota. Le joueur entre par un lien ; devenu
membre, il passe aussi par le tableau de bord.

**Raison** : les quatre déterminants de l'[ossature](#ossature) y mènent tous.

**Écarté** : entrer dans un espace sans tableau de bord (UC-02 le demande) ; loger le joueur sous l'espace
(NFR-CONF-01) ; donner une vue session à l'espace personnel, qui n'a pas de joueurs.

**Condition de retour** : aucune.

### AR-02 — Préparation et vue session séparées

**Décision** : deux surfaces distinctes. Configurer la vue session est un mode de cette vue, pas un écran de
réglages.

**Raison** : en session on lit vite et de loin, en préparation on lit posément (NFR-PERF-01, NFR-ACC-04).
US-06-02 demande que la configuration se fasse dans la vue elle-même.

**Écarté** : un seul écran pour les deux ; un panneau de réglages à part.

**Condition de retour** : aucune.

### AR-03 — Surface joueur à part

**Décision** : la vue joueur ne montre rien de la structure du MJ et ne révèle jamais l'existence d'un
document non partagé.

**Raison** : le secret doit tenir sans que le MJ y pense (NFR-CONF-01, RB-06-08, RB-06-24, RB-06-25).

**Écarté** : une vue du MJ filtrée, où un oubli de filtre suffit à tout montrer.

**Condition de retour** : aucune.

### AR-04 — Vue session épurée par défaut

**Décision** : sans configuration, la vue session montre peu. La zone de notes est toujours visible, même
quand on fait défiler. Un panneau condensé montre au moins le titre et le type.

**Raison** : Émilie et Nadia ne configurent pas ; le défaut est réglé pour elles. Des panneaux partout
repousseraient la zone de notes hors de l'écran.

**Écarté** : plusieurs panneaux denses par défaut.

**Condition de retour** : enrichir le défaut si la plupart des MJ configurent dès la première session.

### AR-05 — Mots campagne et Espace personnel

**Décision** : à l'écran, un espace `CAMPAIGN` s'appelle « campagne » et l'espace personnel « Espace
personnel ». « Espace de jeu » n'apparaît jamais.

**Raison** : UC-02 nomme le bouton « Nouvelle campagne », le mot des personas. L'espace personnel n'a ni
joueurs ni session : « campagne » serait faux.

**Écarté** : « espace de jeu », un mot de conception ; « Mes notes » et « Brouillons », absents du glossaire ;
« bibliothèque », qui annonce une fonction d'après le MVP.

**À revoir** : si les entretiens montrent que « Espace personnel » ne parle pas ; et le bouton du one-shot,
quand UC-13 arrivera.

### AR-07 — Forme cible des écrans

**Décision** : grand écran d'ordinateur portable et tablette, avec adaptation entre les deux. Le mobile n'est
pas réalisé au MVP, mais rien ne le bloque : quand la largeur baisse, la vue session garde un panneau actif
et un rail pour changer de panneau, et la zone de notes reste prioritaire.

**Raison** : à table, le MJ lit à distance normale d'un écran posé (NFR-ACC-04).

**Écarté** : une vue joueur mobile dès le MVP ; ne penser que le grand écran.

**Condition de retour** : faire le mobile en priorité si les entretiens montrent que les joueurs viennent
surtout d'un téléphone.

### AR-09 — Trois modes de la vue session

**Décision** : configuration, `LIVE`, consultation `CLOSED`. Le passage est à sens unique, sans pause ni
retour. On lance depuis la vue session ou depuis la vue campagne. Une session interrompue reste `LIVE` et se
reprend en un clic, jusqu'à 24 heures après la dernière action du MJ (R-SES-32).
La disposition est gardée d'un mode à l'autre, et un indicateur montre toujours le mode.

**Raison** : le cycle de vie d'une session est à sens unique (RB-06-21). Sans indicateur, un MJ peut se
croire en session alors qu'elle est terminée.

**Écarté** : trois écrans ; rouvrir une session terminée.

**Condition de retour** : aucune.

### AR-11 — Navigation dans le contenu

**Décision** : les dossiers sont le chemin principal, et un document est dans un seul dossier, « Non
classés » à défaut. La recherche accélère, partout ; elle porte sur le titre au MVP. En session, ses
résultats s'ouvrent dans un panneau latéral, sans quitter la vue.

**Raison** : UC-05 fixe le dossier unique, UC-14 la recherche par titre.

**Écarté** : un document dans plusieurs dossiers.

**Après le MVP** : les documents qui pointent vers celui-ci, avec les relations entre documents (UC-F06).
Leur place est déjà fixée : zone latérale « Référencé par », sous les documents liés, repliée.

**Condition de retour** : aucune.

### AR-19 — Densité d'un écran

**Décision** : trois niveaux de présence.

1. **Plancher garanti** : quelques zones ne disparaissent jamais. En vue session : le mode, le partage, les
   notes, la recherche.
2. **Plafond borné** : quand la place manque, les autres zones se replient dans un ordre fixé d'avance. La
   feature sessions donne cet ordre.
3. **À la demande** : le reste est accessible, jamais au premier plan.

**Raison** : AR-04 ne dit pas quoi faire quand tout est ouvert à la fois. Sans règle, chaque écran
répondrait autrement.

**Écarté** : une règle de repli sans plancher, qui pourrait cacher les notes.

**Condition de retour** : l'ordre de repli se règle dans la fiche de la vue session sans rouvrir ce point.

## Châssis commun

Ce qui entoure tous les écrans et n'est décrit qu'ici, sauf renvoi.

| Composant | Présent | Règle |
|---|---|---|
| Accès au compte | Toute surface du MJ | Ouvre le profil. En mode local, propose de créer un compte. Un MJ qui ne passe pas par le tableau de bord le trouve quand même. Un joueur membre le trouve au tableau de bord |
| Retour | Tout écran de détail | Revient à l'écran qui l'a ouvert, dans l'état où il était. Aucune destination fixe. Exception : la création d'un espace et la vue campagne reviennent toujours au tableau de bord, car un retour qui suit l'historique rouvrirait le formulaire après une création |
| État de synchronisation | Avec un compte | Signale l'attente et la reprise sans couvrir la vue session ni bloquer la saisie (NFR-OFF-04, NFR-OFF-05) |
| Serveur injoignable | Avec un compte, à l'ouverture | Le dit et propose « Réessayer ». Ne déconnecte pas |
| Reconnexion | Avec un compte, quand la connexion prend fin | Une fenêtre au-dessus de l'écran, sans perdre la saisie (R-ACC-23) |
| Messages | Partout | Sous le champ pour une saisie refusée ; dans la page, avec « Réessayer », pour un chargement en échec ; dans la page ou la fenêtre du formulaire, la saisie gardée, pour l'envoi d'un formulaire en échec ; en notification pour le résultat d'une action. Le texte dit « vous » |
| Accessibilité | Partout | Un titre `h1` sur chaque écran, visible ou caché à la vue ; focus toujours visible, ordre du clavier qui suit l'écran, changements annoncés sans action (NFR-ACC-01, NFR-ACC-02) |
| Recherche | Toute surface du MJ dans un espace ouvert, et en tête de la vue joueur (UC-14 A4) | Dans la feature recherche |
| Bandeaux du mode local | Toute surface du MJ, sans compte | Deux bandeaux séparés, dans la feature mode local |
| Statut de session et partage | Vue session | Dans la feature sessions |

L'état de synchronisation et les bandeaux du mode local sont distincts : le premier parle du réseau, les
seconds de la durée et de la confidentialité des données de l'appareil.

## Termes de région

Une région garde le même nom dans toutes les fiches. Un terme du produit suit le glossaire et n'est pas
renommé ici. Ajouter à ce tableau tout nouveau nom employé sur plusieurs écrans.

| Région | Sens |
|---|---|
| Tableau de bord | Liste des espaces dont on est propriétaire ou membre, et de la session suivie comme invité |
| Vue campagne | Centre d'un espace partagé : dossiers, documents, session, paramètres |
| Panneau de dossiers | Contenu d'un dossier choisi, dans la vue session |
| Panneau des documents épinglés | Documents épinglés de la session, toujours accessible |
| Panneau latéral | Zone secondaire qui s'ouvre sans quitter la vue |
| Zone de notes | Saisie des notes de session, toujours visible (AR-04) |
| Barre de recherche | Saisie de la recherche |
| Rail de bascule | Change de panneau quand l'écran est étroit (AR-07) |
| Formulaire de création rapide | Saisie minimale en session (UC-07) : seul le titre est obligatoire. À ne pas confondre avec la note rapide de la bibliothèque (R-LIB-07) |
| Indicateur de statut de session | Montre le mode de la vue session (AR-09) |
| Indicateur de partage | Montre ce que les joueurs voient en ce moment (AR-12) |
| Bandeau de durabilité | Prévient que les données de l'appareil peuvent disparaître |
| Bandeau de confidentialité | Prévient que toute personne utilisant cet appareil peut lire les données |
| Invite contextuelle | Proposition non bloquante, au moment où une fonction demande plus (AR-13) |
| Confirmation de migration | Écran qui demande confirmation avant d'envoyer les espaces locaux vers le compte |
| Zone d'accès via fournisseur externe | Connexion en un geste, avec Google au MVP |
| Zone de navigation par dossiers | Arborescence d'un espace |
| Liste des documents | Documents du dossier courant, le plus récemment modifié d'abord (R-LIB-58) : titre, type et visibilité, dont le repère « lu par son joueur » (R-LIB-51) |
| Zone d'accès à la vue session | Lance, configure ou reprend la session, depuis la vue campagne |
| Zone d'accès aux paramètres | Mène aux paramètres, depuis la vue campagne |
| Zone d'information du lien | Nom de l'espace et du MJ, avant la saisie du nom. La même pour un lien de session et un lien d'espace (R-ACC-09) |
| Formulaire de saisie du nom | Le nom d'un invité sans compte, et son attestation des 16 ans |
| Zone d'information RGPD | Dit à l'invité qui garde quoi, pourquoi, combien de temps, et comment exercer ses droits |
| Zone de documents partagés | Documents visibles par le joueur, dans la vue joueur |
| Zone de fiche de personnage | Fiche du personnage associé par le MJ |
| Zone de notes du joueur | Ses notes en privé (joueur), après le MVP |
| Zone de message d'erreur | Même message pour tout lien inutilisable, sans dire pourquoi |

## Maquettes

Les [maquettes](../../conception/ux/maquettes/README.md) montrent chaque écran en basse fidélité. En cas
d'écart, le texte fait foi.

Une nouvelle fiche suit le [gabarit](../../conception/ux/gabarit-ecran.md).

## Identité visuelle

Il n'y a pas encore de logo ni de charte graphique. Les couleurs et les polices des maquettes n'engagent rien : une
palette provisoire en part, et [le système de design](../architecture/systeme-de-design.md) permet de la changer sans
toucher aux composants.
