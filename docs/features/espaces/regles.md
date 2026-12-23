---
type: feature
title: "Espaces : règles"
description: Les règles que la feature espaces devra tenir, sur les espaces, les limites, la corbeille, les membres, les invitations et les invités.
---

# Espaces : règles

`RB-NN-NN` désigne une règle d'un cas d'utilisation, `R-SPA-NN` une règle du domaine. Un identifiant ne change
jamais de sens. Les mots sont ceux du [glossaire](../../reference/glossaire.md). « Tenue par » suivi d'un test veut
dire que le code et ce test existent ; « à coder », que la règle n'est pas tenue. Une règle tenue « en partie » dit ce
qui manque. Ce qui vient après le MVP est dans [le besoin](besoin.md#après-le-mvp).

## Créer un espace

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-02-01 | Le nom est obligatoire. La description et le système de jeu sont facultatifs. | US-02-01 | tenue par `SpaceTests`, `CreateSpaceCommandValidatorTests`, `src/Web/apps/App/src/app/features/spaces/components/space-form/space-form.spec.ts` et par les parcours `src/Web/packages/browser-journeys/journeys/create-space.spec.ts` et `src/Web/packages/browser-journeys/journeys/create-space-refusal.spec.ts` |
| RB-02-02 | L'espace a un seul propriétaire, son créateur, membre avec le rôle `OWNER`. | US-02-01 | à coder : l'espace ne note que son propriétaire, et le membre `OWNER` attend le [ticket T57](https://github.com/Pierre-MarieMarchio/haversack/issues/65) |
| RB-02-04 | Sans système de jeu, l'espace est générique. C'est le cas par défaut ; aucun système n'est proposé d'avance. | US-02-01 | tenue par `SpaceTests` et `src/Web/apps/App/src/app/features/spaces/components/space-form/space-form.spec.ts` |
| RB-02-05 | Un espace créé en mode local est aussi complet qu'un espace en ligne, hors invitation, partage, image et corbeille (R-LOC-33, R-LOC-34). | US-02-01 | à coder |
| RB-02-06 | Un one-shot est un espace de type `ONE_SHOT`. Au MVP, il se comporte comme une campagne. | US-02-02 | tenue par `SpaceTypeNamesTests`, `SpaceFieldTests` et `src/Web/apps/App/src/app/features/spaces/components/space-form/space-form.spec.ts` |
| R-SPA-01 | Le propriétaire ne peut pas être retiré de son espace. | Domaine | à coder |
| RB-10-03 | Un rôle vaut pour un espace. Un compte n'a aucun rôle de jeu : il peut être MJ ici et joueur ailleurs. | UC-02, UC-10 | à coder |
| R-SPA-03 | Le contenu appartient à l'espace, pas à la personne qui l'a écrit. Seule exception : un document `PLAYER_PRIVATE`, qui suit son auteur. | Domaine | en partie : un document porte son espace, et son accès vient de l'espace (`CreateDocumentTests`, `GetDocumentTests`, `DocumentFieldTests`) ; l'exception `PLAYER_PRIVATE` est à coder |
| R-SPA-46 | Les espaces se trient par dernière modification de l'espace, la plus récente d'abord. Compte ce qui change l'espace lui-même : nom, description, système de jeu, archivage et désarchivage. Écrire un document ne change pas cette date. | Décision de décembre 2026 | en partie : la liste trie sur la dernière modification de l'espace, sinon sur sa création (`SpaceListTests`, `SpaceSortMapTests`, `SpaceRecordConfigurationTests` et le parcours `src/Web/packages/browser-journeys/journeys/space-list.spec.ts`) ; créer un document ne change pas cette date (`DocumentFieldTests`), enregistrer son contenu non plus (`DocumentContentSaveTests`) ; la modification, l'archivage et le désarchivage sont à coder, comme les autres écritures d'un document, qui ne devront pas la changer, et la date de tri propre à l'espace, avant le premier membre ([ticket T57](https://github.com/Pierre-MarieMarchio/haversack/issues/65)) |
| R-SPA-48 | Le propriétaire d'un espace partagé modifie son nom, sa description et son système de jeu, dans ses paramètres. Le nom reste obligatoire (RB-02-01). Un espace archivé le refuse (R-SPA-10). | Décision de décembre 2026 | à coder |
| R-SPA-56 | Le nom d'un espace fait 100 caractères au plus, son système de jeu 100, sa description 1 000. Au-delà, l'enregistrement est refusé, en mode local aussi : l'espace serait sinon refusé à la migration. | Décision de décembre 2026 | en partie, à la création en ligne : `SpaceTests`, `CreateSpaceCommandValidatorTests`, `src/Web/apps/App/src/app/features/spaces/components/space-form/space-form.spec.ts` et le parcours `src/Web/packages/browser-journeys/journeys/create-space-refusal.spec.ts` ; la modification et le mode local sont à coder |

Les dossiers créés avec l'espace (RB-02-03, RB-02-20) sont tenus par la feature bibliothèque.

## Espace personnel

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-02-18 | L'espace `PERSONAL` existe dès que le compte ouvre ses espaces, sans action de la personne. En mode local, il existe dès le départ. | US-02-00 | à coder |
| R-SPA-05 | Un compte a toujours un espace personnel, et un seul. Il est créé à la naissance du compte ; s'il manque, il l'est à la première ouverture des espaces. | Décision de décembre 2026 | à coder |
| R-SPA-06 | Un espace personnel n'a qu'un membre, son propriétaire. Il refuse tout autre membre, toute invitation, tout invité et toute session. | Domaine | à coder |
| R-SPA-07 | Un espace personnel est toujours `ACTIVE`. On ne peut ni l'archiver, ni le supprimer ; il disparaît avec le compte. | Domaine | à coder |

## Limites de l'offre gratuite

Les valeurs font foi dans la [vision](../../../conception/vision/vision.md#3-modèle-de-monétisation). Ces
limites ne valent que pour les espaces en ligne.

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-02-10 | Un compte gratuit a au plus 3 espaces partagés actifs. Le serveur le vérifie. | US-02-03 | tenue par `SpaceLimitPolicyTests`, `SpacesOptionsTests`, `CreateSpaceTests`, `SpaceLimitTests` et le parcours `src/Web/packages/browser-journeys/journeys/space-limit.spec.ts` |
| RB-02-12 | À la limite, « Nouvelle campagne » reste actif : il dit que la limite de 3 est atteinte et présente l'offre Pro. Le mode local n'est jamais bloqué. | US-02-03 | en partie : « Nouvelle campagne » reste actif et dit que la limite est atteinte, sans ouvrir le formulaire, et un formulaire déjà ouvert le dit au refus (`src/Web/apps/App/src/app/pages/home/home.spec.ts`, `src/Web/apps/App/src/app/pages/new-space/new-space.spec.ts` et le parcours `src/Web/packages/browser-journeys/journeys/space-limit.spec.ts`) ; la présentation de l'offre Pro et le mode local sont à coder |
| RB-02-13 | Un espace archivé ne compte pas. Un espace en corbeille non plus. | US-02-03 | à coder |
| RB-02-19 | L'espace personnel ne compte jamais, quelle que soit l'offre. | US-02-00 | à coder |
| RB-02-23 | Désarchiver est refusé si l'espace redevenu actif dépasse la limite. Sinon, archiver, créer puis désarchiver suffirait à la contourner. | UC-02 | à coder |
| R-SPA-08 | Tout geste qui rend un espace actif passe le même contrôle : créer, désarchiver, restaurer, importer depuis le mode local. Deux demandes simultanées ne peuvent pas passer ensemble. | Domaine | en partie : la création passe le contrôle, deux demandes simultanées comprises (`CreateSpaceTests`, `SpaceLimitTests`) ; désarchiver, restaurer et importer sont à coder |
| RB-09-21 | Sur un compte gratuit, une session a au plus 6 joueurs ayant un accès, membres et invités confondus. Le septième est refusé au moment où il demande son accès. | US-09-01 | à coder |
| R-SPA-42 | Un compte gratuit garde au plus 500 Mo de fichiers déposés, tous ses espaces compris, corbeille comprise. Le texte des documents ne compte pas. Au-delà, un nouveau fichier est refusé ; rien n'est supprimé. Effacer définitivement un document, un espace ou un compte libère la place de ses images. | Décision de décembre 2026 | à coder |
| R-SPA-09 | Pour RB-09-21, le MJ ne compte pas. Une personne compte une fois, même si elle passe d'invitée à membre. Un accès expiré, révoqué ou retiré ne compte plus. On compte les accès, pas les personnes connectées. | Domaine | à coder |

- Un membre a accès à toutes les sessions : il compte donc dans chacune. Accepter un membre vérifie la
  session la plus remplie.
- Le joueur refusé voit « Ce lien n'est pas utilisable » (RB-09-08). Le MJ voit que la limite est atteinte,
  et présente de même l'offre Pro.
- Pour R-SPA-42, le template borne déjà les fichiers, mais par catégorie ([Fichiers](../fichiers.md#quotas)) : le
  total par compte est à ajouter ([où et comment](../bibliotheque/domaine.md#ports)).

## Archiver

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-02-08 | Archiver est un geste du propriétaire, jamais automatique, pour une campagne comme pour un one-shot. | US-02-02 | à coder |
| RB-02-09 | Archiver ne supprime rien. | US-02-02 | à coder |
| RB-02-21 | Un espace ne s'archive pas tant qu'une session y est `LIVE` : ses notes ne pourraient plus s'écrire. Il faut d'abord clore la session. | UC-02 | à coder |
| RB-02-22 | Seul le propriétaire désarchive, à tout moment. Il retrouve l'espace tel qu'il était. | UC-02 | à coder |
| R-SPA-10 | Un espace archivé se lit, mais ne se modifie pas, pour le MJ comme pour les joueurs. Le propriétaire seul peut encore le désarchiver, le mettre en corbeille, retirer un membre, refuser une demande `PENDING`, et révoquer un lien ou un accès invité. Rien ne s'y ajoute : accepter une demande est refusé. Si un invité crée son compte depuis la vue joueur alors que l'espace est archivé, son accès est relié à ce compte, mais aucune demande n'est créée ; l'écran le lui dit. | Décision de décembre 2026 | à coder |

Une session oubliée ne bloque pas longtemps l'archivage ni la suppression : elle se termine d'elle-même
(R-SES-32, [sessions](../sessions/regles.md)).

## Supprimer et restaurer

| Règle | Énoncé | Source | État |
|---|---|---|---|
| R-SPA-11 | Seul le propriétaire supprime un espace partagé. L'espace passe en corbeille (`TRASHED`) pendant 30 jours. | Domaine, décision de décembre 2026 | à coder |
| R-SPA-40 | Un espace ne se supprime pas tant qu'une session y est `LIVE` : il faut d'abord la terminer. La suppression du compte, elle, n'attend pas. | Décision de décembre 2026 | à coder |
| R-SPA-12 | Un espace en corbeille est introuvable pour tous, ses liens compris. Seul son propriétaire le voit, dans la restauration. | Domaine | à coder |
| R-SPA-13 | Seul le propriétaire restaure l'espace, pendant 30 jours. L'espace reprend l'état qu'il avait, actif ou archivé ; s'il redevient actif, la limite s'applique (R-SPA-08). | Domaine | à coder |
| R-SPA-14 | Après 30 jours, l'espace et tout son contenu sont effacés : documents et leurs images, dossiers, sessions, membres, invitations, accès invités. Tout part en une fois, ou rien ; le contenu des fichiers image suit ([Fichiers](../fichiers.md#passages-de-fond)). Relancer l'effacement est sans risque. | Domaine | à coder |
| R-SPA-15 | Dès que l'effacement a eu lieu, la restauration n'est plus possible. Entre les deux, un seul gagne. | Domaine | à coder |
| R-SPA-16 | Aucun e-mail n'annonce la mise en corbeille. L'écran la confirme et donne la date d'effacement. | Domaine | à coder |
| R-SPA-17 | Quand un compte est supprimé, ses espaces sont effacés avec lui, personnels et partagés, images et corbeille comprises, sans attendre 30 jours. | Décision de décembre 2026 | en partie : les espaces du compte s'effacent avec lui sans délai, dossiers, documents et réponses rejouables compris (`SpaceErasureTests`, `FolderErasureTests`, `DeleteSpaceOnAccountDeletedConsumerTests`) ; l'espace personnel, les images et la corbeille sont à coder |
| R-SPA-45 | Quand un espace partagé est effacé avec le compte de son propriétaire, chaque autre membre actif reçoit un e-mail. Il nomme l'espace et dit qu'il a été effacé avec ce compte, sans donner de nom. Un espace déjà en corbeille n'en envoie pas. Un envoi qui échoue ne retient pas l'effacement. | Décision de décembre 2026 | à coder |
| R-SPA-18 | Quand un compte est supprimé, ses appartenances et ses accès invités dans les espaces des autres sont effacés. Les personnages restent et peuvent être associés à quelqu'un d'autre. | UC-10 | à coder |

L'écran de suppression de compte demande de régler d'abord les espaces qui ont des membres (RB-10-17), mais le
serveur ne bloque pas. La suppression du compte elle-même suit
[Comptes](../comptes.md#supprimer-un-compte).

## Inviter

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-11-01 | Seul l'`OWNER` d'un espace partagé crée une invitation. | US-11-01 | à coder |
| RB-11-02 | Un lien peut avoir une date d'expiration, un nombre maximal d'utilisations, les deux ou aucun. Sans nombre, les utilisations sont illimitées. | US-11-01 | à coder |
| RB-11-03 | Un lien d'espace valide donne l'accès tout de suite : l'envoyer vaut accord du MJ. | US-11-01 | à coder |
| RB-11-04 | Haversack n'envoie pas le lien. Le MJ le partage par le moyen de son choix. | US-11-01 | à coder |
| RB-11-05 | Un lien dont la date est passée ou dont les utilisations sont épuisées est `EXPIRED`. Il ne donne plus d'accès. | US-11-01 | à coder |
| R-SPA-39 | Un lien de session ne donne plus d'accès 24 heures après la clôture. Entre la clôture et cette échéance, il donne encore un accès, qui finit à la même heure que les autres. | RB-09-01 | à coder |
| RB-11-06 | Un joueur déjà membre, connecté, qui ouvre un lien d'espace rejoint l'espace, sans doublon ni utilisation comptée, même si le lien est expiré, épuisé ou révoqué, ou l'espace archivé : son accès se vérifie avant l'état du lien. Un lien mal formé, ou celui d'un espace en corbeille, refuse toujours. Le MJ voit ce joueur dans la liste des membres. | US-11-01, décision de décembre 2026 | à coder |
| RB-11-07 | Seul l'`OWNER` révoque une invitation. | US-11-02 | à coder |
| RB-11-08 | Une invitation révoquée passe à `REVOKED` et ne donne plus d'accès, dès cet instant. | US-11-02 | à coder |
| RB-11-09 | À qui n'a pas déjà un accès valide (RB-11-06, RB-09-03), le lien révoqué ou celui d'un espace archivé affiche « Ce lien n'est pas utilisable ». Celui d'un espace en corbeille l'affiche à tous. Rien n'est dit de l'espace. Le lien d'un espace archivé redevient utilisable au désarchivage, s'il n'est ni expiré ni révoqué. | US-11-02, UC-02 | à coder |
| RB-11-10 | Une invitation expirée ou révoquée ne se réactive pas. Il faut en créer une autre. | US-11-02 | à coder |
| RB-09-05 | Il faut un compte pour créer un lien. | US-09-01 | à coder |
| RB-09-08 | À qui n'a pas déjà un accès valide (RB-11-06, RB-09-03), un lien expiré, révoqué, invalide, mal formé, d'un espace archivé ou en corbeille, ou d'une table complète donne la même réponse : rien ne dit si le lien ou l'espace a existé. Pour une table complète, l'écran du lien a déjà montré le nom de l'espace et celui du MJ (R-SPA-49) ; le refus garde le même message et n'ajoute rien. | US-09-02, décision de décembre 2026 | à coder |
| RB-09-09 | Ce message est sobre et invite à contacter le MJ. | US-09-02 | à coder |
| RB-09-10 | Sans date ni nombre d'utilisations, un lien d'espace vaut jusqu'à sa révocation. | US-09-03 | à coder |
| R-SPA-19 | Le jeton d'un lien est unique et impossible à deviner : un UUID v4 tiré d'un générateur cryptographique. Un UUID v7, qui commence par une date, est exclu. Le jeton ne change pas et n'est écrit dans aucun journal. | Domaine | à coder |
| R-SPA-47 | Quand un lien est refusé, la vraie cause (lien expiré, épuisé, révoqué ou mal formé, session terminée depuis plus de 24 heures, espace archivé ou en corbeille, table complète, membre retiré, compte révoqué de la session) va dans les journaux, avec l'identifiant de l'invitation s'il existe, jamais le jeton (R-SPA-19). La réponse au joueur reste la même (RB-09-08). | US-09-02 | à coder |
| R-SPA-49 | L'écran d'un lien utilisable montre le nom de l'espace et celui du MJ, avant la saisie du nom. Il ne montre jamais le nom de la session. C'est le même écran pour un lien d'espace et un lien de session. | Décision de décembre 2026 | à coder |
| R-SPA-20 | Une adresse ouvre au plus 60 liens par minute, contre les essais en série. C'est une valeur de départ, réglable : une table entière ouvre souvent le lien depuis la même adresse. | Domaine, décision de décembre 2026 | à coder |
| R-SPA-21 | Une invitation `SESSION` vise une seule session, de cet espace. Une invitation `SPACE` n'en vise aucune. | Domaine | à coder |
| R-SPA-22 | Une invitation ne porte aucun rôle. Elle fait toujours entrer un `PLAYER`. | Domaine | à coder |
| R-SPA-43 | Un lien de session ne porte pas de personnage : toute la table partage le même. Le MJ associe le personnage à l'arrivée de l'invité. | Décision de décembre 2026 | à coder |
| R-SPA-23 | Révoquer un lien ne retire pas les accès qu'il a déjà donnés. Retirer un accès ne ferme pas le lien. | US-11-02, domaine | à coder |
| R-SPA-55 | La gestion des membres liste tous les liens actifs de l'espace, d'espace comme de session, chacun avec « Copier » et « Révoquer ». Les paramètres montrent le lien d'espace actif le plus récent et renvoient à cette liste. | Décision de décembre 2026 | à coder |

## Gérer les membres

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-09-11 | Un accès durable à un espace demande un compte. | US-09-03 | à coder |
| RB-09-12 | Sans compte, le lien d'espace mène à l'inscription. Le compte ouvert, la personne devient membre de cet espace. | US-09-03 | à coder |
| RB-09-13 | Un membre lit l'historique des sessions et les documents `PUBLIC`. Il ne lit pas les dossiers (AR-03). | US-09-03 | à coder |
| R-SPA-54 | De l'espace lui-même, un joueur membre ou un invité reçoit le nom et le type. Il ne reçoit jamais la description ni le système de jeu, que le MJ peut croire privés. | Décision de décembre 2026 | à coder |
| RB-11-11 | Seul l'`OWNER` retire un membre. | US-11-03 | à coder |
| RB-11-12 | Un membre retiré passe à `REMOVED` et perd l'accès tout de suite, y compris l'accès invité relié à son compte dans cet espace. | Décision de décembre 2026 | à coder |
| RB-11-13 | Le retrait ne supprime aucune donnée de l'espace. | US-11-03 | à coder |
| RB-11-14 | Un membre retiré peut être réinvité, avec un nouveau lien. | US-11-03 | à coder |
| RB-11-15 | Son personnage reste dans l'espace et peut être associé à quelqu'un d'autre. | US-11-03 | à coder |
| R-SPA-24 | Un compte a une seule appartenance par espace. Réinvité, il garde la même : `REMOVED`, puis `PENDING`, puis `ACTIVE`. | Domaine, US-11-03 | à coder |
| R-SPA-25 | Un membre retiré ne revient pas par un lien créé avant son retrait, même encore actif, que ce soit un lien d'espace ou de session. Un invité refusé comme membre n'est pas un membre retiré (R-SPA-51). | Décision de décembre 2026 | à coder |

## Associer un personnage

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-11-16 | Seul l'`OWNER` associe ou dissocie un joueur et un personnage. | US-11-04 | à coder |
| RB-11-17 | Un membre a zéro, un ou plusieurs personnages. | US-11-04 | à coder |
| RB-11-18 | Un personnage n'est associé qu'à un joueur à la fois. Un membre `PENDING` le réserve déjà, jusqu'à ce qu'il soit accepté ou retiré. | US-11-04 | à coder |
| RB-11-19 | L'association donne au joueur la lecture de la fiche, même `GM_ONLY` (RB-12-01). Faite pendant `PENDING`, elle prend effet à l'activation. | US-11-04 | à coder |
| RB-11-20 | Un invité associé à un personnage déjà joué en lit la fiche, jamais les documents privés du joueur précédent. | US-11-04 | à coder |
| RB-11-21 | Dissocier ne supprime pas le personnage. | US-11-04 | à coder |
| R-SPA-26 | Un personnage est un document de type `PLAYER_CHARACTER` du même espace. C'est vérifié au moment de l'association. S'il change de type ensuite, l'association ne donne plus rien à lire ; s'il est effacé, elle disparaît. | Domaine | à coder |
| R-SPA-27 | Un invité a au plus un personnage, et l'exclusivité de RB-11-18 vaut aussi pour lui. La fin de son accès libère le personnage. | US-11-04, domaine | à coder |

## Accès invité

Un invité est une personne sans appartenance à l'espace, avec ou sans compte.

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-09-01 | Un accès invité vaut pendant la session et 24 heures après sa clôture. | US-09-01 | à coder |
| RB-09-02 | Sans compte, il commence quand l'invité donne un nom d'affichage. Ni e-mail, ni mot de passe. | US-09-01 | à coder |
| RB-09-03 | Une personne connectée ne saisit pas de nom. Si elle n'est pas membre, elle reçoit un accès invité relié à son compte. Si elle est membre, elle entre avec ses droits de membre, sans nouvel accès. Qui a déjà un accès valide, membre ou invité, avec ou sans compte, entre avec lui, même si le lien est expiré, épuisé ou révoqué, ou l'espace archivé : l'accès se vérifie avant l'état du lien. Un lien mal formé, ou celui d'un espace en corbeille, refuse toujours. | US-09-01, décision de décembre 2026 | à coder |
| RB-09-04 | Un invité lit ce que lit un joueur membre, dans sa session : documents `PUBLIC` et fiche associée. Il ne lit ni les dossiers, ni l'historique. | US-09-01 | à coder |
| RB-09-06 | Un accès révoqué est coupé tout de suite, canal temps réel compris. | US-09-02 | à coder |
| RB-09-07 | Un accès expiré ne donne plus rien. | US-09-02 | à coder |
| R-SPA-28 | Un accès invité appartient à une seule personne et à une seule session. Le lien se partage, l'accès non : le révoquer ne touche pas les autres invités. | Décision de décembre 2026 | à coder |
| R-SPA-36 | Seul l'`OWNER` révoque un accès invité. | Décision de décembre 2026 | à coder |
| R-SPA-38 | Un compte dont l'accès à une session a été révoqué n'en obtient pas d'autre par un lien de cette session. Sans compte, rien ne permet de reconnaître la personne : au moment de révoquer, l'écran propose donc de révoquer aussi le lien. | RB-09-06 | à coder |
| R-SPA-44 | Un invité sans compte est reconnu par un cookie `HttpOnly` réservé aux invités. Chaque accès a le sien : un navigateur peut donc suivre deux sessions. Le serveur ne garde que l'empreinte du jeton, et décide seul de la fin de l'accès. Il est révocable aussitôt, et accepté seulement sur les routes ouvertes aux invités ([détail](../../architecture/acces-aux-espaces.md#le-cookie-dinvité)). | Décision de décembre 2026 | à coder |
| R-SPA-29 | Deux invités peuvent porter le même nom. C'est l'identifiant de l'accès qui les distingue ; l'écran ajoute un court suffixe. | Domaine | à coder |
| R-SPA-30 | Un espace partagé peut avoir en même temps des membres et des invités. | Domaine | à coder |

Ce que l'invité peut lire est décidé dans
[l'accès aux espaces](../../architecture/acces-aux-espaces.md#qui-accède-à-quoi).

## Devenir membre depuis un accès invité

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-09-15 | L'accès est relié au nouveau compte. La personne garde ses sessions pendant leurs 24 heures, sans rouvrir de lien : une carte au tableau de bord y mène, jusqu'à l'échéance de l'accès. Cette carte vaut pour tout accès invité relié à un compte, nouveau ou existant. | US-09-04, décision de décembre 2026 | à coder |
| R-SPA-50 | L'écran du lien de session offre « Se connecter » et « Créer un compte ». Une fois connectée, la personne revient à la session, et l'accès est relié à son compte (RB-09-03), sans demande au MJ (R-SPA-53). | Décision de décembre 2026 | à coder |
| R-SPA-53 | « Créer un compte », depuis la vue joueur, envoie une demande au MJ : l'accès passe `CONVERTED` et une appartenance `PENDING` naît, que le compte soit neuf ou retrouvé. Se connecter ou s'inscrire depuis l'écran du lien n'en envoie pas : l'accès est `ACTIVE` et relié au compte. Le geste compte, pas l'âge du compte : le client fait deux demandes distinctes au serveur. Un compte déjà membre n'envoie pas de demande. | Décision de décembre 2026 | à coder |
| R-SPA-52 | Une personne n'a qu'un accès par session. Si elle ouvre le lien avec son compte alors que son navigateur porte déjà un accès à cette session, cet accès est relié à son compte, et aucun autre n'est créé. Si son compte a déjà accès à la session, cet accès sert, et celui du navigateur est révoqué. Le personnage de l'accès révoqué passe à l'accès gardé, s'il n'en a pas déjà un ; sinon, il est libéré. Elle compte une fois dans la limite (R-SPA-09). | Décision de décembre 2026 | à coder |
| RB-09-16 | Devenir membre demande l'accord du MJ. Un lien d'espace vaut accord ; sinon, le MJ accepte la demande. Vérifier son adresse ne remplace pas cet accord. | US-09-04 | à coder |
| RB-09-17 | La conversion est définitive. | US-09-04 | à coder |
| R-SPA-31 | Un accès `CONVERTED` garde exactement ses droits d'invité, jamais ceux de `PLAYER`, jusqu'à l'accord du MJ. Son échéance ne change pas : 24 heures après la clôture de la session. Retirer le membre y met fin plus tôt (RB-11-12). | Domaine | à coder |
| R-SPA-41 | Le personnage d'un invité le suit : sa demande `PENDING` le réserve (RB-11-18), puis il l'a en devenant membre. Un refus le libère à la fin de l'accès invité. | Décision de décembre 2026 | à coder |
| R-SPA-37 | Seul l'`OWNER` accepte ou refuse un invité comme membre. | Décision de décembre 2026 | à coder |
| R-SPA-51 | Un invité refusé comme membre garde sa session jusqu'à l'échéance de son accès, et peut rouvrir son lien de session. Le MJ peut révoquer cet accès (R-SPA-36). | Décision de décembre 2026 | à coder |

## Données personnelles des invités

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-09-18 | À la fin de l'accès, expiré ou révoqué, le nom de l'invité n'est plus ni utilisé ni affiché. Il est effacé 90 jours après au plus tard. Ce délai sert seulement à l'exercice de ses droits. | US-09-01 | à coder |
| RB-09-20 | Au moment de saisir son nom, l'invité lit ce qui est conservé (son nom, la partie rejointe, son personnage, et des traces techniques : adresse IP et heures), combien de temps, et ce que deviennent ses données. | US-09-01 | à coder |
| R-SPA-32 | Cette information est à côté du champ, avec un lien vers la politique de confidentialité. Elle nomme le responsable, le but, la base légale (l'intérêt légitime) et la façon d'exercer ses droits. | RGPD, article 13 | à coder |
| R-SPA-33 | L'invité atteste avoir au moins 16 ans au moment de donner son nom. | [Choix de prudence](../../reference/dossier-projet/rgpd/conservation-et-effacement.md#âge) | à coder |
| R-SPA-34 | Les journaux techniques liés à un invité (adresse IP, horodatages) sont effacés 30 jours après la fin de son accès. | RGPD, article 5 | à coder |
| R-SPA-35 | L'effacement à 90 jours ne dépend pas de l'espace. Si l'espace est effacé avant, l'accès part avec lui. | RGPD, article 5 | à coder |

Le nom d'un invité connecté vient de son compte. Il en suit les règles.

À décider : un juriste doit valider le texte d'information, la base légale, l'attestation d'âge et l'adresse de
contact avant l'ouverture au public.
