---
type: concept
title: Architecture
description: Comment ce projet est découpé en couches, dans quel sens pointent ses dépendances de source, et quels tests tiennent la règle.
---

# Architecture

Ce projet est une API HTTP .NET bâtie en quatre couches. Les dépendances de source pointent vers l'intérieur,
et les tests de `tests/Architecture/H.Architecture.Tests` font échouer le build quand l'une pointe dans
l'autre sens. Les pages de cette section énoncent les règles que suivent chaque couche, chaque feature et
chaque endpoint ; aucune ne peut être désactivée.

## Quatre couches et la règle de dépendance

Le schéma montre la forme complète, dessinée avec toutes les options de génération. Un projet sans lequel ce
projet a été généré est absent de sa solution ; la règle vaut pour tout ce qui reste.

```mermaid
flowchart TB
    subgraph Presentation
        Api["Haversack.Api<br/>contrôleurs, pipeline HTTP, tâches de fond, racine de composition"]
        PresCore["Haversack.Presentation.Core<br/>ce dont tout host a besoin, ASP.NET seulement sous Http/"]
        PresClient["Haversack.Presentation.Client<br/>le client .NET de l'API, généré par Kiota"]
    end
    subgraph Infrastructure
        InfraCore["Haversack.Infrastructure.Core<br/>unité de travail, intercepteurs de sauvegarde, horloge, modèles d'e-mail, cache"]
        Modules["Persistence, Auth, Email, Storage, InMemory<br/>un module par capacité"]
    end
    subgraph Application
        AppCore["Haversack.Application.Core<br/>Result, le pipeline des use cases, pagination, idempotence, ports transverses"]
        App["Haversack.Application<br/>use cases métier, ports des features, DTO"]
        AppAuth["Haversack.Application.Auth<br/>comptes et sessions sous forme de use cases"]
    end
    subgraph Domain
        DomCore["Haversack.Domain.Core<br/>entité, racine d'agrégat, événement du domaine, UserId"]
        Dom["Haversack.Domain<br/>agrégats, objets valeur, événements, contrats de repository"]
    end
    Presentation --> Infrastructure
    Presentation --> Application
    Infrastructure --> Application
    Application --> Domain
```

| Couche | Contient | Peut référencer |
|---|---|---|
| Domain | le modèle métier et les invariants qui le protègent | rien hors d'elle-même |
| Application | use cases, ports, DTO, validateurs | le domaine |
| Infrastructure | les adaptateurs derrière les ports | l'application, et le `.Core` de sa propre couche |
| Presentation | les hosts : contrôleurs, pipeline HTTP, tâches de fond, composition | l'application et Presentation.Core ; seul le host référence les modules d'infrastructure |

Chaque couche a un projet `.Core` pour les mécanismes qui ne connaissent aucune feature, à côté du ou des
projets qui portent le métier. [Couches et projets](couches-et-projets.md) les nomme un par un.

## Le trajet d'une requête

Une requête traverse d'abord le pipeline HTTP qu'installe `UseHttpPipeline()`, puis l'authentification et
l'autorisation. Un contrôleur la lie à ses paramètres et envoie le message d'un seul use case par `ISender`.

Le pipeline des use cases trace le message et le refuse quand son validateur le refuse ; son handler charge
ensuite ce qu'il lui faut par un port, demande à l'agrégat de changer ou prépare une ligne par un store, et
fait un seul commit par `IUnitOfWork`. Les intercepteurs de sauvegarde écrivent l'agrégat sur ses lignes,
remplissent les colonnes d'audit et collectent les événements du domaine ; une fois le commit réussi, les
événements atteignent leurs consommateurs dans le même processus.

Le contrôleur transforme le `Result` en réponse : le corps et son `ETag` en cas de succès, ou un document de
problème portant le `code` stable de l'erreur en cas d'échec.

## Les pages de cette section

