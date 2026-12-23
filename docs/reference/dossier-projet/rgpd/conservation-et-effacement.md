---
type: reference
title: Conservation et effacement
description: Combien de temps chaque donnée personnelle est gardée, ce qui se passe à la suppression d'un compte, et comment les droits s'exercent.
---

# Conservation et effacement

**Conformité conçue, non certifiée.** Les choix suivent une lecture du RGPD faite pendant la conception. Un
juriste doit les valider avant l'ouverture au public.

## Durées

| Donnée | Durée | Ce qui l'efface | État |
|---|---|---|---|
| Inscription non confirmée | Code valable 15 minutes, inscription 1 heure, effacée environ un jour après le dernier code | Tâche de fond | Fait |
| Compte et moyens de connexion | Vie du compte | Suppression du compte | Fait |
| Compte inactif | 24 mois sans connexion, un e-mail, puis 30 jours. Se connecter annule l'effacement. Durée à valider | Tâche de fond | Prévu |
| Compte Google resté sans nom ni attestation d'âge | 7 jours | Tâche de fond | Prévu |
| Nom d'affichage | Vie du compte | Suppression du compte | Prévu |
| Session de jeu : titre, résumé, dates | Vie de son espace, sans durée propre | Effacement de l'espace | Prévu |
| Espace ou document en corbeille, dont l'original d'un document rangé dans une campagne (R-LIB-37) | 30 jours | Tâche de fond | Prévu |
| Image d'un document, et sa version réduite, faite sur le serveur | Vie du document, corbeille comprise | Effacement définitif du document, de l'espace ou du compte | Prévu |
| Fichier que plus aucun document ne cite | 24 heures | Tâche de fond | Prévu |
| Espaces d'un compte supprimé, leurs dossiers et leurs documents | Aucune attente | Suppression du compte, corbeille comprise | Fait |
| Réponse gardée contre les doublons, qui peut redire un nom ou une description | 24 heures (`Idempotency:Retention`), aucune attente à la suppression du compte | Tâche de fond, ou suppression du compte | Fait |
| Trace d'un import : identifiants, empreinte et date | Vie du compte, même si l'espace est effacé avant | Suppression du compte | Prévu |
| Nom d'un invité | Usage jusqu'à la fin de l'accès, effacé 90 jours après au plus | Tâche de fond | Prévu |
| Journaux techniques d'un invité | 30 jours au plus après la fin de l'accès | Tâche de fond | Prévu |
| Journal de sécurité | 90 jours, réglable | Tâche de fond | Fait |
| Sauvegardes | 30 jours | Rotation | Prévu |
| Mesures d'usage | 12 mois au plus, le temps de juger les hypothèses. À valider | Tâche de fond | Prévu |
| Données du mode local | La personne décide | Elle-même, son navigateur, ou une migration confirmée | Prévu |
| Saisie en attente de réseau, avec un compte | Jusqu'à l'envoi ou la déconnexion, sur l'appareil | L'envoi au retour du réseau, ou la personne qui se déconnecte après un avertissement | Prévu |

**Session jamais terminée.** Les durées d'un invité partent de la fin de son accès, donc de la clôture de la
session. Une session oubliée se termine d'elle-même 24 heures après la dernière action du MJ
([R-SES-32](../../../features/sessions/regles.md)) : ces durées commencent donc toujours.

**Sauvegardes.** Le socle n'en fait aucune. Elles seront gardées 30 jours. Une donnée effacée peut donc
rester dans une sauvegarde pendant ce temps. Après une restauration, les effacements faits depuis la
sauvegarde doivent être rejoués : la procédure est à écrire.

