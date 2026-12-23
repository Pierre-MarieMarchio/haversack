---
type: reference
title: Points ouverts
description: Tout ce qui attend encore une réponse, en un coup d'œil, avec la personne qui peut répondre, le moment où il la faut et la page concernée.
---

# Points ouverts

Ce que personne ne peut trancher en lisant la documentation : il faut une personne, un avis ou une mesure. Un point
réglé sort de cette page, et sa réponse va dans la page concernée.

## Le porteur du projet répond

| Point | Il le faut avant | Où va la réponse |
|---|---|---|
| Budget, dates, capacité de travail | Non fixé | [Note de cadrage](note-de-cadrage.md) |
| Seuils de la décision marché | Epic 8 | [Points de décision](note-de-cadrage.md#points-de-décision) |
| Taille du marché | Non fixé | Hors du dépôt, avec la méthode de calcul |
| Nom de domaine | Epic 3 | [Déploiement](dossier-d-architecture.md#déploiement) |
| Serveur à domicile : modèle, année, processeur, mémoire | Epic 3 | [Déploiement](dossier-d-architecture.md#déploiement) |
| Offre OVH et région | Le passage chez OVH | [Déploiement](dossier-d-architecture.md#déploiement) |
| Outil de sauvegarde | Le passage chez OVH, et avant la cohorte pilote : la première vraie campagne d'une autre personne | [Déploiement](dossier-d-architecture.md#déploiement) |
| Service d'envoi d'e-mails | La cohorte pilote : H5 demande que chaque MJ crée lui-même son compte | [Registre des traitements](rgpd/registre-des-traitements.md) |
| Identité de l'éditeur : nom, forme juridique, adresse, immatriculation, contact | L'ouverture au public | [Mentions légales](rgpd/public/mentions-legales.md) |
| Adresses de contact : données personnelles, faille, contenu illégal | L'ouverture au public | [Mentions légales](rgpd/public/mentions-legales.md), [sécurité](securite.md#dettes-connues) |
| Référent en écoconception | L'examen | [Écoconception](ecoconception.md#parties-prenantes-et-maturité) |
| Dates de l'examen et du rapport | L'examen | [Certification](ecoconception.md#certification-rs7457) |

## Le certificateur répond

| Point | Il le faut avant | Où va la réponse |
|---|---|---|
| Cinq à sept pratiques, toutes appliquées, suffisent-elles ? | La fin de l'epic 3 | [Certification](ecoconception.md#certification-rs7457) |

## Le juriste répond

Aucun juriste n'a été saisi. Ses réponses bloquent la [cohorte
pilote](../../../conception/decouverte/plan-de-recrutement.md#la-cohorte-pilote) et l'ouverture au public, pas le
code.

| Point | Où est la question |
|---|---|
| Enfants, rôle de sous-traitant, nom des invités, effacement, adresse d'autrui | [Les cinq questions](rgpd/cadrage-validation-pre-lancement-eu.md#les-cinq-questions) |
| Données sensibles, analyse d'impact, délégué, équité de la suppression des espaces partagés, journal de 90 jours, compteurs d'usage, mesure de l'ouverture d'un document partagé, preuve d'identité d'un invité, texte sur les sauvegardes, portabilité, compte inactif, accord de sous-traitance, entretiens et cohorte, paiement | [Questions liées](rgpd/cadrage-validation-pre-lancement-eu.md#questions-liées) |
| Bases légales et durées du registre | [Registre](rgpd/registre-des-traitements.md#points-ouverts) |

## Les entretiens répondent

Aucun entretien n'a eu lieu. Les hypothèses H1 à H5 restent à vérifier.

| Point | Où est la question |
|---|---|
| Les hypothèses et les questions de chaque cas d'utilisation | [Guide d'entretien](../../../conception/decouverte/guide-d-entretien.md) |
| Qui interroger pour l'écoconception, avec leur accord | [Parties prenantes](ecoconception.md#parties-prenantes-et-maturité) |
| Qui rencontrer, et comment | [Plan de recrutement](../../../conception/decouverte/plan-de-recrutement.md) |

## Une mesure répond

| Point | Quand | Où va le résultat |
|---|---|---|
| Un vrai long scénario tient-il dans 1 Mio ? Un fictif de 60 pages en prend [le quart](ecoconception/mesures.md#le-jeu-long) | Au premier vrai scénario écrit | [R-LIB-45](../../features/bibliotheque/regles.md) |
| Poids et coût du parcours UF1, avant et après optimisation | Tickets [T7](https://github.com/Pierre-MarieMarchio/haversack/issues/15) et [T8](https://github.com/Pierre-MarieMarchio/haversack/issues/16) | [Mesures](ecoconception/mesures.md#relevés-suivants) |
| Taille de la machine d'OVH | Epic 3, par un essai de charge, avec les chiffres publiés par OVH | [Déploiement](dossier-d-architecture.md#déploiement) |
| Intervalles et repli du canal en direct | Epic 8 | [Temps réel](../../architecture/temps-reel.md) |
