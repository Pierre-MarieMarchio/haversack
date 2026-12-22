---
type: feature
title: "Mode local : domaine"
description: Le stockage IndexedDB, la projection vers un fichier JSON versionné, et l'import d'un espace par le serveur.
---

# Mode local : domaine

Rien n'est codé. Cette page fixe ce que le code devra respecter ; les noms de tables et de champs restent à
confirmer avec lui. Les entités sont décrites dans [espaces](../espaces/domaine.md),
[bibliothèque](../bibliotheque/domaine.md) et [sessions](../sessions/domaine.md).

## Deux régimes

| Régime | Où vivent les données | Qui décide |
|---|---|---|
| Mode local | IndexedDB, dans un seul navigateur | L'app, avec des contrôles simples (R-LOC-08) |
| Avec un compte | Le serveur | Le domaine C# |

On passe de l'un à l'autre par la migration, une fois par espace et dans un seul sens (R-LOC-32). Il n'y a ni
journal de modifications, ni suivi de versions, ni fusion dans le navigateur. Garder une saisie pendant une
coupure, avec un compte, est un autre sujet (NFR-OFF-04, NFR-OFF-05).

Il n'y a pas de compte en mode local : aucun utilisateur, aucun membre, aucun propriétaire. L'espace
personnel est bien de type `PERSONAL`, mais sans propriétaire jusqu'à la migration.

## Stockage du navigateur

Tout part de l'espace. Les données ne copient pas les tables du serveur : refaire ses contraintes en
TypeScript reviendrait à écrire le domaine deux fois.

```mermaid
erDiagram
    spaces ||--o{ folders : contient
    spaces ||--o{ documents : contient
    spaces ||--o{ sessions : contient
    spaces ||--o| session_view_configs : configure
    folders ||--o{ documents : range
    documents ||--o{ document_blocks : "se compose de"
    documents ||--o{ document_links : "est source de"
    documents ||--o{ document_tags : porte
    sessions ||--o{ session_pinned_documents : epingle
    sessions ||--o{ session_live_notes : rattache
    documents ||--o{ session_pinned_documents : "est epingle dans"
    documents ||--o{ session_live_notes : "est note de"
    session_view_configs ||--o{ session_view_folders : affiche
    folders ||--o{ session_view_folders : "est affiche dans"

    spaces {
        uuid id PK
        string type "PERSONAL, CAMPAIGN, ONE_SHOT"
        string name
        string description "facultatif"
        string game_system "facultatif"
        string status
        datetime last_modified_at
    }
    folders {
        uuid id PK
        uuid space_id FK
        string name
        int order "vide pour Non classés"
        string origin "CHARACTERS, PLAYERS, SCENARIOS, NOTES, UNSORTED ou vide"
        string default_type "facultatif"
        uuid template_id FK "facultatif"
    }
    documents {
        uuid id PK
        uuid space_id FK
        uuid folder_id FK
        string title
        string type "nom technique, facultatif"
        string visibility
        bool is_reusable
        json properties
        datetime created_at
        datetime last_modified_at
    }
    document_blocks {
        uuid id PK
        uuid document_id FK
        int order
        string type
        json content
    }
    document_links {
        uuid source_id PK
        uuid target_id PK
        int order
    }
    document_tags {
        uuid document_id PK
        string tag PK
    }
    sessions {
        uuid id PK
        uuid space_id FK
        uuid scenario_id FK
        string title
        string status "LIVE, CLOSED, ARCHIVED"
        string summary
        datetime started_at
        datetime closed_at
        datetime last_game_master_action_at
        bool closed_automatically
    }
    session_pinned_documents {
        uuid session_id PK
        uuid document_id PK
    }
    session_live_notes {
        uuid session_id PK
        uuid document_id PK
    }
    session_view_configs {
        uuid id PK
        uuid space_id FK
    }
    session_view_folders {
        uuid session_view_config_id PK
        uuid folder_id PK
        int order
    }
```

- Une note de session est un document de type `LIVE_NOTE` ; `session_live_notes` ne fait que la rattacher.
- Les types de document fournis sont dans l'app. Un magasin `document_types` viendra avec les types
  personnalisés, après le MVP.
