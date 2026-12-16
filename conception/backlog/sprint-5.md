# Sprint 5 — La partie

**La tranche** : mener une session, avec sa vue et ses notes, en ligne et sans compte. C'est
[le jalon J2](../../docs/reference/dossier-projet/note-de-cadrage.md#jalons), qui dit quand elle est finie.

Une ligne par ticket ; les détails s'écrivent quand le sprint commence. Les scénarios sont dans la page `acceptation.md`
de chaque feature.

## Mener la partie

| Ticket | Résultat | Stories et règles | Dépend de |
|---|---|---|---|
| T45 — Configurer la vue | Je choisis les dossiers que je veux sous la main | US-06-02 ; R-SES-07 à R-SES-11 | T24 |
| T46 — Lancer, reprendre et terminer | Je lance une session, je la retrouve après une coupure, je la termine et je l'archive | US-06-01, US-06-06, US-06-09, US-06-10 ; R-SES-28, R-SES-30, R-SES-32, R-SES-33 ; R-SPA-40 | T45 |
| T47 — Parcourir et épingler | Pendant la partie, j'ouvre mes documents et j'épingle ceux qui servent | US-06-03, US-06-05 ; R-SES-12 à R-SES-15, R-SES-27 | T46 |
| T48 — Prendre des notes | J'écris pendant la partie, même si le réseau tombe | US-06-04 ; R-SES-16 à R-SES-18, R-SES-34, R-SES-35 | T30, T46 |
| T49 — Créer à la volée | J'ajoute un PNJ ou un lieu sans quitter la partie | US-07-01, US-07-02 ; R-SES-19 | T28, T47 |
| T50 — Chercher en session | Je retrouve un document en moins de cinq secondes | US-14-03 ; RB-14-08, R-SEA-10 | T31, T47 |

## Sans compte, et au passage au compte

| Ticket | Résultat | Stories et règles | Dépend de |
|---|---|---|---|
| T51 — Mener une partie sans compte | La session entière marche dans le navigateur, et elle est dans l'export | R-LOC-02, R-LOC-14 ; les stories de « Mener la partie » en mode local | T40, T48, T49, T50 |
| T52 — Migrer les sessions | Mon historique de parties arrive avec l'espace | R-LOC-18, R-LOC-40 ; R-LOC-16 pour une session en cours | T42, T51 |

## Mesurer, et préparer la cohorte

| Ticket | Résultat | Stories et règles | Dépend de |
|---|---|---|---|
| T53 — Compter l'usage de la vue session | On sait si la vue sert pendant la partie, sans lire les notes | R-SES-31 | T43, T51 |
| T54 — Budget de la vue session | La vue reste légère pendant une longue partie | NFR-PERF-01, NFR-PERF-03, NFR-ECO-01 | T51 |
| T55 — Protéger les vraies parties | Les données d'une autre personne peuvent être confiées au service | [Conditions de la cohorte](../decouverte/plan-de-recrutement.md#la-cohorte-pilote) | T22, T52 |

T55 réunit les sauvegardes et leur essai de restauration, le chiffrement du disque et le service d'envoi d'e-mails. L'avis
du juriste ne dépend pas du code : le demander dès le début du sprint. Le lieu où la cohorte est hébergée, à domicile ou
chez OVH, se décide avec ce ticket.

**Après ce sprint** : la cohorte pilote, puis la
[décision marché](../../docs/reference/dossier-projet/note-de-cadrage.md#points-de-décision). Le sprint 6 ne commence que
si la réponse est oui.
