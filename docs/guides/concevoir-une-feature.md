---
type: guide
title: Concevoir une feature
description: Comment passer d'une idée à des tickets prêts à coder, quelles pages écrire dans quel ordre, et comment changer une feature déjà écrite.
---

# Concevoir une feature

## Quand

Une idée arrive, ou une feature écrite doit changer. À la fin, les pages disent quoi coder et comment savoir que c'est
bon. La suite, le code, est dans [Ajouter une feature](ajouter-une-feature.md).

## Choisir la taille

| Taille | Exemple | Étapes |
|---|---|---|
| Retouche | Changer une limite, corriger un texte d'écran | [Changer une règle](#changer-une-feature-déjà-écrite), rien d'autre |
| Ajout à une feature | Une action de plus, un filtre | 1, 2, 4, 5, puis 3, 6, 7 et 8 seulement si leur question a une réponse nouvelle, et 9 |
| Nouvelle feature | Des données et des règles qu'aucune feature ne possède | Les neuf |

Une étape sans réponse nouvelle se saute sans l'écrire : pas de « sans objet ».

Un ajout s'écrit dans les pages qui existent : des lignes et un scénario de plus, sans suivre le gabarit d'une page entière.
Un schéma ne change que s'il devient faux. Si le cas d'utilisation existe déjà, la matrice ne bouge pas : une ligne dans
les décisions donne le rang et la raison.

## Les étapes

L'ordre compte : chaque étape s'appuie sur la précédente. Revenir en arrière est normal, souvent depuis les écrans.

