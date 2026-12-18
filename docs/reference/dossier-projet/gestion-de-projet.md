---
type: reference
title: Gestion de projet
description: Comment le travail est organisé et suivi, pourquoi Kanban avec des pratiques de Scrum, qui décide, et où en voir les traces.
---

# Gestion de projet

## La méthode

Le projet suit **Kanban, avec des pratiques de Scrum**, ce qu'on appelle souvent Scrumban. Ce n'est pas du Scrum : il
demande une équipe et des sprints de durée fixe, un mois au plus.

| Pratique | Vient de | Pourquoi ici |
|---|---|---|
| Un tableau visible, et trois tickets de code en cours au plus, plus un hors code | Kanban | Une personne seule finit plus vite ce qu'elle ne mène pas trop de front |
| Un flux, sans sprint | Kanban | La capacité de travail varie, et aucune date n'est fixée |
| Le temps de cycle et le nombre de tickets finis | Kanban | Ils se calculent depuis GitHub, sans rien saisir |
| Un objectif de produit et un backlog ordonné | Scrum | Dire ce qui compte, et ce qu'on coupe d'abord |
| Une définition de « fini » | Scrum | Un ticket qui compile ne prouve rien |
| Une revue et une rétrospective | Scrum | Montrer le résultat, et changer une seule chose à la fois |

Une définition de « prêt » s'y ajoute : elle est courante dans les équipes agiles, sans faire partie de Scrum.

Les règles précises, colonnes et limites comprises, sont dans
[les règles de contribution](../../../CONTRIBUTING.md#project-management).

## Le découpage

**L'objectif de produit** est le MVP : préparer, mener, partager ([note de cadrage](note-de-cadrage.md#objectif)).

Il se découpe en huit **epics**. Chacune livre une tranche qui se montre, de l'écran à la base, et finit par une version
étiquetée. Une epic se découpe en **tickets** : stories, tâches et bugs. Le travail hors code, comme les entretiens ou
l'avis du juriste, a aussi ses tickets, car il prend sur le même temps.

## Qui fait quoi

| Rôle | Qui |
|---|---|
| Product Owner : périmètre, priorités, décisions | Le porteur du projet |
| Développement, tests et revue | Le porteur du projet |
| Assistance | Une IA lit le tableau, rédige des brouillons et signale un blocage. Elle ne décide pas, ne fusionne pas, et n'écrit pas la rétrospective. Ses consignes sont dans `.claude/skills/pm/` |

Si une personne rejoint le projet, la relecture des demandes de fusion devient obligatoire et la limite se compte par
personne. Des sprints peuvent alors s'ajouter au tableau, sans refaire les tickets.

## Où voir les traces

| Question | Où |
|---|---|
| Où en est le travail ? | [Le tableau](https://github.com/users/Pierre-MarieMarchio/projects/7) |
| Que livre chaque epic, et quand finit-elle ? | [Les epics](https://github.com/Pierre-MarieMarchio/haversack/milestones) |
| Qu'est-ce qui est fini, et par quelle demande de fusion ? | [Les tickets fermés](https://github.com/Pierre-MarieMarchio/haversack/issues?q=is%3Aissue+is%3Aclosed) |
| Qu'a-t-on appris à la fin de l'epic 1 ? | [Sa revue](https://github.com/Pierre-MarieMarchio/haversack/issues/82), à la fin de l'epic |
| Quelles versions sont sorties ? | [Les versions](https://github.com/Pierre-MarieMarchio/haversack/releases) |
| Pourquoi ces choix ? | [Les décisions](../../../conception/decisions-produit.md) |

## Ce que les chiffres ne disent pas

- Les tickets ont été créés ensemble le 16 décembre 2026, puis repris le 17. Leur date de création ne mesure donc rien.
- T1 a été fait avant, le 15 décembre : il ne compte pas dans le temps de cycle.
- Aucune version n'est encore sortie.
