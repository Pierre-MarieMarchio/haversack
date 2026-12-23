---
type: reference
title: Registre des traitements
description: Chaque traitement de données personnelles prévu, avec son but, sa base légale pressentie, ses données, sa durée et son état.
---

# Registre des traitements

**Document de conception, non validé par un juriste.** Les bases légales sont des propositions. Aucun service
n'est ouvert au public : aucun de ces traitements ne porte encore sur de vraies personnes.

Les durées et les effacements sont détaillés dans
[Conservation et effacement](conservation-et-effacement.md).

## Responsable

| Champ | Valeur |
|---|---|
| Responsable du traitement | À compléter |
| Contact pour les données personnelles | À compléter |
| Délégué à la protection des données | À décider : est-il obligatoire ? |

## Traitements

| Réf. | But | Personnes et données | Base légale pressentie | Durée | État |
|---|---|---|---|---|---|
| PR-01 | Ouvrir et tenir un compte | Titulaire : adresse e-mail, mot de passe haché ou lien avec Google, langue, sessions, nom d'affichage | Exécution du contrat | Vie du compte. Inscription abandonnée : environ un jour. Compte Google sans nom ni attestation : 7 jours | Fait, sauf le nom d'affichage |
| PR-02 | Garder lisibles les espaces des autres après le départ d'une personne | Auteur : le lien entre lui et ses contributions est effacé | Intérêt légitime, à valider | Le lien disparaît avec le compte | Après le MVP. Mécanisme fait |
| PR-03 | Effacer les données d'une personne qui supprime son compte | Titulaire : compte, espaces, documents privés | Obligation légale | Immédiat | Compte, fichiers, espaces, avec leurs dossiers et leurs documents, faits, le reste prévu |
| PR-04 | Garder les contributions partagées dans les espaces des autres | Auteur : textes `PUBLIC` et `GM_ONLY`, sans son nom | Intérêt légitime, mise en balance à faire | Vie de l'espace | Après le MVP |
| PR-05 | Confirmer à une personne la suppression de son compte | Titulaire : adresse e-mail | Obligation légale | Le temps de l'envoi | Prévu |
| PR-06 | Reconnaître un invité pendant la session | Invité : nom d'affichage, session, personnage associé | Intérêt légitime, à valider ([ébauche d'arguments](cadrage-validation-pre-lancement-eu.md#le-nom-dun-invité)) | 90 jours au plus après la fin de l'accès | Prévu |
| PR-07 | Protéger et dépanner l'accès des invités | Invité : adresse IP, horodatages | Intérêt légitime, à valider | 30 jours au plus après la fin de l'accès | Prévu |
| PR-08 | Mesurer l'usage pour valider le produit | MJ : compteurs et dates, sans contenu. Joueurs et invités : le fait qu'un document partagé a été ouvert, sans dire par qui | À valider | 12 mois au plus, à valider | Prévu |
| PR-09 | Recontacter un MJ volontaire | Aucune donnée | — | — | Non prévu : l'application ne demande aucune adresse de contact |
| PR-10 | Héberger ce que le MJ écrit sur d'autres personnes | Personnes décrites : texte libre | Haversack serait sous-traitant du MJ, à valider | Vie de l'espace | Prévu |
| PR-11 | Détecter et comprendre les attaques sur les comptes | Titulaire ou visiteur : identifiant du compte, adresse IP, navigateur, heure | Intérêt légitime, à valider | 90 jours, même après la suppression du compte | Fait |
| PR-12 | Enregistrer le contenu de la personne | MJ et joueurs : espaces, documents, sessions, fichiers, trace des imports | Exécution du contrat, à valider | Vie du compte ou de l'espace ; 30 jours en corbeille | Fichiers, espaces, titres et texte des documents faits (le texte par l'API seule), le reste prévu |
| PR-13 | Répondre aux demandes de droits | Demandeur : message, nom, espace, dates | Obligation légale, à valider | À décider | Prévu, [procédure](procedure-droits-invites.md) |
| PR-14 | Prévenir les membres actifs d'un espace effacé avec le compte de son propriétaire (R-SPA-45) | Membre : adresse e-mail, langue | À valider | Le temps de l'envoi | Prévu |
| PR-15 | Prévenir, puis effacer un compte resté 24 mois sans connexion | Titulaire : adresse e-mail, langue, date de la dernière connexion | À valider | 30 jours après l'e-mail, sauf connexion. À valider | Prévu |
| PR-16 | Mener les entretiens et suivre la cohorte pilote, hors de l'application ([plan](../../../../conception/decouverte/plan-de-recrutement.md#les-données-des-personnes)) | MJ et joueurs interrogés : prénom ou pseudonyme, moyen de contact, profil, voix avec leur accord, compte rendu | À valider | Voix : jusqu'au compte rendu. Contact : fin de l'essai, ou demande de la personne. Compte rendu : à décider | Prévu, aucun entretien mené |

Précisions :

- **PR-05.** L'e-mail part avant la suppression, car l'adresse disparaît avec le compte. Aucune adresse n'est
  gardée après.
- **PR-08.** H3 et H4 se mesurent en ligne, au moment du partage : seul un total est nécessaire, sans identité.
  En mode local, les compteurs restent dans le navigateur et ne partent qu'avec une migration confirmée. Ils
  arrivent alors avec un compte : les dire « anonymes » suppose de ne jamais les relier à lui. À décider quand
  la feature `usage`, qui les recevra, sera conçue.
- **PR-10.** Le contenu est libre. Il peut contenir des données sensibles que Haversack ne cherche pas et ne
  lit pas.
- **PR-11.** Ce journal ne contient jamais d'adresse e-mail
  ([journal de sécurité](../../../features/comptes.md#le-journal-de-sécurité)).
- **Mode local.** Les données restent sur l'appareil et Haversack n'y a pas accès. Aucun traitement n'est
  inscrit pour elles ; à valider.

## Destinataires

| Destinataire | Ce qu'il reçoit | État |
|---|---|---|
| Autres membres et invités d'un espace | Nom d'affichage, contenu partagé | Prévu |
| Google, si la personne choisit cette connexion | Le fait qu'elle se connecte à Haversack | À régler |
| Hébergeur, base de données et fichiers | Toutes les données en ligne | OVH à l'ouverture, contrat à signer. Avant, un serveur du porteur du projet |
| Service d'envoi d'e-mails | Adresse, contenu du message | À compléter |

## Transferts hors de l'Union européenne

À compléter quand la région de la machine d'OVH et le service d'e-mails seront choisis. La connexion Google est à examiner.

## Mesures de sécurité

Elles sont dans [Sécurité](../securite.md), avec ce qui est fait et ce qui est prévu.

## Points ouverts

- Valider la base légale de chaque ligne.
- Valider les durées de PR-08 et de PR-15, et fixer celle de PR-13 et des comptes rendus de PR-16.
- Qualifier le rôle de Haversack pour PR-10.
- Confirmer l'âge minimal de 16 ans pour PR-01 et PR-06.

Les questions au juriste sont réunies dans
[Validation juridique avant l'ouverture](cadrage-validation-pre-lancement-eu.md).
