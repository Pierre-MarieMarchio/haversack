---
type: reference
title: État au regard du RGESN
description: Les 78 critères du référentiel général d'écoconception, ceux qui s'appliquent au projet, et la preuve ou le manque pour chacun.
---

# État au regard du RGESN

**Aucun critère n'est déclaré validé.** Cette page n'est ni une déclaration de conformité, ni un score : il n'y a pas
encore de service à évaluer. Elle sert à choisir [les bonnes pratiques du projet](referentiel.md) et à voir ce qui
manque.

Source : [RGESN, version 2024](https://ecoresponsable.numerique.gouv.fr/docs/2024/rgesn-mai2024/referentiel_general_ecoconception_des_services_numeriques_version_2024.pdf),
publié le 17 mai 2024 par l'Arcep et l'Arcom, en lien avec l'ADEME. Consulté le 15 décembre 2026. Les intitulés sont
résumés : la fiche officielle fait foi. Un critère n'est validé que si tous les contrôles de sa fiche passent.

## Les états

| État | Sens | Nombre |
|---|---|---|
| Fait en partie | Du code ou une configuration répond au fond. La preuve demandée manque | 2 |
| Décidé | Une décision écrite répond au fond. Sa justification dans une déclaration manque | 2 |
| Prévu | Écrit dans une règle, pas codé | 6 |
| Prévu en partie | La règle écrite ne couvre qu'une partie de la fiche | 5 |
| Partiel | Une partie existe, une autre manque | 15 |
| Non écrit | Vrai aujourd'hui parce que la fonction n'existe pas, sans règle qui le garantisse | 2 |
| Absent | Rien de trouvé dans les pages lues | 31 |
| **Applicables** | | **63** |
| N/A | Non applicable, d'après le champ « Cible » de la fiche | 15 |

« Prévu » et « décidé » ne prouvent pas une démarche : la plupart de ces choix ont une autre raison, comme la sécurité,
la simplicité ou la confidentialité.

## 1. Stratégie

| N° | Priorité | Critère, résumé | Applicable | État | Preuve ou manque |
|---|---|---|---|---|---|
| 1.1 | Prioritaire | Utilité évaluée au regard des impacts | Oui | Partiel | Le besoin est décrit ([Vision produit, « Le besoin non adressé »](../../../../conception/vision/vision.md#12-le-besoin-non-adressé)) et comparé au papier dans [l'analyse](analyse-du-cycle-de-vie.md#utilité-et-solution-sans-numérique). L'utilité reste à vérifier en entretien |
| 1.2 | Prioritaire | Cibles, besoins et attentes réelles | Oui | Partiel | Personas et parcours écrits ; les entretiens restent à mener : [Plan de recrutement, « Deux groupes, deux moments »](../../../../conception/decouverte/plan-de-recrutement.md#deux-groupes-deux-moments) |
| 1.3 | Recommandé | Référent en écoconception | Oui | Absent | Une seule personne réalise le projet. Référent à nommer : [parties prenantes](../ecoconception.md#parties-prenantes-et-maturité) |
| 1.4 | Prioritaire | Revues régulières de la démarche | Oui | Absent | Rythme de revue proposé, aucune revue faite : [mesures, « Stratégie »](mesures.md#stratégie) |
| 1.5 | Prioritaire | Objectifs de réduction des impacts | Oui | Partiel | [Budget](../ecoconception.md#budget-environnemental) accepté le 15 décembre 2026, rien de réduit à ce jour |
| 1.6 | Recommandé | Collecte de données raisonnée | Oui | Prévu | Pour le RGPD, pas pour l'empreinte : [Conservation et effacement, « Durées »](../rgpd/conservation-et-effacement.md#durées), [Registre des traitements, « Traitements »](../rgpd/registre-des-traitements.md#traitements) |
| 1.7 | Modéré | Chiffrement adapté au besoin | Oui | Partiel | [Sécurité, « OWASP Top 10 »](../securite.md#owasp-top-10) ; HTTPS et disques attendent l'hébergement |
| 1.8 | Recommandé | Efforts d'open source | Oui | Absent | [Haversack, « Licence »](../../../../README.md#licence) : pas de licence. Sans elle, un dépôt public n'est pas réutilisable |
| 1.9 | Prioritaire | Technologies standard et interopérables | Oui | Fait en partie | HTTP, OpenAPI, PostgreSQL : [Spécifications techniques, « API »](../specifications-techniques.md#api), [Spécifications techniques, « Technologies »](../specifications-techniques.md#technologies). Export JSON prévu. Choix fait pour une autre raison |
| 1.10 | Recommandé | API ouvertes pour interagir avec le matériel | N/A | - | Aucun objet connecté ni périphérique |

## 2. Spécifications

| N° | Priorité | Critère, résumé | Applicable | État | Preuve ou manque |
|---|---|---|---|---|---|
| 2.1 | Prioritaire | Liste des profils de matériels | Oui | Absent | [AR-07](../../interface.md#ar-07--forme-cible-des-écrans) donne des tailles d'écran, pas un matériel minimal. Il est dans [NFR-ECO-06](../../exigences.md#écoconception) |
| 2.2 | Prioritaire | Utilisable sur d'anciens terminaux (processeur de dix ans ou plus) | Oui | Absent | Exigence acceptée, jamais essayée : [NFR-ECO-06](../../exigences.md#écoconception) |
| 2.3 | Recommandé | Bas débit ou hors connexion | Oui | Prévu | Hors connexion : [Exigences non fonctionnelles, « NFR-OFF-01 — Utilisation intégrale sans connexion en mode local »](../../exigences.md#nfr-off-01--utilisation-intégrale-sans-connexion-en-mode-local), [Mode local : règles, « Rien ne sort du navigateur »](../../../features/mode-local/regles.md#rien-ne-sort-du-navigateur). Le mode en ligne n'a pas d'essai à 512 kbit/s |
| 2.4 | Prioritaire | Anciens navigateurs (jusqu'à deux ans) | Oui | Absent | Aucune liste décidée. Angular vise par défaut « baseline widely available » : c'est un réglage de l'outil, pas une décision. Voir [la veille](veille.md#relevé-du-15-décembre-2026) |
| 2.5 | Prioritaire | Adaptation aux types d'écran | Oui | Partiel | [Interface, « AR-07 — Forme cible des écrans »](../../interface.md#ar-07--forme-cible-des-écrans) : ordinateur et tablette ; téléphone hors MVP |
| 2.6 | Recommandé | Revue de conception et de code avec l'empreinte | Oui | Absent | [Contributing, « Pull requests »](../../../../CONTRIBUTING.md#pull-requests) ne cite pas ce sujet |
| 2.7 | Prioritaire | Maintenance et décommissionnement | Oui | Partiel | Mises à jour : [Upgrading](../../../guides/mettre-a-jour-le-template.md), `.github/dependabot.yml`. Rien sur l'arrêt du service |
| 2.8 | Prioritaire | Exigences envers les fournisseurs | Oui | Absent | [Note de cadrage, « Parties prenantes »](../note-de-cadrage.md#parties-prenantes) : OVH choisi pour l'ouverture, aucune exigence écrite ; service d'e-mail à choisir |
| 2.9 | Modéré | Impact des composants d'interface prêts à l'emploi | Oui | Absent | [Interface, « Identité visuelle »](../../interface.md#identité-visuelle) : aucune bibliothèque choisie. Bon moment pour décider |
| 2.10 | Prioritaire | Impact des services tiers | Oui | Absent | Google et e-mail : [Registre des traitements, « Transferts hors de l'Union européenne »](../rgpd/registre-des-traitements.md#transferts-hors-de-lunion-européenne) |

## 3. Architecture

| N° | Priorité | Critère, résumé | Applicable | État | Preuve ou manque |
|---|---|---|---|---|---|
| 3.1 | Prioritaire | Architecture conçue pour réduire les impacts | Oui | Absent | Aucune raison environnementale dans les pages d'architecture lues |
| 3.2 | Recommandé | Ressources adaptées à la charge | Oui | Absent | Une instance, sans mesure de charge : [Dossier d'architecture, « Déploiement »](../dossier-d-architecture.md#déploiement). Étude : [P6](referentiel.md#p6--une-seule-machine-choisie-sur-mesure) |
| 3.3 | Modéré | Évolution des protocoles (IPv6, TLS) | Oui | Absent | TLS attend la mise en ligne. Aucun essai IPv6 écrit ; `src/Web/apps/App/nginx.conf` écarte IPv6 pour la résolution interne |
| 3.4 | Prioritaire | Correctifs pendant la vie de l'équipement | N/A | - | Le service n'est pas vendu avec un terminal |
| 3.5 | Modéré | Correctifs séparés des évolutions | Oui | Absent | La fiche dit le critère rarement pertinent pour un service destiné au public. À justifier dans la déclaration |
| 3.6 | Modéré | Mises à jour incrémentielles | Oui | Absent | Un seul fichier JavaScript : un changement renvoie tout. `src/Web/apps/App/angular.json`, `src/Web/apps/App/src/app/app.routes.ts` |
| 3.7 | Modéré | Environnements de test sollicités au besoin | Oui | Partiel | Une CI remplace la précédente : `.github/workflows/ci.yml`. Un essai de charge tourne chaque semaine, même sans changement : `.github/workflows/load.yml` |

## 4. Expérience et interface

| N° | Priorité | Critère, résumé | Applicable | État | Preuve ou manque |
|---|---|---|---|---|---|
| 4.1 | Prioritaire | Pas de lecture automatique | Oui | Non écrit | Aucune vidéo ni son dans les fiches lues, mais aucune règle ne l'interdit |
| 4.2 | Prioritaire | Pas de défilement infini | Oui | Prévu en partie | Recherche par pages numérotées : [Recherche : règles, « Filtre et présentation »](../../../features/recherche/regles.md#filtre-et-présentation). Pas de règle générale |
| 4.3 | Recommandé | Parcours de navigation optimisé | Oui | Prévu | Durées cibles : [Stratégie de test et de recette, « Accessibilité et performance »](../strategie-de-test.md#accessibilité-et-performance) |
| 4.4 | Recommandé | Choix d'activer un service tiers | Oui | Prévu | Google est un choix de la personne : [Comptes : domaine, « Entrer avec Google »](../../../features/comptes/domaine.md#entrer-avec-google) |
| 4.5 | Modéré | Composants natifs | Oui | Absent | [Interface, « Identité visuelle »](../../interface.md#identité-visuelle) : rien n'est décidé |
| 4.6 | Recommandé | Vidéo, son et animation utiles seulement | Oui | Non écrit | Même situation que 4.1 |
| 4.7 | Modéré | Choix le plus sobre entre texte, image, son, vidéo | Oui | Prévu en partie | Le produit est surtout du texte ; pas d'image en mode local : [Mode local : domaine, « Limites du mode local au MVP »](../../../features/mode-local/domaine.md#limites-du-mode-local-au-mvp) |
| 4.8 | Modéré | Nombre de polices limité | Oui | Absent | [Interface, « Identité visuelle »](../../interface.md#identité-visuelle) : polices à choisir. Celles des maquettes viennent de Google et n'engagent rien |
| 4.9 | Modéré | Requêtes limitées pendant la saisie | Oui | Partiel | La recherche part 250 ms après la dernière touche : [Recherche : écrans, « Ce qui est livré »](../../../features/recherche/ecrans.md#ce-qui-est-livré). L'enregistrement automatique, du texte comme du titre, part deux secondes après la dernière frappe, et sans attendre quand le document est quitté ou que l'onglet est caché ; le titre part aussi quand on sort de son champ ([R-LIB-49](../../../features/bibliotheque/regles.md)) |
| 4.10 | Modéré | Format de saisie annoncé | Oui | Prévu en partie | Contrôles simples dans le navigateur : [Spécifications techniques, « Principes propres à Haversack »](../specifications-techniques.md#principes-propres-à-haversack) |
| 4.11 | Modéré | Poids et formats de fichier annoncés avant l'envoi | Oui | Absent | Le serveur limite ([Fichiers, « Catégories et visibilité »](../../../features/fichiers.md#catégories-et-visibilité)) ; aucune règle d'écran trouvée |
| 4.12 | Recommandé | Fonction à fort impact signalée | Oui | Absent | Rien trouvé |
| 4.13 | Prioritaire | Notifications limitées et désactivables | Oui | Décidé | Aucune notification active au MVP : [Matrice de priorités, « Notification du joueur au partage d'un document (UC-12) »](../../../../conception/vision/matrice-de-priorites.md#notification-du-joueur-au-partage-dun-document-uc-12). Raison : priorité, pas sobriété |
| 4.14 | Recommandé | Pas de procédé manipulatoire | Oui | Prévu en partie | Compte « proposé et jamais imposé » : [Exigences non fonctionnelles, « NFR-CONF-04 — Transparence sur un appareil partagé »](../../exigences.md#nfr-conf-04--transparence-sur-un-appareil-partagé). Pas de règle générale |
| 4.15 | Recommandé | Moyen de contrôle de ses usages | Oui | Absent | Rien trouvé |

## 5. Contenus

| N° | Priorité | Critère, résumé | Applicable | État | Preuve ou manque |
|---|---|---|---|---|---|
| 5.1 | Recommandé | Format d'image adapté | Oui | Partiel | PNG, JPEG et WebP acceptés tels quels : [Fichiers, « Catégories et visibilité »](../../../features/fichiers.md#catégories-et-visibilité). Ni AVIF ni conversion. Étude : [P2](referentiel.md#p2--servir-une-image-à-sa-taille-utile) |
| 5.2 | Recommandé | Compression des images | Oui | Absent | Une image est acceptée jusqu'à 10 MiB. Étude : [P2](referentiel.md#p2--servir-une-image-à-sa-taille-utile) |
| 5.3 | Prioritaire | Définition des vidéos | N/A | - | Aucune vidéo. La fiche limite le cas N/A au multicast : à justifier |
| 5.4 | Prioritaire | Compression des vidéos | N/A | - | Aucune vidéo |
| 5.5 | Prioritaire | Mode « écoute seule » | N/A | - | Aucune vidéo |
| 5.6 | Modéré | Compression du son | N/A | - | Aucun contenu audio |
| 5.7 | Modéré | Format adapté pour chaque document | Oui | Partiel | PDF, CSV, texte : [Fichiers, « Catégories et visibilité »](../../../features/fichiers.md#catégories-et-visibilité). Plafond de 50 MiB, sans choix propre au produit |
| 5.8 | Recommandé | Archivage et suppression des contenus | Oui | Prévu en partie | Corbeille de 30 jours, images effacées avec leur document : [durées](../rgpd/conservation-et-effacement.md#durées). Mais une session ne se supprime pas au MVP ([R-SES-33](../../../features/sessions/regles.md#cycle-de-vie)) : elle vit avec son espace. Un compte inactif est prévenu, puis effacé |

## 6. Frontend

| N° | Priorité | Critère, résumé | Applicable | État | Preuve ou manque |
|---|---|---|---|---|---|
| 6.1 | Recommandé | Poids maximal et limite de requêtes par écran | Oui | Partiel | Seuil de construction fait : `src/Web/apps/App/angular.json`. Budget de poids et de requêtes accepté, et contrôlé en CI pour le premier chargement : [NFR-ECO-01](../../exigences.md#écoconception). Les autres écrans restent à contrôler : [P4](referentiel.md#p4--un-budget-par-écran-contrôlé-en-ci) |
| 6.2 | Recommandé | Cache côté client | Oui | Partiel | Fichiers à empreinte gardés un an : `src/Web/apps/App/nginx.conf`. Pour les images de document, le cache est à étudier : [P3](referentiel.md#p3--revalider-au-lieu-de-retélécharger) |
| 6.3 | Modéré | Compression des ressources transférées | Oui | Partiel | App : fait, `src/Web/apps/App/nginx.conf`. Landing : absent, `src/Web/apps/Landing/src/server.ts`. Vérifié par mesure |
| 6.4 | Recommandé | Dimensions d'image adaptées | Oui | Prévu | Une version réduite faite sur le serveur ([R-LIB-55](../../../features/bibliotheque/regles.md#images)), au plus deux fois la largeur affichée ([NFR-ECO-05](../../exigences.md#écoconception)). Rien n'est codé : [P2](referentiel.md#p2--servir-une-image-à-sa-taille-utile) |
| 6.5 | Recommandé | Pas de ressources inutilisées chargées | Oui | Absent | Aucune route, donc aucun chargement à la demande : `src/Web/apps/App/src/app/app.routes.ts` |
| 6.6 | Modéré | Capteurs limités au besoin | N/A | - | Aucun capteur |
| 6.7 | Modéré | Ressources statiques sur un même domaine | Oui | Fait en partie | La politique du navigateur l'impose à l'App : `src/Web/apps/App/nginx.conf`. Faite pour la sécurité |

## 7. Backend

| N° | Priorité | Critère, résumé | Applicable | État | Preuve ou manque |
|---|---|---|---|---|---|
| 7.1 | Recommandé | Cache serveur | Oui | Partiel | `HybridCache` : [Architecture, « La pile »](../../../architecture/README.md#la-pile). La Landing est recalculée à chaque visite : `src/Web/apps/Landing/src/server.ts`. Des fichiers fixes sont [décidés](../../../decisions/1007-angular-pour-les-deux-apps.md) |
| 7.2 | Recommandé | Durées de conservation | Oui | Partiel | Faites pour les comptes et le journal de sécurité, prévues ailleurs : [durées](../rgpd/conservation-et-effacement.md#durées) |
| 7.3 | Modéré | Traitement en arrière-plan signalé | Oui | Prévu | État de synchronisation : [Interface, « Châssis commun »](../../interface.md#châssis-commun) |
| 7.4 | Prioritaire | Mécanisme de consensus sobre | N/A | - | Aucun registre distribué |

## 8. Hébergement

| N° | Priorité | Critère, résumé | Applicable | État | Preuve ou manque |
|---|---|---|---|---|---|
| 8.1 | Prioritaire | Démarche environnementale de l'hébergeur | Oui | Absent | [Note de cadrage, « Parties prenantes »](../note-de-cadrage.md#parties-prenantes) |
| 8.2 | Prioritaire | Gestion durable des équipements | Oui | Absent | [Note de cadrage, « Parties prenantes »](../note-de-cadrage.md#parties-prenantes) |
| 8.3 | Prioritaire | PUE minimisé | Oui | Absent | [Note de cadrage, « Parties prenantes »](../note-de-cadrage.md#parties-prenantes) |
| 8.4 | Recommandé | WUE minimisé | Oui | Absent | [Note de cadrage, « Parties prenantes »](../note-de-cadrage.md#parties-prenantes) |
| 8.5 | Recommandé | Électricité documentée et renouvelable | Oui | Absent | Chiffres d'OVH à relever. Ce critère est dans [les objectifs](../ecoconception.md#axes-de-réduction) |
| 8.6 | Recommandé | Localisation cohérente | Oui | Absent | [Note de cadrage, « Parties prenantes »](../note-de-cadrage.md#parties-prenantes) |
| 8.7 | Recommandé | Chaleur des serveurs | Oui | Absent | [Note de cadrage, « Parties prenantes »](../note-de-cadrage.md#parties-prenantes) |
| 8.8 | Modéré | Données « chaudes » et « froides » séparées | N/A | - | N/A sous 10 To. À revoir si le volume dépasse ce seuil |
| 8.9 | Recommandé | Duplication au strict nécessaire | Oui | Absent | Sauvegardes prévues, gardées 30 jours : [Conservation et effacement, « Durées »](../rgpd/conservation-et-effacement.md#durées). Une seule instance limite la duplication, sans que ce soit la raison |
| 8.10 | Recommandé | Calculs différés hors des pics | Oui | Absent | Les tâches suivent un intervalle fixe, sans heure : [Tâches de fond, « Les tâches »](../../../features/taches-de-fond.md#les-tâches) |

## 9. Algorithmie

| N° | Priorité | Critère, résumé | Applicable | État | Preuve ou manque |
|---|---|---|---|---|---|
| 9.1 | Prioritaire | Nécessité d'un entraînement interrogée | Oui | Décidé | Assistant IA écarté : [Exclusions, « UC-F02 — Assistant IA pour le MJ »](../../../../conception/vision/exclusions.md#uc-f02--assistant-ia-pour-le-mj). Raison : positionnement, pas sobriété |
| 9.2 | Prioritaire | Complexité de l'apprentissage | N/A | - | Aucun apprentissage automatique |
| 9.3 | Prioritaire | Quantité d'entraînement | N/A | - | Aucun apprentissage automatique |
| 9.4 | Prioritaire | Données d'apprentissage | N/A | - | Aucun apprentissage automatique |
| 9.5 | Prioritaire | Réentraînements | N/A | - | Aucun apprentissage automatique |
| 9.6 | Recommandé | Compression des modèles | N/A | - | Aucun apprentissage automatique |
| 9.7 | Prioritaire | Inférence optimisée | N/A | - | Aucun apprentissage automatique |

## Limites

- **Lecture.** L'applicabilité vient du champ « Cible » des 78 fiches. Les conditions de contrôle ont été lues en entier
  pour 1.1, 1.5, 2.1 à 2.4, 2.6, 3.7, 6.1 à 6.3, 7.1 et 9.1. Les autres critères sont jugés sur leur intitulé et leur
  cible.
- **« Absent »** veut dire « non trouvé par recherche de mots et dans les pages citées », pas « absent partout ».
- **Priorités.** Les titres du document officiel annoncent 30 critères prioritaires, 28 recommandés et 20 modérés. Ses
  listes et ses fiches en donnent 30, 29 et 19. Cette page suit les fiches.
- **Score.** Il vaudrait les points des critères validés, divisés par les points des critères applicables : 79,75 ici,
  avec 1,5 point pour un critère prioritaire, 1,25 pour un recommandé, 1 pour un modéré. C'est un score d'avancement, pas
  d'impact. Il se calcule avec l'outil officiel, et se publie seulement avec son détail.
