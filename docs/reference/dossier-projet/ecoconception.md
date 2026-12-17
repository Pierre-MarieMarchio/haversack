---
type: reference
title: Écoconception
description: Le cadrage de la démarche d'écoconception, engagée sans résultat à ce jour, avec ses objectifs, ses parties prenantes et son budget.
---

# Écoconception

**La démarche est engagée, sans résultat à ce jour.** Le porteur du projet a accepté les objectifs et les seuils de
départ le 15 décembre 2026. Une seule pratique est appliquée en partie :
le [budget de premier chargement](ecoconception/referentiel.md#p4--un-budget-par-écran-contrôlé-en-ci). Aucune
réduction n'est démontrée. Le produit n'est pas « écoconçu » et cette page ne permet pas de l'affirmer.

| Mot employé ici | Sens |
|---|---|
| **Mesuré** | Relevé sur le projet, avec sa date et ses conditions |
| **Estimé** | Calculé avec un facteur publié |
| **Hypothèse** | Posé pour pouvoir calculer. À remplacer par un fait |
| **Proposé** | Écrit ici, pas encore accepté |
| **À faire** | Rien n'existe |

## Les pages

| Question | Page |
|---|---|
| D'où viennent les impacts ? | [Analyse du cycle de vie](ecoconception/analyse-du-cycle-de-vie.md) |
| Quelles pratiques le projet retient-il, et comment les vérifie-t-il ? | [Référentiel du projet](ecoconception/referentiel.md) |
| Que mesure-t-on, avec quoi, et quels sont les résultats ? | [Mesures](ecoconception/mesures.md) |
| Sur quelles sources s'appuie-t-on ? | [Veille](ecoconception/veille.md) |
| Où en est le projet face au référentiel de l'État ? | [État au regard du RGESN](ecoconception/rgesn.md) |

```mermaid
flowchart LR
    A["Analyser<br/>estimation faite"] --> B["Cadrer<br/>objectifs acceptés"]
    B --> C["Choisir les pratiques<br/>proposé"]
    C --> D["Coder et tester<br/>P4 en partie"]
    D --> E["Mesurer<br/>squelette seulement"]
    E -->|"nouveaux chiffres"| A
```

En texte : l'analyse donne les points chauds ; le cadrage fixe les objectifs ; le référentiel choisit les pratiques ;
le code les applique avec leurs tests ; la mesure vérifie, puis corrige l'analyse. Aujourd'hui, les trois premières
étapes ont une première version. La quatrième a commencé par le contrôle du
premier chargement. La cinquième n'a porté que sur des pages d'exemple.

## Ce que dit l'analyse

Ce sont des estimations, avec de grandes marges ([calculs](ecoconception/analyse-du-cycle-de-vie.md#résultats)).

1. **Le terminal domine dès que le produit est assez utilisé**, surtout par sa fabrication.
2. **Le serveur peut dominer quand il y a peu d'utilisateurs** et qu'il est trop grand.
3. **Le transfert de données pèse peu en CO₂.** Le réduire aide surtout les personnes au réseau lent ou au vieux matériel.

## Axes de réduction

Classés selon le gain estimé, l'effort et ce que le projet maîtrise.

| Rang | Axe | Nature | Pourquoi |
|---|---|---|---|
| 1 | Rester utilisable sur un matériel ancien | Stratégique | Le plus gros poste, mais le projet n'agit qu'indirectement : il évite d'être une raison de changer d'appareil |
| 2 | Choisir une machine juste assez grande, et un hébergeur qui publie ses chiffres | Stratégique et technique | Le projet décide seul, d'abord chez lui, puis chez OVH. Les chiffres d'OVH restent à relever |
| 3 | Faire gagner du temps à l'écran | Stratégique | Va dans le sens du produit : retrouver un document en moins de 5 secondes (UC-14) |
| 4 | Limiter le poids des pages et des images | Technique | Gain faible en CO₂, mais utile sur un réseau lent. Facile à mesurer |
| 5 | Donner une fin de vie à chaque donnée | Stratégique | Évite l'accumulation. Gain non chiffré |

**Accord avec la stratégie du produit.** Aucun axe ne doit ralentir la partie ni restreindre le mode local
([vision](../../../conception/vision/vision.md#22-choix-produit-assumés)). Les axes 1 et 3 servent les mêmes buts
qu'elle. L'axe 5 peut gêner un MJ qui veut garder l'historique de sa campagne : il se discute avec les MJ.

## Budget environnemental

**Accepté comme point de départ.** Un budget fixe une limite, puis note ce qui est dépensé.

| Objectif | Limite | Dépense connue | Nature |
|---|---|---|---|
| O1. Durée de vie du matériel | Le produit marche sur un ordinateur dont le processeur a dix ans | Inconnue | À faire : essai sur un appareil réel |
| O2. Machines de production | 21 kg CO₂e par an, soit une machine moyenne. C'est la moitié d'une variante à deux machines, 41 kg | 3 à 63 kg selon la taille et le nombre | Estimé. Rien n'est hébergé |
| O3a. Premier chargement de chaque app | 250 ko et 15 requêtes | App : 97,6 ko et 4 requêtes. Landing : **297,8 ko** et 4 requêtes | Mesuré sur la page d'exemple d'Angular |
| O3b. Vue session et vue du joueur | 500 ko hors images, 30 requêtes, 600 éléments | Inconnue | À faire : les écrans n'existent pas |
| O3c. Image affichée | 300 ko | Jusqu'à 10 MiB permis aujourd'hui | Règle actuelle, pas une mesure |
| O4. Temps pour retrouver un document | 5 secondes, déjà fixé par [la recette](strategie-de-test.md#accessibilité-et-performance) | Inconnue | À faire |
| O5. Fin de vie des données | Chaque type de donnée a une durée et une tâche qui l'efface | Durées décidées, une partie est codée | Constat dans [les durées](rgpd/conservation-et-effacement.md#durées) |

Aucune limite n'est donnée en CO₂e par geste : la durée d'un geste est encore une hypothèse. La fixer après la première
mesure du parcours.

Les huit exigences NFR-ECO qui en découlent sont dans [les exigences](../exigences.md#écoconception), acceptées le
15 décembre 2026. Les seuils se revoient avec les premiers écrans.

## Parties prenantes et maturité

| Partie | Ce qu'on attend d'elle | État |
|---|---|---|
| Porteur du projet | Valider le périmètre, les objectifs et les seuils | Objectifs et seuils acceptés le 15 décembre 2026 |
| Référent en écoconception | Tenir ces pages à jour et mener les revues | À nommer. Une seule personne réalise le projet : elle aurait les deux rôles |
| Maîtres du jeu et joueurs | Dire quel matériel ils utilisent et ce qu'ils veulent conserver | À interroger, avec leur accord |
| Personne extérieure qui connaît le développement | Relire l'analyse et les priorités | À trouver |
| Hébergeur | Donner ses chiffres : PUE, eau, électricité, durée de vie du matériel | OVH, à partir de l'ouverture. Chiffres à relever |

**La maturité n'est pas mesurée.** Le questionnaire ci-dessous n'a été envoyé à personne.

### Questionnaire de maturité

Répondre de 0 à 3 : 0, jamais entendu parler ; 1, j'en ai une idée ; 2, je peux l'expliquer ; 3, je l'ai déjà pratiqué.
Ne demander ni nom, ni adresse. Noter seulement le rôle.

| N° | Question | Pour qui | Réponse |
|---|---|---|---|
| 1 | Je sais quelle étape de la vie d'un appareil pèse le plus | Tous | |
| 2 | Je sais ce qui consomme des ressources quand j'ouvre une application web | Tous | |
| 3 | Je garde mes appareils aussi longtemps que possible, et je sais pourquoi | Tous | |
| 4 | Je sais distinguer une preuve d'un simple argument « vert » | Tous | |
| 5 | Je sais ce qu'est une analyse du cycle de vie | Réalisation, relecture | |
| 6 | Je sais ce que sont une unité fonctionnelle et un flux de référence | Réalisation, relecture | |
| 7 | Je connais au moins un référentiel, comme le RGESN | Réalisation, relecture | |
| 8 | Je sais mesurer le poids et les requêtes d'une page | Réalisation | |
| 9 | Je sais fixer un budget et le faire respecter par un test | Réalisation | |
| 10 | Je sais quelles questions poser à un hébergeur | Porteur, réalisation | |

Deux questions ouvertes pour les joueurs et les MJ : « Quel appareil utilisez-vous à table, et de quelle année ? »,
« Que voulez-vous garder d'une campagne terminée ? ».

### Plan d'accompagnement

**À adapter aux réponses.** Les dates se fixent quand les personnes sont connues.

| Moyenne du groupe | Objectif | Modalité | Quand |
|---|---|---|---|
| Moins de 1 | Comprendre d'où viennent les impacts | Échange de 30 minutes sur les [résultats](ecoconception/analyse-du-cycle-de-vie.md#résultats), avec le schéma et un exemple | Avant de parler des objectifs |
| De 1 à 2 | Savoir discuter les priorités | Atelier d'une heure : classer les axes, puis comparer avec le classement proposé | Avant la validation du budget |
| Plus de 2 | Contredire et améliorer | Relecture écrite des hypothèses et des pratiques | Avant la première mesure du parcours |
| Tous | Suivre les progrès | Une page de résultats à chaque version, avec ce qui a échoué | Après chaque campagne de mesure |

Le même questionnaire est proposé à la fin, pour voir ce qui a changé.

### Journal des échanges

| Date | Rôle consulté | Document montré | Retour | Suite donnée |
|---|---|---|---|---|
| | | | | |

**Vide à ce jour** : aucun échange n'a eu lieu. Ne pas remplir après coup de mémoire.

## Conditions de réussite et charge

1. Le porteur accepte les objectifs et nomme le référent.
2. Une première mesure du parcours est faite **avant** d'optimiser.
3. Chaque pratique appliquée a un test, vu échouer une fois.
4. La machine de production se choisit après un essai de charge.
5. Une autre personne relit l'analyse.

| Option | Contenu | Avantage | Limite | Charge |
|---|---|---|---|---|
| A. Minimale | P1, P4 et P6 du [référentiel](ecoconception/referentiel.md), plus une mesure avant et après | Va vite, porte sur des choix proches | Laisse de côté le matériel ancien, premier poste | À chiffrer par la personne qui réalise |
| B. Complète, conseillée | Les six pratiques, chacune avec la feature qui la porte | Couvre le premier poste et les images | Attend la bibliothèque et un vieil ordinateur | À chiffrer par la personne qui réalise |

La charge reste vide, car la capacité de travail n'est pas fixée ([points ouverts](points-ouverts.md)).

Les pratiques sont réparties dans les trois premières [epics](https://github.com/Pierre-MarieMarchio/haversack/milestones).

## Les choix déjà faits

Ils viennent de la confidentialité, du coût ou de la simplicité. **Ce ne sont pas des preuves de démarche.**

| Choix | Effet probable | Nuance | État |
|---|---|---|---|
| Le mode local n'envoie rien au serveur ([règles](../../features/mode-local/regles.md#rien-ne-sort-du-navigateur)) | Ni transfert ni stockage en ligne pour le contenu | L'application est quand même téléchargée | Prévu |
| Le canal en direct n'envoie qu'un signal ([temps réel](../../architecture/temps-reel.md#ce-que-le-canal-transporte)) | Messages courts | Connexion longue, et relecture régulière pour rattraper un signal perdu | Prévu |
| La corbeille se vide après 30 jours, et emporte les images | Moins d'accumulation | Les sessions ne se suppriment pas au MVP ([R-SES-33](../../features/sessions/regles.md#cycle-de-vie)), et un document pèse jusqu'à 1 Mio de texte (R-LIB-45) | Prévu |
| Un seuil de poids arrête la construction d'une app | Évite une très grosse dérive | Valeurs par défaut d'Angular, trop hautes pour garantir une page légère : `src/Web/apps/App/angular.json` | Fait |
| Ni publicité, ni outil de mesure externe | Pas de script tiers | - | Prévu |
| L'image d'un document passe par le document et par le serveur ([R-LIB-42](../../features/bibliotheque/regles.md#images)) | Permet un cache qui respecte les droits | Sans cache, chaque lecture renvoie l'image. Une version réduite est décidée (R-LIB-55) ([P2](ecoconception/referentiel.md#p2--servir-une-image-à-sa-taille-utile), [P3](ecoconception/referentiel.md#p3--revalider-au-lieu-de-retélécharger)) | Décidé, à coder |

## Ce qu'il ne faut pas dire

- « Écoconçu », « vert » ou « conforme au RGESN » : rien ne le prouve.
- « EcoIndex A » : la note vient d'une page d'exemple presque vide.
- « Le mode local est un choix écologique » : c'est un choix de confidentialité.
- « X grammes de CO₂ par partie » sans la marge et les hypothèses.

## Certification RS7457

Cette certification évalue cinq compétences, sur un service existant ou en conception. Elle demande 100 % des critères.
Le dossier se prépare sur Haversack, encore en conception. L'examen est prévu fin mars ou début avril 2027.

| Compétence | Critères | Ce qui existe ici | Ce qui manque |
|---|---|---|---|
| C1. Conduire une analyse du cycle de vie simplifiée | 10 | Méthode, unités, calcul par phase et par composant, marges | Valider les hypothèses, remplacer le découpage par composant par des mesures, partager les résultats |
| C2. Contribuer au cadrage | 12 | Axes, budget, conditions, deux options, questionnaire vide, plan à adapter | Réponses au questionnaire, charge, échange daté avec les parties prenantes |
| C3. Élaborer un référentiel | 12 | Six pratiques avec source, test et priorité ; indicateur ; objectifs non couverts | Accord sur les pratiques, échéances, partage |
| C4. Optimiser et tester | 6 | P4 en partie : budget du premier chargement, contrôlé en CI et vu échouer | Le reste du code, tests, blocages notés, mise à jour du référentiel |
| C5. Évaluer avec un outil | 11 | Stratégie, choix d'outil, outil intégré au projet, deux relevés du squelette | Mesure d'un vrai parcours, causes, progrès, conformité mise à jour |

Sur 51 critères, 30 peuvent se préparer sans code, 6 demandent en plus une autre personne, et 15 attendent du code : tout
C4 et neuf critères de C5. « Se préparer » ne veut pas dire « acquis » : seul le jury en décide. L'accessibilité des
documents est aussi un critère ; elle n'a pas été contrôlée avec un lecteur d'écran.

Trois points de méthode, d'après ce que le porteur a retenu de sa formation :

| Point | Réponse |
|---|---|
| Présenter un service qui n'est pas encore en ligne | Oui. Un scénario de fréquentation posé convient, s'il reste marqué comme hypothèse |
| Un screening chiffré en fourchettes | Oui |
| Cinq à sept pratiques, toutes appliquées | Probable, **à reconfirmer** |

## Points ouverts

Ils sont tous dans [la page des points ouverts](points-ouverts.md).