- Un magasin à part, `app_state`, garde ce qui n'appartient à aucun espace : compteurs d'usage et migration en
  attente.
- Deux témoins vivent hors de cette base. « Déjà venu » se pose à l'entrée en mode local et se retire après une
  migration complète (R-LOC-06). « Un compte s'est connecté ici » se pose à la connexion. Il se retire à la
  déconnexion, après la suppression du compte et quand le serveur refuse de renouveler la connexion, jamais sur un
  échec du réseau (R-LOC-03). Dans l'App, le second est une clé de `localStorage`, `haversack.signedIn`, qui ne porte aucun
  secret : `SignedInMarker` la lit, la pose et la retire (`src/Web/apps/App/src/app/core/session/services/signed-in-marker.ts`).
- `last_game_master_action_at` et `closed_automatically` servent à la fin automatique d'une session (R-SES-32).
- Les contraintes du schéma sont logiques : IndexedDB n'en vérifie aucune. Supprimer un document retire aussi, dans
  la même transaction IndexedDB, ce qui dépend de lui ou le cite. Sinon l'espace serait refusé à la migration
  (R-LOC-25) :
  - ses blocs, ses tags, et les liens qui partent de lui ou y mènent ;
  - ses épinglages et son rattachement à une session (`session_live_notes`) ;
  - le `scenario_id` des sessions qui l'ont joué, et le `template_id` des dossiers qui l'ont pour modèle (RB-05-08).
- L'app refuse de modifier ou de supprimer la note d'une session `ARCHIVED` (R-SES-35).

| Index | Magasins | Sert à |
|---|---|---|
| `by_space` | `folders`, `documents`, `sessions`, `session_view_configs` | Lister le contenu d'un espace |
| `by_folder` | `documents` | Ouvrir un dossier |
| `by_document` | `document_blocks`, `document_links`, `document_tags` | Lire un document |

La recherche par titre parcourt en mémoire les documents de l'espace ouvert. Un index n'aiderait pas :
IndexedDB ne cherche que par début de texte, alors que la recherche trouve une partie du titre.

### Accès au stockage

Aucun composant ne touche IndexedDB directement. Chaque agrégat a son service d'accès : espace, dossier,
document, session, configuration de la vue session. Il n'y a pas de service commun qui les regroupe. Une
règle de lint interdira l'accès à IndexedDB ailleurs.

L'interface se construit contre ces services sans attendre le domaine du serveur : une doublure qui rend des
données d'essai suffit. Le domaine C# reste l'autorité du contrat.

### Versions

Deux numéros évoluent séparément :

| Numéro | Ce qu'il décrit | Quand il change |
|---|---|---|
| Version de la base IndexedDB | La forme interne du stockage | À chaque nouveau magasin ou index, avec sa mise à jour (R-LOC-12) |
| `schemaVersion` | Le format du fichier et de l'import | Seulement si le contrat avec le serveur change |

Un onglet resté ouvert sur une ancienne version bloque la mise à jour : il ferme sa connexion et demande à
être rechargé.

## Projection et format

Une fonction unique, la projection, transforme les données locales en JSON. Elle absorbe les changements du
stockage, pour que le format reste stable. Elle a deux usages (R-LOC-14) :

| | Export | Migration |
|---|---|---|
| Destination | Un fichier sur l'appareil | Le serveur |
| Forme | JSON | JSON |
| Session en cours | Incluse | L'espace n'est pas envoyé |
| Configuration de la vue session | Incluse | Omise |

Avec un compte, le serveur écrit l'export : un ZIP, avec ce même JSON et les images des documents exportés. La
migration n'emploie jamais le ZIP, car le mode local n'a pas d'image (R-LOC-33).

```json
{
  "schemaVersion": 1,
  "exportedAt": "2026-12-15T20:30:00Z",
  "appVersion": "<version>",
  "spaces": [
    {
      "id": "<identifiant local>",
      "type": "CAMPAIGN",
      "name": "Les Cendres de Kar-Thol",
      "status": "ACTIVE",
      "folders": [],
      "documents": [],
      "documentLinks": [],
      "sessions": [],
      "sessionViewConfig": { "folders": [] }
    }
  ]
}
```

