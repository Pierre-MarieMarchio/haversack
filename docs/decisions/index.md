# Décisions

Written by `dotnet cleanarch docs-index` from the frontmatter of each page:
edit the pages, then run it again.

- [Décisions](README.md) - Pourquoi un ADR est un dernier recours, quand un choix en mérite un malgré tout, comment les ADR sont numérotés et remplacés, et quelles décisions ce projet contient.
- [0001. Le domaine n'est pas mappé par EF](0001-le-domaine-n-est-pas-mappe-par-ef.md) - Accepted. Pourquoi EF mappe des records de lignes et jamais les types du domaine, et comment un agrégat est persisté par des lignes, un mapper et un tracker.
- [0002. Les événements après le commit, sans outbox](0002-les-evenements-apres-le-commit-sans-outbox.md) - Accepted. Pourquoi les événements du domaine sont publiés dans le processus après le commit, au plus une fois, sans outbox ni nouvelle tentative.
- [0003. Les use cases sont des messages Mediator, et les ports sont explicites](0003-les-use-cases-sont-des-messages-mediator-et-les-ports-sont-explicites.md) - Accepted. Pourquoi un use case est un message Mediator et son handler, et pourquoi les ports d'une feature restent des interfaces explicites.
- [0004. La propriété est dans la requête](0004-la-propriete-est-dans-la-requete.md) - Accepted. Pourquoi le propriétaire est dans le prédicat de chaque requête, si bien que la ligne d'un autre appelant répond 404 exactement comme une ligne absente.
- [1000. Sans compte, l'app marche sans serveur](1000-sans-compte-l-app-marche-sans-serveur.md) - Accepted. Pourquoi l'app sans compte fonctionne entièrement dans le navigateur, avec des contrôles simples, et laisse au serveur la vérification complète.
- [1001. Passer au compte est un import](1001-passer-au-compte-est-un-import.md) - Accepted. Pourquoi un espace local rejoint le compte une seule fois, en entier et dans un seul sens, au lieu d'être synchronisé.
- [1002. Tout contenu est un document](1002-tout-contenu-est-un-document.md) - Accepted. Pourquoi un scénario, une scène, un personnage ou une note sont un même objet, avec un type facultatif, et non des classes séparées.
- [1003. Un seul espace pour ranger](1003-un-seul-espace-pour-ranger.md) - Accepted. Pourquoi l'espace personnel, la campagne et le one-shot sont un même objet, l'espace, et pourquoi tout contenu en a un.
- [1004. L'accès passe par l'espace](1004-l-acces-passe-par-l-espace.md) - Accepted. Pourquoi le droit de lire une ressource vient de l'accès à son espace, décidé à un seul endroit, et pourquoi une image passe par son document.
- [1005. Le temps réel n'envoie qu'un signal](1005-le-temps-reel-n-envoie-qu-un-signal.md) - Accepted. Pourquoi le canal de la session dit seulement que la vue a changé, par SignalR et SSE, et s'ouvre avec un cookie.
- [1006. Un invité n'est pas un compte](1006-un-invite-n-est-pas-un-compte.md) - Accepted. Pourquoi une personne qui joue une seule fois est reconnue par un accès et un cookie à elle, sans compte caché.
- [1007. Angular pour les deux apps](1007-angular-pour-les-deux-apps.md) - Accepted. Pourquoi l'application et la page publique sont écrites avec Angular, et non avec Blazor ou deux technologies différentes.
- [1008. L'état du front dans NgRx SignalStore](1008-l-etat-du-front-dans-signalstore.md) - Accepted. Pourquoi l'App range son état dans NgRx SignalStore dès le départ, et non dans de simples signaux ou dans le Store classique.
- [1009. Un éditeur Tiptap, découpé en blocs à l'enregistrement](1009-un-editeur-tiptap-decoupe-en-blocs.md) - Accepted. Pourquoi un document s'écrit dans un seul éditeur Tiptap alors que le serveur le garde en blocs, et non dans un éditeur par bloc.
