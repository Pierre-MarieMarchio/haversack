---
type: reference
title: Note de cadrage
description: La raison d'être du projet, son périmètre, ses parties prenantes, ses jalons, ses points de décision et ses risques principaux.
---

# Note de cadrage

## Raison d'être

Un maître du jeu (MJ) prépare sa campagne dans un outil, la mène dans un autre et envoie des informations à ses
joueurs dans un troisième. Pendant la partie, il cherche. Les outils de notes ne connaissent pas le jeu de
rôle ; les tables virtuelles s'occupent de la carte et des règles, pas de la préparation.

Haversack réunit préparation, conduite de la partie et partage. Le problème, le positionnement et la
concurrence sont dans [la vision](../../../conception/vision/vision.md).

## Ce qui le distingue

- On commence sans compte, et on garde ses données : tout espace s'exporte.
- Une vue est faite pour mener la partie en direct.
- L'outil ne dépend d'aucun système de jeu.
- Le MJ choisit document par document ce que voient les joueurs.
- Un joueur entre sans créer de compte.

## Objectif

Livrer un produit minimal (MVP) complet : préparer, mener, partager. Puis vérifier par l'usage s'il apporte
quelque chose. Cinq hypothèses, H1 à H5, ont chacune un seuil et un délai fixés d'avance dans
[la vision](../../../conception/vision/vision.md#23-ce-que-le-mvp-doit-démontrer). Un seuil manqué est un
constat, il ne se réinterprète pas.

**H2 est l'hypothèse centrale** : la vue session aide vraiment pendant une partie. Si elle est fausse, le
produit n'a pas lieu d'être sous cette forme.

## Périmètre

| Niveau | Contenu |
|---|---|
| Indispensable | UC-01 à UC-10, avec les dossiers simples de UC-05 ; l'espace personnel ; l'export d'un espace ; la mesure d'usage |
| Important | UC-11 membres, UC-12 vue du joueur, UC-14 recherche, UC-05 enrichi. UC-13 scénario réutilisable, hors première livraison |
| Plus tard ou exclu | Paiement, gel des espaces, notes du joueur, table virtuelle, moteur de règles, IA générative |

Le détail et les raisons sont dans [la matrice de priorités](../../../conception/vision/matrice-de-priorites.md)
et [les exclusions](../../../conception/vision/exclusions.md).

## Parties prenantes

| Partie | Rôle ou attente |
|---|---|
| Maître du jeu | Utilisateur principal : il prépare, mène et partage |
| Joueur membre | Consulte ce que le MJ partage, avec un compte |
| Joueur invité | Consulte pendant une session, sans compte |
| Porteur du projet | Décide du périmètre, des priorités et des points ouverts |
| Équipe de réalisation | Une personne, qui conçoit, code et teste |
| Juriste en droit européen | Valide les textes et les qualifications avant la cohorte pilote et l'ouverture au public. À saisir pendant J2 |
| Google | Fournit la connexion par compte Google |
| Hébergeur | Un serveur au domicile du porteur d'abord, puis OVH ([déploiement](dossier-d-architecture.md#déploiement)) |
| Jury et lecteurs externes | Évaluent la démarche et le résultat |

Les personas sont décrits dans [leur page](../../../conception/decouverte/personas/README.md).

## Jalons

```mermaid
flowchart LR
    J0["J0<br/>Socle"] --> T["Première tranche<br/>en ligne"]
    T --> S["Epics 2 et 3<br/>Images, mise en ligne"]
    S --> J1["J1<br/>Mode local<br/>et passage au compte"]
    J1 --> J2["J2<br/>La partie"]
    J2 --> CO["Cohorte pilote"]
    CO --> DM{"Décision<br/>marché"}
    DM --> J3["J3<br/>Partage et temps réel"]
    J2 -.-> VJ{"Validation<br/>juridique"}
    VJ --> CO
    J3 --> L["Ouverture<br/>au public"]
    VJ --> L
```

| Jalon | Ce qu'il apporte | Terminé quand | État |
|---|---|---|---|
| J0, socle | Le projet, ses contrôles automatiques, les comptes et les sessions de connexion | Le projet se construit, et un test refuse une dépendance interdite entre features | Atteint |
| Première tranche | Se connecter, ouvrir une campagne, écrire un document, le retrouver et le modifier. Elle valide toute la chaîne avant de l'élargir ([epic 1](https://github.com/Pierre-MarieMarchio/haversack/milestones)) | Un test de bout en bout joue le parcours, mesuré avant et après optimisation | Commencée : T1 est fait |
| Epics 2 et 3 | Des images dans un document, puis la mise en ligne sur le serveur à domicile, pour quelques testeurs, avec des données d'essai | Les images sont mesurées avant et après optimisation ; les testeurs se connectent, et un essai de charge a donné la taille de la machine | Pas commencés |
| J1, mode local et passage au compte | Préparer sans compte, dans le navigateur ; exporter un espace ; importer ses données locales dans un compte ; supprimer ce compte | Toute la préparation locale marche sans appel à l'API ; la conservation est demandée et son refus affiché ; un espace s'exporte ; un export local s'importe de bout en bout, et le rejouer ne crée pas de doublon ; toute lecture passe par le contrôle d'accès ; un espace s'efface en entier | Pas commencé |
| J2, la partie | Mener une session, en ligne et sans compte | Tout le périmètre local, session comprise, marche sans appel à l'API ; toute lecture d'une session passe par le contrôle d'accès | Pas commencé |
| J3, partage et temps réel | Inviter, partager, mettre à jour la vue du joueur en direct | Un invité révoqué ne reçoit plus rien et sa connexion se ferme ; aucun jeton n'apparaît dans une URL ni dans un journal | Pas commencé |

J1 réunit les [epics](https://github.com/Pierre-MarieMarchio/haversack/milestones) 4, 5 et 6 ; J2 est l'epic 7, et J3 l'epic 8. Un jalon découpe le
travail ; il n'est pas une version publique. Le MVP est livré en une fois, après J3.
Aucune date n'est fixée. L'ouverture se fait en France d'abord.

## Points de décision

| Point | Quand | Sur quoi | Si la réponse est non |
|---|---|---|---|
| Décision marché | Entre J2 et J3, avant la partie la plus coûteuse | Les mesures liées à H1, H2 et, pour H5, au seul besoin de sauvegarde en ligne ; les [entretiens](../../../conception/decouverte/guide-d-entretien.md). Le reste de H5 se mesure après J3 | Le partage en temps réel n'est pas engagé tel quel |
| Validation juridique | Avant la [cohorte pilote](../../../conception/decouverte/plan-de-recrutement.md#la-cohorte-pilote) et l'ouverture au public | [Les questions au juriste](rgpd/cadrage-validation-pre-lancement-eu.md) | Ni cohorte, ni ouverture. Le développement peut continuer |
| Bilan du MVP | Aux délais de chaque hypothèse | H1 à H5 | Le pilier concerné est revu, ou le produit arrêté si c'est H2 |

Les mesures du mode local ne viennent que des personnes qui confirment une migration vers un compte. H1 et H5 se
lisent donc avec les entretiens, jamais seules. Aucun entretien n'a encore eu lieu : les personas et les hypothèses
viennent de l'équipe, pas du terrain.

## Risques principaux

Le niveau multiplie la probabilité par l'impact, notés chacun de 1 à 4 : faible jusqu'à 2, moyen jusqu'à 4, élevé de
6 à 9, très élevé à partir de 12. Il n'est donné que pour les risques réellement cotés ; les autres sont
à évaluer.

| Risque | Niveau | Réponse |
|---|---|---|
| Personne n'est trouvé pour la cohorte pilote : aucune hypothèse ne peut être mesurée | Élevé | Un [plan de recrutement](../../../conception/decouverte/plan-de-recrutement.md), à lancer avant la décision marché |
| Les événements d'usage ne sont pas définis à temps | Élevé | [Un ticket à part](https://github.com/Pierre-MarieMarchio/haversack/issues/25) dans l'epic 3, avant les premiers testeurs ([matrice](../../../conception/vision/matrice-de-priorites.md#instrumentation-de-validation-du-mvp)) |
| L'effacement d'un espace ou d'un compte laisse des restes | Élevé | Une transaction par espace, une politique par feature, un passage de rattrapage ([conservation](rgpd/conservation-et-effacement.md)) |
| La vue session n'aide pas assez pendant la partie (H2) | Critique si elle est confirmée | La mesurer tôt, et demander pourquoi en entretien |
| Un produit complet d'emblée rend un échec difficile à expliquer | Non coté | Une mesure séparée pour chaque pilier |
| Le joueur se contente mal d'une vue en lecture seule (H4) | Non coté | Mesure du partage et entretiens |
| Le one-shot reste servi comme une campagne | Non coté | Choix assumé au MVP ; la création accélérée vient après |
| Un navigateur efface les données locales | Très élevé | Demande de conservation, bandeau, export ([règles](../../features/mode-local/regles.md)) |
| Un secret du MJ arrive chez un joueur, par un contrôle d'accès oublié | Élevé | [Sécurité](securite.md) et [stratégie de test](strategie-de-test.md) |
| La validation juridique arrive tard | Non coté | Saisir le juriste pendant J2, en parallèle du code |
| Le coût de l'offre gratuite est inconnu | Non coté | Le coût se calculera à partir d'une mesure en production ; la méthode est gardée hors du dépôt |
| Une seule personne porte tout | Non coté | Pratiques écrites, contrôles automatiques, périmètre coupé d'abord dans l'important |

## Organisation

- Le porteur du projet tranche le périmètre et les points ouverts.
- Une règle du produit vit dans la page de sa feature, un choix technique dans la page ou
  [la décision](../../decisions/README.md) concernée.
- Le travail avance par tickets et par epics, selon [la gestion de projet](gestion-de-projet.md).
- Un changement passe par les contrôles de [la chaîne de construction](../../guides/build-et-ci.md).

## Points ouverts

Ils sont tous dans [la page des points ouverts](points-ouverts.md).
