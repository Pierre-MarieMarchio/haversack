---
type: reference
title: Référentiel du projet
description: Les six bonnes pratiques proposées pour Haversack, leur source, leur test et leur priorité, puis celles qui attendent.
---

# Référentiel du projet

**Proposé. Aucune pratique n'est validée : 0 sur 6.** Les gains sont estimés avec les facteurs de
[l'analyse](analyse-du-cycle-de-vie.md#facteurs), pas mesurés.

## Comment les pratiques sont choisies

1. Partir des points chauds de [l'analyse](analyse-du-cycle-de-vie.md#points-chauds-par-priorité) et des
   [objectifs](../ecoconception.md#budget-environnemental).
2. Chercher dans le [RGESN](rgesn.md), puis dans les [115 bonnes pratiques](https://rweb.greenit.fr/fr) (version 5). Le
   [GR491](https://en.wiki.isit-europe.org/nr/GR491) sert de contrôle de périmètre : seul son résumé a été lu.
3. Garder ce qui sert un objectif, se teste et dépend du projet.
4. S'arrêter à six : une liste courte, entièrement appliquée, vaut mieux qu'une longue liste.

## Les six pratiques

| Pratique | Sources | Objectif | Gain estimé | Effort | Priorité |
|---|---|---|---|---|---|
| P6. Une seule machine, choisie sur mesure | RGESN 3.2 | O2 | Fort : 20,6 kg CO₂e par an si une machine moyenne suffit au lieu de deux | Faible à moyen | 1 |
| P5. Fonctionner sur un matériel ancien et un réseau lent | RGESN 2.2, 2.3, 2.4 ; pratique 58 | O1 | Potentiellement fort, **non attribuable** : 17,4 g par heure si un portable dure 10 ans au lieu de 5 | Moyen | 2 |
| P1. Compresser tout texte servi | RGESN 6.3 ; pratique 76 | O3a | Très faible en CO₂, net en octets : 177 ko de moins sur la Landing | Faible | 3 |
| P4. Un budget par écran, contrôlé en CI | RGESN 6.1 ; pratique 47 | O3a, O3b | Nul directement : empêche la dérive | Moyen | 4 |
| P2. Servir une image à sa taille utile | RGESN 5.1, 5.2, 6.4 ; pratiques 48 et 49 | O3c | Faible : par lecture, 6 mg sur réseau fixe, 106 à 503 mg sur mobile | Moyen à fort | 5 |
| P3. Revalider au lieu de retélécharger | RGESN 6.2 ; pratiques 74 et 75 | O3c | Faible : par relecture d'une image de 10,49 Mo, 7 mg sur fixe, 109 à 518 mg sur mobile | Moyen | 6 |

La priorité croise le gain et l'effort. P1 passe avant P2 parce qu'elle est presque prête, pas parce qu'elle réduit
davantage. Elle sert aussi à essayer toute la chaîne : mesurer, corriger, tester, mesurer de nouveau.

### P1 — Compresser tout texte servi

- **Condition de réussite** : toute réponse HTML, CSS, JavaScript ou JSON de plus de 1 ko arrive compressée.
- **Aujourd'hui** : mesuré, l'App compresse son JavaScript (`src/Web/apps/App/nginx.conf`) ; la Landing ne compresse rien
  (`src/Web/apps/Landing/src/server.ts`).
- **Mise en œuvre** : la Landing sera produite en fichiers fixes
  ([décision](../../../decisions/1007-angular-pour-les-deux-apps.md)).
  Préparer les fichiers compressés à la construction, ou compresser dans le proxy de production. Choisir
  un seul endroit.
- **À examiner** : une page qui mêle un secret et un texte fourni par le visiteur ne se compresse pas sans avis de
  sécurité. Commencer par les fichiers statiques.
- **Test** : demander chaque fichier avec `Accept-Encoding`, vérifier `Content-Encoding` et une taille réduite. Le test doit
  échouer sur la Landing actuelle.

### P2 — Servir une image à sa taille utile

- **Condition de réussite** : une image affichée pèse 300 ko au plus et ne dépasse pas deux fois sa largeur à l'écran.
  L'original s'ouvre seulement à la demande.
- **Aujourd'hui** : PNG, JPEG et WebP jusqu'à 10 MiB, servis tels quels ([Fichiers](../../../features/fichiers.md#catégories-et-visibilité)).
- **Mise en œuvre** : le serveur fait une version réduite
  ([R-LIB-55](../../../features/bibliotheque/regles.md#images)). La façon de la faire se choisit avec son ticket.
  Mesurer le calcul et la place ajoutés.
- **Place** : une version réduite ne compte pas dans les 500 Mo, et s'efface avec l'image (R-LIB-55).
- **Test** : déposer une image de 10 MiB, ouvrir le document, vérifier la taille et la largeur reçues.

### P3 — Revalider au lieu de retélécharger

- **Condition de réussite** : une image déjà lue et inchangée n'est pas renvoyée. Un joueur qui a perdu le droit n'obtient
  ni l'image, ni la confirmation qu'elle existe.
- **Aujourd'hui** : la règle veut que le serveur vérifie le droit à chaque demande. Elle ne dit rien du cache.
- **Mise en œuvre** : répondre avec `Cache-Control: private, no-cache` et un `ETag`. Le navigateur garde l'image, mais
  demande à chaque fois. Le serveur contrôle **d'abord** le droit, puis répond `304` sans corps si rien n'a changé.
- **À examiner** : la copie reste sur l'appareil après le retrait du partage. Sur un appareil prêté, est-ce acceptable ?
  Sinon, garder `no-store` et abandonner P3.
- **Test** : lire deux fois et attendre `304` ; retirer le partage et attendre `404`, même avec le bon `ETag`.

### P4 — Un budget par écran, contrôlé en CI

- **Condition de réussite** : chaque écran d'un parcours mesuré reste sous son budget de poids, de requêtes et d'éléments.
- **Aujourd'hui** : le premier chargement de chaque app a un budget, contrôlé en CI
  (`src/Web/packages/browser-smoke/page-budget.json`). La Landing le dépasse : ce dépassement est noté avec sa raison et
  sa propre limite, 300 ko. Il reste à donner un budget à chaque écran, et à compter les éléments.
- **Mise en œuvre** : ajouter l'écran au contrôle en même temps qu'il est codé.
- **Test** : le contrôle lui-même. Vu échouer le 15 décembre 2026 sur la Landing, sans sa limite à part.

### P5 — Fonctionner sur un matériel ancien et un réseau lent

- **Condition de réussite** : les parcours indispensables se terminent sur un ordinateur dont le processeur a dix ans, avec
  un navigateur sorti depuis deux ans, et à 512 kbit/s.
- **Aujourd'hui** : rien n'est essayé. Angular 22 vise les navigateurs de la base « widely available », soit environ 30 mois
  ([versions](https://angular.dev/reference/versions)) : c'est cohérent avec deux ans, mais à vérifier sur Haversack.
- **Mise en œuvre** : noter le matériel et les navigateurs visés, charger le code par écran, éviter les longs calculs.
- **Test** : en automatique, un débit et un processeur ralentis. À chaque version, un essai à la main sur un vrai appareil,
  avec son année. Le ralentissement simulé ne remplace pas l'appareil.

### P6 — Une seule machine, choisie sur mesure

- **Condition de réussite** : la charge qu'une seule machine moyenne tient est mesurée, et une plus grande demande une
  mesure qui la justifie.
- **Aujourd'hui** : une seule instance de l'API est prévue, jusqu'à ce que l'essai de charge montre une limite. Elle
  tournera
  [chez le porteur, puis chez OVH](../dossier-d-architecture.md#déploiement). La taille
  n'est pas choisie, et aucune charge n'est fixée d'avance.
- **Mise en œuvre, chez le porteur** : réutiliser une machine existante plutôt qu'en acheter une. Mesurer sa consommation à la
  prise, au repos et pendant l'essai de charge : c'est la seule électricité du projet qui se mesure au lieu de s'estimer.
  Limiter le processeur et la mémoire pour trouver la taille qui suffit.
- **Mise en œuvre, chez OVH** : louer la plus petite offre qui couvre cette taille. Relever auprès d'OVH son PUE, son eau, son
  électricité et la durée de vie de son matériel. Compter aussi la base et le stockage de fichiers.
- **Test** : lancer [l'essai de charge](../../../guides/tester.md#le-smoke-test-de-charge) avec la limite de processeur et de mémoire de la machine choisie, et
  garder le relevé. L'essai actuel ne suffit pas : il faut y ajouter le parcours de UF1.
- **Attention** : une vieille machine allumée jour et nuit peut consommer plus qu'une petite offre louée. La mesure le dira ;
  ne pas présenter le serveur à domicile comme plus écologique d'avance.
- **Limite** : une seule machine n'offre pas de secours en cas de panne. C'est un arbitrage du porteur.

## Objectifs non couverts

| Objectif | Ce qui manque | Pratique complémentaire proposée |
|---|---|---|
| O4. Temps pour retrouver un document | Aucune pratique retenue ne le mesure | C1 : chronométrer UF1 et compter ses étapes, pendant la recette |
| O5. Fin de vie des données | Le code : un compte inactif 24 mois est prévenu, puis effacé 30 jours plus tard ([durées](../rgpd/conservation-et-effacement.md#durées)). Une session de jeu vit avec son espace | C2 : vérifier sur des données d'essai qu'un compte inactif est prévenu, puis effacé |
| Attente pendant une session de 4 heures | Ni l'écran allumé ni le canal ne sont traités | C3 : vérifier que la relecture s'arrête dans un onglet caché ([réglages](../../../architecture/temps-reel.md#les-réglages)), et répondre `304` quand rien n'a changé |

C1, C2 et C3 sont nées du projet. Elles ne font pas partie des six.

## Plus tard

| Pratique | Attend |
|---|---|
| C3, relecture sobre du canal | Le partage en temps réel |
| Pause de frappe avant l'enregistrement automatique (RGESN 4.9) | L'éditeur. Celle de la recherche vaut [250 ms](../../../features/recherche/ecrans.md#ce-qui-est-livré) |
| Polices limitées, composants légers (RGESN 2.9, 4.8) | Le choix de l'identité visuelle |
| Code chargé par écran (RGESN 3.6, 6.5) | Plusieurs écrans. Peut devenir un moyen de P5 |
| Landing préparée d'avance au lieu d'être calculée à chaque visite (RGESN 7.1) | Le code. C'est [décidé](../../../decisions/1007-angular-pour-les-deux-apps.md), et une autre protection contre les scripts reste à prouver avant ([raison](../../../features/front-web.md#images-et-en-têtes)) |
| Inspection des fichiers moins fréquente quand rien n'est déposé | Une mesure de sa consommation |
| Essai de charge lancé seulement s'il y a du changement (RGESN 3.7) | Une décision sur la CI |
| Taille maximale d'un document (RGESN 4.11) | L'éditeur. La limite est décidée : 1 Mio, images à part ([R-LIB-45](../../../features/bibliotheque/regles.md)) |
| Critères de l'hébergeur (RGESN 8.1 à 8.7) | Le choix de l'hébergeur, avec P6 |

## Plan d'action

| Étape | Action | Moyen | Preuve attendue | Quand |
|---|---|---|---|---|
| 1 | Valider objectifs et pratiques | Porteur | Accord daté dans le [journal](../ecoconception.md#journal-des-échanges) | Avant le code |
| 2 | P4 : intégrer l'outil | Navigateur automatisé, CI | Relevé produit sans erreur | Fait le 15 décembre 2026 |
| 3 | Première mesure de UF1, **avant** toute optimisation | Outil de P4 | Relevé daté, avec le commit | [Ticket T7](https://github.com/Pierre-MarieMarchio/haversack/issues/15) |
| 4 | P1, sur l'App et la Landing | Configuration et test | Mesure avant et après | [Ticket T8](https://github.com/Pierre-MarieMarchio/haversack/issues/16), pas avant la mesure |
| 5 | P5 sur UF1 | Vieil appareil à trouver | Compte rendu d'essai | Juste après |
| 6 | P2 et P3 | Bibliothèque | Tests et relevé | Avec les images |
| 7 | P6 | Essai de charge, réponses de l'hébergeur | Relevé et raison du choix | Avant la mise en ligne |

La personne qui réalise le projet porte les étapes 2 à 7. Les dates attendent la capacité de travail.

## Conformité

**Indicateur** : pratiques validées ÷ 6. Une pratique est validée si sa condition de réussite est tenue **et** si son test
passe. Un test absent compte comme un échec. Ce n'est ni un score RGESN, ni une mesure d'impact.

| Pratique | Appliquée | Test | Validée |
|---|---|---|---|
| P1 | En partie : App seulement, pour une autre raison | À écrire | Non |
| P2 | Non | À écrire | Non |
| P3 | Non | À écrire | Non |
| P4 | En partie : premier chargement | Fait pour le premier chargement, vu échouer ; à étendre à chaque écran | Non |
| P5 | Non | À faire | Non |
| P6 | Non | À compléter | Non |

La conformité se relit à chaque version, avec les [mesures](mesures.md#stratégie). Une pratique qui gêne le produit se
change ici, avec la raison.

### Blocages et adaptations

| Date | Pratique | Blocage ou changement | Décision |
|---|---|---|---|
| | | | |

**Vide** : aucun blocage noté.