[L'index](index.md) liste les pages de cette section, chacune avec la question à laquelle elle répond.

Où va chaque fichier, et comment il s'appelle : c'est [l'organisation du
projet](../reference/organisation-du-projet.md).

## La pile

Voici les choix sur lesquels ce projet repose. Chacun aurait pu être différent ; la ligne donne sa raison en
une phrase et renvoie à la page qui dit ce que coûte son changement : les tests qui le tiennent, les fichiers
qui bougent, les étapes de mise en production qui en dépendent. Une décision de produit qui remplace une ligne
est un ADR numéroté à partir de 1000, lié dans la cellule *Changé par* de la ligne : le tableau montre ainsi
d'un coup d'œil quels choix tiennent encore. Ce sans quoi ce projet a été généré est absent du tableau et du
code, et non désactivé.

Une fondation se juge à ce qu'elle facilite plus tard, pas au nombre d'endpoints qui s'en servent
aujourd'hui : celle que rien n'utilise encore reste jusqu'à ce que quelqu'un décide de la retirer, et ce
retrait est une décision comme une autre.

| Choix | Pourquoi, en une ligne | Décrit dans | Changé par |
|---|---|---|---|
| Clean Architecture en quatre couches, dépendances vers l'intérieur | Ce qui peut dépendre de quoi est la règle d'organisation ; `LayerDependencyTests` la tient | [Quatre couches](#quatre-couches-et-la-règle-de-dépendance) | — |
| `Presentation.Core` ne dépend d'aucun type de host, sauf son dossier `Http/`, qui porte ce que partagent les hosts servant du HTTP et reste le seul endroit où il nomme ASP.NET Core ; aucun pilote de base de données | Un CLI, une application de bureau ou un second host compose les mêmes use cases, et les hosts HTTP partagent un format de problème, une limite de débit, un jeu d'en-têtes de sécurité et une lecture des en-têtes transmis ; `PortabilityTests` le tient | [Couches et projets](couches-et-projets.md#presentationcore--indépendant-du-host) | — |
| Les fondations sont livrées avant qu'une feature s'en serve : pagination, idempotence, HTTP sortant, tâches de fond et baux, cache | Une feature code son métier, pas sa plomberie | [Mécanismes partagés](mecanismes-partages.md) | — |
| Commentaires sobres : un commentaire ne reste que pour ce que le code ne peut pas dire (une raison, une contrainte extérieure, une référence) | Un commentaire qui répète le code devient faux dès que quelque chose bouge | [AGENTS.md](../../AGENTS.md#changing-code) | — |
| SDK .NET fixé par `global.json`, versions des paquets dans `Directory.Packages.props`, avertissements traités en erreurs, un diagnostic réduit au silence seulement par une ligne de la liste de la barrière | Une seule chaîne d'outils sur chaque machine et en CI ; `SilencedDiagnosticTests` refuse un silence sans sa ligne | [Build et CI](../guides/build-et-ci.md#la-barrière) | — |
| Une seule solution à la racine, `Haversack.slnx` | Un projet ajouté ou retiré est une ligne à relire et à fusionner, sans GUID à réconcilier | [Ajouter un projet](../guides/ajouter-un-projet.md#étapes) | — |
| Chaque dépendance à une version exacte : les paquets, les images de conteneur par digest, les actions des workflows par commit ; Dependabot propose les mises à jour par groupes et n'ignore que les versions majeures de la ligne .NET et de Roslyn, qu'EF Core fixe | Un tag ou une plage bouge sans prévenir ; une dépendance ignorée est une dépendance que personne ne revoit, et un autre .NET est une migration | [Chaîne d'approvisionnement](../guides/build-et-ci.md#chaîne-dapprovisionnement) | — |
| Contrôleurs ASP.NET Core MVC, `Asp.Versioning`, `Microsoft.AspNetCore.OpenApi` ; Scalar en Development | Les contrôleurs routés par attributs portent les conventions ; le générateur du framework lui-même écrit le document | [API HTTP](api-http.md#versions-et-document-openapi) | — |
| PostgreSQL par EF Core et Npgsql | Un seul stockage relationnel, avec des schémas, des verrous consultatifs et `xmin` | [Modèle de persistance](modele-de-persistance.md) | — |
| FluentValidation, lancé par le pipeline des use cases avant chaque handler | Un message que son validateur refuse n'atteint jamais son handler, et le validateur se teste sans host | [Les use cases sont des messages](domaine-et-resultats.md#les-use-cases-sont-des-messages) | — |
| Comptes locaux sur ASP.NET Core Identity : jetons d'accès JWT, jetons de rafraîchissement à rotation | Le projet est son propre fournisseur d'identité ; le mode décide quels modules existent | [Authentification](../features/authentification.md) | — |
| `HybridCache`, dans le processus | Un second niveau partagé n'est qu'un enregistrement d'`IDistributedCache` de plus, sans changer aucun appelant | [Cache](mecanismes-partages.md#cache) | — |
| Globalisation invariante ; la langue d'une réponse est une étiquette | Pas d'ICU dans l'image ; les e-mails sont choisis par étiquette et les dates écrites au format aller-retour. La recherche sans accents [le fera changer](modele-de-persistance.md#texte-et-temps) | [Langue de la réponse](pipeline-des-requetes.md#langue-de-la-réponse) | — |
| OpenTelemetry sur OTLP | Un export neutre vis-à-vis des fournisseurs, le backend étant choisi à chaque déploiement | [Observabilité](../features/observabilite.md) | — |
| E-mail par SMTP ou Postmark, choisi par configuration ; Mailpit en local | Un seul transport, choisi une fois, sans SDK | [E-mail](../features/email.md) | — |
| Un stockage d'objets compatible S3 ; SeaweedFS en local, à partir de l'image que publie son propre projet | MinIO ne publie pas d'image à lui ; SeaweedFS passe la suite de tests du stockage sans changement | [Fichiers](../features/fichiers.md#stockage) | — |
| Docker Compose pour la pile locale | Une commande lance les hosts et leurs dépendances | [Premier lancement](../prise-en-main/premier-lancement.md#lancer-avec-compose) | — |
| TLS se termine en amont : HTTP simple, pas de redirection HTTPS, pas de HSTS ; en-têtes transmis crus seulement s'ils viennent d'un proxy nommé, aucun ne l'étant par défaut | Seul le composant qui termine TLS connaît les engagements du domaine | [Derrière un proxy](../guides/deploiement.md#derrière-un-proxy) | — |
| La migration initiale de chaque contexte a été écrite ici par `bootstrap`, pas livrée par le template | Une migration écrite pour toutes les formes que le projet pourrait prendre se conditionne à la main et dérive ; EF écrit la première à partir du modèle et de la base de ce projet | [La migration initiale](../guides/migrations.md#la-migration-initiale) | — |
| Migrations appliquées à la mise en production : un bundle par contexte, lancé par un compte qui a les droits DDL ; les hosts ne migrent qu'en Development | Un processus ne modifie jamais son propre schéma en production | [Migrations à la mise en production](../guides/deploiement.md#les-migrations-à-la-release) | — |
| Images des hosts « chiseled », construites depuis un seul `Dockerfile` à la racine, exécutées sans privilèges | Ni shell ni gestionnaire de paquets dans une image en service, et pas de liste de projets à tenir alignée avec la solution | [L'image](../guides/deploiement.md#limage) | — |
| Un seul workspace pnpm sous `src/Web`, Node et pnpm à version fixée | Les apps et les paquets partagent un seul lockfile ; rien dans le build .NET n'a besoin de Node | [Front web](../features/front-web.md) | — |
| Angular pour les deux apps, dans leur dernière version stable | Une seule technologie web à connaître | [Architecture du front](front.md) | [ADR 1007](../decisions/1007-angular-pour-les-deux-apps.md) |
| NgRx SignalStore pour l'état de l'App ; prévu, pas encore codé | Un cadre dès le départ coûte moins qu'une reprise de code en service | [L'état](front.md#létat) | [ADR 1008](../decisions/1008-l-etat-du-front-dans-signalstore.md) |
| Un style en variables CSS dans `tokens`, des composants dans `ui` ; prévu, pas encore codé | Le style change sans toucher aux composants | [Système de design](systeme-de-design.md) | — |
| xUnit v3, Shouldly, NSubstitute, Testcontainers, NetArchTest | Les tests d'intégration tournent sur un vrai PostgreSQL ; l'architecture est tenue par des tests | [Tester](../guides/tester.md) | — |
| GitHub Actions | La barrière tourne là où vit le dépôt | [Workflows](../guides/build-et-ci.md#workflows) | — |
| Analyse de code CodeQL à côté de la barrière, chaque semaine et à chaque changement de `main` | Des chemins de propagation de données non sûres qu'un test ne parcourt pas, signalés là où GitHub affiche les alertes | [Workflows](../guides/build-et-ci.md#workflows) | — |
| Sonar pour l'analyse statique et la couverture | Problèmes et couverture se lisent à un seul endroit, en local comme en CI | [Sonar](../guides/build-et-ci.md#sonar) | — |

La raison d'une ligne cesse de tenir quand la plateforme bouge, quand son coût apparaît dans un incident ou
une mesure, ou quand l'équipe se surprend à la contourner sans avoir noté pourquoi : c'est à ce moment qu'une
ligne est revue.

## Ce qui est volontairement absent

| Absent ici | À la place | Voir |
|---|---|---|
| MediatR, un répartiteur résolu à l'exécution | Le générateur de source de Mediator écrit la répartition de chaque host à la compilation | [ADR 0003](../decisions/0003-les-use-cases-sont-des-messages-mediator-et-les-ports-sont-explicites.md) |
| Un repository générique, `IQueryable` dans un port | quatre mots pour quatre façons d'atteindre le stockage | [Ports et adaptateurs](ports-et-adaptateurs.md#repository-queries-store-table) |
| EF Core mappant les types du domaine | des records de ligne, un mapper et un tracker | [ADR 0001](../decisions/0001-le-domaine-n-est-pas-mappe-par-ef.md) |
| Suppression logique | `DELETE` retire les lignes | [Modèle de persistance](modele-de-persistance.md#supprimer-retire-les-lignes) |
| Une outbox, un bus de messages | des événements publiés dans le processus après le commit, et des balayages qui recalculent | [ADR 0002](../decisions/0002-les-evenements-apres-le-commit-sans-outbox.md) |
| AutoMapper, Mapperly | des mappings écrits à la main, vérifiés par le compilateur : un mapping qui associe les membres par leur nom publierait un champ sans une ligne dans le diff ; `BannedPackageTests` refuse les deux paquets | [Couches et projets](couches-et-projets.md#mappings) |
| Minimal APIs | des contrôleurs MVC, qui portent les filtres, le mapping des résultats et la gestion de l'`ETag` | [API HTTP](api-http.md) |
| Cache des réponses | des en-têtes de revalidation sur les réponses, `ICacheStore` pour les valeurs | [Mécanismes partagés](mecanismes-partages.md#cache) |
| Une abstraction faite pour un seul cas | une abstraction extraite seulement quand deux cas réels prouvent sa forme | [Ports et adaptateurs](ports-et-adaptateurs.md#les-ports-portent-le-nom-de-lintention) |
| Un projet `.Core` et un projet `.<Technology>` par module | un projet par capacité | [Modules et frontières](modules-et-frontieres.md#une-infrastructure-par-capacité) |
| Migrations au démarrage hors de Development | un bundle par contexte, appliqué à la mise en production | [Déploiement](../guides/deploiement.md#les-migrations-à-la-release) |
| Redirection HTTPS, HSTS | TLS se termine en amont | [Déploiement](../guides/deploiement.md#derrière-un-proxy) |
| Permissions, tenants | une seule politique `Administrator` à côté du repli qui refuse par défaut | [Pipeline des requêtes](pipeline-des-requetes.md#autorisation) |
| Authentification de machine à machine | chaque jeton appartient à une personne qui s'est connectée | [Authentification](../features/authentification.md) |
| Un assembly de contrats partagé | les apps web utilisent un client généré depuis le document OpenAPI de l'API | [Front web](../features/front-web.md#appeler-lapi) |

## Décisions

- [0001. Le domaine n'est pas mappé par EF](../decisions/0001-le-domaine-n-est-pas-mappe-par-ef.md)
- [0002. Les événements après le commit, sans outbox](../decisions/0002-les-evenements-apres-le-commit-sans-outbox.md)
- [0003. Les use cases sont des messages Mediator, et les ports sont explicites](../decisions/0003-les-use-cases-sont-des-messages-mediator-et-les-ports-sont-explicites.md)
- [0004. La propriété est dans la requête](../decisions/0004-la-propriete-est-dans-la-requete.md)
