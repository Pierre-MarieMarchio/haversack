---
type: reference
title: Mesures
description: Ce que le projet mesure et avec quel outil, le premier relevé du squelette, et ce qui manque pour mesurer un vrai parcours.
---

# Mesures

**Haversack n'est pas encore mesuré.** Les deux relevés portent sur la page d'exemple d'Angular, la même dans les
deux apps. Ils servent de point de départ technique, pas de résultat du produit. Aucun progrès n'est donc démontré.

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

Trois jeux fictifs, à écrire. Les tailles partent de l'usage d'un MJ, deux à trois pages par séance et cinq à vingt
séances par campagne, élargi par hypothèse. Les entretiens diront s'il faut les changer.

| Jeu | Contenu | Sert à |
|---|---|---|
| Courant | 20 séances de 3 pages, avec fiches et lieux : 10 dossiers, 200 documents | Tout relevé avant et après une optimisation |
| Long | Un document de 60 pages, 289 Kio d'après un essai sur un texte fictif | La frappe, et la limite de 1 Mio (R-LIB-45) |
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
([fonctionnement](../../../guides/tester.md#le-smoke-test-du-navigateur)). Il ne sait pas encore jouer un parcours : les écrans
n'existent pas.

## Relevés suivants

Une ligne par campagne. **Ne jamais remplacer une ancienne ligne.**

| Date | Commit | Parcours et profil | Requêtes | Transféré | Éléments | Pratiques validées | Écart et cause |
|---|---|---|---|---|---|---|---|
| 15 décembre 2026 | Non noté | Landing, page d'exemple, une passe | 4 | 297,8 ko | 48 | 0 sur 6 | Premier relevé |
| 15 décembre 2026 | `16a3268` | Landing, page d'exemple, cinq passes, deux profils | 4 | 297,8 ko | 48 | 0 sur 6 | Aucun : même page, autre outil |
| 15 décembre 2026 | `16a3268` | App, page d'exemple, cinq passes, deux profils | 4 | 97,6 ko | 47 | 0 sur 6 | Premier relevé daté d'un commit |
| À faire | | UF1, avant optimisation | | | | | |
| À faire | | UF1, après optimisation | | | | | |

Comparer seulement deux relevés faits avec le même parcours, le même profil et le même jeu de données. Si la version du
navigateur change, refaire l'ancien relevé.

## Pas encore mesuré

Le processeur, la mémoire, l'énergie, l'API, la seconde visite, un vrai réseau lent, un appareil ancien, la vue session et la vue
du joueur.

## Premiers axes d'amélioration

1. Mesurer UF1 **avant** d'optimiser quoi que ce soit, la Landing comprise. Si le parcours est déjà léger, le gain sera
   petit : le dire, et montrer que le budget est tenu.
2. Compresser la Landing, puis refaire le même relevé, en cinq passes.
