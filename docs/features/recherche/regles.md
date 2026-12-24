---
type: feature
title: "Recherche : règles"
description: Ce que la recherche respecte toujours, règle par règle, avec sa source et son état.
---

# Recherche : règles

« Dans l'API » : la route la tient. « À l'écran » : la barre de recherche la tient aussi. « À coder » : la règle n'est encore
tenue par aucun code.
Une règle qui vit dans une autre feature n'est citée ici que par son identifiant.

## Ce qui est cherché

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-14-01 | La recherche porte sur les documents d'un seul espace, celui qui est ouvert. | UC-14, US-14-01 | dans l'API : `SearchTests` |
| RB-14-04 | Les notes des sessions passées se trouvent comme tout document. | US-14-01 | à coder |
| R-SEA-01 | Seul le titre est comparé. Le contenu, les propriétés et les tags ne le sont pas. | UC-14 | dans l'API, qui ne compare que le titre ; aucun document n'a encore de contenu |
| R-SEA-02 | Une partie du titre suffit, où qu'elle soit. Majuscules et minuscules se valent, dans toutes les langues, et les accents ne comptent pas : « foret » trouve « Forêt ». | US-14-01, NFR-I18N-03 | dans l'API : `SimplifiedTitleTests`, `SearchTitleMigrationTests`, `SearchTests` ; après un changement de titre, `DocumentRenameTests`, et dans un navigateur le parcours `src/Web/packages/browser-journeys/journeys/rename-document.spec.ts` |
| R-SEA-03 | Les caractères spéciaux du texte cherché sont pris tels quels : aucun n'est un joker. Des écritures voisines se valent : « œ » et « oe », les [autres lettres](domaine.md#ce-que-la-base-doit-offrir) de même, l'apostrophe courbe et la droite, l'espace insécable et l'espace. Les caractères invisibles ne comptent pas. | NFR-I18N-03 | dans l'API : `SimplifiedTitleTests`, `SearchTests` |
| R-SEA-04 | Un document en corbeille n'est jamais trouvé. | [Accès aux espaces](../../architecture/acces-aux-espaces.md) | à coder |
| R-SEA-05 | Sans texte, il n'y a pas de recherche. | UC-14 | dans l'API : `SearchInputPolicyTests`, `SearchTests` ; à l'écran : `title-search.spec.ts`, `search.store.spec.ts` |

La base du template compare octet par octet ([texte et casse](../../architecture/modele-de-persistance.md#texte-et-temps)) :
R-SEA-02 demande donc [un titre simplifié](domaine.md#ce-que-la-base-doit-offrir).

## Qui voit quoi

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-14-02 | Le MJ trouve les documents `GM_ONLY` et `PUBLIC` de l'espace. | US-14-01 | en partie, dans l'API : `GM_ONLY`, la seule visibilité codée (`SearchTests`) |
| RB-14-03 | Un joueur trouve les documents `PUBLIC` et la fiche d'un personnage qui lui est associé. Un autre document `GM_ONLY` ne lui est jamais rendu. | US-14-01, UC-14 A4, RB-12-01 | à coder |
| RB-14-09 | Les mêmes règles valent depuis la vue session. Épingler un document ne le rend pas visible. | US-14-03 | à coder |
| R-SEA-06 | Un document `PLAYER_PRIVATE` n'est rendu qu'à son auteur. Le MJ ne fait pas exception : il ne reçoit pas celui d'un joueur. | RB-06-25 | à coder |
| R-SEA-07 | Les totaux, les groupes et les filtres ne comptent que ce que l'appelant peut voir. | UC-14 E1 | à coder |
| R-SEA-08 | Sans accès à l'espace, la réponse est celle d'un espace absent, pas une liste vide. | [Les listes](../../architecture/acces-aux-espaces.md#les-listes) | dans l'API, où seul le MJ passe : `SearchServiceTests`, `SearchTests`, `ForeignRecordTests` |

## Filtre et présentation

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-14-05 | Le filtre de type s'ajoute à la recherche par titre. Il ne lève aucune règle de visibilité. | US-14-02 | à coder |
| RB-14-06 | Les types proposés sont ceux de l'espace ouvert. | US-14-02 | à coder |
| RB-14-10 | Les résultats arrivent par pages numérotées, une page à la fois : ni suite qui s'ajoute, ni défilement infini. | US-14-03 | à coder : l'API rend les 20 premiers et le total, que l'écran montre en invitant à préciser |
| R-SEA-09 | Les résultats sont regroupés par type. Un document sans type est dans « Sans type ». | UC-14 | à coder |

Au MVP, seul le MJ a ce filtre (R-LIB-58).

Une page compte 20 résultats.

## Pendant une session

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-14-07 | Un résultat s'ouvre dans un panneau latéral. La vue session reste active. | US-14-03 | à coder |
| RB-14-08 | Pour le MJ, les documents liés à la session viennent en tête : épinglés, notes de cette session, scénario associé et documents qu'il relie. Pour un joueur, rien ne vient en tête : l'ordre révélerait ce qui est épinglé (R-SES-21). | UC-14 A5, US-14-03, décision de décembre 2026 | à coder |
| R-SEA-10 | La mise en tête ordonne, sans rien ajouter : un document lié dont le titre ne correspond pas n'apparaît pas. | US-14-03 | à coder |