**Journaux ordinaires.** Ils ne contiennent ni adresse e-mail, ni adresse IP, ni contenu de requête
([journal des requêtes](../../../architecture/pipeline-des-requetes.md#log-des-requêtes)). Aucun journal ne doit
relier un compte à son adresse. Leur durée se fixe au déploiement.

## Supprimer son compte

La suppression est immédiate et définitive. Les règles sont dans
[la feature comptes](../../../features/comptes/regles.md#suppression-du-compte), le détail de chaque feature
dans [son domaine](../../../features/comptes/domaine.md#ce-que-chaque-feature-fait).

| Donnée | Sort | Raison |
|---|---|---|
| Compte, sessions, nom, fichiers | Supprimés | Plus aucun but |
| Réponses gardées contre les doublons | Supprimées | Elles redisent ce que la personne a écrit |
| Espace personnel | Supprimé | Personne d'autre n'y a accès |
| Espaces partagés dont la personne est propriétaire | Supprimés | Le contenu appartient à l'espace, et l'espace à son propriétaire |
| Après le MVP, documents `PLAYER_PRIVATE` écrits par la personne | Supprimés partout | Elle seule les lisait |
| Après le MVP, contributions `PUBLIC` et `GM_ONLY` dans les espaces des autres | Gardées, auteur affiché « Compte supprimé » | Intérêt légitime des autres membres, à valider |
| Journal de sécurité | Gardé jusqu'à 90 jours, sans adresse e-mail | Enquête en cas d'attaque |

- L'écran demande d'abord de régler les espaces qui ont d'autres membres. Le serveur ne bloque pas : la
  suppression est un droit. Les membres actifs reçoivent un e-mail qui nomme l'espace, pas la personne (R-SPA-45).
- Chaque feature efface à l'annonce de la suppression. Un balayage régulier rattrape une annonce perdue. Un
  court délai est donc possible.
- L'écran dit qu'une copie peut rester 30 jours dans les sauvegardes, et renvoie à la politique de confidentialité.
  Texte à valider par le juriste.
- Un texte gardé peut encore désigner son auteur par son contenu. Effacer le nom ne suffit pas toujours à
  rendre un texte anonyme.

## Ce qui est gardé malgré une demande

Au MVP, personne n'écrit dans l'espace d'un autre : la question se pose quand les notes des joueurs ou le rôle
de co-MJ arrivent. Les contributions partagées restent alors pour que les autres membres gardent une campagne complète. Cette position
s'appuie sur l'intérêt légitime. Le juriste doit peser :

- le besoin des autres membres ;
- ce que la personne pouvait attendre en écrivant dans l'espace d'un autre ;
- le risque qu'un texte la désigne encore.

Si l'équilibre n'est pas retenu, il faudra offrir l'effacement de ces textes à la demande.

## Les droits

| Droit | Titulaire d'un compte | Invité |
|---|---|---|
| Information (art. 13) | Politique de confidentialité, et rappel à l'inscription | À côté du champ de nom ([règles](../../../features/espaces/regles.md#données-personnelles-des-invités)) |
| Accès (art. 15) | Ses pages et l'export de ses espaces ; le reste sur demande | [Procédure](procedure-droits-invites.md) |
| Rectification (art. 16) | Dans l'application | Procédure |
| Effacement (art. 17) | Suppression du compte | Procédure |
| Limitation (art. 18) | Sur demande, à préciser | Sur demande, à préciser |
| Portabilité (art. 20) | L'export couvre un espace. Un export de toutes les données du compte vient après le MVP, à valider | Sans objet pressenti, la base étant l'intérêt légitime |
| Opposition (art. 21) | Sur demande, pour ce qui repose sur l'intérêt légitime | Procédure |

**Délai.** Une réponse est due sous un mois. Une demande complexe permet deux mois de plus, à condition de
prévenir la personne pendant le premier mois, avec la raison (art. 12). La suppression d'un compte est immédiate.

**Confirmation.** Un e-mail confirme la suppression. Il part avant elle, car aucune adresse n'est gardée
ensuite. Si l'envoi échoue, la suppression a lieu quand même.

## Âge

L'âge minimal est de 16 ans. Il est attesté à l'inscription et avant de donner un nom d'invité. Rien ne le
vérifie. C'est un choix de prudence, pas une règle de la loi : l'article 8 fixe un âge (16 ans, 15 en France)
seulement pour un traitement fondé sur le consentement, et les nôtres reposent surtout sur le contrat et
l'intérêt légitime. Avec Google, l'attestation est
sur l'écran du nom. Aucune preuve à part n'est gardée : sans elle, le nom n'est pas enregistré.

## Contenu qui parle d'autres personnes

Un MJ peut écrire sur ses joueurs. Pour ce contenu, Haversack se voit comme sous-traitant du MJ. Cette
position, et son application à l'espace personnel, sont à valider. Le contrat est préparé dans
[le plan de l'accord](plan-de-l-accord-de-sous-traitance.md).

## Points ouverts

- La base légale de chaque traitement et la mise en balance des intérêts.
- La durée d'inactivité d'un compte avant son effacement.
- Les cas où le délai de réponse est prolongé.
- La durée des mesures d'usage.
