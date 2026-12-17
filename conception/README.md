# Conception

L'amont du produit : pour qui est Haversack, ce qu'il choisit de faire, et pourquoi l'interface est ainsi.
Ce qu'il faut pour coder une fonctionnalité est dans `docs/features/`.

## Lire dans cet ordre

1. [La vision](vision/vision.md) : le problème, le positionnement, les hypothèses, les offres.
2. [La matrice de priorités](vision/matrice-de-priorites.md) : ce qui est au MVP, et ce qui attend.
3. [Les personas](decouverte/personas/README.md), puis [les parcours](parcours/README.md) de chacun.
4. [Le raisonnement UX](ux/raisonnement-ux.md), et [les maquettes](ux/maquettes/README.md).

| Dossier | Contenu |
|---|---|
| `vision/` | [Vision](vision/vision.md), [priorités](vision/matrice-de-priorites.md), [exclusions](vision/exclusions.md) |
| `decouverte/` | [Personas](decouverte/personas/README.md), [guide d'entretien](decouverte/guide-d-entretien.md), [plan de recrutement](decouverte/plan-de-recrutement.md), [résultats des entretiens](decouverte/entretiens/README.md) |
| `parcours/` | [Parcours de bout en bout](parcours/README.md), un par persona |
| `ux/` | [Raisonnement](ux/raisonnement-ux.md), [gabarit de fiche d'écran](ux/gabarit-ecran.md), [maquettes](ux/maquettes/README.md) |

[Les décisions de décembre 2026](decisions-produit.md) disent qui a choisi quoi, et pourquoi.
[Le tableau](https://github.com/users/Pierre-MarieMarchio/projects/7) porte les tickets, rangés par epic ; [la gestion de projet](../docs/reference/dossier-projet/gestion-de-projet.md) dit comment ils avancent.
[Concevoir une feature](../docs/guides/concevoir-une-feature.md) dit comment passer d'une idée à un ticket prêt à coder.

## Où trouver un identifiant

Ces pages citent les cas d'utilisation (UC), leurs stories (US), leurs parcours (UJ) et leurs règles (RB)
par leur identifiant. Chacun se trouve dans le dossier de sa feature.

| Feature | Nom dans le code | Cas d'utilisation |
|---|---|---|
| [Mode local](../docs/features/mode-local.md) | `local-mode` | UC-01 mode local |
| [Espaces](../docs/features/espaces.md) | `spaces` | UC-02 espace de jeu, UC-11 membres, UC-15 gel des espaces |
| [Bibliothèque](../docs/features/bibliotheque.md) | `library` | UC-03 scénario, UC-04 documents, UC-05 dossiers, UC-13 scénario réutilisable |
| [Sessions](../docs/features/sessions.md) | `sessions` | UC-06 vue session, UC-07 création à la volée, UC-08 partage, UC-09 accès joueur, UC-12 vue joueur |
| [Comptes](../docs/features/comptes.md) | `accounts` | UC-10 compte |
| [Recherche](../docs/features/recherche.md) | `search` | UC-14 recherche |

Une règle (RB) est dans la feature qui modifie la donnée, qui n'est pas toujours celle de son UC. Les
arbitrages d'interface (AR) sont dans `docs/reference/interface.md`, les exigences (NFR) dans
`docs/reference/exigences.md`.
