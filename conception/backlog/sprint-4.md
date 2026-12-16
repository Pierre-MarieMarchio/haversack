# Sprint 4 — Sans compte

**La tranche** : préparer dans le navigateur, exporter un espace, passer au compte, et pouvoir supprimer ce compte. C'est
[le jalon J1](../../docs/reference/dossier-projet/note-de-cadrage.md#jalons), qui dit quand elle est finie.

**C'est le plus gros sprint.** Il finit d'abord la préparation et les comptes en ligne, puis les porte dans le navigateur.
À sa préparation, il se coupe en deux s'il le faut : le groupe « Finir la préparation » se montre seul.

Une ligne par ticket ; les détails s'écrivent quand le sprint commence. Les scénarios sont dans la page `acceptation.md`
de chaque feature.

## Finir la préparation

| Ticket | Résultat | Stories et règles | Dépend de |
|---|---|---|---|
| T24 — Organiser les dossiers | Je crée, renomme, ordonne et supprime mes dossiers, et j'y déplace des documents | US-05-01, US-05-02, US-05-04, US-05-05 ; RB-04-03 | T4 |
| T25 — Types, tags et liens | Un document a un type si je le veux, des tags et des liens vers d'autres | US-04-04, US-04-05 ; R-LIB-04 à R-LIB-06, R-LIB-20, R-LIB-38, R-LIB-39 | T5 |
| T26 — Corbeille des documents | Je supprime un document et je peux le reprendre pendant 30 jours | RB-04-02, R-LIB-28 à R-LIB-30 ; R-LIB-43 pour ses images | T11, T25 |
| T27 — Régler, archiver et supprimer un espace | Je corrige le nom d'une campagne, je l'archive, je la supprime et je la restaure | R-SPA-48 ; RB-02-08, RB-02-09, RB-02-21 à RB-02-23 ; R-SPA-10 à R-SPA-17 ; R-LIB-31, R-LIB-32 | T26 |
| T28 — Scénarios et scènes | J'écris un scénario, libre ou découpé en scènes, avec son statut | US-03-01 à US-03-07 ; R-LIB-41, R-LIB-52, R-LIB-57 | T24, T25 |
| T29 — Modèle d'un dossier | Un document créé depuis un dossier part du modèle de ce dossier | US-05-03 ; R-LIB-24 à R-LIB-26, R-LIB-56 | T24, T25 |
| T30 — Espace personnel et note rapide | Je note une idée sans campagne, puis je la range | US-02-00, US-04-02 ; R-LIB-07, R-LIB-37 | T24, T26 |
| T31 — Filtrer la recherche | Je limite les résultats à un type | US-14-02 ; R-SEA-09 | T6, T25 |

T29 et T31 sont dans « Should » de [la matrice](../vision/matrice-de-priorites.md) : ce sont les premiers à retirer.

## Ouvrir les comptes à tous

| Ticket | Résultat | Stories et règles | Dépend de |
|---|---|---|---|
| T32 — S'inscrire | Je crée mon compte avec mon adresse, et je choisis mon nom | US-10-01 ; R-ACC-03, R-ACC-06 à R-ACC-09 | T16 |
| T33 — Entrer avec Google | J'entre avec mon compte Google | US-10-03 ; R-ACC-04, R-ACC-15 | T32 |
| T34 — Mot de passe oublié | Je choisis un nouveau mot de passe depuis un lien | US-10-04 ; RB-10-12 | T32 |
| T35 — Profil | Je change mon nom, et il change partout | US-10-05 ; RB-10-14, RB-10-16 | T32 |
| T36 — Supprimer son compte | Je supprime mon compte, et il ne reste rien | US-10-06 ; R-ACC-10 à R-ACC-14 | T27, T35 |
| T37 — Comptes abandonnés | Un compte Google inachevé, ou inutilisé depuis 24 mois, est supprimé | R-ACC-17, R-ACC-22 | T33, T36 |

Le service d'envoi d'e-mails reste à choisir ([points ouverts](../../docs/reference/dossier-projet/points-ouverts.md)).
T32, T33 et T34 se développent avec la boîte locale ; personne de l'extérieur ne s'inscrit avant ce choix.

## Préparer sans compte, puis migrer

| Ticket | Résultat | Stories et règles | Dépend de |
|---|---|---|---|
| T38 — Entrer sans compte | J'ouvre l'app sans compte et sans réseau, et je sais où sont mes données | US-01-01, US-01-02, US-01-06 ; R-LOC-03, R-LOC-04, R-LOC-11, R-LOC-30 | T30 |
| T39 — Préparer sans compte | Tout ce que je prépare en ligne se prépare aussi dans le navigateur | US-01-09, et les stories de préparation en mode local ; R-LOC-09, R-LOC-33, R-LOC-34 | T27, T28, T38 |
| T40 — Exporter un espace | J'emporte mon espace dans un fichier lisible sans Haversack | US-01-07 ; R-LOC-14, RB-01-17 | T39 |
| T41 — Importer un espace | Le serveur reçoit un espace entier, ou le refuse entier | R-LOC-17, R-LOC-19 à R-LOC-26, R-LOC-35, R-LOC-36, R-LOC-38, R-LOC-39, R-LOC-41, R-LOC-42 | T40 |
| T42 — Passer au compte | Je crée un compte, je choisis mes espaces, et ils arrivent en ligne sans doublon | US-01-04, US-01-05 ; R-LOC-15, R-LOC-16, R-LOC-27 à R-LOC-29, R-LOC-32, R-LOC-37 | T32, T41 |
| T43 — Compter l'usage sans compte | L'usage local n'est connu qu'après une migration confirmée | R-LOC-31 | T17, T42 |
| T44 — Budget des nouveaux écrans | Chaque nouvel écran a son budget, et la préparation est mesurée avant et après | NFR-ECO-01, NFR-ECO-03 | T42 |

Les sessions arrivent au sprint 5. L'export, l'import et le format les reprennent alors (T51, T52).