- `schemaVersion` est un entier obligatoire. `exportedAt` et `appVersion` servent au diagnostic et ne
  décident de rien.
- Un document porte ses blocs et ses tags. Une session porte ses épinglés et ses notes rattachées,
  chaque note avec sa date locale de création.
- À la migration, `spaces` contient un seul espace par requête, et `sessionViewConfig` n'y est pas.
- Le fichier ne contient jamais un compte, un membre, un rôle, une date de suppression ni un jeton.

| Champ | À l'import |
|---|---|
| Identifiants | Remplacés. Ils servent à relier les éléments du fichier entre eux |
| Propriétaire, auteur, dates de création et de modification | Ignorés s'ils sont là, attribués par le serveur |
| Date locale d'une note de session | Gardée sur le lien entre la session et la note, pour l'ordre seulement (R-LOC-40) |
| Type d'un document, propriétés, visibilité | Revalidés par le domaine |
| Statut de l'espace | `ACTIVE` ou `ARCHIVED` seulement. Un espace archivé arrive archivé (R-LOC-38) |
| Statut de session | `CLOSED` ou `ARCHIVED` seulement |
| Dates et titre de session, résumé | Repris : sans eux, l'historique n'a plus de sens. Les dates doivent être cohérentes |
| Contenu des blocs | Revalidé nœud par nœud, contre la liste fermée des types (R-LOC-10) |

## Migration, vue par le navigateur

```mermaid
stateDiagram-v2
    state "Sur l'appareil" as Local
    state "Envoi en cours" as Envoi
    state "Refusé" as Refuse
    state "En ligne" as EnLigne

    [*] --> Local
    Local --> Envoi : confirmé par le MJ
    Envoi --> EnLigne : import confirmé
    Envoi --> Refuse : raison donnée
    Envoi --> Envoi : réponse perdue, nouvel essai
    Refuse --> Local : le MJ corrige
    Refuse --> Envoi : réessayer
    EnLigne --> [*] : copie locale effacée
```

- Pendant l'envoi, l'espace est en lecture seule sur l'appareil. Il le reste tant que la réponse n'est pas
  connue. Sans cela, une modification faite après un import réussi mais sans réponse serait perdue. L'empreinte du
  registre (R-LOC-39) est le second filet, si ce verrou a manqué.
- L'état d'envoi est enregistré dans `app_state`, pour survivre à la fermeture du navigateur.

## Import d'un espace

L'import est un use case de la feature [espaces](../espaces/domaine.md), avec une requête par espace. Un import
global serait plus lourd, dépasserait la taille permise et lierait le sort de tous les espaces.

| Feature | Son rôle dans l'import |
|---|---|
| espaces | Vérifie la confirmation et la limite du compte, crée l'espace ou prend l'espace personnel existant, tient le registre des imports, fait le commit |
| bibliothèque | Offre un port d'écriture pour les dossiers, les documents et leurs liens |
| sessions | Offre un port d'écriture pour les sessions terminées, leurs notes et leurs épinglés |

