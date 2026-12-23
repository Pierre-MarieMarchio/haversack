---
type: feature
title: "Recherche : écrans"
description: Ce que montre la barre de recherche, en préparation, en session et côté joueur.
---

# Recherche : écrans

Rien n'est codé. La recherche n'est pas un écran où l'on va : c'est un composant posé sur les autres. Son
rôle à côté des dossiers est fixé par
[AR-11](../../reference/interface.md#ar-11--navigation-dans-le-contenu).

## Recherche en préparation

Le MJ retrouve un document par son titre sans perdre ce qu'il regardait.

Maquette : [recherche en préparation](../../../conception/ux/maquettes/sv3-preparation/recherche-preparation/recherche-preparation.dc.html).
Couvre : UC-14, US-14-01, US-14-02, NFR-PERF-04, NFR-ACC-01, NFR-ACC-02, AR-07, AR-11. Espaces :
`CAMPAIGN`, `ONE_SHOT`, `PERSONAL`.

| Zone | Rôle | Présence | Vue par |
|---|---|---|---|
| Barre de recherche | Saisie du texte, avec une commande pour l'effacer | Toujours visible | MJ |
| Pastilles de type | Garder un seul type, ou revenir à tous | Avec des résultats ou un filtre actif | MJ |
| Zone de résultats | Nombre total, puis groupes par type ; la partie trouvée du titre ressort | Dès la première saisie, en panneau latéral | MJ |

**Actions**

- Taper une partie du titre → les résultats suivent la frappe, sans valider (UC-14).
- Choisir un type → la liste se réduit aussitôt (UC-14 A2).
- Choisir un résultat → le document s'ouvre dans l'éditeur et la zone se ferme (UC-14).
- Choisir « Précédente », un numéro de page ou « Suivante » → les résultats de cette page remplacent ceux affichés.
  Ces commandes ne sont là que s'il y a plus d'une page (RB-14-10).
- Fermer la zone → l'écran est tel qu'il était.

**États**

- Vide, rien de saisi : la barre seule.
- Chargé : nombre total, groupes par type, « Sans type » à la fin.
- Aucun résultat : le dire, proposer de modifier la saisie ou de créer un document de ce titre. Dans un espace
  archivé, seulement de modifier la saisie : rien ne s'y crée (R-LIB-31).
- Aucun résultat avec un filtre : proposer d'abord de retirer le filtre.
- Erreur : un message, et l'accès aux dossiers (UC-14 E2).

**Accessibilité** : l'arrivée des résultats, leur nombre et l'absence de résultat sont annoncés sans
déplacer le focus. L'annonce attend la fin de la frappe. La liste se parcourt au clavier, et fermer la
zone rend le focus à la barre. Ordre de lecture : barre, types, résultats.

**Mode local** : la recherche fonctionne sans compte et sans réseau. Les bandeaux du mode local restent
affichés.

**Après le MVP** : filtre par tag, recherches récentes, texte des documents, types personnalisés.

## Recherche en session

Le MJ retrouve un document pendant la partie, sans quitter la vue session. L'écran entier est décrit
dans [les écrans de sessions](../sessions/ecrans.md).

Maquette : [vue session MJ](../../../conception/ux/maquettes/sv-session/vue-session-mj/vue-session-mj.dc.html).
Couvre : UC-14 A5, US-14-03, NFR-PERF-04, NFR-ACC-01 à NFR-ACC-04, AR-11, AR-19. Espaces : `CAMPAIGN`,
`ONE_SHOT`.

Ce qui change par rapport à la préparation :

- La barre fait partie des zones qui ne disparaissent jamais (AR-19).
- Une section « Dans cette session » précède les autres groupes (RB-14-08).
- Le document choisi s'ouvre dans le panneau latéral. Le fermer rend la vue telle qu'elle était
  (RB-14-07).
- La zone de notes reste visible et garde sa saisie.

## Recherche du joueur

Un joueur cherche dans ce qui lui est visible (UC-14 A4).

Maquette : [recherche du joueur](../../../conception/ux/maquettes/sv5-joueur/recherche-joueur/recherche-joueur.dc.html).

- Le champ est en tête de la vue joueur. Les résultats remplacent la liste des documents ; effacer le texte la
  ramène.
- Il n'y a pas de filtre par type au MVP (R-LIB-58).
- La zone de résultats ne montre ni visibilité, ni proposition de créer un document.
- L'état vide dit seulement qu'aucun titre ne correspond. Il ne laisse pas penser qu'un document est
  caché.
