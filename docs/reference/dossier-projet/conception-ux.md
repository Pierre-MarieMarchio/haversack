---
type: reference
title: Conception UX
description: La démarche de conception de l'interface, des personas aux maquettes, ses choix principaux, et la page qui détaille chaque étape.
---

# Conception UX

Cette page résume la démarche et renvoie aux pages qui font foi. Les écrans sont dessinés en basse fidélité ;
l'App n'en code qu'une partie de quelques-uns (accueil, connexion, profil, tableau de bord, création d'un espace et vue
campagne), et le reste est prévu.

## Le chemin suivi

| Étape | Résultat | Page |
|---|---|---|
| 1. Comprendre | Un guide pour interroger des MJ. Aucun entretien n'a encore eu lieu | [Guide d'entretien](../../../conception/decouverte/guide-d-entretien.md) |
| 2. Représenter | Sept personas, qui sont des hypothèses et non des portraits tirés du terrain | [Personas](../../../conception/decouverte/personas/README.md) |
| 3. Raconter | Un parcours par persona, et un par cas d'utilisation | [Parcours](../../../conception/parcours/README.md), puis la page `besoin.md` de chaque feature |
| 4. Organiser | L'enchaînement des écrans et les arbitrages AR | [Interface](../interface.md) |
| 5. Justifier | Pourquoi ces choix, relus sous quatre angles | [Raisonnement UX](../../../conception/ux/raisonnement-ux.md) |
| 6. Dessiner | Vingt-cinq maquettes cliquables | [Maquettes](../../../conception/ux/maquettes/README.md) |
| 7. Préciser | Contenu, états et erreurs de chaque écran | [Les pages d'écrans](#les-écrans) |

## Les choix principaux

| Choix | Pourquoi | Détail |
|---|---|---|
| Préparer et mener sont deux surfaces | On ne fait pas la même chose au calme et devant la table | [AR-02](../interface.md#ar-02--préparation-et-vue-session-séparées) |
| La surface du joueur est construite à part | Cacher des éléments de la vue du MJ finirait par en montrer un | [AR-03](../interface.md#ar-03--surface-joueur-à-part) |
| La vue session est épurée au départ | Elle doit servir à qui ne règle rien | [AR-04](../interface.md#ar-04--vue-session-épurée-par-défaut) |
| La densité d'un écran est limitée | Retrouver une information vite compte plus que tout voir | [AR-19](../interface.md#ar-19--densité-dun-écran) |
| On écrit avant de s'inscrire | L'intérêt se voit avant d'ouvrir un compte | [Mode local](../../features/mode-local/besoin.md) |

L'accessibilité, la langue et la fluidité attendues sont dans les [exigences](../exigences.md).

## Les écrans

La liste des écrans, avec leur maquette et leur public, est dans [l'interface](../interface.md#écrans). Le contenu de
chacun est dans la page d'écrans de sa feature : [mode local](../../features/mode-local/ecrans.md),
[espaces](../../features/espaces/ecrans.md), [bibliothèque](../../features/bibliotheque/ecrans.md),
[sessions](../../features/sessions/ecrans.md), [comptes](../../features/comptes/ecrans.md),
[recherche](../../features/recherche/ecrans.md).

La page d'écrans fait foi ; la maquette se corrige avec elle.

## Ce qui n'est pas fait

- Aucun entretien de terrain : les hypothèses H1 à H5 ne sont pas validées. Le
  [plan de recrutement](../../../conception/decouverte/plan-de-recrutement.md) est prêt.
- Aucune maquette en haute fidélité, aucun composant codé.
- Sans maquette : le choix du nom et la présentation de l'offre Pro.
- Les questions encore ouvertes sont dans le
  [raisonnement UX](../../../conception/ux/raisonnement-ux.md#5-questions-laissées-ouvertes).
