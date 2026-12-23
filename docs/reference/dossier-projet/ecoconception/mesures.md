---
type: reference
title: Mesures
description: Ce que le projet mesure et avec quel outil, le premier relevé du squelette, et ce qui manque pour mesurer un vrai parcours.
---

# Mesures

**Aucun parcours d'Haversack n'est encore mesuré.** Les deux premiers relevés portent sur la page d'exemple d'Angular,
la même dans les deux apps : un point de départ technique, pas un résultat du produit. L'accueil de l'App et l'écran d'un
document ont depuis [leur ligne](#relevés-suivants) et [le jeu long](#le-jeu-long). Un seul relevé avant et après une
optimisation : [la frappe dans une liste](#la-borne-des-listes-corrigée), sans la pile. Aucun progrès d'un parcours
entier n'est démontré.

## Relevé du 15 décembre 2026

**Mesuré, une seule passe par page.** Sans répétition, un petit écart ne veut rien dire.

| Condition | Valeur |
|---|---|
| Version | Images construites le 15 décembre 2026 à 11 h 13. Le commit exact n'a pas été noté |
| Lieu | Pile locale, sans réseau réel ni proxy de production |
| Navigateur | Chrome 159 sans interface, sous Linux, 1920 × 1080, cache vide |
| Parcours | Ouvrir, attendre 3 s, descendre en bas de page, attendre 3 s |
| Outil | Script temporaire, avec la [méthode publiée d'EcoIndex](https://www.ecoindex.fr/comment-ca-marche/). L'outil officiel n'a pas été lancé |

| Page | Requêtes | Transféré | Éléments | EcoIndex calculé |
|---|---|---|---|---|
| App | 4 | 97,6 ko | 47 | 94,2 (A) |
| Landing | 4 | 297,8 ko | 48 | 93,1 (A) |

| JavaScript | Taille brute | Servi | Avec gzip, niveau 6 |
|---|---|---|---|
| App | 219,5 ko | 79,8 ko | 68,0 ko |
| Landing | 259,1 ko | **259,1 ko** | 82,0 ko |

La dernière colonne vient d'une compression faite à part. Elle dit ce qu'on peut attendre, pas ce qui est servi.

## Second relevé, avec l'outil du projet

Le même jour, cinq passes par page et par profil. Le fichier complet est
`src/Web/packages/browser-smoke/measurements/2026-12-15T2232-16a3268.json`.

| Page | Profil | Requêtes | Transféré | Éléments | Chargement, médiane et extrêmes |
|---|---|---|---|---|---|
| App | Ordinateur | 4 | 97,6 ko | 47 | 41 ms (38 à 78) |
| App | Lent | 4 | 97,6 ko | 47 | 1,39 s (1,39 à 1,40) |
| Landing | Ordinateur | 4 | 297,8 ko | 48 | 41 ms (39 à 42) |
| Landing | Lent | 4 | 297,8 ko | 48 | **4,50 s** (4,50 à 4,51) |

- Le profil lent ralentit le processeur quatre fois et limite le réseau à 512 kbit/s, sans délai de réponse ajouté. Un vrai
  réseau lent serait donc plus lent encore.
- Requêtes, octets et éléments sont identiques dans les cinq passes, et égaux au premier relevé, fait avec un autre outil.
- Le commit est celui de l'outil. Les images mesurées datent de 11 h 13 ; les deux apps n'ont pas changé depuis.
- Sur un réseau lent, la Landing met trois fois plus de temps que l'App, pour la même page.

## Lecture

| Indicateur | Ce qu'il dit | Partie du service | Phase | Importance |
|---|---|---|---|---|
| Transféré | La Landing envoie trois fois plus que l'App, pour la même page | Réseau | Usage | Faible en CO₂ ([estimation](analyse-du-cycle-de-vie.md#points-chauds-par-priorité)), sensible à 512 kbit/s : 4,5 s contre 1,4 s, [mesuré](#second-relevé-avec-loutil-du-projet) |
| Requêtes | Même nombre, très bas | Réseau et serveur | Usage | Ne dit rien du produit : aucune donnée n'est chargée |
| Éléments | Page presque vide | Terminal | Usage | Non significatif |
| EcoIndex | 1,1 point d'écart seulement entre les deux | Les trois | Note globale | Ne voit presque pas le défaut. Un « A » ici ne prouve rien |

**Cause identifiée.** Le serveur de la Landing n'envoie pas ses fichiers compressés : aucune réponse ne portait
`Content-Encoding`. Composant en cause : `src/Web/apps/Landing/src/server.ts`. Compresser retirerait environ 177 ko. C'est
[P1](referentiel.md#p1--compresser-tout-texte-servi).

Ces mesures ne voient ni la fabrication du terminal, ni l'énergie, ni le serveur. L'analyse montre pourtant que ces postes
pèsent le plus : un bon résultat ici ne suffit donc pas.

## Stratégie

**Proposée.** Elle suit les unités de [l'analyse](analyse-du-cycle-de-vie.md#unités-fonctionnelles-et-flux-de-référence).

| Point | Choix proposé |
|---|---|
| Outil | Playwright, déjà présent, pour le parcours, les octets, les requêtes et les éléments |
| Environnement | Chromium de la version installée, sous Linux, images de production. Deux profils : ordinateur 1920 × 1080 au débit libre ; processeur ralenti quatre fois et 512 kbit/s. À la main : un ordinateur ancien |
| Unité | UF1 d'abord. UF2 avec le partage |
| Parcours de UF1 | Se connecter, ouvrir la campagne, taper une partie du titre, ouvrir le document, le lire en descendant, changer une phrase, attendre « enregistré ». Cache vide, puis seconde visite |
| Jeu de données | Le [jeu courant](#les-jeux-de-données), toujours le même. Aucune donnée réelle |
| Répétition | Cinq passes par profil ; garder la médiane et les extrêmes |
| Déclencheurs | À chaque demande de fusion qui touche `src/Web`, et à chaque version |
| Périodicité | Revue des résultats à chaque version, au moins tous les trois mois |
| Serveur | Processeur et mémoire pendant l'essai de charge, pour P6 |
| Conservation | Un fichier par relevé, avec date, commit, versions et profil |

### Les jeux de données

Trois jeux fictifs ; seul le jeu long est écrit. Les tailles partent de l'usage d'un MJ, deux à trois pages par séance et cinq à vingt
séances par campagne, élargi par hypothèse. Les entretiens diront s'il faut les changer.

| Jeu | Contenu | Sert à |
|---|---|---|
| Courant | 20 séances de 3 pages, avec fiches et lieux : 10 dossiers, 200 documents | Tout relevé avant et après une optimisation |
| Long | Un document de 60 pages, 259 Kio de contenu, et le même allongé jusqu'à près de 1 Mio (`src/Web/packages/browser-journeys/src/long-document.ts`) | La frappe, et la limite de 1 Mio (R-LIB-45) |
| Plafond | 200 dossiers et 2 000 documents (R-LIB-62) | Les listes, la recherche et l'import, avant l'ouverture au public |

Une page compte 500 mots.

## Choix de l'outil

| Outil | Pour | Contre | Place |
|---|---|---|---|
| Playwright et un script du projet | Sait se connecter et jouer le parcours ; déjà installé ; s'intègre à la CI | Compte des causes, pas des impacts | **Retenu** |
| EcoIndex | Méthode publique, facile à expliquer | Presque aveugle au défaut trouvé ici ; pas d'usage commercial [sans accord](https://www.ecoindex.fr/a-propos/) ; à vérifier pour Haversack, qui prévoit une offre payante | À la main, en complément, sans en faire un objectif |
| [Lighthouse](https://developer.chrome.com/docs/lighthouse/overview) | Rapport détaillé sur la vitesse et l'accessibilité | Mesure la performance, pas l'impact ; pas essayé ici | En secours, pour chercher une cause |
| [Boavizta](https://doc.api.boavizta.org/Explanations/services/cloud/) | Estime une machine, fabrication comprise | Estimation avec de grandes marges | Pour l'analyse et P6 |

Aucun outil ne mesure toute l'empreinte. Le lien entre les octets et les impacts se fait dans l'analyse.

**État** : l'outil est intégré. À chaque passage, la chaîne pèse le premier chargement de chaque app et refuse un dépassement
([fonctionnement](../../../guides/tester.md#le-smoke-test-du-navigateur)). Le [jeu long](#le-jeu-long) a son script, lancé à
la main. Aucun ne joue encore le parcours de UF1.

## Relevés suivants

Une ligne par campagne. **Ne jamais remplacer une ancienne ligne.**

| Date | Commit | Parcours et profil | Requêtes | Transféré | Éléments | Pratiques validées | Écart et cause |
|---|---|---|---|---|---|---|---|
| 15 décembre 2026 | Non noté | Landing, page d'exemple, une passe | 4 | 297,8 ko | 48 | 0 sur 6 | Premier relevé |
| 15 décembre 2026 | `16a3268` | Landing, page d'exemple, cinq passes, deux profils | 4 | 297,8 ko | 48 | 0 sur 6 | Aucun : même page, autre outil |
| 15 décembre 2026 | `16a3268` | App, page d'exemple, cinq passes, deux profils | 4 | 97,6 ko | 47 | 0 sur 6 | Premier relevé daté d'un commit |
| 23 décembre 2026 | `2ada7a5` | App, accueil sans compte, cinq passes, deux profils ([fichier](../../../../src/Web/packages/browser-smoke/measurements/2026-12-23T1747-2ada7a5.json)) | 6 | 175,0 ko | 22 | Non comptées | Plus la page d'exemple. L'éditeur n'y est pas chargé |
| 23 décembre 2026 | `2ada7a5` | App, écran d'un document de 60 pages, trois ouvertures à cache vide, deux profils | 8 | 353,5 ko | 1 372 | Non comptées | Premier relevé de cet écran. L'éditeur est chargé à part : 135 ko tels que nginx les sert |
| 23 décembre 2026 | `2ada7a5` | Le même écran, avec un document de près de 1 Mio | 8 | 525,9 ko | 5 243 | Non comptées | Le document reçu passe de 59 à 232 ko |
| 23 décembre 2026 | `be1318e` fusionné avec `4889107`, avant le commit | App, écran d'un document avec la barre de recherche, jeu de 60 pages puis de près de 1 Mio ([fichier](../../../../src/Web/packages/browser-journeys/measurements/2026-12-23T1913-be1318e.json)) | 8 | 357,7 ko, et 530,1 ko près de 1 Mio | 1 385, et 5 256 près de 1 Mio | Non comptées | La recherche ajoute 4,2 ko et 13 éléments au jeu de 60 pages. Près de 1 Mio, processeur lent : texte lisible en 7,1 s, éditeur prêt en 9,2 s, frappe dans une liste à 30 ms en médiane |
| À faire | | UF1, avant optimisation | | | | | |
| À faire | | UF1, après optimisation | | | | | |

Comparer seulement deux relevés faits avec le même parcours, le même profil et le même jeu de données. Si la version du
navigateur change, refaire l'ancien relevé.

## Le jeu long

Relevé du 23 décembre 2026, sur `2ada7a5`, avec Chromium 161 sans interface sous Linux, en 1920 × 1080, sur la machine de
développement
([fichier](../../../../src/Web/packages/browser-journeys/measurements/2026-12-23T1746-2ada7a5.json)). « Lent » ralentit le
processeur quatre fois et limite le réseau à 512 kbit/s. Une frappe va de la touche à la première tâche qui suit l'image
suivante : l'attente de cette image en fait partie, environ 17 ms à 60 images par seconde.

| Mesure | 60 pages, bureau | 60 pages, lent | Près de 1 Mio, bureau | Près de 1 Mio, lent |
|---|---|---|---|---|
| Envoyé à chaque enregistrement | 266 ko | 266 ko | 1 044 ko | 1 044 ko |
| Document reçu, compressé | 59 ko | 59 ko | 232 ko | 232 ko |
| Ouverture à cache vide, texte lisible (médiane de trois) | 0,10 s | 3,8 s | 0,29 s | 7,2 s |
| Ouverture à cache vide, éditeur prêt | 0,16 s | 5,9 s | 0,47 s | 9,2 s |
| Frappe au début (médiane et pire de 50) | 17 et 18 ms | 20 et 31 ms | 18 et 20 ms | 41 et 77 ms |
| Frappe au milieu | 17 et 18 ms | 20 et 22 ms | 18 et 19 ms | 42 et 54 ms |
| Frappe à la fin | 17 et 18 ms | 19 et 19 ms | 18 et 18 ms | 42 et 49 ms |
| Frappe dans une liste, au milieu | 18 et 19 ms | 21 et 24 ms | 22 et 23 ms | **56** et 68 ms |
| Durée de la requête d'enregistrement | 17 ms | 4,2 s | 41 ms | 16,4 s |

Au-delà de 1 Mio, le serveur répond `413` `document.tooLarge`, l'écran donne la limite et le texte reste.

- **La frappe dans une liste passait 50 ms** en médiane sur un processeur lent et près de 1 Mio : 56 à 59 ms sur trois
  passages. Au début, au milieu et à la fin, la médiane a été de 41 à 58 ms sur ces mêmes passages. La borne des listes a
  été [corrigée depuis](#la-borne-des-listes-corrigée).
- **Où partait le temps**, sur 200 frappes de ce cas, fonctions chronométrées une à une : la borne des 5 niveaux de liste
  (`tooDeepItem`, qui situait chaque élément de liste du document à chaque frappe) prenait 15 ms par frappe ; la barre,
  4 ms en moyenne, et bien plus dans une liste, où « Augmenter le retrait » refait le même contrôle ; le retrait des
  caractères que la base ne garde pas, 2 ms ; la lecture de la page en blocs, 0,6 ms. Ensemble, environ 22 des 24 ms de
  script d'une frappe. Le reste de la frappe est ProseMirror, Angular et l'affichage, non séparés.
- **L'enregistrement part sans compression.** Près de 1 Mio, il prend 16 s à 512 kbit/s. L'App coupe un envoi resté sans
  réponse au bout de 3 minutes : sous environ 50 kbit/s en envoi, un tel document ne s'enregistrerait plus.

Le script, `pnpm --filter "*browser-journeys" measure` depuis `src/Web`, demande une pile démarrée, dont il lit les ports
comme les parcours, avec [les limites de débit relevées](../../../guides/tester.md#les-parcours-dans-un-navigateur). Il
écrit un fichier par relevé et dure environ deux minutes.

### La borne des listes corrigée

`tooDeepItem` compte désormais les niveaux en descendant le document, sans entrer dans les paragraphes ni les titres.
Relevé du 23 décembre 2026, fait **sans la pile** : la construction de production, servie avec une fausse API par un
script jetable, qui n'est pas au dépôt, avant et après la correction, en alternance. Même Chromium, même fenêtre, même
contenu de près de 1 Mio, processeur ralenti quatre fois, 50 frappes dans une liste au milieu, trois passages. La machine
servait aussi à d'autres travaux (charge de 7 à 9 sur 16 fils) : ces durées ne se comparent pas à celles du tableau.

| Frappe dans une liste, près de 1 Mio, processeur lent | Avant | Après |
|---|---|---|
| Médiane, par passage | 55, 55 et 58 ms | 35, 31 et 40 ms |
| Pire des 50, par passage | 85, 84 et 111 ms | 68, 63 et 87 ms |
| Script par frappe | 31 à 34 ms | 6 à 8 ms |

## Pas encore mesuré

Le processeur hors de la frappe, la mémoire, l'énergie, l'API, la seconde visite, un vrai réseau lent, un appareil ancien, la vue session et la vue
du joueur.

## Premiers axes d'amélioration

1. Mesurer UF1 **avant** d'optimiser quoi que ce soit, la Landing comprise. Si le parcours est déjà léger, le gain sera
   petit : le dire, et montrer que le budget est tenu.
2. Compresser la Landing, puis refaire le même relevé, en cinq passes.
