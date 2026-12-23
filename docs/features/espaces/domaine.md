---
type: feature
title: "Espaces : domaine"
description: Les agrégats, états, événements, ports, flux et tables de la feature espaces, pour qui va la coder.
---

# Espaces : domaine

Une part est codée : l'agrégat `Space` avec `id`, `ownerId`, `name`, `description`, `gameSystem`, `type` et
`Create()`, l'énumération `SpaceType` sans `PERSONAL`, la table `Spaces` avec les colonnes de ces champs, de l'audit,
de la version et de la date du tri, la liste des espaces d'un propriétaire, la limite d'espaces actifs à la création,
la lecture de cette limite avec le nombre d'espaces actifs d'un compte, l'événement `SpaceCreated`, qui porte
l'identifiant de l'espace et l'heure, le port `ISpaceAccess`, qui ne reconnaît que le propriétaire, le port
`ISpaceDirectory`, qui énumère les espaces par lots et dit lesquels existent encore, sans leur type, et, à la
suppression d'un compte, l'effacement de ses espaces, de leurs dossiers et de leurs documents. Un espace naît sans son
membre `OWNER` : `SpaceMemberships` attend le
[ticket T57](https://github.com/Pierre-MarieMarchio/haversack/issues/65), qui devra aussi créer ce membre pour les
espaces déjà là. Jusque-là, `ownerId` seul dit à qui est l'espace.

Le reste n'est pas codé. Les noms de types et d'opérations sont ceux à employer ; leurs signatures se fixeront avec le
code. Les règles citées par leur identifiant sont dans [Règles](regles.md).

## Types d'espace

Un seul objet, `Space`, pour les trois types. Les différences sont dans le comportement.

| Comportement | `CAMPAIGN` | `ONE_SHOT` | `PERSONAL` |
|---|---|---|---|
| Usage | Plusieurs séances, un groupe stable | Une séance, un groupe qui change | Le contenu hors campagne d'une personne |
| Création | Par le MJ | Par le MJ, même formulaire | Automatique, à la naissance du compte (R-SPA-05) |
| Membres et invités | Oui | Oui | Non, le propriétaire seul |
| Sessions | Plusieurs | Une attendue, sans l'imposer | Aucune |
| Archivage et suppression | Oui | Oui | Non |
| Compte dans la limite | Oui, si actif | Oui, si actif | Non |

Au MVP, `CAMPAIGN` et `ONE_SHOT` se comportent de la même façon.

En mode local, il n'y a ni compte ni propriétaire. L'espace personnel local rejoint celui du compte à la
migration.

## Agrégats

```mermaid
classDiagram
    class Space {
        <<agrégat>>
        +id
        +ownerId
        +name
        +description
        +gameSystem
        +type : SpaceType
        +status : SpaceStatus
        +trashedAt
        +statusBeforeTrash
        +Create()
        +ChangeDetails()
        +Join()
        +RequestMembership()
        +ActivateMember()
        +RemoveMember()
        +AssociateCharacter()
        +DissociateCharacter()
        +CreateInvitation()
        +RevokeInvitation()
        +Archive()
        +Unarchive()
        +Trash()
        +Restore()
    }
    class SpaceMembership {
        +userId
        +role : MemberRole
        +status : MembershipStatus
        +characterIds
        +joinedAt
        +removedAt
    }
    class Invitation {
        +id
        +token : InvitationToken
        +type : InvitationType
        +scope : InvitationScope
        +sessionId
        +expiresAt
        +maxUses
        +usedCount
        +revokedAt
        +createdAt
    }
    class GuestAccess {
        <<agrégat>>
        +id
        +spaceId
        +sessionId
        +userId
        +displayName
        +tokenHash
        +characterId
        +status : GuestAccessStatus
        +expiresAt
        +endedAt
        +Grant()
        +AssociateCharacter()
        +DissociateCharacter()
        +LinkAccount()
        +SetExpiry()
        +Revoke()
        +Convert()
    }
    class SpaceType {
        <<énumération>>
        CAMPAIGN
        ONE_SHOT
        PERSONAL
    }
    class SpaceStatus {
        <<énumération>>
        ACTIVE
        ARCHIVED
        FROZEN
        TRASHED
    }
    class MemberRole {
        <<énumération>>
        OWNER
        GM
        PLAYER
    }
    class MembershipStatus {
        <<énumération>>
        PENDING
        ACTIVE
        REMOVED
    }
    class InvitationScope {
        <<énumération>>
        SPACE
        SESSION
    }
    class InvitationType {
        <<énumération>>
        LINK
        EMAIL
    }
    class InvitationStatus {
        <<énumération>>
        ACTIVE
        REVOKED
        EXPIRED
    }
    class GuestAccessStatus {
        <<énumération>>
        ACTIVE
        EXPIRED
        REVOKED
        CONVERTED
    }

    Space "1" *-- "1..*" SpaceMembership
    Space "1" *-- "0..*" Invitation
    GuestAccess ..> Space : par identifiant
    Space --> SpaceType
    Space --> SpaceStatus
    SpaceMembership --> MemberRole
    SpaceMembership --> MembershipStatus
    Invitation --> InvitationScope
    Invitation --> InvitationType
    Invitation --> InvitationStatus
    GuestAccess --> GuestAccessStatus
```

`FROZEN`, `GM` et `EMAIL` ne servent pas au MVP. Le gel est dans
[UC-15](besoin.md#uc-15--geler-les-espaces-au-retour-en-gratuit).

**`Space`** protège ses membres et ses invitations : un seul propriétaire, un seul joueur par personnage, aucune
invitation dans un espace personnel (R-SPA-01, R-SPA-06, RB-11-18).

**`SpaceMembership`** relie un compte à l'espace. Le propriétaire en a une aussi, avec le rôle `OWNER` ;
`ownerId` répète cette information pour compter les espaces d'un compte. Le personnage actif n'y est pas :
c'est un choix de l'écran (RB-12-07).

**`Invitation`** est un lien. Elle ne garde pas qui l'a utilisée.

**`GuestAccess`** est un agrégat à part, car il vit et finit avec une session, pas avec l'espace. `userId` est
vide pour une personne sans compte. `displayName` et `tokenHash` sont vides quand `userId` est rempli : le nom vient
alors de la feature profiles, et le compte remplace le cookie.

| Objet valeur | Règle |
|---|---|
| `InvitationToken` | UUID v4 d'un générateur cryptographique, unique, fixe (R-SPA-19) |

Un accès invité n'a pas de jeton dans une adresse. Un invité sans compte est reconnu par un cookie (R-SPA-44), dont
`tokenHash` garde l'empreinte ([détail](../../architecture/acces-aux-espaces.md#le-cookie-dinvité)).

## États

### Espace

```mermaid
stateDiagram-v2
    state "Effacé" as Efface
    [*] --> ACTIVE : créer
    ACTIVE --> ARCHIVED : archiver, sans session LIVE
    ARCHIVED --> ACTIVE : désarchiver, si la limite le permet
    ACTIVE --> TRASHED : supprimer, sans session LIVE
    ARCHIVED --> TRASHED : supprimer
    TRASHED --> ACTIVE : restaurer un espace actif, si la limite le permet
    TRASHED --> ARCHIVED : restaurer un espace archivé
    TRASHED --> Efface : après 30 jours
    ACTIVE --> FROZEN : geler, après le MVP
    FROZEN --> ACTIVE : dégeler, après le MVP
    Efface --> [*]
```

Dans un espace `ARCHIVED`, `RemoveMember()`, qui sert aussi à refuser une demande, `RevokeInvitation()` et `Revoke()`
restent permis au propriétaire, et rien d'autre hors désarchivage et corbeille (R-SPA-10).

Un espace personnel reste `ACTIVE`, puis est effacé avec le compte. La suppression du compte efface aussi ses
autres espaces, depuis n'importe quel état (R-SPA-17). Les adresses des membres se lisent avant l'effacement, qui
retire leurs appartenances ; les e-mails partent une fois l'effacement enregistré (R-SPA-45).

### Invitation

```mermaid
stateDiagram-v2
    [*] --> ACTIVE : créer
    ACTIVE --> EXPIRED : date passée ou utilisations épuisées
    ACTIVE --> REVOKED : révoquer
    EXPIRED --> [*]
    REVOKED --> [*]
```

`EXPIRED` n'est pas enregistré : il se calcule à la lecture, avec la date et le compteur. Aucun événement ne
l'annonce. Archiver l'espace rend le lien inutilisable sans changer son état.

### Membre

```mermaid
stateDiagram-v2
    [*] --> ACTIVE : créer l'espace, rôle OWNER
    [*] --> PENDING : ouvrir un lien d'espace, ou convertir un accès invité
    PENDING --> ACTIVE : tout de suite avec un lien d'espace, sinon par accord du MJ
    PENDING --> REMOVED : demande refusée
    ACTIVE --> REMOVED : retirer, sauf le propriétaire
    REMOVED --> PENDING : ouvrir un lien d'espace, créé après un éventuel retrait
```

`removedAt` n'est rempli que par le retrait d'un membre actif, et reste ensuite. Un refus ne le touche pas : c'est ce
qui distingue un membre retiré d'un invité refusé (R-SPA-25, R-SPA-51).

### Accès invité

```mermaid
stateDiagram-v2
    [*] --> ACTIVE : ouvrir un lien de session
    ACTIVE --> EXPIRED : 24 heures après la clôture
    ACTIVE --> REVOKED : révoquer
    ACTIVE --> CONVERTED : créer un compte depuis la vue joueur
    CONVERTED --> EXPIRED : 24 heures après la clôture
    CONVERTED --> REVOKED : révoquer, ou retirer le membre
    EXPIRED --> [*] : effacé 90 jours après
    REVOKED --> [*] : effacé 90 jours après
```

Un accès `CONVERTED` garde les mêmes droits et la même échéance (R-SPA-31). Le geste choisit l'opération, pas l'âge du
compte (R-SPA-53) :

| Geste | Opération | Résultat |
|---|---|---|
| « Créer un compte », depuis la vue joueur | `Convert()` | Accès `CONVERTED`, et une appartenance `PENDING` |
| Le même, dans un espace archivé entre-temps | `LinkAccount()` | Accès `ACTIVE` relié au compte, sans demande (R-SPA-10) |
| Ouvrir le lien avec son compte, ou s'y connecter ou s'y inscrire depuis l'écran du lien | `Grant()`, ou `LinkAccount()` si le navigateur porte déjà un accès à cette session | Accès `ACTIVE` relié au compte, sans demande |

Se connecter ailleurs dans l'application ne relie rien : c'est l'ouverture du lien qui le fait. Si le compte a déjà
accès à la session, l'accès du navigateur est révoqué, et son personnage passe à l'accès gardé s'il n'en a pas déjà un
(R-SPA-52). Retirer un membre révoque aussi son accès relié, dans la même transaction
(RB-11-12).

L'expiration se vérifie à chaque lecture avec `expiresAt`. Elle ne dépend donc pas du passage qui met l'état à
jour.

## Événements

Un événement part après l'enregistrement, en mémoire, au plus une fois
([ADR 0002](../../decisions/0002-les-evenements-apres-le-commit-sans-outbox.md)). La dernière colonne dit comment
l'effet est obtenu si l'événement se perd.

### Émis

| Événement | Quand | Qui réagit | Si l'événement se perd |
|---|---|---|---|
| `SpaceCreated` | Un espace est créé | bibliothèque crée les dossiers de départ, puis sessions la configuration de la vue, sauf pour `PERSONAL`. Pour un espace importé, aucun dossier ne s'ajoute | Un passage régulier de bibliothèque crée les dossiers ; la configuration naît à la première ouverture de la vue |
| `MemberJoined` | Un membre est ajouté, en attente ou actif | Personne au MVP | Sans effet |
| `MemberActivated` | Un membre devient actif | Personne au MVP | L'accès est lu en base |
| `MemberRemoved` | Un membre est retiré | sessions, qui fait fermer sa connexion par le canal en direct | Le contrôle à chaque envoi la ferme |
| `CharacterAssociated`, `CharacterDissociated` | Une association change | sessions, qui fait signaler au joueur de relire sa vue | La vue se relit à intervalle régulier |
| `InvitationCreated`, `InvitationRevoked` | Un lien change | Personne au MVP | Sans effet |
| `SpaceArchived`, `SpaceUnarchived` | L'espace change d'état | Personne : bibliothèque et sessions lisent l'état par `ISpaceAccess` | Sans effet |
| `SpaceTrashed` | L'espace passe en corbeille | sessions, qui fait fermer ses connexions | Le contrôle à chaque envoi les ferme |
| `SpaceRestored` | L'espace revient | Personne au MVP | Sans effet |
| `GuestAccessCreated` | Un invité entre | sessions, qui fait signaler au MJ de relire sa vue | Elle se relit à intervalle régulier |
| `GuestAccessExpired`, `GuestAccessRevoked` | Un accès prend fin | sessions, qui fait fermer la connexion | Le contrôle à chaque envoi la ferme |
| `GuestAccessConverted` | Un invité crée son compte depuis la vue joueur | Personne au MVP | Sans effet |

Le canal en direct n'écoute pas ces événements lui-même : sessions les reçoit et le prévient
([temps réel](../../architecture/temps-reel.md)).

Le template demande de lister chaque événement sans consommateur
([comment](../../guides/appeler-une-autre-feature.md#le-laisser-non-consommé)). Mieux vaut n'écrire un événement de
la colonne « Personne au MVP » que le jour où quelqu'un en a besoin.

### Reçus

| Fait | Source | Réaction | Rattrapage |
|---|---|---|---|
| `UserAccountCreated` | [Comptes](../comptes/domaine.md) | Créer son espace personnel (R-SPA-05) | S'il manque, il est créé à la première ouverture des espaces |
| `DocumentsPurged` | [bibliothèque](../bibliotheque/domaine.md) | Retirer les associations à un personnage effacé | Un passage régulier demande à bibliothèque lesquels existent encore |
| `UserAccountDeleted` | [Comptes](../comptes.md#supprimer-un-compte) | Effacer ses espaces, ses appartenances, ses accès invités et le registre de ses imports, puis prévenir les membres de ses espaces (R-SPA-45) | Le passage du template sur les données orphelines |
| Une session est close | La feature sessions | Fixer la fin des accès invités à 24 heures plus tard | Un passage régulier relit les sessions closes |

## Ports

### Offerts

| Port | Pour | Réponse |
|---|---|---|
| `ISpaceAccess` | bibliothèque, sessions avec son canal en direct, et recherche | Ce que l'appelant peut faire dans un espace, ou rien ([description](../../architecture/acces-aux-espaces.md#le-port-ispaceaccess)) |
| Espaces accessibles | Une feature qui lit sur plusieurs espaces | Les identifiants des espaces de l'appelant |
| Espaces existants | bibliothèque, pour son passage de rattrapage | Les espaces et leur type, par petits lots, pour créer les dossiers manquants. Parmi une liste d'identifiants, ceux qui existent encore |
| Fiches associées | bibliothèque, pour le repère « lu par son joueur » (R-LIB-51) | Parmi ces fiches d'un espace, celles qu'un membre actif ou un invité en cours lit comme son personnage, sans dire qui |
| Joueurs d'une session | sessions, pour la vue du MJ | Les membres et les invités qui y ont accès, avec nom, état et personnages, et si la limite de joueurs est atteinte (RB-09-21) |

### Demandés

| Besoin | À qui | Usage |
|---|---|---|
| L'espace a-t-il une session `LIVE` ? | sessions | Refuser l'archivage et la suppression (RB-02-21, R-SPA-40) |
| Parmi ces espaces, lesquels ont une session `LIVE`, et laquelle ? | sessions | Montrer « session en cours » au tableau de bord et la reprendre |
| Quelles sessions de cet espace sont terminées : titre, dates, état ? | sessions | Les lister dans la vue campagne |
| Cette session existe-t-elle dans cet espace ? | sessions | Créer un lien de session (R-SPA-21) |
| Quelle session est close, et depuis quand ? | sessions | Fixer la fin des accès |
| Ce document est-il un personnage de cet espace ? | bibliothèque | Associer un personnage (R-SPA-26) |
| Quel nom affiche ce compte ? | profiles | Lister les membres, et nommer le MJ sur l'écran d'un lien (R-SPA-49) |
| Quels comptes existent encore ? | comptes, par `IUserAccountDirectory` | Effacer les données orphelines |
| Quelles sont l'adresse et la langue de ce compte ? | comptes, par `IUserAccountDirectory` | Prévenir les membres d'un espace effacé avec un compte (R-SPA-45) |
| Envoyer un e-mail | [Email](../email.md), du template | Le même envoi |
| Lire tout le contenu d'un espace | bibliothèque, sessions | Exporter l'espace, pour son propriétaire. Le fichier est un ZIP, images jointes (R-LOC-14) |
| Importer le contenu d'un espace local | bibliothèque, sessions | Écrire dans la même transaction que l'espace, dossiers compris ([migration](../mode-local/domaine.md#import-dun-espace)) |
| Effacer tout le contenu d'un espace | Chaque feature qui en a | Effacer les espaces d'un compte supprimé (R-SPA-17) ; à coder, vider la corbeille, fichiers image compris (R-SPA-14) |

Pour l'effacement, plusieurs features répondent à la même demande. Le port, `ISpaceContentErasure`, est donc déclaré
une seule fois, dans les ports communs, et chacune l'implémente
([comment](../../guides/appeler-une-autre-feature.md#un-port-décriture)). Il prépare l'effacement sans enregistrer :
le contenu et ses espaces partent dans le même enregistrement, ou aucun ne part. La bibliothèque l'implémente pour les
dossiers et les documents.

## Flux

### Créer un espace

```mermaid
sequenceDiagram
    actor MJ
    participant A as Comptes
    participant S as Feature spaces
    participant L as Feature bibliothèque
    participant V as Feature sessions

    alt Campagne ou one-shot
        MJ->>S: Créer (nom, type, description, système)
        S->>S: Prendre le verrou du compte
        alt Verrou tenu plus de 10 secondes
            S-->>MJ: Refus, réessayer
        else Verrou obtenu
            S->>S: Compter les espaces partagés actifs
            alt Limite atteinte
                S-->>MJ: Refus, avec la limite
            else Place disponible
                S->>S: Créer l'espace et son membre OWNER, puis enregistrer
                S-->>MJ: Espace créé
                S--)L: SpaceCreated, une fois la transaction validée
                L->>L: Créer les 4 dossiers et Non classés
                L--)V: Dossiers de départ créés
                V->>V: Créer la configuration de la vue session
            end
        end
    else Espace personnel
        alt Compte créé
            A--)S: UserAccountCreated
        else Espace manquant
            MJ->>S: Ouvrir ses espaces pour la première fois
        end
        S->>S: Créer l'espace PERSONAL, s'il n'existe pas
        S--)L: SpaceCreated
        L->>L: Créer Non classés seul
    end
    Note over S,V: Les réactions suivent l'enregistrement.<br/>Ce qui manque est rattrapé.
```

Un passage régulier de bibliothèque crée les dossiers manquants. La configuration manquante naît à la première
ouverture de la vue session.

Les dossiers naissent après l'enregistrement de l'espace, mais avant la réponse à la création. Ils ne manquent que si la
réaction a échoué, jusqu'au passage de rattrapage : la [vue campagne](ecrans.md#vue-campagne) le dit et propose
« Réessayer », sans nouvel essai d'elle-même.

Un espace importé arrive avec ses dossiers, écrits dans la même transaction que lui
([import](../mode-local/domaine.md#import-dun-espace)). La réaction à `SpaceCreated` n'en ajoute pas.

L'événement qui annonce un compte peut se perdre : l'espace personnel naît alors à la première ouverture des espaces.
L'index unique évite d'en créer deux (R-SPA-05).

### Inviter un joueur

```mermaid
sequenceDiagram
    actor MJ
    participant S as Feature spaces

    MJ->>S: Créer un lien (portée, expiration, utilisations)
    S->>S: Vérifier OWNER, espace partagé et actif
    S->>S: Créer l'invitation et son jeton, puis enregistrer
    S-->>MJ: Lien à copier
    MJ->>MJ: Partager le lien (Discord, WhatsApp, e-mail)
```

### Rejoindre par un lien d'espace

```mermaid
sequenceDiagram
    actor J as Joueur
    participant S as Feature spaces
    participant A as Comptes

    J->>S: Ouvrir le lien
    S->>S: Vérifier l'espace et l'accès existant, puis l'invitation
    alt Invitation inconnue, ou espace en corbeille
        S-->>J: Ce lien n'est pas utilisable
    else Connecté et déjà membre, quel que soit l'état du lien
        S-->>J: Ouvrir l'espace, sans rien compter
    else Expirée, épuisée, révoquée, ou espace archivé
        S-->>J: Ce lien n'est pas utilisable
    else Utilisable
        opt Pas encore connecté
            S-->>J: Nom de l'espace et du MJ, puis se connecter ou créer un compte
            J->>A: Connexion, ou inscription avec le code reçu
            J->>S: Reprendre avec le même lien
        end
        alt Déjà membre
            S-->>J: Ouvrir l'espace, sans rien compter
        else Retiré après la création du lien
            S-->>J: Ce lien n'est pas utilisable
        else Limite de 6 joueurs atteinte
            S-->>J: Ce lien n'est pas utilisable
        else Place disponible
            S->>S: Appartenance PENDING, puis ACTIVE
            S->>S: Compter une utilisation, puis enregistrer
            S-->>J: Ouvrir l'espace
        end
    end
```

### Entrer par un lien de session

```mermaid
sequenceDiagram
    actor J as Joueur
    participant S as Feature spaces
    participant A as Comptes

    J->>S: Ouvrir le lien
    S->>S: Vérifier l'espace et l'accès existant, puis l'invitation et la session
    alt Invitation inconnue, ou espace en corbeille
        S-->>J: Ce lien n'est pas utilisable
    else Membre connecté, ou compte qui a déjà un accès valide à cette session
        opt Le navigateur porte un autre accès
            S->>S: Le révoquer, son personnage passe à l'accès gardé s'il n'en a pas
        end
        S-->>J: Ouvrir la session avec cet accès, sans rien compter
    else Compte déjà révoqué de cette session, ou membre retiré après la création du lien
        S-->>J: Ce lien n'est pas utilisable
    else Le navigateur porte un accès valide à cette session
        opt Connecté
            S->>S: Relier cet accès au compte, puis enregistrer
        end
        S-->>J: Ouvrir la session, sans rien compter
    else Lien expiré, épuisé ou révoqué, session close depuis 24 heures, ou espace archivé
        S-->>J: Ce lien n'est pas utilisable
    else Aucun accès à cette session
        opt Pas connecté
            S-->>J: Nom de l'espace et du MJ, information RGPD, Se connecter, Créer un compte
            break La personne choisit « Se connecter » ou « Créer un compte »
                J->>A: Connexion, ou inscription
                J->>S: Reprendre avec le même lien, depuis le début
            end
            J->>S: Nom d'affichage et attestation d'âge
        end
        alt Limite de 6 joueurs atteinte
            S-->>J: Ce lien n'est pas utilisable
        else Place disponible
            S->>S: Créer un accès invité personnel, relié au compte s'il y en a un
            S->>S: Compter une utilisation, puis enregistrer
            S-->>J: Ouvrir la session
        end
    end
```

### Conversion d'un invité

Un invité sans compte choisit « Créer un compte » dans la vue joueur. Son accès continue ; devenir membre demande
l'accord du MJ. Le déroulement est le même si le compte existait déjà, par exemple avec Google (R-SPA-53).

```mermaid
sequenceDiagram
    actor J as Invité
    participant A as Comptes
    participant S as Feature spaces
    actor MJ

    J->>A: S'inscrire depuis la vue joueur
    A-->>J: Code envoyé par e-mail
    J->>A: Saisir le code
    A-->>J: Compte ouvert et connecté
    J->>S: Convertir mon accès invité avec ce compte
    S->>S: Vérifier que l'accès est bien celui de l'appelant
    break Espace archivé entre-temps
        S->>S: Relier l'accès au compte, sans demande
        S-->>J: Même session, et pas de demande envoyée
    end
    S->>S: Accès CONVERTED et appartenance PENDING, avec son personnage, enregistrés ensemble
    S-->>J: Même session, mêmes droits, même échéance
    MJ->>S: Voir la demande dans la liste des membres
    alt Le MJ accepte, sous la limite de 6 joueurs
        S->>S: Appartenance ACTIVE
    else Le MJ accepte, limite atteinte
        S-->>MJ: Refus expliqué, la demande reste PENDING
    else Le MJ refuse
        S->>S: Appartenance REMOVED, accès invité inchangé
    end
```

La feature espaces ne crée pas de compte, et la feature comptes ne connaît pas les invités : c'est l'application
cliente qui enchaîne les deux demandes. La seconde doit prouver l'accès invité **et** le compte. Si elle échoue, le
compte existe, l'accès invité aussi, et elle peut être refaite. « Convertir » et « relier », depuis l'écran du lien,
sont deux demandes distinctes : le serveur n'a pas à deviner le geste.

Si le compte retrouvé a déjà accès à la session, R-SPA-52 dit quel accès reste. S'il est membre, il n'y a pas de
demande ; si sa demande attend déjà, il n'y en a pas de deuxième.

Le personnage de l'invité passe à l'appartenance `PENDING` (R-SPA-41) : sinon, un autre joueur pourrait le
prendre entre-temps. Jusqu'à l'accord du MJ, l'invité le lit par son accès invité.

### Associer un personnage à un membre

```mermaid
sequenceDiagram
    actor MJ
    participant S as Feature spaces
    participant L as Port de bibliothèque

    MJ->>S: Associer (membre, personnage)
    S->>L: Ce document est-il un personnage de cet espace ?
    L-->>S: Oui
    S->>S: Vérifier qu'aucun autre joueur ne l'a
    alt Personnage libre
        S->>S: Ajouter l'association, puis enregistrer
        S-->>MJ: Personnage associé
    else Déjà associé
        S-->>MJ: Refus, avec le nom du joueur
    end
```

### Supprimer, puis effacer un espace

```mermaid
sequenceDiagram
    actor P as Propriétaire
    participant S as Feature spaces
    participant T as Passage régulier
    participant L as Feature bibliothèque
    participant V as Feature sessions
    participant A as Comptes
    participant E as E-mail

    P->>S: Supprimer l'espace
    break Une session est LIVE
        S-->>P: Refus, terminer la session d'abord
    end
    S->>S: État TRASHED et date, puis enregistrer
    S-->>P: Confirmé, effacement dans 30 jours
    opt Pendant 30 jours
        P->>S: Restaurer
        S->>S: Retour à l'état précédent, si la limite le permet
    end

    T->>S: Espaces en corbeille depuis plus de 30 jours ?
    loop Un espace à la fois, une transaction par espace
        T->>V: Effacer le contenu de l'espace (port commun)
        T->>L: Effacer le contenu de l'espace, images comprises (port commun)
        T->>S: Effacer accès, invitations, membres, puis l'espace
        T->>T: Enregistrer tout, ou rien
    end

    A--)S: UserAccountDeleted
    S->>A: Adresse et langue des autres membres actifs, hors espaces en corbeille
    S->>S: Effacer de la même façon ses espaces, sans attendre
    S->>S: Effacer ses appartenances ailleurs
    S--)E: Prévenir ces membres, une fois l'effacement enregistré
```

- Les features partagent la même base métier : une seule transaction couvre tout l'espace. Un échec laisse
  l'espace en corbeille, et le passage suivant recommence.
- Aucune clé étrangère ne relie deux features. Chacune efface ses propres lignes, dans l'ordre qui lui
  convient.
- Le passage tient un [bail](../taches-de-fond.md#baux) : deux instances ne vident pas la corbeille en même
  temps. La version de la ligne départage une restauration et un effacement simultanés (R-SPA-15).

Supprimer un espace pendant une session `LIVE` est refusé, comme l'archiver (R-SPA-40) : les joueurs
perdraient la partie en cours.

## Données

Les tables de la feature sont dans son propre schéma. Les colonnes qui désignent un compte, une session ou un
document sont de simples identifiants, sans clé étrangère : le template interdit tout lien entre schémas
([modèle de persistance](../../architecture/modele-de-persistance.md#une-seule-base-un-schéma-par-feature)).

```mermaid
erDiagram
    Spaces ||--|{ SpaceMemberships : "a pour membres"
    Spaces ||--o{ Invitations : "a pour liens"
    Spaces ||--o{ GuestAccesses : "accueille"
    SpaceMemberships ||--o{ MembershipCharacters : "joue"

    Spaces {
        uuid Id PK
        uuid OwnerId "compte, sans clé étrangère"
        varchar Name "100"
        varchar Description "1000, facultatif"
        varchar GameSystem "100, facultatif"
        varchar Type "CAMPAIGN, ONE_SHOT, PERSONAL"
        varchar Status "ACTIVE, ARCHIVED, FROZEN, TRASHED"
        timestamptz TrashedAt "facultatif"
        varchar StatusBeforeTrash "facultatif"
        timestamptz CreatedAt
        uuid CreatedBy "facultatif"
        timestamptz LastModifiedAt "facultatif"
        uuid LastModifiedBy "facultatif"
        timestamptz LastChangedAt "calculée par la base"
    }
    SpaceMemberships {
        uuid SpaceId PK, FK
        uuid UserId PK "compte, sans clé étrangère"
        varchar Role "OWNER, GM, PLAYER"
        varchar Status "PENDING, ACTIVE, REMOVED"
        timestamptz JoinedAt
        timestamptz RemovedAt "facultatif"
    }
    MembershipCharacters {
        uuid SpaceId PK, FK
        uuid UserId PK, FK
        uuid CharacterId PK "document, sans clé étrangère"
    }
    Invitations {
        uuid Id PK
        uuid SpaceId FK
        uuid Token UK
        varchar Type "LINK, EMAIL"
        varchar Scope "SPACE, SESSION"
        uuid SessionId "si SESSION, sans clé étrangère"
        timestamptz ExpiresAt "facultatif"
        int MaxUses "vide si illimité"
        int UsedCount "0 au départ"
        timestamptz RevokedAt "facultatif"
        timestamptz CreatedAt
    }
    GuestAccesses {
        uuid Id PK
        uuid SpaceId FK
        uuid SessionId "sans clé étrangère"
        uuid UserId "facultatif, sans clé étrangère"
        varchar DisplayName "100, vide si compte"
        varchar TokenHash UK "empreinte du jeton, vide si compte"
        uuid CharacterId "facultatif, sans clé étrangère"
        varchar Status "ACTIVE, EXPIRED, REVOKED, CONVERTED"
        timestamptz ExpiresAt "vide tant que la session dure"
        timestamptz EndedAt "facultatif"
        timestamptz CreatedAt
    }
```

| Contrainte | Tient |
|---|---|
| `Spaces` : `OwnerId` unique quand le type est `PERSONAL` | R-SPA-05 |
| `SpaceMemberships` : clé `SpaceId` et `UserId` | R-SPA-24 |
| `SpaceMemberships` : un seul `OWNER` par espace | RB-02-02 |
| `MembershipCharacters` : `CharacterId` unique | RB-11-18, entre membres |
| `GuestAccesses` : `CharacterId` unique parmi les accès en cours | R-SPA-27, entre invités |
| `GuestAccesses` : `SessionId` et `UserId` uniques ensemble parmi les accès en cours | Un seul accès par compte et par session |
| `GuestAccesses` : `TokenHash` unique | R-SPA-44 |
| `Invitations` : `Token` unique | R-SPA-19 |
| `Invitations` : `SessionId` rempli si, et seulement si, la portée est `SESSION` | R-SPA-21 |

- `MembershipCharacters` désigne un membre par ses deux colonnes, `SpaceId` et `UserId` : `UserId` seul
  n'est pas unique. Retirer un membre efface ses lignes ici, ce qui libère ses personnages.
- Aucun index ne couvre l'exclusivité entre un membre et un invité. Le code la vérifie dans la même
  transaction, en verrouillant l'espace.
- Les deux limites (espaces et joueurs) se comptent sur plusieurs lignes : il faut un verrou, par compte pour
  l'une, par espace pour l'autre. Une lecture suivie d'une écriture ne suffit pas. Celui des espaces est codé, derrière
  le port `ISpaceLimitLock` : un verrou de transaction, sous lequel la création compte, par `ISpaceUsageQueries`, puis
  écrit ([modèle de persistance](../../architecture/modele-de-persistance.md)). La lecture de la limite compte par le
  même port, sans verrou. Tous les espaces du propriétaire sont comptés.
- Aucune donnée ne note l'offre d'un compte avant l'offre Pro : les limites de l'offre gratuite valent pour tous.
- La limite de 500 Mo (R-SPA-42) ne se vérifie pas ici : elle l'est au dépôt d'une image, par
  [bibliothèque](../bibliotheque/domaine.md#ports) et [Fichiers](../fichiers.md#quotas).
- Les espaces se trient sur `LastModifiedAt`, ou sur `CreatedAt` tant que l'espace n'a pas changé (R-SPA-46). Le
  template remplit ces dates ([audit](../../architecture/modele-de-persistance.md#le-pipeline-de-sauvegarde)). La
  colonne `LastChangedAt`, que la base calcule et stocke, porte la date du tri, et l'index
  `IX_Spaces_OwnerId_LastChangedAt_Id`, sur `OwnerId`, `LastChangedAt` et `Id`, sert la liste d'un propriétaire.
- Cette date ne suffira plus avec les membres et les invitations : un enfant qui change marquera sa racine
  ([concurrence](../../architecture/modele-de-persistance.md#concurrence)), donc `LastModifiedAt` bougera aussi quand un
  membre ou une invitation changera, ce que R-SPA-46 ne compte pas. Avant le premier des deux, le
  [ticket T57](https://github.com/Pierre-MarieMarchio/haversack/issues/65) donnera à l'espace une date de tri qui lui est
  propre.
- La version qui protège une écriture est celle du
  [template](../../architecture/modele-de-persistance.md#concurrence).

L'import d'un espace local garde une trace, pour ne jamais créer deux fois le même espace :

```mermaid
erDiagram
    SpaceImports {
        uuid UserId PK "compte, sans clé étrangère"
        uuid LocalSpaceId PK "identifiant donné par le navigateur"
        uuid SpaceId "espace créé"
        varchar ContentHash "empreinte du contenu importé"
        timestamptz ImportedAt
    }
```

La ligne reste quand l'espace est effacé : c'est ce qui évite de croire encore en ligne un espace disparu
(R-LOC-39). Elle part avec le compte.