Les trois features partagent la même base et le même contexte : un seul commit écrit tout
([unité de travail](../../architecture/modele-de-persistance.md#lunité-de-travail-et-la-frontière-du-commit)).

```mermaid
sequenceDiagram
    actor MJ
    participant App as App Angular
    participant API
    participant I as Import (espaces)
    participant L as Port de bibliothèque
    participant S as Port de sessions

    Note over App: le compte vient d'être créé
    App->>App: lire les espaces locaux
    App-->>MJ: espaces trouvés, historique, sessions en cours
    MJ->>App: choisit et confirme une fois
    loop pour chaque espace choisi
        App->>App: projeter l'espace en JSON
        App->>API: importer, confirmation et Idempotency-Key
        API->>I: compte connecté, contenu reçu
        I->>I: confirmation, version, limite du compte
        I->>I: déjà importé ? comparer l'empreinte, sinon créer l'espace
        I->>L: dossiers, documents, liens
        L-->>I: correspondance des identifiants, ou refus
        I->>S: sessions, notes, épinglés
        S-->>I: accepté, ou refus
        alt tout est valide
            I->>I: un seul commit, registre compris
            I-->>App: espace en ligne
            App->>App: effacer la copie locale
        else au moins un refus
            I-->>App: toutes les raisons, rien n'est écrit
            App->>App: garder l'espace intact
        end
    end
    App-->>MJ: rapport par espace
```

Les raisons sont rassemblées avant de répondre (R-LOC-29) : un port continue après une première erreur et
rend la liste complète.

### Ordre de création

1. L'espace, ou l'espace personnel du compte.
2. Ses dossiers, dans la même transaction. Ce sont ceux de l'appareil, « Non classés » compris, et rien ne s'y ajoute
   (R-LOC-42). Dans l'espace personnel du compte, « Non classés » existe déjà : les documents rejoignent celui-là.
3. Les documents et leurs blocs.
4. Les liens entre documents, une fois tous les documents créés.
5. Les sessions, puis leurs notes et leurs épinglés.

Un lien qui tourne en rond, comme un dossier qui désigne un document modèle rangé dans ce même dossier, se
pose en deux temps : vide d'abord, rempli à la fin.

### Pas de doublon

Deux protections se complètent :

- L'en-tête [`Idempotency-Key`](../../architecture/api-http.md#idempotency-key) du template, une valeur par espace,
  par contenu et par choix du MJ. Une requête renvoyée à l'identique reçoit la première réponse, pendant 24 heures par
  défaut.
- Un registre des imports dans la feature espaces : le compte, l'identifiant local de l'espace, l'espace créé et
  l'empreinte du contenu importé. Il est unique par compte et par identifiant local, et s'écrit dans le même
  commit que l'espace. Il couvre ce que l'en-tête ne couvre pas : un arrêt du serveur entre le commit et la
  réponse, ou une reprise des jours plus tard.

Pour un espace déjà au registre, le serveur compare (R-LOC-39) :

| Ce que le serveur trouve | Réponse | Copie locale |
|---|---|---|
| Même empreinte, espace présent en ligne | Un succès, avec l'espace existant | Effacée |
| Empreinte différente | « Déjà importé, modifié depuis » ; rien n'est écrit | Gardée |
| L'espace importé n'existe plus, ou est en corbeille | « Déjà importé, plus en ligne » ; rien n'est écrit | Gardée |
| Espace personnel, empreinte différente, et le MJ demande de le verser | Un succès, avec un nouveau dossier (R-LOC-41) | Effacée |

L'empreinte se calcule sans `exportedAt` ni `appVersion`, qui changent d'un envoi à l'autre. Importer comme un
nouvel espace demande un nouvel identifiant local, car le registre est unique par identifiant ; la limite du
compte s'applique alors.

Un compte n'a qu'un espace personnel (R-LOC-22), donc le sien ne s'importe pas comme un nouvel espace. Ses documents
vont tous dans le dossier `Import du <date>`, car un dossier n'en contient pas d'autre (RB-05-03). Le registre prend
alors la nouvelle empreinte, dans le même commit : relancer ne crée pas un deuxième dossier.

### Événements

Un import réussi lève les événements ordinaires de création, publiés après le commit et au plus une fois. La réaction
à « espace créé » reconnaît un espace importé et n'y ajoute aucun dossier (R-LOC-42). La configuration de la vue
session se crée à la première ouverture de la vue (RB-06-07).

## Limites du mode local au MVP

- **Pas d'image.** Un bloc image demande un compte (R-LOC-33). La migration n'a donc aucun fichier à envoyer.
- **Pas de corbeille.** Supprimer efface tout de suite, et l'écran le dit avant (R-LOC-34).
- **30 Mio par espace importé** (R-LOC-35). Le relais de l'app laisse passer 31 Mio ; la route d'import demande
  sa propre limite. Une page de 500 mots pèse environ 5 Kio : un espace au plafond de 2 000 documents (R-LIB-62), d'une
  page et demie chacun, ferait 14 Mio. La mémoire que demande un tel import se mesure avec le ticket qui le code.
- **Toutes les versions du format** publiées depuis la première sont acceptées au MVP.
- **Le registre des imports** vit aussi longtemps que le compte, et disparaît avec lui.
