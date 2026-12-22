---
type: decision
title: 1003. Un seul espace pour ranger
description: Pourquoi l'espace personnel, la campagne et le one-shot sont un même objet, l'espace, et pourquoi tout contenu en a un.
status: Accepted
---

# 1003. Un seul espace pour ranger

Status: Accepted

## Contexte

Un MJ note souvent une idée avant de savoir à quelle campagne elle servira. Si tout contenu dépend d'une campagne, cette
idée n'a pas de place. Il faut pourtant une seule réponse à deux questions : qui peut lire ce contenu, et quand
disparaît-il ?

## Décision

- Tout contenu appartient à **un espace**, et un seul.
- Un espace est `PERSONAL`, `CAMPAIGN` ou `ONE_SHOT`. C'est le même objet, avec des règles selon son type.
- Chaque compte a un seul espace personnel. Il n'a ni joueur, ni invitation, ni session.
- L'espace a un propriétaire. Le document n'en a pas : il a un auteur, et suit le sort de son espace. Seule
  exception, après le MVP : un document `PLAYER_PRIVATE`, qui suit son auteur (R-SPA-03).

L'espace, son propriétaire et les types `CAMPAIGN` et `ONE_SHOT` sont codés, avec leurs tests ; l'espace personnel et
le contenu restent à coder, selon les règles de [la feature espaces](../features/espaces/regles.md).

## Solutions écartées

- **Rattacher chaque document à une personne, avec une campagne facultative.** Deux façons de calculer un droit et deux
  façons d'effacer vivraient côte à côte. Le mode local, qui n'a pas de compte, n'aurait pas de propriétaire à écrire.
- **Créer une campagne cachée pour les idées.** Moins de code, mais un mensonge dans le modèle : il faudrait l'exclure
  partout, des limites, des listes et des invitations.

## Conséquences

- Les droits, la corbeille, l'import et l'effacement n'ont qu'une règle, celle de l'espace, hors cette exception.
- Plusieurs gestes doivent vérifier le type de l'espace, comme inviter ou lancer une session.
- Passer un document d'un espace à un autre n'est pas un simple rangement : ses lecteurs changent.

## À revoir quand

Un contenu doit vivre dans plusieurs espaces à la fois, par exemple un univers partagé entre deux campagnes.
