# Sprint 6 — Les joueurs

**La tranche** : partager, inviter, et mettre à jour la vue des joueurs en direct. C'est
[le jalon J3](../../docs/reference/dossier-projet/note-de-cadrage.md#jalons), qui dit quand elle est finie.

**Elle dépend de la [décision marché](../../docs/reference/dossier-projet/note-de-cadrage.md#points-de-décision).** Ses
tickets peuvent donc changer, ou ne pas se faire.

Une ligne par ticket ; les détails s'écrivent quand le sprint commence. Les scénarios sont dans la page `acceptation.md`
de chaque feature.

## Faire entrer les joueurs

| Ticket | Résultat | Stories et règles | Dépend de |
|---|---|---|---|
| T56 — Partager un document | Je rends un document visible par ma table, et je reviens en arrière | US-04-03, US-08-01, US-08-02 ; R-LIB-51 | T25 |
| T57 — Inviter et gérer les membres | J'envoie un lien, un joueur devient membre, et je peux le retirer | US-11-01, US-11-02, US-11-03, US-09-03 ; R-SPA-19, R-SPA-20, R-SPA-55 | T32 |
| T58 — Entrer sans compte dans une session | Un joueur ouvre le lien, donne un nom, et il est entré | US-09-01, US-09-02 ; R-SPA-28 à R-SPA-30, R-SPA-32, R-SPA-36, R-SPA-38, R-SPA-44 ; R-SES-26 | T46, T57 |
| T59 — Associer un personnage | Un joueur lit la fiche de son personnage | US-11-04 ; RB-12-01, R-SPA-26, R-SPA-27 | T57, T58 |
| T60 — La vue du joueur | Le joueur lit sa fiche et ce qui est partagé, rien d'autre | US-06-07, US-12-01, US-12-02 ; R-SES-20 à R-SES-25 ; R-SPA-54, R-LIB-36 | T56, T59 |
| T61 — Partager en direct | Ce que je partage pendant la partie arrive aussitôt chez les joueurs | US-08-03 ; RB-06-13, RB-09-06 ; [temps réel](../../docs/architecture/temps-reel.md) | T60 |
| T62 — D'invité à membre | Un invité crée un compte et demande à rester | US-09-04 ; R-SPA-37, R-SPA-41, R-SPA-50 à R-SPA-53 | T58, T59 |
| T63 — Recherche du joueur | Le joueur cherche dans ce qu'il a le droit de lire | US-14-01, pour le joueur ; RB-14-03, R-SEA-07 | T6, T60 |

## Tenir les promesses

| Ticket | Résultat | Stories et règles | Dépend de |
|---|---|---|---|
| T64 — Compter l'usage du partage | On sait qu'un partage a servi, sans dire par qui | R-SES-36 | T53, T60 |
| T65 — Effacer invités et membres | Les données d'un invité partent à la date promise, et un compte supprimé quitte les espaces des autres | RB-09-18, R-SPA-34, R-SPA-35 ; R-SPA-18, R-SPA-45, RB-10-17, R-ACC-12 ; R-LIB-33 à R-LIB-35 | T36, T62 |
| T66 — Une session calme et légère | La vue du joueur ne demande rien quand rien ne change, et sa lecture (UF2) est mesurée | NFR-ECO-04, NFR-ECO-05 | T61 |
| T67 — Ouvrir au public | Le service est chez OVH, avec ses textes légaux | [Déploiement](../../docs/reference/dossier-projet/dossier-d-architecture.md#déploiement), [points ouverts](../../docs/reference/dossier-projet/points-ouverts.md) | T55, T65, T66 |

T67 attend aussi l'avis du juriste et l'identité de l'éditeur.
