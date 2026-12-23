---
type: reference
title: Modèle de données
description: Les données de Haversack et leurs liens, du modèle conceptuel au dictionnaire, avec l'état de la base réelle.
---

# Modèle de données

| Niveau | Répond à | Où |
|---|---|---|
| Conceptuel (MCD) | Quelles informations, et quels liens ? | [Ici](#modèle-conceptuel) |
| Logique (MLD) | Quelles tables ? | [Dans chaque feature](#modèle-logique) |
| Dictionnaire | Que veut dire chaque donnée ? | [Ici](#dictionnaire) |
| Physique (MPD) | Que contient vraiment la base ? | [Ici](#modèle-physique) |

Les tables des comptes, des fichiers, des espaces, des dossiers, des documents et de leurs blocs existent. Les autres
tables de Haversack sont prévues.

## Modèle conceptuel

Les liens sont ceux du métier. Entre deux features, la base ne les vérifie pas : elle ne garde qu'un
identifiant ([pourquoi](../../architecture/modele-de-persistance.md#une-seule-base-un-schéma-par-feature)).

```mermaid
erDiagram
    COMPTE ||--o| PROFIL : "se nomme"
    COMPTE ||--|{ ESPACE : "possède"
    COMPTE ||--o{ APPARTENANCE : "a"
    ESPACE ||--|{ APPARTENANCE : "réunit"
    ESPACE ||--o{ INVITATION : "s'ouvre par"
    ESPACE ||--o{ ACCES_INVITE : "accueille"
    SESSION |o--o{ INVITATION : "peut être visée par"
    SESSION ||--o{ ACCES_INVITE : "est ouverte à"
    COMPTE |o--o{ ACCES_INVITE : "peut détenir"
    APPARTENANCE |o--o{ DOCUMENT : "joue le personnage"
    ACCES_INVITE |o--o| DOCUMENT : "joue le personnage"

    ESPACE ||--|{ DOSSIER : "contient"
    DOSSIER ||--o{ DOCUMENT : "range"
    TYPE_DE_DOCUMENT |o--o{ DOCUMENT : "décrit"
    TYPE_DE_DOCUMENT |o--o{ DOSSIER : "est proposé par"
    DOCUMENT |o--o{ DOSSIER : "sert de modèle à"
    DOCUMENT ||--o{ BLOC : "se compose de"
    DOCUMENT }o--o{ DOCUMENT : "cite, dans un ordre"
    DOCUMENT }o--o{ TAG : "porte"
    COMPTE |o--o{ DOCUMENT : "écrit"

    ESPACE ||--o{ SESSION : "accueille"
    DOCUMENT |o--o{ SESSION : "est le scénario de"
    SESSION }o--o{ DOCUMENT : "épingle"
    SESSION |o--o{ DOCUMENT : "rattache comme note"
    ESPACE ||--o| VUE_SESSION : "règle"
    VUE_SESSION }o--o{ DOSSIER : "met en avant, dans un ordre"
```

À savoir pour le lire :

- Un compte possède toujours un espace personnel, d'où « au moins un » espace. Cet espace n'a ni invité, ni
  session, ni vue session.
- Un scénario, une scène, un PNJ, une fiche de personnage et une note de session sont des documents. Leur type
  les distingue.
- Un personnage n'est joué que par une personne à la fois.
- En mode local, les mêmes données existent sans compte, appartenance, invitation ni accès invité. Leur
  stockage est décrit dans [le mode local](../../features/mode-local/domaine.md#stockage-du-navigateur).

## Modèle logique

| Schéma de base | Tables | État | Page |
|---|---|---|---|
| spaces | Espaces, appartenances, personnages joués, invitations, accès invités, imports | Espaces faits, le reste prévu | [Espaces](../../features/espaces/domaine.md#données) |
| library | Dossiers, types, documents, blocs, liens, tags, images sans document | Dossiers, documents et blocs faits, le reste prévu | [Bibliothèque](../../features/bibliotheque/domaine.md#données) |
| sessions | Sessions, épinglés, notes rattachées, vues, dossiers mis en avant | Prévu | [Sessions](../../features/sessions/domaine.md#les-données) |
| profiles | Profils | Prévu | [Comptes](../../features/comptes/domaine.md#données) |
| identity | Comptes, sessions de connexion, liens avec Google, journal de sécurité | Fait | [Modèle de persistance](../../architecture/modele-de-persistance.md#une-seule-base-un-schéma-par-feature) |
| files | Fichiers déposés | Fait | [Fichiers](../../features/fichiers.md) |
| platform | Clés contre les doublons | Fait | [HTTP API](../../architecture/api-http.md#idempotency-key) |

La recherche n'a pas de table.

## Dictionnaire

Les noms sont ceux des modèles logiques. « Oui » dans la colonne **Obl.** veut dire obligatoire. Les mots sont
dans le [glossaire](../glossaire.md). Les index et les contraintes restent dans la page de chaque feature.

### Espaces

**`Spaces`** : un espace.

La table existe, sans `Status`, `TrashedAt` ni `StatusBeforeTrash`, et la valeur `PERSONAL` de `Type` est refusée. Le
socle y ajoute les auteurs de suivi, `CreatedBy` et `LastModifiedBy`, et la version.

| Donnée | Type | Obl. | Sens |
|---|---|---|---|
| `Id` | uuid | Oui | Identifiant |
| `OwnerId` | uuid | Oui | Compte propriétaire |
| `Name` | texte, 100 | Oui | Nom donné par le MJ (R-SPA-56) |
| `Description` | texte, 1 000 | Non | Présentation, que les joueurs ne reçoivent pas (R-SPA-54) |
| `GameSystem` | texte, 100 | Non | Système de jeu, que les joueurs ne reçoivent pas. Vide : générique |
| `Type` | liste | Oui | `CAMPAIGN`, `ONE_SHOT`, `PERSONAL` |
| `Status` | liste | Oui | `ACTIVE`, `ARCHIVED`, `TRASHED` ; `FROZEN` après le MVP |
| `TrashedAt` | date et heure | Non | Mise en corbeille |
| `StatusBeforeTrash` | liste | Non | État à retrouver à la restauration |
| `CreatedAt`, `LastModifiedAt` | date et heure | Création seule | Création, dernière modification |
| `LastChangedAt` | date et heure | Oui | Calculée par la base : la dernière modification, sinon la création. La liste des espaces se trie dessus (R-SPA-46) |

**`SpaceMemberships`** : un compte dans un espace.

| Donnée | Type | Obl. | Sens |
|---|---|---|---|
| `SpaceId`, `UserId` | uuid | Oui | L'espace et le compte. Ensemble, ils identifient la ligne |
| `Role` | liste | Oui | `OWNER`, `PLAYER` ; `GM` après le MVP |
| `Status` | liste | Oui | `PENDING`, `ACTIVE`, `REMOVED` |
| `JoinedAt` | date et heure | Oui | Entrée |
| `RemovedAt` | date et heure | Non | Retrait |

**`MembershipCharacters`** : un personnage joué par un membre.

| Donnée | Type | Obl. | Sens |
|---|---|---|---|
| `SpaceId`, `UserId` | uuid | Oui | Le membre |
| `CharacterId` | uuid | Oui | Le document de type personnage |

**`Invitations`** : un lien à envoyer.

| Donnée | Type | Obl. | Sens |
|---|---|---|---|
| `Id` | uuid | Oui | Identifiant |
| `SpaceId` | uuid | Oui | Espace concerné |
| `Token` | uuid | Oui | Secret contenu dans le lien |
| `Type` | liste | Oui | `LINK` ; `EMAIL` après le MVP |
| `Scope` | liste | Oui | `SPACE` : devenir membre. `SESSION` : entrer dans une séance |
| `SessionId` | uuid | Selon la portée | Séance visée, avec `SESSION` seulement |
| `ExpiresAt` | date et heure | Non | Fin de validité |
| `MaxUses` | entier | Non | Utilisations permises. Vide : sans limite |
| `UsedCount` | entier | Oui | Utilisations faites |
| `RevokedAt` | date et heure | Non | Annulation par le propriétaire |
| `CreatedAt` | date et heure | Oui | Création |

**`GuestAccesses`** : l'accès d'une personne non membre à une session.

| Donnée | Type | Obl. | Sens |
|---|---|---|---|
| `Id` | uuid | Oui | Identifiant |
| `SpaceId`, `SessionId` | uuid | Oui | Espace et session ouverts |
| `UserId` | uuid | Non | Compte, si la personne en a un |
| `DisplayName` | texte, 100 | Sans compte | Nom saisi à l'entrée |
| `TokenHash` | texte | Sans compte | Empreinte du jeton que porte le cookie de l'invité. Unique. Vide si l'accès est relié à un compte |
| `CharacterId` | uuid | Non | Personnage joué |
| `Status` | liste | Oui | `ACTIVE`, `EXPIRED`, `REVOKED`, `CONVERTED` |
| `ExpiresAt` | date et heure | Non | Fin prévue. Vide tant que la session dure |
| `EndedAt` | date et heure | Non | Fin réelle |
| `CreatedAt` | date et heure | Oui | Entrée |

**`SpaceImports`** : la trace d'un espace venu du navigateur, pour ne pas l'importer deux fois.

| Donnée | Type | Obl. | Sens |
|---|---|---|---|
| `UserId`, `LocalSpaceId` | uuid | Oui | Le compte, et l'identifiant de l'espace dans le navigateur |
| `SpaceId` | uuid | Oui | L'espace créé |
| `ContentHash` | texte | Oui | L'empreinte du contenu importé, pour voir s'il a changé depuis (R-LOC-39) |
| `ImportedAt` | date et heure | Oui | Import |

### Bibliothèque

**`Folders`** : un dossier.

| Donnée | Type | Obl. | Sens |
|---|---|---|---|
| `Id` | uuid | Oui | Identifiant |
| `SpaceId` | uuid | Oui | Espace |
| `Name` | texte, 200 | Oui | Nom |
| `Order` | entier | Non | Place dans la liste. Vide pour « Non classés », qui vient en dernier |
| `Origin` | liste | Non | `CHARACTERS`, `PLAYERS`, `SCENARIOS`, `NOTES` ou `UNSORTED` : le dossier est né avec l'espace. Vide pour un dossier créé par le MJ. `UNSORTED` est « Non classés » ; `NOTES` reçoit les notes rapides, et celles créées en session ou depuis un scénario (R-LIB-57) |
| `DefaultTypeId` | uuid | Non | Type proposé à la création. Prévu |
| `TemplateId` | uuid | Non | Document qui sert de modèle à ceux créés depuis ce dossier (R-LIB-56). Prévu |

`Folders` et `Documents` portent aussi des dates et des auteurs de suivi, et une version, fournis par le socle.

**`DocumentTypes`** : un type fourni.

| Donnée | Type | Obl. | Sens |
|---|---|---|---|
| `Id` | uuid | Oui | Identifiant |
| `Slug` | texte, 50 | Oui | Nom technique, unique |
| `Name` | texte, 100 | Oui | Nom |
| `PropertiesSchema` | JSON | Non | Propriétés permises |

**`Documents`** : un contenu.

| Donnée | Type | Obl. | Sens |
|---|---|---|---|
| `Id` | uuid | Oui | Identifiant |
| `SpaceId` | uuid | Oui | Espace |
| `FolderId` | uuid | Oui | Dossier qui le range |
| `TypeId` | uuid | Non | Type. Prévu |
| `Title` | texte, 500 | Oui | Titre |
| `SearchTitle` | texte | Oui | Titre simplifié, calculé par la base, [pour la recherche](../../features/recherche/domaine.md#ce-que-la-base-doit-offrir). Sans limite propre : un titre de 500 caractères peut en donner davantage |
| `ContentFormat` | entier | Oui | Version du format des blocs, `1` au départ |
| `Properties` | JSON | Non | Propriétés du type. Prévu |
| `Visibility` | liste | Oui | `GM_ONLY` au départ, `PUBLIC`, `PLAYER_PRIVATE`. Seul `GM_ONLY` existe dans le code |
| `State` | liste | Oui | `ACTIVE`, `TRASHED`. Prévu |
| `TrashedAt` | date et heure | Non | Mise en corbeille |
| `IsReusable` | oui ou non | Oui | Sert de modèle |
| `AuthorId` | uuid | Non | Compte auteur. Vide après sa suppression |

**`DocumentBlocks`** : un morceau de contenu.

| Donnée | Type | Obl. | Sens |
|---|---|---|---|
| `DocumentId` | uuid | Oui | Document. Avec `Order`, il identifie la ligne |
| `Order` | entier | Oui | Place, à partir de 0 |
| `Type` | liste | Oui | `TEXT`, `TABLE`, `IMAGE`, `DIVIDER`. Seul `TEXT` existe dans le code |
| `Content` | JSON | Oui | Contenu, en arbre de nœuds |

**`DocumentLinks`** : une citation. **`DocumentTags`** : un tag.

| Donnée | Type | Obl. | Sens |
|---|---|---|---|
| `SourceId`, `TargetId` | uuid | Oui | Le document qui cite, le document cité |
| `Order` | entier | Oui | Place de la citation. Pour un scénario, l'ordre des scènes |
| `DocumentId`, `Value` | uuid ; texte, 50 | Oui | Le document, et le tag posé |

**`UncitedImages`** : une image que plus aucun document ne cite, en attente d'effacement (R-LIB-54).

| Donnée | Type | Obl. | Sens |
|---|---|---|---|
| `FileId` | uuid | Oui | Le fichier |
| `Since` | date et heure | Oui | Première fois vue sans document |

### Sessions

**`Sessions`** : une séance.

| Donnée | Type | Obl. | Sens |
|---|---|---|---|
| `Id` | uuid | Oui | Identifiant |
| `SpaceId` | uuid | Oui | Espace |
| `Title` | texte, 300 | Oui | Titre |
| `Status` | liste | Oui | `LIVE`, `CLOSED`, `ARCHIVED` |
| `ScenarioId` | uuid | Non | Scénario joué |
| `Summary` | texte | Non | Résumé écrit après la séance |
| `StartedAt` | date et heure | Oui | Début |
| `LastGameMasterActionAt` | date et heure | Oui | Dernière action du MJ, d'où part la fin automatique (R-SES-32) |
| `ClosedAt` | date et heure | Non | Fin |
| `ClosedAutomatically` | oui ou non | Oui | Vrai si la session s'est terminée d'elle-même |
| `CreatedAt`, `LastModifiedAt` | date et heure | Création seule | Création, dernière modification |
| `CreatedBy` | uuid | Non | Compte qui l'a lancée |

**Tables de liaison et de réglage.**

| Table | Donnée | Type | Sens |
|---|---|---|---|
| `SessionPinnedDocuments` | `SessionId`, `DocumentId` | uuid | Un document gardé sous la main |
| `SessionLiveNotes` | `SessionId`, `DocumentId` | uuid | Une note rattachée à la séance |
| `SessionLiveNotes` | `LocalCreatedAt` | date et heure | Date d'une note venue du mode local, pour l'ordre seulement. Vide hors import |
| `SessionViewConfigs` | `Id`, `SpaceId` | uuid | La vue d'un espace, une seule par espace |
| `SessionViewConfigs` | `LastModifiedAt` | date et heure | Dernière modification |
| `SessionViewFolders` | `SessionViewConfigId`, `FolderId` | uuid | Un dossier mis en avant |
| `SessionViewFolders` | `Order` | entier | Ordre des panneaux |

### Comptes et profils

| Donnée | Type | Obl. | Sens | État |
|---|---|---|---|---|
| Profil : `OwnerId` | uuid | Oui | Le compte | Prévu |
| Profil : `DisplayName` | texte, 100 | Oui | Nom montré aux autres | Prévu |
| Profil : `CreatedAt`, `LastModifiedAt` | date et heure | Création seule | Création, dernière modification | Prévu |
| Compte : adresse | texte | Oui | Identifie la personne à la connexion | Fait |
| Compte : empreinte du mot de passe | texte | Non | Vide avec Google seul | Fait |
| Inscription en attente : adresse, empreinte du mot de passe, langue | texte | Oui | Effacée environ un jour après le dernier code | Fait |
| Compte : langue | texte | Non | Langue des e-mails | Fait |
| Compte : naissance par Google | oui ou non | Oui | Retrouver un compte resté sans nom (R-ACC-17) | Prévu |
| Compte : dernière connexion | date et heure | Oui | Repérer un compte inactif (R-ACC-22) | Prévu |
| Compte : e-mail d'inactivité | date et heure | Non | Date d'envoi. Vide après une connexion | Prévu |

Les tables du compte appartiennent au socle : leurs colonnes exactes sont dans ses migrations.

### Données personnelles

| Donnée | Pourquoi |
|---|---|
| Adresse, nom d'affichage, nom d'un invité | Désignent une personne |
| `OwnerId`, `UserId`, `AuthorId`, `CreatedBy` | Relient une ligne à un compte |
| Titres, contenus, propriétés, tags, résumés | Texte libre : le MJ peut y parler de quelqu'un |
| Réponse gardée contre les doublons (`IdempotencyKeys`) | Redit ce que la personne vient d'enregistrer, sous son identifiant de compte |

Les durées et l'effacement sont dans
[conservation et effacement](rgpd/conservation-et-effacement.md).

## Modèle physique

**Fait.** La première migration crée les schémas `identity`, `files` et `platform`, `AddSpaces` le schéma `spaces`,
`AddSpaceListOrder` la colonne et l'index du tri des espaces, `AddLibrary` le schéma `library` avec les dossiers,
`AddDocuments` les documents, `AddSearchTitle` leur titre simplifié et `AddDocumentBlocks` leurs blocs. Leur forme exacte
est dans `src/Infrastructure/H.Infrastructure.Auth/Migrations` et
`src/Infrastructure/H.Infrastructure.Persistence/Migrations`.

**Prévu.** Le modèle physique de Haversack sera tiré de la vraie base après les premières migrations de ses
features. Le dessiner avant donnerait une seconde version, qui divergerait.

Aucune table ne note l'offre d'un compte : tous sont gratuits tant que l'offre Pro n'existe pas.
