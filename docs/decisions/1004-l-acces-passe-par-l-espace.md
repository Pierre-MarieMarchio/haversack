---
type: decision
title: 1004. L'accès passe par l'espace
description: Pourquoi le droit de lire une ressource vient de l'accès à son espace, décidé à un seul endroit, et pourquoi une image passe par son document.
status: Accepted
---

# 1004. L'accès passe par l'espace

Status: Accepted

## Contexte

[La décision 0004](0004-la-propriete-est-dans-la-requete.md) met le propriétaire dans chaque requête. Elle prévoit d'être revue
quand des ressources se partagent : c'est le cas ici. Un document se lit par son MJ, par des membres et par des invités,
et chacun n'en voit qu'une partie. Une seule vérification oubliée montrerait aux joueurs ce que le MJ leur cache.

## Décision

- La feature espaces répond seule à la question « que peut faire cet appelant dans cet espace ? ». Les autres la posent par
  le port `ISpaceAccess`.
- La requête porte ensuite **l'espace et la visibilité**. Aucune ressource n'est chargée pour être refusée après.
- Ce que l'appelant ne voit pas répond `404`, exactement comme une ressource absente. `403` n'existe que pour une action
  interdite sur une ressource qu'il voit.
- Une image se lit **en passant par son document** : le serveur vérifie le droit, puis envoie l'image.
- La réponse du port n'est jamais gardée en cache.

0004 reste valable, et celle-ci l'étend aux espaces. La lecture d'un espace, celle de ses dossiers, la création, la
lecture, la liste et l'enregistrement du contenu des documents passent par le port, et la requête d'un document porte son
espace ; la visibilité dans la requête et le reste ne sont pas codés. Le test d'architecture `SpaceAccessTests` tient que le handler d'un cas
d'utilisation portant sur un espace prend le port ; qu'il l'appelle, le test unitaire du handler le prouve. Des tests
d'intégration jouent [les accès directs par
identifiant](../architecture/acces-aux-espaces.md#les-cas-daccès-direct-par-identifiant), à mesure que les routes
existent.

## Solutions écartées

- **Une vérification écrite dans chaque route.** Simple au début, mais rien ne signale celle qu'on oublie.
- **Le rôle dans le jeton de connexion.** Plus rapide, mais un joueur retiré garderait son accès jusqu'à la fin du jeton.
- **Une copie des membres dans chaque feature, tenue par événements.** Une requête de moins par lecture, mais un
  événement peut se perdre ([0002](0002-les-evenements-apres-le-commit-sans-outbox.md)) : un joueur retiré garderait son accès.
- **Un filtre global de la base de données.** Il s'applique tout seul, mais il cache la règle, et chaque exception le
  désactive en entier.
- **Pour une image, une adresse signée et temporaire.** Le serveur travaillerait moins, mais l'adresse marcherait encore
  après la fin du partage, et pour toute personne qui la reçoit.
- **Pour une image, une adresse secrète mais permanente.** Même défaut, sans fin.

## Conséquences

- Retirer un partage ou un joueur vaut dès la requête suivante.
- Chaque lecture coûte une requête de plus, car le port et la feature lisent des schémas séparés.
- La route de chaque ressource porte l'espace.
- Les images passent par l'API : il faudra les réduire et les revalider pour ne pas tout renvoyer
  ([pratiques P2 et P3](../reference/dossier-projet/ecoconception/referentiel.md)).

## Quand cette décision ne s'applique pas

- Les ressources d'un seul compte, comme son profil ou ses fichiers : 0004 s'applique seule.
- « Mes espaces » et la restauration d'un espace : spaces part des appartenances de l'appelant, sans passer par le port.

## À revoir quand

La lecture des droits pèse dans les mesures de performance, ou l'envoi des images occupe une part notable du serveur.
