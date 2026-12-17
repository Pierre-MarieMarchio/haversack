# Architecture

Written by `dotnet cleanarch docs-index` from the frontmatter of each page:
edit the pages, then run it again.

- [Architecture](README.md) - Comment ce projet est découpé en couches, dans quel sens pointent ses dépendances de source, et quels tests tiennent la règle.
- [API HTTP](api-http.md) - Le contrat que chaque endpoint offre à un client, de la gestion des versions et du format d'erreur aux écritures conditionnelles, aux nouvelles tentatives sans risque et aux collections.
- [Accès aux espaces](acces-aux-espaces.md) - Comment Haversack décide qui peut lire ou modifier une ressource d'un espace, et ce que l'API répond sinon.
- [Architecture du front](front.md) - Comment le code de l'App est rangé, où vit son état, d'où viennent ses données, et comment elle tient ses adresses, ses formulaires, sa session et ses textes.
- [Couches et projets](couches-et-projets.md) - Quels projets composent chaque couche, ce que contient chacun, et comment un projet déclare ce qu'il référence.
- [Domaine et résultats](domaine-et-resultats.md) - Comment un agrégat fait respecter ses règles, comment un use case rend un échec attendu sous forme de valeur, et comment un fait devient un événement du domaine.
- [Formes d'une feature](formes-d-une-feature.md) - Laquelle des deux formes prend une feature, un agrégat avec des use cases ou un service sur un store, et la seule question qui en décide.
- [Modules et frontières](modules-et-frontieres.md) - De quoi une feature ou un module d'infrastructure peut dépendre, pour que chacun reste retirable.
- [Modèle de persistance](modele-de-persistance.md) - Comment ce projet stocke ses données, du schéma par feature et des lignes séparées des agrégats à la sauvegarde, à la suppression et à la concurrence.
- [Mécanismes partagés](mecanismes-partages.md) - Les mécanismes qu'une feature compose sans les écrire, comme le cache, le budget HTTP sortant, l'horloge et l'appelant courant.
- [Pipeline des requêtes](pipeline-des-requetes.md) - Le pipeline que traverse chaque requête, dans son ordre, et pourquoi chaque étape est à sa place.
- [Ports et adaptateurs](ports-et-adaptateurs.md) - Comment l'application n'atteint le stockage et le monde extérieur que par des ports, où chaque port est déclaré et ce qui l'implémente.
- [Système de design](systeme-de-design.md) - Comment le style du site peut changer sans toucher aux composants, et quelles règles suivent les couleurs, les tailles et les composants.
- [Temps réel](temps-reel.md) - Comment les joueurs voient un partage sans recharger la page pendant une session, et ce qui protège ce canal.
