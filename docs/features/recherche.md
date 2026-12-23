---
type: feature
title: Recherche
description: Retrouver un document d'un espace par son titre, en préparation comme en session.
---

# Recherche

**L'API cherche un document par son titre, pour le propriétaire de l'espace seul, et la vue campagne comme l'écran d'un
document portent la barre et la zone de résultats.** Le filtre de type, la recherche en session, les pages de résultats et
le mode local restent à coder. Cette page résume la feature recherche (UC-14) ; le détail est dans les pages du dossier.

| Page | Elle répond à |
|---|---|
| [Besoin](recherche/besoin.md) | Qui cherche, pourquoi, et comment cela se passe |
| [Règles](recherche/regles.md) | Ce qui est toujours vrai |
| [Acceptation](recherche/acceptation.md) | Ce qu'un test doit montrer |
| [Domaine](recherche/domaine.md) | Les ports, la requête et la pagination |
| [Écrans](recherche/ecrans.md) | Ce que l'utilisateur voit |

## Ce que cela apporte

Une personne qui a accès à un espace y retrouve un document en tapant une partie de son titre. Le MJ
cherche dans tout l'espace, sauf les documents privés des joueurs, et peut garder un seul type ; un joueur
cherche dans ce qui lui est visible. Pendant une session, les documents liés à la séance viennent en tête pour
le MJ.

## Fonctionnement

La recherche ne possède aucune donnée. Son service demande à la feature espaces ce que l'appelant peut faire dans
l'espace, à sessions les documents liés à la séance, puis à bibliothèque les titres qui correspondent et
que l'appelant peut voir. C'est une lecture sans état à protéger, donc la forme simple
([formes](../architecture/formes-d-une-feature.md)). Les refus suivent
[l'accès aux espaces](../architecture/acces-aux-espaces.md).

En mode local, la même recherche tourne dans le navigateur, sans serveur. La feature mode local la
porte.

## Utilisation

`POST /api/v1/spaces/{spaceId}/search` rend les 20 premiers documents dont le titre contient le texte, et leur total
([référence](../reference/api.md#search)). Le texte est dans le corps, pour les raisons que dit
[le contrat HTTP](../architecture/api-http.md#tri-et-filtres). Les filtres et les pages sont à coder.

## Réglages

Rien à régler. Le nombre de résultats rendus et la longueur du texte cherché sont des constantes du code.

## Tests

`SearchServiceTests` et `SearchInputPolicyTests` tiennent qui cherche et quel texte est accepté ; `SearchTests`, ce que
la route trouve, répond, refuse et n'écrit pas dans les journaux ; `ForeignRecordTests`, l'espace d'un autre ;
`SimplifiedTitleTests` et `SearchTitleMigrationTests`, le titre simplifié. `RequestLogRedactionTests` tient qu'aucun
contexte de base de l'API ne journalise les valeurs de ses paramètres SQL, et `WebNginxTests`, qu'aucun `nginx.conf` ne
nomme `$request_body`, le corps d'une requête ; il ne lit pas le journal. Dans le front, les specs de la feature
`search`, de la vue d'un espace et de celle d'un document tiennent ce que l'écran envoie et montre. Les
[parcours](../guides/tester.md#les-parcours-dans-un-navigateur)
`src/Web/packages/browser-journeys/journeys/search.spec.ts` et
`src/Web/packages/browser-journeys/journeys/search-failure.spec.ts` jouent la recherche au clavier, depuis les deux
écrans.

## Décisions

- [0004 La propriété est dans la requête](../decisions/0004-la-propriete-est-dans-la-requete.md)
