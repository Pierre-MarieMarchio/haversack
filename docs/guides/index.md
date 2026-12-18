# Guides

Written by `dotnet cleanarch docs-index` from the frontmatter of each page:
edit the pages, then run it again.

- [Ajouter un behaviour au pipeline](ajouter-un-behaviour-au-pipeline.md) - Comment ajouter un behaviour qui s'exécute autour de chaque use case, à une place du pipeline qu'un test garantit.
- [Ajouter un projet](ajouter-un-projet.md) - Comment ajouter un projet à la solution pour qu'il compile, parte dans l'image de chaque host, ait ses tests et soit lu par chaque règle de structure.
- [Ajouter un réglage](ajouter-un-reglage.md) - Comment ajouter un réglage que choisit un déploiement, lié depuis sa propre section et vérifié avant que le host ne serve quoi que ce soit.
- [Ajouter une feature](ajouter-une-feature.md) - Comment ajouter une feature propre au projet, dans la forme que ses règles demandent, avec ses tests et sa page.
- [Appeler une autre feature](appeler-une-autre-feature.md) - Comment une feature lit une autre feature, la change ou y réagit par un port ou un événement du domaine, pour que chacune reste supprimable.
- [Build et CI](build-et-ci.md) - Quelle commande construit, vérifie et teste ce projet, ce que tient la barrière, et ce que lance chaque workflow.
- [Changer le code généré](changer-le-code-genere.md) - Comment ce projet change le code qu'écrit un générateur, par des templates de code à lui.
- [Concevoir une feature](concevoir-une-feature.md) - Comment passer d'une idée à des tickets prêts à coder, quelles pages écrire dans quel ordre, et comment changer une feature déjà écrite.
- [Déploiement](deploiement.md) - Comment livrer ce projet dans un environnement autre que votre machine, de ses images et migrations à ses secrets et instances.
- [Mettre à jour le template](mettre-a-jour-le-template.md) - Comment voir ce qu'une version plus récente du paquet qui a généré ce projet change ici, avant d'en prendre quoi que ce soit.
- [Migrations](migrations.md) - Comment créer, vérifier et appliquer les migrations de chaque contexte de base de données.
- [Remplacer la clé de signature](remplacer-la-cle-de-signature.md) - Comment remplacer la clé qui signe les jetons d'accès sans refuser un appelant connecté.
- [Retirer une feature](retirer-une-feature.md) - Comment supprimer une feature, un exemple ou une autre partie dont ce projet n'a plus besoin.
- [Tester](tester.md) - Quel type de test tient quel risque, où va un nouveau test, et comment les suites se lancent.
- [Travailler avec des agents](travailler-avec-des-agents.md) - Comment un ticket va de l'idée à la fusion quand des agents de code y travaillent, qui fait quoi, avec quel modèle et à quelle condition, et où reste la trace de ce qui a été trouvé.
- [Écrire du code](ecrire-du-code.md) - À quoi se reconnaît ici un code bien conçu et bien écrit, les questions que se posent le codeur puis le relecteur, et ce que les contrôles ne voient pas.
