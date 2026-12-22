---
type: reference
title: Dossier de projet
description: La carte du dossier, pour trouver quelle page répond à quelle question sur le projet, la sécurité, les tests et les données personnelles.
---

# Dossier de projet

Haversack aide le maître du jeu à préparer ses parties de jeu de rôle, à les mener et à montrer aux joueurs ce
qu'il choisit. Ce dossier présente le projet à une personne qui le découvre : un jury, un juriste, un
partenaire. Chaque page résume un sujet et renvoie à la page qui fait foi.

**État du projet.** Le socle technique existe : comptes, sessions de connexion, fichiers, tâches de fond. L'outil
qui mesure une page aussi. Parmi les fonctions propres à Haversack, on peut déjà créer une campagne ou un one-shot ;
les autres sont conçues, pas encore codées.

## Trois mots à distinguer

| Mot | Sens |
|---|---|
| **Fait** | Le code existe, avec ses tests. La page citée le décrit |
| **Prévu** | C'est décidé, mais rien n'est codé |
| **À décider** | Personne n'a encore tranché |

## Pas encore fait

| Ce qui manque | Où c'est expliqué |
|---|---|
| Le code des features propres à Haversack | [Jalons](note-de-cadrage.md#jalons) |
| Les entretiens avec des MJ et des joueurs | [Plan de recrutement](../../../conception/decouverte/plan-de-recrutement.md) |
| La charte graphique : logo, couleurs, composants | [Identité visuelle](../interface.md#identité-visuelle) |
| Les maquettes en haute fidélité | [Conception UX](conception-ux.md#ce-qui-nest-pas-fait) |
| La veille | Un premier relevé existe pour [l'écoconception](ecoconception/veille.md). Rien sur la technique en général ni sur la sécurité, qui dit seulement de [suivre les alertes](securite.md#owasp-top-10) |
| Le modèle physique des données de Haversack. Celui du socle existe | [Modèle physique](donnees.md#modèle-physique) |
| L'avis du juriste | [Validation juridique](rgpd/cadrage-validation-pre-lancement-eu.md) |
| Un test d'intrusion ou un audit externe | [Limites de la sécurité](securite.md#limites) |
| Les sauvegardes, la procédure en cas de violation, l'adresse de signalement | [Dettes connues](securite.md#dettes-connues) |
| La machine de production, les dates, le budget | [Points ouverts](points-ouverts.md) |

## Quelle question, quelle page

| Question | Page |
|---|---|
| Pourquoi ce projet, pour qui, en quelles étapes ? | [Note de cadrage](note-de-cadrage.md) |
| Comment le travail est-il organisé et suivi ? | [Gestion de projet](gestion-de-projet.md) |
| Que doit faire le produit ? | [Cahier des charges](cahier-des-charges.md) |
| Qui fait quoi ? | [Diagrammes de cas d'utilisation](cas-d-utilisation.md) |
| Comment l'interface a-t-elle été conçue ? | [Conception UX](conception-ux.md) |
| Avec quelles technologies et sous quelles contraintes ? | [Spécifications techniques](specifications-techniques.md) |
| Quelle forme a le système ? | [Dossier d'architecture](dossier-d-architecture.md) |
| Comment chaque partie fonctionne-t-elle ? | [Conception détaillée](conception-detaillee.md) |
| Quelles données, et quels liens entre elles ? | [Modèle de données](donnees.md) |
| Comment sait-on que cela marche ? | [Stratégie de test et de recette](strategie-de-test.md) |
| Qu'est-ce qui menace le produit, et qu'est-ce qui le protège ? | [Sécurité](securite.md) |
| Que fait-on pour l'environnement ? | [Écoconception](ecoconception.md) |
| Où trouver un schéma ? | [Carte des schémas](schemas.md) |
| Qu'est-ce qui attend encore une réponse, et de qui ? | [Points ouverts](points-ouverts.md) |

## Données personnelles

| Question | Page |
|---|---|
| Quelles données, pour quoi faire, sur quelle base ? | [Registre des traitements](rgpd/registre-des-traitements.md) |
| Combien de temps, et comment sont-elles effacées ? | [Conservation et effacement](rgpd/conservation-et-effacement.md) |
| Quels risques pour les personnes ? | [Analyse d'impact](rgpd/analyse-d-impact.md) |
| Comment un invité sans compte exerce-t-il ses droits ? | [Procédure pour les droits des invités](rgpd/procedure-droits-invites.md) |
| Que doit valider un juriste avant l'ouverture ? | [Validation juridique avant l'ouverture](rgpd/cadrage-validation-pre-lancement-eu.md) |
| Quel contrat si Haversack est sous-traitant ? | [Plan de l'accord de sous-traitance](rgpd/plan-de-l-accord-de-sous-traitance.md) |

Textes destinés au public. Ce sont des brouillons : aucun ne se publie avant l'avis d'un juriste.

- [Politique de confidentialité](rgpd/public/politique-confidentialite.md)
- [Politique relative aux cookies](rgpd/public/politique-cookies.md)
- [Conditions générales d'utilisation](rgpd/public/cgu.md)
- [Mentions légales](rgpd/public/mentions-legales.md)

## Ailleurs dans le dépôt

| Sujet | Page |
|---|---|
| Vision, personas, parcours, maquettes | [Conception](../../../conception/README.md) |
| Le vocabulaire | [Glossaire](../glossaire.md) |
| Les exigences de qualité | [Exigences](../exigences.md) |
| Les écrans et la navigation | [Interface](../interface.md) |
| L'architecture du code | [Architecture](../../architecture/README.md) |
| Les choix techniques et leurs raisons | [Décisions](../../decisions/README.md) |
