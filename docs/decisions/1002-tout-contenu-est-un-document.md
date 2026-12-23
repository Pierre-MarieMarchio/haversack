---
type: decision
title: 1002. Tout contenu est un document
description: Pourquoi un scénario, une scène, un personnage ou une note sont un même objet, avec un type facultatif, et non des classes séparées.
status: Accepted
---

# 1002. Tout contenu est un document

Status: Accepted

## Contexte

Un MJ écrit des scénarios, des scènes, des lieux, des personnages et des notes. Chacun a sa façon de ranger, et beaucoup
écrivent d'abord sans classer. Le partage, la recherche, la corbeille et les images doivent marcher pareil pour tous ces
contenus.

## Décision

- Tout contenu écrit par le MJ est un **`Document`** : un titre, des blocs, des liens ordonnés vers d'autres documents.
  Seule exception : le résumé d'une session, qui est un champ de celle-ci.
- Le type est facultatif. Il peut ajouter des propriétés, jamais limiter les blocs.
- Il y a un seul identifiant, `DocumentId`. Ni `ScenarioId`, ni `CharacterId`.
- Les propriétés ne s'écrivent qu'à travers un objet qui les valide contre le type.
- Une donnée qui décide d'un droit est une vraie colonne, jamais une propriété.

Le document est codé avec son titre, son dossier et sa visibilité ; les blocs, les liens, les types et les propriétés
ne le sont pas. Les tests du domaine de library tiendront la validation des propriétés. Le modèle est dans
[la bibliothèque](../features/bibliotheque/domaine.md#le-modèle-documentaire).

## Solutions écartées

- **Une classe et une table par sorte de contenu.** Le compilateur distinguerait un personnage d'un lieu. Mais le partage,
  la recherche et la corbeille seraient à refaire pour chacune, et transformer une note en personnage demanderait de
  déplacer des données.
- **Des documents dont les propriétés ne sont pas contrôlées.** Plus rapide à écrire, mais une erreur resterait cachée
  jusqu'à l'affichage.

## Conséquences

- Un nouveau type ne demande ni table ni migration.
- Le compilateur ne voit plus la différence entre un personnage et un lieu. Associer un joueur à un document demande donc
  de vérifier son type à l'exécution.
- Chercher dans les propriétés sera plus lent que dans des colonnes. La recherche du MVP ne lit que le titre.

## À revoir quand

Un type prend un comportement à lui, comme un combat avec des tours de jeu. Il devient alors un objet à part, et les
autres restent des documents.
