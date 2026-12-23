---
type: reference
title: Spécifications techniques
description: Les technologies, les contraintes techniques et leur état d'avancement, avec la page qui détaille chacune.
---

# Spécifications techniques

## Objet

Cette page dit sur quoi Haversack est construit et ce que la technique doit respecter. Elle résume et renvoie.
Les mots « fait », « prévu » et « à décider » sont définis dans [le dossier](README.md#trois-mots-à-distinguer).
Ce qui attend encore une réponse est dans [les points ouverts](points-ouverts.md).

## Technologies

Toutes sont en place. Les raisons de chaque choix sont dans
[la pile technique](../../architecture/README.md#la-pile). Les versions exactes sont dans les fichiers cités.

| Rôle | Technologie | Où la version est fixée |
|---|---|---|
| API | .NET 10, ASP.NET Core | `global.json`, `Directory.Packages.props` |
| Accès aux données | EF Core, Npgsql | `Directory.Packages.props` |
| Base de données | PostgreSQL 19 | `docker-compose.database.yml` |
| Applications web | Angular 22 : `App` dans le navigateur, `Landing` rendue par un serveur Node.js, à remplacer par des fichiers fixes ([décision](../../decisions/1007-angular-pour-les-deux-apps.md)) | `src/Web/apps/App/package.json`, `src/Web/apps/Landing/package.json` |
| Éditeur de document | Tiptap, sur ProseMirror ([décision](../../decisions/1009-un-editeur-tiptap-decoupe-en-blocs.md)) | `src/Web/apps/App/package.json` |
| Outils web | Node.js, pnpm | `src/Web/.node-version`, `src/Web/package.json` |
| Fichiers | Stockage compatible S3 | [Fichiers](../../features/fichiers.md#stockage) |
| E-mail | SMTP ou Postmark | [Email](../../features/email.md) |
| Suivi | OpenTelemetry | [Observabilité](../../features/observabilite.md) |
| Livraison | Images Docker, GitHub Actions | [Build et CI](../../guides/build-et-ci.md) |

Prévu, et absent du code : SignalR pour le [temps réel](../../architecture/temps-reel.md), IndexedDB pour le
[mode local](../../features/mode-local/domaine.md), l'extension PostgreSQL `pg_trgm` pour la
[recherche](../../features/recherche/domaine.md#ce-que-la-base-doit-offrir).

## Principes propres à Haversack

| Principe | Ce qu'il impose | État |
|---|---|---|
| Tout contenu est un document | Scénario, scène, PNJ, lieu et note partagent le même objet. Le type ajoute au plus des propriétés vérifiées ([modèle](../../features/bibliotheque/domaine.md#le-modèle-documentaire)) | Fait pour le titre, le dossier et le texte d'un document, prévu pour le reste |
| Tout contenu appartient à un espace | L'espace décide des droits. L'espace personnel suit la même règle ([types d'espace](../../features/espaces/domaine.md#types-despace)) | Prévu |
| Le mode local est complet | Préparer et mener sans compte ni réseau. Le serveur ne reçoit rien avant la migration ([deux régimes](../../features/mode-local/domaine.md#deux-régimes)) | Prévu |
| Le serveur fait foi | Le navigateur fait des contrôles simples ; le domaine C# revalide tout ce qui arrive | Prévu |
| L'accès se décide à un seul endroit | `ISpaceAccess` sert à l'API comme au canal en direct ([accès](../../architecture/acces-aux-espaces.md)) | Fait pour la lecture d'un espace et de ses dossiers, la création, la lecture, la liste et l'enregistrement du contenu des documents, prévu pour le reste |
| Les features ne partagent pas leurs tables | Elles se parlent par des ports et des événements ([frontières](../../architecture/modules-et-frontieres.md)) | Fait pour le socle, tenu par des tests |

## Contraintes

### Données

| Contrainte | État | Détail |
|---|---|---|
| Un schéma par feature, sans clé étrangère ni jointure entre schémas | Fait | [Modèle de persistance](../../architecture/modele-de-persistance.md#une-seule-base-un-schéma-par-feature) |
| Aucune suppression logique générale : supprimer retire les lignes. La corbeille de 30 jours est un état | Fait, puis prévu pour la corbeille | [Suppression](../../architecture/modele-de-persistance.md#supprimer-retire-les-lignes) |
| Deux écritures simultanées ne s'écrasent pas | Fait | [Concurrence](../../architecture/modele-de-persistance.md#concurrence) |
| Un événement peut se perdre ; un passage régulier rattrape son effet | Fait pour le mécanisme | [Décision 0002](../../decisions/0002-les-evenements-apres-le-commit-sans-outbox.md) |

Les données elles-mêmes sont dans [le modèle de données](donnees.md).

### API

| Contrainte | État | Détail |
|---|---|---|
| Le contrat OpenAPI est produit par le code, et le client web par le contrat | Fait | [HTTP API](../../architecture/api-http.md) |
| Une ressource que l'appelant ne peut pas voir répond `404` | Fait pour les comptes, les fichiers, la lecture d'un espace et de ses dossiers, la création, la lecture, la liste et l'enregistrement du contenu des documents, prévu pour le reste | [404 ou 403](../../architecture/acces-aux-espaces.md#404-ou-403) |
| Une création peut être renvoyée sans doublon | Fait | [Idempotency-Key](../../architecture/api-http.md#idempotency-key) |
| L'import d'un espace dépasse la taille de requête permise par défaut | 30 Mio, sur la route d'import seule (R-LOC-35) | [Mode local](../../features/mode-local.md) |
| L'enregistrement d'un document la dépasse aussi | Fait : 1 Mio de contenu au plus, images à part (R-LIB-45), et 64 Kio d'enveloppe, sur la route d'enregistrement seule | [Bibliothèque](../../features/bibliotheque/regles.md) |
| L'envoi d'une image la dépasse aussi | Décidé : 10 Mio au plus, sur la route d'envoi (R-LIB-53) | [Fichiers](../../features/fichiers.md#catégories-et-visibilité) |

### Temps réel

Le canal envoie un signal, jamais un contenu. Il ne sert que pendant une session en cours. Au MVP, l'API tourne
en une seule instance, jusqu'à ce que l'essai de charge montre une limite. En ajouter demande un relais commun et
l'affinité des connexions ([détail](../../architecture/temps-reel.md#une-ou-plusieurs-instances)).

Le canal s'ouvrira avec un cookie `HttpOnly` qui ne sert qu'à lui, et le serveur contrôlera l'origine de la demande
([détail](../../architecture/temps-reel.md)). Un invité sans compte sera reconnu par un autre cookie `HttpOnly`,
révocable aussitôt ([accès](../../architecture/acces-aux-espaces.md)). Les deux sont prévus.

### Stockage et limites

Les limites de l'offre gratuite sont dans
[la vision](../../../conception/vision/vision.md#3-modèle-de-monétisation). Elles ne valent qu'en ligne. En mode
local, seule la capacité de l'appareil limite.

Une image s'envoie par l'API, qui vérifie pendant l'envoi le droit, la taille et les premiers octets. La politique du
navigateur (`connect-src 'self'`) ne change donc pas ([bibliothèque](../../features/bibliotheque/regles.md#images)).

### Sécurité, données personnelles, qualité

| Sujet | Page |
|---|---|
| Comptes, sessions, menaces, réponses | [Sécurité](securite.md) |
| Données personnelles | [Registre](rgpd/registre-des-traitements.md), [conservation et effacement](rgpd/conservation-et-effacement.md) |
| Performance, hors connexion, accessibilité, langue | [Exigences](../exigences.md) |
| Tests et seuils | [Stratégie de test](strategie-de-test.md) |

## Développer et livrer

| Besoin | Page | État |
|---|---|---|
| Lancer le projet sur sa machine | [First run](../../prise-en-main/premier-lancement.md) | Fait |
| Ce que chaque modification doit passer | [Build et CI](../../guides/build-et-ci.md) | Fait |
| Mettre en ligne | [Déploiement](../../guides/deploiement.md), et [le dossier d'architecture](dossier-d-architecture.md#déploiement) | Guide fait, aucun environnement ouvert |
