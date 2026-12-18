---
type: decision
title: 0004. La propriété est dans la requête
description: Pourquoi le propriétaire est dans le prédicat de chaque requête, si bien que la ligne d'un autre appelant répond 404 exactement comme une ligne absente.
status: Accepted
---

# 0004. La propriété est dans la requête

Status: Accepted

## Contexte

Une feature dont les lignes appartiennent à un appelant doit en tenir tous les autres à l'écart. La façon
courante est de charger la ligne par son identifiant, puis de comparer son propriétaire à l'appelant. Elle
lit d'abord en mémoire la ligne d'un autre utilisateur, et elle répond « pas à vous » (`403`) autrement que « n'existe
pas » (`404`) : n'importe qui peut alors demander si un identifiant désigne quelque chose de réel.

## Décision

Le propriétaire est dans chaque prédicat. Chaque lecture et chaque écriture d'une feature limitée au propriétaire
filtre par l'identifiant de l'appelant dans l'instruction même qui trouve la ligne, et une ligne qui appartient à
quelqu'un d'autre reçoit exactement la réponse d'une ligne qui n'existe pas : l'erreur « introuvable » de la feature,
un `404`, jamais un `403`. Un agrégat ne fait pas exception : son repository le charge par son propriétaire et son
identifiant ensemble, `GetAsync(ownerId, id, cancellationToken)`, l'adaptateur met les deux dans la clause `WHERE`, et
un agrégat que l'unité de travail détient déjà est rendu sous le même prédicat. Le use case passe l'appelant et répond
son erreur « introuvable » quand rien ne revient : aucun agrégat d'un autre utilisateur n'est donc jamais chargé pour
être refusé. Un fichier qu'une catégorie ouvre à tout appelant connecté se lit par `GetReadableAsync(readerId, id,
categories)`, dont le prédicat nomme aussi le lecteur : le fichier du lecteur, ou un fichier disponible dans une
catégorie que la configuration ouvre.

Les lectures qui traversent volontairement les propriétaires n'ont aucun appelant derrière elles et portent un nom à
elles : les identifiants des propriétaires qui ont encore des données, pour le balayage de suppression des comptes,
qui renvoie des identifiants et rien d'autre, et les lots qu'un passage de fond traite.

Le contenu d'un espace fait exception : l'accès y vient de l'espace, pas d'un propriétaire, et `403` y répond à qui
voit la ressource sans avoir le droit de faire l'action ([ADR 1004](1004-l-acces-passe-par-l-espace.md), [accès aux
espaces](../architecture/acces-aux-espaces.md#404-ou-403)).

L'option `--access owner` du générateur écrit une feature de cette façon ; `--access shared` en écrit une dont
tous les appelants authentifiés voient les lignes, sans aucun propriétaire.

## Conséquences

- Aucune route ne révèle si un identifiant existe, et aucune requête ne charge la ligne d'un autre utilisateur pour
  la refuser.
- `OwnedAggregateLoadTests` tient la forme : chaque port du domaine qui renvoie un seul `IOwnedAggregate`
  prend le `UserId` du propriétaire.
- `StoredFileOwnerQueryTests` exécute les deux lectures du repository des fichiers stockés sur SQLite.
- Une vérification de version porte sur la ligne que la requête par propriétaire a trouvée : un appelant en retard
  n'apprend donc jamais rien d'une ligne qui n'est pas à lui.
- L'index derrière chaque champ triable commence par l'identifiant du propriétaire, par lequel chaque lecture filtre ;
  pour le contenu d'un espace, par celui de l'espace.
- Un test de divulgation vérifie la réponse entière, comparée à la réponse pour un identifiant absent.
  `ForeignRecordTests` le fait pour chaque route qui nomme une ligne.

[Autorisation](../architecture/pipeline-des-requetes.md#autorisation) situe la règle sur le chemin de la
requête, et [Générer](../guides/ajouter-une-feature.md#la-générer) montre `--access`.

## À revoir quand

Des lignes viennent à être partagées entre utilisateurs, par des équipes, des tenants ou une délégation : la
propriété devient alors un prédicat d'appartenance, toujours écrit dans la requête.
