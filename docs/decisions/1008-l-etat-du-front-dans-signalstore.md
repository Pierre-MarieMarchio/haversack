---
type: decision
title: 1008. L'état du front dans NgRx SignalStore
description: Pourquoi l'App range son état dans NgRx SignalStore dès le départ, et non dans de simples signaux ou dans le Store classique.
status: Accepted
---

# 1008. L'état du front dans NgRx SignalStore

Status: Accepted

## Contexte

L'App va grossir : comptes, espaces, bibliothèque, recherche, mode local, puis une vue session dont plusieurs zones
partagent un état qui change en direct. Une seule personne la maintient. Les premiers écrans n'ont pas besoin d'une
bibliothèque d'état, mais en ajouter une plus tard demanderait de reprendre du code qui marche, avec un risque de
régression.

## Décision

- L'état partagé de l'App vit dans des stores **NgRx SignalStore** (`@ngrx/signals`, licence MIT), dès le premier écran.
- Seules les entrées stables du paquet servent. L'entrée `/resource`, expérimentale, est interdite par le lint.
- Les règles d'usage sont dans [l'architecture du front](../architecture/front.md#létat).

Le paquet est dans `src/Web/apps/App/package.json`, en version exacte, et le premier store est `SessionStore`
(`src/Web/apps/App/src/app/core/session/stores/session.store.ts`). Le lint refuse `/resource`, ce que prouve
`src/Web/packages/eslint-config/test/angular.test.js`.

## Solutions écartées

- **De simples signaux d'Angular, derrière une façade.** Aucune dépendance, et assez pour les premiers écrans. Mais le
  cadre repose sur la seule discipline, et le passage à une bibliothèque se ferait sur du code déjà en service.
- **NgRx Store et Effects.** Un historique des actions et des outils de débogage, au prix de plus de code par action et
  d'environ 7,6 ko compressés, contre 1,3 ko pour SignalStore, mesurés avec esbuild hors du build d'Angular. Aucun ticket
  n'a besoin de cet historique.
- **ngx-statewise.** Écrite par l'auteur de ce projet. Sa version 1.0 est en bêta, avec des défauts ouverts sur
  l'annulation d'une requête, et elle ferait deux projets à maintenir pour une personne.

## Conséquences

- Chaque store a la même forme, et son état ne se change pas de l'extérieur.
- Une version majeure d'Angular attend celle de NgRx. De la 18 à la 22, l'attente a duré d'un à trois mois.
- La file d'enregistrement et les règles de conflit restent à écrire : la bibliothèque range l'état, elle ne décide
  pas.

## À revoir quand

NgRx ne suit plus une version majeure d'Angular en six mois, ou Angular livre son propre équivalent stable.
