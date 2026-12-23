---
type: feature
title: "Comptes : règles"
description: Les règles propres à Haversack sur le compte, le nom d'affichage et la suppression, et celles que le template tient déjà.
---

# Comptes : règles

« Tenue par le template » veut dire que le code et ses tests existent. « Tenue par » suivi d'un test dit la même
chose du code de ce projet, et nomme le test. « À coder » veut dire que rien n'existe.

## Inscription et connexion

| Règle | Énoncé | Source | État |
|---|---|---|---|
| R-ACC-01 | Aucun compte n'existe avant la preuve de l'adresse : par le code à huit chiffres, ou par Google. | UC-10 | tenue par le template ([inscription](../comptes.md#inscription-et-confirmation-de-ladresse-e-mail)) |
| R-ACC-02 | Inscription, connexion et réinitialisation ne disent jamais si une adresse a un compte. | UC-10 E1, E2 | tenue par le template ([même page](../comptes.md#inscription-et-confirmation-de-ladresse-e-mail)) |
| R-ACC-03 | L'écran d'inscription demande d'attester avoir 16 ans ou plus. Sans cela, rien n'est envoyé. | [Choix de prudence](../../reference/dossier-projet/rgpd/conservation-et-effacement.md#âge) | à coder |
| R-ACC-15 | Avec Google, la même attestation est demandée sur l'écran du choix du nom : le nom n'est pas enregistré sans elle. Dans les deux cas, aucune autre trace n'est gardée. | Décision de décembre 2026 | à coder |
| R-ACC-04 | Google est le seul fournisseur proposé. Son ajout est un réglage, sans code serveur. | UC-10 | à régler ([`ExternalIdentity`](../../reference/configuration.md#externalidentity)) |
| R-ACC-05 | Après une inscription ou une connexion, la personne arrive là où UC-10 le dit, sans écran de bienvenue. Venue d'un lien d'espace, elle arrive dans cet espace, même avec un compte existant. Venue d'un lien de session ou de la vue joueur, elle revient à cette session ; seul « Créer un compte » depuis la vue joueur envoie une demande au MJ (R-SPA-53, [arrivées](besoin.md#où-lon-arrive)). | UC-10, décision de décembre 2026 | à coder |
| R-ACC-16 | On se déconnecte depuis le profil, puis on revient à l'accueil. | Décision de décembre 2026 | tenue par `src/Web/apps/App/src/app/pages/profile/profile.spec.ts` et par le parcours `src/Web/packages/browser-journeys/journeys/sign-out.spec.ts` |
| R-ACC-18 | Si une saisie n'est pas encore envoyée, l'écran prévient avant de déconnecter. La personne reste, ou part et perd cette saisie. Après son départ, rien de cette saisie ne reste sur l'appareil. | Décision de décembre 2026 | à coder |
| R-ACC-19 | Une connexion dure 30 jours au plus, même utilisée. Inutilisée, elle finit après 14 jours. Ensuite, la personne se connecte de nouveau. | Décision de décembre 2026 | à régler : le template sait borner une connexion, mais ne fixe aucune borne, et ferme une connexion inutilisée après 7 jours |
| R-ACC-23 | Si la connexion prend fin pendant une saisie, l'écran reste et demande de se reconnecter. La saisie est gardée pour le même compte, et effacée si un autre se connecte. | Décision de décembre 2026 | à coder |
| R-ACC-24 | Se déconnecter vaut pour tous les onglets du navigateur. | Décision de décembre 2026 | tenue par `src/Web/apps/App/src/app/core/session/services/signed-in-marker.spec.ts`, `src/Web/apps/App/src/app/core/session/stores/session.store.spec.ts` et par le parcours `src/Web/packages/browser-journeys/journeys/sign-out.spec.ts` |
| R-ACC-17 | Un compte créé avec Google, resté sans nom ni attestation des 16 ans, est supprimé 7 jours après sa création. | Décision de décembre 2026 | à coder |

RB-10-04 et RB-10-09, sur la confirmation avant migration, sont dans la feature mode local.

## Mot de passe

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-10-10 | Un compte créé avec Google n'a pas de mot de passe. Il s'en donne un premier par le lien de réinitialisation, reçu à son adresse prouvée. Google continue de fonctionner. | UC-10, US-10-03 | tenue par le template ([réinitialisation](../comptes.md#réinitialisation-du-mot-de-passe-et-changement-dadresse)) |
| RB-10-12 | Un lien de réinitialisation vaut 15 minutes. Dès qu'un mot de passe est changé, tous les liens déjà envoyés cessent de valoir. | US-10-04 | durée à régler, le reste tenu par le template |
| R-ACC-20 | Un mot de passe fait 12 caractères au moins. Aucune règle ne porte sur sa composition. | Décision de décembre 2026 | à régler : le template demande déjà 12 caractères, mais aussi une minuscule, une majuscule, un chiffre, un signe et 4 caractères différents |
| R-ACC-21 | Un mot de passe est haché par PBKDF2, celui d'ASP.NET Core Identity. Son nombre de tours suit la recommandation de l'OWASP, vérifiée au moment de coder. | Décision de décembre 2026 | PBKDF2 : tenu par le template ; nombre de tours : à régler |

Pour RB-10-12, le template donne une heure par défaut : régler `PasswordReset:TokenLifespan` sur
`00:15:00` ([réglage](../../reference/configuration.md#passwordreset)). Demander un nouveau lien n'annule pas
le précédent, qui expire seul. Un essai refusé, par exemple pour un mot de passe trop court, n'use pas
le lien. Le risque est borné : un lien vit 15 minutes, et le premier changement réussi annule tous les autres.

Pour R-ACC-19, régler `RefreshToken:MaximumSessionLifetimeInDays` sur 30
et `RefreshToken:LifetimeInDays` sur 14 ([réglage](../../reference/configuration.md#refreshtoken)). Pour R-ACC-20, mettre les quatre `PasswordRequire…` à `false` et
`PasswordRequiredUniqueChars` à 1.

Le reste est dans le template : [politique de mot de passe et verrouillage](../../reference/configuration.md#identity),
[preuve d'identité](../authentification.md#réauthentification), [sessions](../authentification.md#sessions).

## Nom d'affichage

La future feature profiles possède ce nom. Le compte du template ne le connaît pas.

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-10-14 | Son titulaire, et lui seul, change son nom quand il veut. | US-10-05 | à coder |
| RB-10-16 | Un compte a un seul nom, le même dans tous ses espaces. Un changement se voit partout dès la lecture suivante. | US-10-05 | à coder |
| R-ACC-06 | Le nom n'est pas vide et fait 100 caractères au plus, espaces de bord retirés. Deux comptes peuvent porter le même. | [Glossaire](../../reference/glossaire.md) | à coder |
| R-ACC-07 | Le nom est demandé après la création du compte. Avec Google, il est prérempli et se corrige. | UC-10 | à coder |
| R-ACC-08 | Aucune feature ne recopie le nom d'un compte : elle le demande à profiles au moment d'afficher. | RB-10-16 | à coder |
| R-ACC-09 | Le nom d'autrui ne se voit que dans un espace partagé avec lui. Seule exception : le nom du MJ se lit sur l'écran d'un lien utilisable, avant tout accès. Un lien inutilisable ne dit rien. Aucune route ne donne le profil d'un autre compte. | [Accès aux espaces](../../architecture/acces-aux-espaces.md), décision de décembre 2026 | à coder |

Une personne qui ferme l'application avant d'avoir choisi son nom le choisit à la connexion suivante, avant tout
autre écran. Les autres ne la voient donc jamais sans nom.

Avec Google, le compte existe avant le nom et l'attestation (R-ACC-15). Si la personne s'arrête là, R-ACC-17 le
supprime.

## Suppression du compte

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-10-17 | Avant la suppression, l'écran liste les espaces de la personne qui ont d'autres membres et demande de les régler. Le serveur ne bloque pas. | UC-10 E4 | à coder |
| RB-10-18 | La suppression est immédiate et définitive. Le compte et ses sessions disparaissent, puis chaque feature supprime ou rend anonymes ses données. | UC-10 A4 | compte et sessions : tenue par le template ([suppression](../comptes.md#supprimer-un-compte)) ; espaces : tenue par `SpaceErasureTests` ; dossiers et documents : tenue par `FolderErasureTests` ; le reste : à coder |
| R-ACC-10 | La personne prouve son identité juste avant : mot de passe, code si elle a armé un second facteur, ou connexion de moins de cinq minutes avec Google. | UC-10 A4 | tenue par le template ([preuve d'identité](../authentification.md#réauthentification)) |
| R-ACC-11 | Un e-mail de confirmation part vers son adresse avant la suppression. Après, l'adresse n'existe plus. Un envoi qui échoue ne retient pas la suppression. | RGPD, article 12 | à coder |
| R-ACC-12 | Dans les espaces des autres, le nom d'un compte supprimé devient « Compte supprimé ». | UC-10 A4 | à coder |
| R-ACC-13 | Chaque feature applique son effacement deux fois : à l'annonce de la suppression, puis par un balayage régulier qui rattrape une annonce perdue. | [ADR 0002](../../decisions/0002-les-evenements-apres-le-commit-sans-outbox.md) | mécanisme tenu par le template, une politique par feature à coder |
| R-ACC-14 | Aucun journal n'associe un compte à son adresse. | RGPD, article 17 | tenue par le template pour [le journal de sécurité](../comptes.md#le-journal-de-sécurité) ; une règle à suivre pour tout nouveau journal |
| R-ACC-22 | Après 24 mois sans connexion, un compte reçoit un e-mail qui annonce sa suppression. Il est supprimé 30 jours plus tard, sauf si la personne se connecte avant. | Décision de décembre 2026 | à coder |

L'écran de suppression dit aussi qu'une copie peut rester 30 jours dans les sauvegardes
([écran](ecrans.md#suppression-de-compte)). Le juriste doit valider ce texte, et les durées de R-ACC-22. Une
suppression de R-ACC-17 ou de R-ACC-22 efface la même chose qu'une suppression demandée (RB-10-18).

Au MVP, personne n'écrit dans l'espace d'un autre : R-ACC-12 n'aura d'effet qu'après.

Ce que chaque feature efface est dans [le domaine](domaine.md#ce-que-chaque-feature-fait). Les durées sont dans
[conservation et effacement](../../reference/dossier-projet/rgpd/conservation-et-effacement.md#durées).
