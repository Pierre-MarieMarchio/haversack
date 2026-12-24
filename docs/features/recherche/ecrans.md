---
type: feature
title: "Recherche : écrans"
description: Ce que montre la barre de recherche, en préparation, en session et côté joueur.
---

# Recherche : écrans

Seule la [recherche en préparation](#recherche-en-préparation) est codée, sur la vue campagne et sur l'écran d'un
document : [ce qui est livré](#ce-qui-est-livré). La recherche n'est pas un écran où l'on va : c'est un composant posé sur les autres. Son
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

### Ce qui est livré

La barre et la zone sont sur la [vue campagne](../espaces/ecrans.md#vue-campagne), une fois l'espace lu, et sur
l'[écran d'un document](../bibliotheque/ecrans.md#écran-dun-document), une fois le document lu, où elles cherchent dans
l'espace que nomme l'adresse. Les pastilles de type, les groupes, la partie trouvée en gras, les pages et le mode local
sont à coder. Un document s'ouvre [sur son écran](../bibliotheque/ecrans.md#écran-dun-document), où il s'écrit.

**Textes livrés**

- Barre : « Rechercher un titre » ; boutons « Effacer la recherche », qui n'est là que si la barre porte un texte, et
  « Fermer », sur la zone
- Zone : « Résultats de la recherche » ; en attente, « Recherche en cours… »
- Nombre, dit aussi à un lecteur d'écran : « 3 résultats », « 1 résultat » ; au-delà de 20, « 23 résultats, les 20
  premiers sont affichés. Précisez votre recherche. »
- Résultat : le titre, qui ouvre le document, puis « Modifié le 23 décembre 2026 », le jour local de la personne
- Aucun résultat : « Aucun titre ne correspond », puis « Modifiez votre saisie, ou créez un document « drakon ». », avec
  « Créer « drakon » » ; sans dossier connu, « Modifiez votre saisie. »
- Un texte dont il ne reste rien une fois [simplifié](domaine.md#ce-que-la-base-doit-offrir), comme « ¨ » : « Aucun titre
  ne correspond », puis « Modifiez votre saisie. », sans création
- Échec : « La recherche ne répond pas. Vous pouvez retrouver vos documents par les dossiers. », avec « Réessayer » et
  « Ouvrir les dossiers »
- Plus de 100 caractères, comptés sans les espaces des bords : sous la barre, « 100 caractères au plus. »

**Comportement livré**

- La recherche part 250 ms après la dernière touche, ou tout de suite sur Entrée, qui rouvre aussi une zone fermée.
  Entrée n'envoie rien si ce texte est déjà demandé ou affiché ; après un échec, elle réessaie
- Une réponse dépassée est ignorée. Les résultats affichés restent jusqu'aux suivants
- Effacer le texte, ou ne laisser que des espaces, ferme la zone et abandonne la recherche en cours. Au-delà de 100
  caractères, rien ne part et la zone reste comme elle est
- « Fermer », ou Échap dans la barre ou dans la zone, ferme la zone, garde le texte et rend le focus à la barre ; une
  frappe encore en attente ne part pas
- Choisir un résultat ferme la zone et ouvre le document, dont le titre prend le focus, puis le texte s'il est vide. Si
  c'est le document déjà ouvert, la zone se ferme et le focus va sur son titre. L'ouvrir dans un autre onglet ne ferme
  rien
- Depuis un document, ouvrir un résultat et « Ouvrir les dossiers » le quittent : la saisie est
  [envoyée d'abord](../bibliotheque/ecrans.md#écran-dun-document), et la fenêtre de départ s'ouvre si elle ne peut pas
  l'être. « Créer » fait de même avant d'ouvrir la fenêtre de création
- « Créer « drakon » » ouvre la [fenêtre d'un nouveau document](../bibliotheque/ecrans.md#formulaire-dun-nouveau-document),
  titre rempli, dans le dossier ouvert, ou dans celui du document lu. Sur l'écran d'un document, les dossiers sont lus à
  la première recherche : tant que celui du document n'est pas connu, ou si leur lecture échoue, la création n'est pas
  proposée. Après un échec de leur lecture, chaque recherche envoyée les relit, celle de « Réessayer » comprise
- Un document créé depuis l'écran d'un document, la fenêtre restée ouverte, ferme la zone et s'ouvre
- Un document créé sans que l'écran s'ouvre sur lui, la fenêtre fermée pendant l'envoi par exemple, et le titre
  enregistré du document ouvert qui change font redemander la recherche affichée. La zone fermée, rien ne part, et la
  prochaine recherche du même texte est envoyée
- Une recherche redemandée laisse le focus où il est, y compris sur un résultat que la réponse déplace. Il ne va sur le
  titre de la zone que si ce qui le portait l'a quittée
- « Réessayer » place le focus sur le titre de la zone ; « Ouvrir les dossiers » ferme la zone et le place sur le titre
  « Dossiers ». Depuis un document, la vue campagne s'ouvre d'abord sur le dossier de ce document ; « Précédent »,
  « Suivant » et un rechargement ne rejouent pas la demande de focus
- Un autre espace, ou un autre document, ne garde ni le texte, ni les résultats du précédent
- Le nombre, l'absence de résultat et l'échec sont annoncés sans déplacer le focus, une fois la réponse arrivée

**Disposition livrée**

- Le contenu, la barre comprise, tient sur 48rem au plus, et le
  [cadre](../../architecture/systeme-de-design.md#les-tailles-décran) ne change pas de largeur quand la zone s'ouvre
- Fenêtre plus large que 48rem (768 px) : la zone est à droite du contenu, et sa place reste vide tant qu'elle est
  fermée. L'ouvrir ou la fermer ne déplace ni n'élargit la barre, le titre et l'en-tête ; quand la fenêtre n'a pas la
  place des deux colonnes, seul le contenu se resserre
- À 48rem et en dessous : la zone est entre la barre et le contenu, sur toute la largeur
- La zone ne passe jamais par-dessus le contenu. L'ordre de lecture est la barre, la zone, puis le contenu

Ce qui diffère de la maquette, pour ce qui est codé : la barre est sous le nom de l'espace, ou sous le titre du
document, avec son libellé au-dessus ;
les boutons disent leur nom au lieu d'une croix ; le contenu n'est pas estompé ; et chaque résultat montre sa date.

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
