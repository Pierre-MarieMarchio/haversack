---
type: decision
title: 1009. Un éditeur Tiptap, découpé en blocs à l'enregistrement
description: Pourquoi un document s'écrit dans un seul éditeur Tiptap alors que le serveur le garde en blocs, et non dans un éditeur par bloc.
status: Accepted
---

# 1009. Un éditeur Tiptap, découpé en blocs à l'enregistrement

Status: Accepted

## Contexte

Le MJ doit écrire sans y penser : cliquer, taper, sélectionner, annuler, partout dans sa page. Le serveur garde pourtant
un document en blocs de types différents, texte, image, séparateur, puis tableau, et d'autres viendront. Le
format enregistré coûte cher à changer, car chaque document déjà écrit le porte.

## Décision

- L'éditeur est **Tiptap** (`@tiptap/core`, licence MIT), chargé seulement quand un document s'ouvre en écriture. La lecture a
  son propre composant, sans Tiptap.
- **Un seul éditeur** tient tout le document. L'App le découpe en blocs à l'enregistrement, et les recolle à l'ouverture :
  le texte qui se suit forme un bloc `TEXT`, chaque élément spécial a le sien ([la découpe](../features/bibliotheque/domaine.md#de-léditeur-aux-blocs)).
- Le format est celui des nœuds de l'éditeur, en JSON, limité à la liste fermée de R-LIB-12 et numéroté.

Le serveur garde, rend et remplace les blocs de texte, et l'App découpe et recolle une page, que l'éditeur écrit sur
l'écran d'un document. `src/Web/apps/App/src/app/features/library/rules/content.rules.spec.ts` tient
l'aller-retour : un document découpé puis recollé est identique. Un essai hors du dépôt l'a montré sur 5 000 documents
tirés au hasard.

## Solutions écartées

- **Un éditeur par bloc.** Il suit le modèle du serveur, mais une sélection s'arrête au bord d'un bloc et « Annuler » se coupe
  en morceaux.
- **Un document d'un seul tenant sur le serveur.** Plus simple, mais le serveur ne saurait plus contrôler, citer ou
  afficher une image ou un futur élément sans lire tout le contenu.
- **ProseMirror seul**, sur lequel Tiptap repose. 71 ko compressés contre 126 pour Tiptap et son kit complet, mesurés avec
  esbuild hors du build d'Angular. Mais tableaux, images et cases à cocher demandent plus de code à écrire et à tenir.
- **Lexical.** 89 ko et aucune faille publiée, mais encore en version 0 : son format peut changer.
- **Quill.** 46 ko, mais aucune version depuis janvier 2025, et une faille publiée sans correctif.
- **`ngx-tiptap`.** Un petit composant écrit ici évite une dépendance de plus à suivre à chaque version d'Angular.

## Conséquences

- Un nouveau type de bloc demande une extension, un affichage, un contrôle du serveur et un test. La table ne change pas.
- Un onglet resté sur une vieille version peut recevoir un type qu'il ne connaît pas. Il passe en lecture seule (R-LIB-61),
  car enregistrer effacerait ce bloc.
- L'identifiant d'un bloc change quand le texte se redécoupe : rien ne doit pointer vers lui. Un lien vers un passage
  demandera un repère dans le texte.
- Tiptap et ProseMirror ont eu trois failles publiées en 2026, toutes corrigées : leurs mises à jour ne s'attendent pas.
- Le poids de l'éditeur s'ajoute à l'ouverture en écriture, pas au premier chargement. Il est à part, et pèse 135 ko tels
  que nginx les sert, qui compresse au niveau le plus faible ([mesures](../reference/dossier-projet/ecoconception/mesures.md#relevés-suivants)) ;
  la construction l'estime à 97 ko. L'écran qui l'emploie ajoute, selon la même estimation, 8 ko au premier chargement.

## À revoir quand

Plusieurs personnes doivent écrire ensemble dans un même document, ou Tiptap cesse d'être maintenu : ProseMirror lit le
même format.