| Étape | Question | Résultat |
|---|---|---|
| 1. L'idée | Quel problème, pour quel [persona](../../conception/decouverte/personas/README.md), avec quelle preuve ? | Une section à son rang dans [la matrice](../../conception/vision/matrice-de-priorites.md), ou un refus motivé dans [les exclusions](../../conception/vision/exclusions.md) |
| 2. Le cadre | [Quelle règle l'idée contredit-elle](#chercher-ce-que-lidée-contredit) ? Quelle feature possède la donnée ? Au MVP ou plus tard ? | Une ligne dans [les décisions](../../conception/decisions-produit.md), avec sa raison |
| 3. Le besoin | Qui fait quoi, et pourquoi ? Que se passe-t-il quand ça rate ? | `besoin.md`, d'après [son gabarit](../_page-templates/conception-besoin.md) |
| 4. Les règles | Qu'est-ce qui est permis, refusé, limité ? | `regles.md`, d'après [son gabarit](../_page-templates/conception-regles.md) |
| 5. La preuve | Comment saura-t-on que ça marche ? | `acceptation.md`, d'après [son gabarit](../_page-templates/conception-acceptation.md) |
| 6. Le domaine | Quels objets, états, événements, ports et données ? | `domaine.md`, d'après [son gabarit](../_page-templates/conception-domaine.md) |
| 7. Les écrans | Que voit-on, y compris vide, en erreur et au clavier ? D'où vient-on, où va-t-on ? | `ecrans.md`, d'après [le gabarit d'écran](../../conception/ux/gabarit-ecran.md), et [une maquette](#la-maquette) si l'écran est nouveau |
| 8. Les effets | Qui d'autre est touché ? | Les pages [de la liste](#les-effets-à-vérifier) |
| 9. Les tickets | Quelle est la plus petite tranche qui se montre ? | [Un ticket](#écrire-un-ticket) sur [le tableau](https://github.com/users/Pierre-MarieMarchio/projects/7) |

Les cinq pages vivent dans `docs/features/<feature>/`, à côté de la page de synthèse `<feature>.md`, faite sur
[le gabarit du socle](../_page-templates/feature.md). Deux exemples : [la recherche](../features/recherche.md), courte et sans
données à elle, et [les espaces](../features/espaces.md), avec des états et des tables.

**Sans preuve**, l'idée reste une hypothèse : le dire dans la matrice, et ajouter une question
[au guide d'entretien](../../conception/decouverte/guide-d-entretien.md). Ne jamais inventer un besoin ni un chiffre. Le
responsable du produit peut quand même la mettre au MVP : sa raison va dans les décisions.

**Une décision se prend avant d'être écrite.** Tant que le responsable n'a pas choisi, la question et une proposition
restent sous « À décider » de `besoin.md`, ou de `domaine.md` si elle est technique.

**Après le MVP**, une idée tient en une ligne de la section « Après le MVP » de `besoin.md`. Ni règle, ni scénario, ni écran
avant d'être programmée. Deux cas font exception, UC-13 et UC-15 : leurs règles sont déjà écrites, dans `besoin.md`.

**Un choix technique** va sur la page qu'il concerne. [Un ADR](../decisions/README.md#quand-en-écrire-un) reste le dernier
recours.

### Chercher ce que l'idée contredit

Avant d'écrire, chercher dans `docs` et `conception` les mots de l'idée, puis ceux de son contraire. « Un joueur répond »
se heurte ainsi à R-SES-25, « un joueur n'écrit rien », que plusieurs pages répètent. Relire aussi en entier le `regles.md`
de la feature : une règle touchée n'emploie pas toujours les mots de l'idée.

Chaque règle touchée se garde, se précise ou se remplace, selon
[changer une feature déjà écrite](#changer-une-feature-déjà-écrite). Si l'idée heurte une
[exclusion](../../conception/vision/exclusions.md), le responsable tranche d'abord.

### La maquette

Un fichier HTML en basse fidélité, dans le dossier de sa surface sous `conception/ux/maquettes/`, ajouté au
[hub](../../conception/ux/maquettes/README.md) et au tableau des [écrans](../reference/interface.md#écrans). Le dessin peut
venir après les textes ; un ticket d'écran, lui, l'attend.

### Écrire un ticket

Un ticket est une issue GitHub, écrite en français. Son titre est `T<n> — <verbe et résultat>`.

| Partie | Elle dit | Pour |
|---|---|---|
| But | « En tant que…, je veux…, afin de… » ; pour une tâche, le résultat en une phrase | Story, tâche |
| Constat | Comment le reproduire, l'attendu, l'observé | Bug |
| Critères d'acceptation | Deux à cinq cases qu'un test ou une commande vérifie, dont un refus ou une erreur pour une story, avec les stories et les règles jouées | Tous |
| À faire | Les écrans, ports et tables, par des liens | Story, tâche |
| Hors du ticket | Ce qui attend, et le ticket qui le reprend | Story ; tâche si utile |
| À trancher | Les détails encore ouverts, avec une proposition | Si besoin |

L'epic, le type, la priorité, la taille et les blocages sont des champs de GitHub : le texte ne les répète pas.

**Un ticket, un résultat, une demande de fusion.** Il se coupe s'il a plus de cinq critères, si son but contient deux
actions indépendantes, si une partie se montre seule, ou si sa taille est L. Le nouveau morceau reçoit un nouveau numéro.

Le numéro est le plus grand plus un, et ne se réutilise pas. Un ticket se détaille quand son epic approche ; avant, son
résultat, ses stories et ses dépendances suffisent. Comment il avance est dans
[les règles de contribution](../../CONTRIBUTING.md#project-management).

### Les effets à vérifier

| Question | Page |
|---|---|
| Une feature voisine donne ou reçoit un port, un événement ? | Le `domaine.md` des deux, [la carte](../reference/dossier-projet/dossier-d-architecture.md) et [la conception détaillée](../reference/dossier-projet/conception-detaillee.md) |
| Qui a le droit de lire, par quel identifiant ? | [L'accès aux espaces](../architecture/acces-aux-espaces.md) |
| Une donnée personnelle, une durée, un stockage du navigateur ? | [Conservation et effacement](../reference/dossier-projet/rgpd/conservation-et-effacement.md), [le registre](../reference/dossier-projet/rgpd/registre-des-traitements.md), [la politique de confidentialité](../reference/dossier-projet/rgpd/public/politique-confidentialite.md) et [celle des cookies](../reference/dossier-projet/rgpd/public/politique-cookies.md) |
| Que devient la donnée quand le compte disparaît ? | [Ce que chaque feature efface](../features/comptes/domaine.md#ce-que-chaque-feature-fait) |
| Une table ou une colonne ? | [Les données](../reference/dossier-projet/donnees.md) |
| Cela marche-t-il sans compte ? | [Le mode local](../features/mode-local.md) |
| Un écran, un mot ou une exigence de plus ? | [L'interface](../reference/interface.md), [le glossaire](../reference/glossaire.md), [les exigences](../reference/exigences.md) |
| Une nouvelle feature, ou un cas d'utilisation de plus ? | [La conception](../../conception/README.md#où-trouver-un-identifiant), [les cas d'utilisation](../reference/dossier-projet/cas-d-utilisation.md), [le cahier des charges](../reference/dossier-projet/cahier-des-charges.md) |
| Un persona fait-il autrement ? | Son [parcours](../../conception/parcours/README.md) |
| La page devient-elle plus lourde ? | [Le référentiel d'écoconception](../reference/dossier-projet/ecoconception/referentiel.md) |

## Prêt à coder

Un ticket commence quand tout est vrai :

- [ ] Le propriétaire a confirmé le but, ce que le ticket livre et ce qu'il ne livre pas, tels que les a redits celui
      qui a détaillé le ticket.
- [ ] Il livre quelque chose qui se montre. Les tickets dont il dépend existent et viennent avant lui.
- [ ] Chaque story a un scénario, avec au moins un refus ou une erreur, et chaque refus a son code de
      réponse. Le code se choisit ici, avec la route, pas pendant la conception.
- [ ] Les cas limites du [gabarit d'acceptation](../_page-templates/conception-acceptation.md) ont été passés en revue.
- [ ] Dans un `Plan du scénario`, chaque variable `<nom>` a sa colonne sous `Exemples`. Hors d'un plan, aucun `<...>` ne
      reste du gabarit.
- [ ] Ses scénarios ne vérifient rien que le ticket ne livre pas ; sinon, le ticket dit lesquels attendent, et quel
      ticket les reprend.
- [ ] Aucune de ses règles n'attend une décision. Un détail peut rester « à trancher », s'il est nommé dans le ticket.
- [ ] On voit comment arriver à chaque écran, dans [la navigation](../reference/interface.md#navigation), et où mène chaque
      action.
- [ ] Chaque état affiché a son texte, et chaque donnée affichée ou triée existe dans `domaine.md`.
- [ ] Chaque port dont un écran a besoin est livré par ce ticket ou par un ticket d'avant.
- [ ] Chaque critère d'acceptation se vérifie par un test ou une commande.

## Fini

La liste est dans [AGENTS.md](../../AGENTS.md#done-means). S'y ajoute : dans `regles.md`, l'état « à coder » devient le nom du
test qui tient la règle, et les pages disent ce que fait le code.

## Donner un numéro

Un numéro ne change pas de sens et ne sert jamais deux fois. Le suivant est le plus grand plus un, dans tout le dépôt.

```bash
grep -rhoE 'R-LIB-[0-9]+' docs conception | sort -V | tail -1
```

| Forme | Quand |
|---|---|
| `UC-NN` | Un but complet d'une personne. Une action de plus dans un but existant est une story |
| `US-NN-NN` | Une story ; le premier nombre est celui de son UC |
| `R-XXX-NN` | Toute règle nouvelle. `XXX` est le préfixe de la feature : `ACC`, `LIB`, `LOC`, `SEA`, `SES`, `SPA`. Une nouvelle feature en choisit un, l'ajoute ici et au [glossaire](../reference/glossaire.md) |
| `CR-UCNN-NN` | Un cas de la recette manuelle. Un scénario peut s'en passer |

Les règles `RB-NN-NN` gardent leur numéro, et on n'en crée plus. Une règle retirée quitte `regles.md` et
toutes les pages qui la citent. Si elle portait le plus grand numéro, le prochain saute par-dessus : `git log -S` le montre.

## Changer une feature déjà écrite

1. Remplacer la ligne du choix dans [les décisions](../../conception/decisions-produit.md), ou l'ajouter, avec sa raison. Une
   question tranchée quitte « À décider ».
2. Changer la règle dans son `regles.md`. Un énoncé précisé garde son numéro ; une règle contraire en prend un nouveau.
3. Chercher partout l'identifiant, puis **l'ancienne valeur et l'ancienne phrase** : `grep -rnE '4 (joueurs|au plus)' docs conception`.
   Les copies oubliées ne citent pas toujours la règle.
4. Relire les quatre autres pages de la feature, schémas compris, puis [les effets](#les-effets-à-vérifier).
5. Si la maquette dit autre chose, la corriger dans le même changement, puis la regarder dans un navigateur. Si c'est
   impossible, le noter sous « Écarts avec la maquette » dans `ecrans.md`.

Tout va dans le même commit. Les pages disent ce qui vaut aujourd'hui : ni ancienne version, ni « avant », ni page gardée
pour mémoire. Git tient l'historique.

## Vérifier

```bash
dotnet cleanarch docs-index
dotnet cleanarch test --no-integration
dotnet run --project docs-site
```

`AcceptanceCoverageTests` et `FeatureDesignPagesTests` refusent une page manquante, une règle ou une story énoncée deux fois,
une règle sans preuve,
et une règle citée qui n'existe plus. Le sens reste à relire : aucun test ne voit que deux pages se contredisent.

## Défaire

Une idée abandonnée avant d'être codée : retirer ses pages et ses lignes, puis écrire la raison dans
[les exclusions](../../conception/vision/exclusions.md). 
