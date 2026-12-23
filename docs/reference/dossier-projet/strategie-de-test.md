---
type: reference
title: Stratégie de test et de recette
description: Ce que le projet vérifie d'abord, avec quels tests, sur quelles données, qui valide, et quand la recette est terminée.
---

# Stratégie de test et de recette

## Objet

Cette page dit quoi vérifier et dans quel ordre. La façon d'écrire et de lancer les tests est dans
[Tester](../../guides/tester.md).

- Les critères d'acceptation vivent dans la page `acceptation` de chaque feature, en scénarios Gherkin. Ils
  ne sont recopiés nulle part.
- Une règle sans scénario en reçoit un, déduit de son énoncé.
- Un point encore « à décider » ne reçoit aucun test : on n'invente pas la réponse dans un test.

**Fait** : la chaîne de tests du socle et ses contrôles automatiques. **Prévu** : les tests des features de
Haversack, écrits avec leur code.

## Approche

L'effort va d'abord là où une erreur coûte le plus.

| Rang | Risque | Pourquoi |
|---|---|---|
| 1 | Un joueur voit un contenu réservé au MJ | Le secret révélé gâche la campagne, et ne se reprend pas |
| 1 | Une personne lit l'espace d'une autre | Atteinte à la confidentialité |
| 2 | Une migration perd ou mélange des données | Le travail du MJ est irremplaçable |
| 2 | Un compte est détourné | Accès à tout son contenu |
| 3 | Un accès révoqué reçoit encore des mises à jour | Fuite discrète, difficile à voir |
| 4 | L'application ralentit ou se bloque pendant la partie | Touche l'hypothèse centrale |

**Privé par défaut** se vérifie à chaque niveau : dans le domaine (RB-04-01), dans la session (RB-06-11) et
dans les réponses de l'API.

Chaque risque se teste au niveau le plus bas qui peut le voir :

| Niveau | Ce qu'il prouve pour Haversack |
|---|---|
| Unitaire | Les règles des agrégats, les décisions des cas d'utilisation, la logique locale de l'app |
| Architecture | Les frontières entre features, les listes fermées |
| Intégration, sur un vrai PostgreSQL | L'accès, les limites, la migration, l'effacement |
| Contrat | Les routes et les réponses de l'API |
| Bout en bout | Un petit nombre de parcours entiers |
| Navigateur | Ce que seul un navigateur bloque ou permet |
| Parcours, prévu | Ce que vit une personne : le parcours d'un ticket et son refus, au clavier |
| À la main | Performance perçue, lecteur d'écran, lisibilité en salle |

## Sécurité

Ces tests jouent le rôle de l'attaquant.

| Attaque | Résultat attendu | État |
|---|---|---|
| Demander par son identifiant la ressource d'un autre | `404`, identique à une ressource absente, pour [chaque cas listé](../../architecture/acces-aux-espaces.md#les-cas-daccès-direct-par-identifiant) | Prévu |
| Écouter le canal après une révocation | Plus aucun signal, connexion fermée ([cas](../../architecture/temps-reel.md#les-cas-à-tester)) | Prévu |
| Trouver un jeton dans une URL ou un journal | Aucun | Fait pour les journaux du socle, prévu pour l'invité |
| Deviner un mot de passe, un code ou un lien | Blocage et limite de débit | Fait pour les comptes, prévu pour les liens d'invitation |
| Rejouer un jeton de rafraîchissement | Toutes les sessions du compte sont terminées | Fait |
| Apprendre si une adresse a un compte | Réponses identiques | Fait |
| Occuper l'adresse d'autrui avant lui | Aucun compte sans preuve de l'adresse | Fait |
| Glisser un script dans un document | Contenu refusé, aucun script exécuté | Fait : le refus du serveur, la politique du navigateur, et l'App à la lecture et au collage |
| Falsifier un fichier de migration | Auteur, propriétaire et identifiants ignorés, espace refusé en entier s'il est invalide | Prévu |
| Appeler l'API depuis le mode local | Aucune requête | Prévu |

Les menaces et leurs réponses sont dans [Sécurité](securite.md).

## Accessibilité et performance

Les [exigences](../exigences.md) fixent les critères. Aucun seuil technique en millisecondes n'existe : la recette note
une observation par exigence. Trois durées d'usage sont fixées, et la recette les chronomètre
([matrice](../../../conception/vision/matrice-de-priorites.md)) : créer un espace en moins de 2 minutes (UC-02),
créer un élément pendant la partie en moins de 10 secondes (UC-07), retrouver un document en moins de 5 secondes
(UC-14). La recette doit comprendre un passage au clavier seul et un passage avec un
lecteur d'écran sur les parcours indispensables.

## Environnements et données

| Environnement | À préparer | Cas à couvrir |
|---|---|---|
| Local | Un navigateur neuf, puis un navigateur avec des données | Conservation accordée, puis refusée ; stockage plein ; sans réseau |
| Migration | Des exports d'exemple, un par version du format | Import accepté, refusé, coupé puis relancé ; sans confirmation |
| En ligne | PostgreSQL dans un conteneur, API | Droits, limites, corbeille, effacement |
| Temps réel | Une session en cours, un MJ, un membre, deux invités | Partage, retrait, révocation d'un seul invité, coupure de réseau |

Comptes de test : un MJ propriétaire, un joueur membre, un membre retiré, une personne sans lien avec
l'espace, un invité actif, un invité expiré, un compte Google sans mot de passe, un compte gratuit à sa limite.

**Les données sont toutes inventées.** Aucune copie d'une base réelle, aucune adresse réelle. Des titres sont en
écriture non latine.

## Rôles

| Rôle | Responsabilité |
|---|---|
| Développement | Écrit les tests avec le code, les exécute, corrige |
| Intégration continue | Bloque un changement dont un contrôle échoue ([chaîne](../../guides/build-et-ci.md#la-barrière)) |
| Porteur du projet | Tranche les points ouverts, prononce la recette |
| Juriste | Valide ce qu'aucun test ne prouve |

L'équipe compte une personne : celle qui code est aussi celle qui teste. Les contrôles automatiques et les
scénarios écrits avant le code compensent en partie. Une recette menée par un MJ extérieur est souhaitable.

## Processus et anomalies

Une anomalie suit cinq états : nouvelle, confirmée, corrigée, vérifiée, close. Une correction vient avec le
test qui échouait avant elle.

| Gravité | Sens | Exemple |
|---|---|---|
| Critique | Fuite, perte de données ou parcours indispensable bloqué | Un joueur lit un document `GM_ONLY` |
| Majeure | Fonction importante fausse, sans contournement praticable | Un document partagé n'arrive pas chez les joueurs, même en rechargeant |
| Mineure | Gêne limitée, ou fonction fausse avec un contournement | Un épinglé disparaît au rechargement, et s'épingle de nouveau |
| Cosmétique | Aspect seul | Un alignement |

Une anomalie critique sur un parcours indispensable suspend la recette. Elle reprend quand la correction est
vérifiée.

À gravité égale, une anomalie du parcours indispensable passe d'abord, puis la plus ancienne.

## Sortie de recette

La recette est terminée quand :

1. tous les cas des fonctions indispensables ont été exécutés ;
2. aucune anomalie critique ou majeure n'est ouverte ;
3. chaque cas a un verdict : réussi, échoué ou sans objet, ce dernier étant justifié ;
4. les contrôles automatiques du projet passent sans dérogation.

## Limites

Aucun test automatique ne prouve :

- que Google dit vrai quand il annonce une adresse vérifiée ;
- qu'un navigateur gardera les données locales : il peut les effacer quand la place manque ;
- la mise à jour du stockage local sur un vrai navigateur resté longtemps sur une vieille version ;
- le coût du temps réel sous une charge réelle ;
- la conformité au droit ;
- que la vue session aide vraiment : c'est le rôle des hypothèses et des entretiens.

La modification hors connexion sur plusieurs appareils n'est pas testée, car le produit ne la propose pas.
