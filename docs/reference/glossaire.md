---
type: reference
title: Glossaire
description: Le mot à employer pour chaque notion de Haversack, son sens et son nom dans le code.
---

# Glossaire

Un mot par notion, à employer partout : pages, écrans, issues et code. Le nom dans le code est en anglais,
le reste en français. Les termes anglais ci-dessous fixent le nommage ; tous ne sont pas encore codés.

Cette page fixe les mots, pas les règles. Une règle est dans la feature qui la tient. Si une entrée contredit
un cas d'utilisation, c'est l'entrée qu'on corrige.

## Personnes et rôles

| Terme | Nom dans le code | Sens |
|---|---|---|
| Compte | `User` | Une personne inscrite. Un compte ne porte aucun rôle de jeu : le rôle se définit dans chaque espace. |
| Propriétaire | `OWNER` | Le seul membre qui possède l'espace. Il peut le supprimer et gérer tous ses membres. |
| Co-MJ | `GM` | Un membre qui anime avec le propriétaire, sans pouvoir supprimer l'espace ni gérer les autres co-MJ. Après le MVP ([UC-F08](../../conception/vision/exclusions.md#uc-f08--rôle-gm-co-mj)). |
| MJ, maître du jeu | `OWNER` ou `GM` | Celui ou celle qui anime un espace partagé. Dans un espace personnel, on dit « propriétaire » : il n'y a pas de joueurs. |
| Joueur | `PLAYER` ou `GuestAccess` | Une personne qui joue dans un espace partagé, comme membre ou comme invité. |
| Membre | `SpaceMembership` actif | Un compte qui participe à un espace, avec un rôle. États : en attente (`PENDING`), actif (`ACTIVE`), retiré (`REMOVED`). |
| Invité | `GuestAccess` | Un joueur entré par un lien de session sans être membre, avec ou sans compte. |
| Nom d'affichage | `displayName` | Le nom que voient les autres. Un compte en a un seul, le même dans tous ses espaces ; un invité sans compte saisit le sien en arrivant. |

Une même personne peut être MJ dans un espace et joueur dans un autre.

## Compte et offres

| Terme | Nom dans le code | Sens |
|---|---|---|
| Mode local | — | Utiliser Haversack sans compte. Les données restent dans le navigateur. Ce n'est pas une offre, et il n'a pas de limite. |
| Gratuit | `FREE` | L'offre d'un compte à sa création. |
| Pro | `PRO` | L'offre payante, vendue après le MVP. À l'écran, toujours « Pro » (AR-21) : ni « Premium », ni « Payant ». |
| Migration | — | Copier les espaces du mode local vers le compte, espace par espace ; chaque espace passe en entier ou pas du tout. |
| Confirmation de migration | — | L'écran qui montre les espaces trouvés dans le navigateur et demande une confirmation avant de les importer. Les maquettes et les parcours l'appellent aussi « gate de migration » ou « gate de reconnaissance ». |

Les limites de chaque offre sont dans la [vision](../../conception/vision/vision.md#3-modèle-de-monétisation).

## Espaces

| Terme | Nom dans le code | Sens |
|---|---|---|
| Espace | `Space` | Le conteneur de tout contenu. Il a un seul propriétaire, des dossiers et des documents. |
| Campagne | `CAMPAIGN` | Un espace pour une suite de séances. |
| One-shot | `ONE_SHOT` | Un espace pour une séance unique. Au MVP, il se comporte comme une campagne. |
| Espace personnel | `PERSONAL` | L'espace privé d'une personne. Il naît avec le compte, ou dès le départ en mode local. Il reçoit ce qui est créé hors d'un espace partagé. Il n'a pas d'autre membre que son propriétaire, ni invité, ni session. |
| Espace partagé | `CAMPAIGN` ou `ONE_SHOT` | Un espace qui peut accueillir des joueurs, même s'il n'en a pas encore. Le terme à employer dans une règle. |
| Espace de jeu | — | La même chose, dans un texte courant. Jamais à l'écran (AR-05). |
| Actif, archivé, gelé | `ACTIVE`, `ARCHIVED`, `FROZEN` | Un espace archivé ou gelé se lit sans se modifier. Le propriétaire archive et désarchive ; le gel suit un retour à l'offre gratuite, après le MVP (UC-15). Un espace personnel reste toujours actif. |
| Corbeille | `TRASHED` | L'état d'un espace ou d'un document supprimé, restaurable pendant 30 jours. Il est effacé ensuite. Elle n'existe qu'en ligne : en mode local, supprimer efface aussitôt. |
| Export d'espace | — | Tout un espace dans un format ouvert : un fichier JSON en mode local, un ZIP avec les images pour un espace en ligne. |

À l'écran ([AR-05](interface.md#ar-05--mots-campagne-et-espace-personnel)), on écrit « campagne » et « Espace personnel ».

## Entrer dans un espace

| Terme | Nom dans le code | Sens |
|---|---|---|
| Invitation | `Invitation` | Le lien que le MJ envoie. Le même lien peut servir à plusieurs personnes. |
| Accès invité | `GuestAccess` | L'accès d'une seule personne non membre à une session, créé quand elle ouvre un lien de session. Sans compte, elle donne d'abord son nom. Il prend fin 24 heures après la session. Le MJ peut le révoquer sans toucher aux autres. États : `ACTIVE`, `EXPIRED`, `REVOKED`, `CONVERTED`. |
| Lien de session | `SESSION` | Une invitation à une séance. À qui n'est pas membre, il donne un accès invité. |
| Lien d'espace | `SPACE` | Une invitation à devenir membre, dans la durée. Il demande un compte. |
| Accès converti | `CONVERTED` | L'accès d'un invité qui a choisi « Créer un compte » depuis sa vue : une demande pour devenir membre part au MJ (R-SPA-53). Il garde ses droits d'invité tant que le propriétaire ne l'a pas accepté comme membre. |

## Contenu

| Terme | Nom dans le code | Sens |
|---|---|---|
| PNJ | `NPC` | Un personnage non joueur : tout personnage que le MJ fait vivre. |
| Document | `Document` | L'unité de contenu. Scénario, scène, PNJ, lieu, note : tout est un document. |
| Type de document | `DocumentType` | Ce que le document représente. Il est facultatif et n'impose pas la forme du contenu. |
| Bloc | `DocumentBlock` | Un morceau du contenu d'un document. |
| Lien entre documents | `DocumentLink` | Une référence, ordonnée, d'un document vers un autre. |
| « Référencé par » | — | Les documents qui pointent vers celui-ci. Calculé à la lecture, jamais enregistré. Après le MVP. |
| Tag | `Tag` | Un mot que le MJ pose librement sur un document. Ce n'est ni un type, ni un dossier. |
| Dossier | `Folder` | Range les documents d'un espace. Un document est dans un seul dossier. |
| Dossiers de départ | `StarterFolder` | Personnages, Joueurs, Scénarios et Notes, créés avec un espace partagé. On peut les renommer et les supprimer. |
| Origine d'un dossier | `FolderOrigin` | De quel dossier de départ il s'agit : `CHARACTERS`, `PLAYERS`, `SCENARIOS`, `NOTES` ou `UNSORTED`. Un dossier créé par le MJ n'en a pas. Le renommer n'y change rien. |
| « Non classés » | `UNSORTED` | Le dossier de repli, un par espace. On peut le renommer, pas le supprimer. Vide, il se cache, sauf dans un espace qui n'a pas d'autre dossier. |
| Note de session | `LIVE_NOTE` | Un document rattaché à une session, écrit pendant celle-ci ou juste après. Elle ne s'épingle pas. |
| Note rapide | `NOTE` | Une note ouverte en un geste dans la bibliothèque, avec la date pour titre (R-LIB-07). |
| Création rapide | — | Le panneau de la vue session qui crée un document à la volée (UC-07). Son titre est obligatoire. |
| Révélation | `REVEAL` | Un document préparé pour être dévoilé aux joueurs. Il reste privé jusqu'au partage. |
| Personnage joueur | `PLAYER_CHARACTER` | La fiche d'un personnage : un document comme un autre, que le MJ associe à un joueur. |
| Personnage actif | — | Parmi les personnages d'un joueur, celui que sa vue met en avant. Un choix d'affichage, sans effet sur les droits. |
| Modèle | `isReusable` | Un document dont on peut créer des copies. Au MVP, il sert de modèle à un dossier du même espace, pour les documents créés depuis ce dossier (R-LIB-56). |
| Scénario réutilisable | `isReusable` | Un scénario modèle, dont on lance des copies dans d'autres espaces. Après le MVP (UC-13). |
| Instance | `sourceDocumentId` | Une copie d'un scénario réutilisable. Elle ne suit plus l'original. |
| Bibliothèque personnelle | — | Les scénarios réutilisables de l'espace personnel : une vue, pas un conteneur. |

Les types fournis sont `SCENARIO`, `SCENE`, `NPC`, `LOCATION`, `NOTE`, `PLAYER_CHARACTER`, `LIVE_NOTE` et
`REVEAL`.

## Visibilité

| À l'écran | Nom dans le code | Qui lit le document |
|---|---|---|
| Visible par les joueurs | `PUBLIC` | Les membres de l'espace et les invités |
| Privé MJ | `GM_ONLY` | Le MJ. Seule exception : la fiche d'un personnage, que lit le joueur à qui elle est associée (RB-12-01) ; elle porte alors le repère « lu par son joueur » (R-LIB-51). C'est la valeur de départ. |
| Privé (joueur) | `PLAYER_PRIVATE` | Son auteur seul. Le MJ ne voit ni le document, ni son existence. |

**Partager** un document, c'est le rendre visible par les joueurs. **Épingler**, c'est le garder sous la main
pendant la session : un document épinglé n'est pas partagé pour autant (AR-12).

## Session

| Terme | Nom dans le code | Sens |
|---|---|---|
| Session | `Session` | Une séance de jeu dans un espace partagé. Une seule en cours à la fois par espace. |
| En cours | `LIVE` | La séance se joue. Une session commence dans cet état. |
| Terminée | `CLOSED` | La séance est finie ; le MJ peut encore écrire le résumé et des notes. |
| Archivée | `ARCHIVED` | Lecture seule, définitivement. |
| Documents épinglés | `pinnedDocumentIds` | Les documents gardés sous la main pendant la session. |
| Résumé | `summary` | Le récit que le MJ écrit après la séance. Ce n'est pas une note de session. |
| Vue session | — | L'écran du MJ pour conduire une séance : ses dossiers, les épinglés, les notes, la recherche. |
| Configuration de la vue session | `SessionViewConfig` | Les dossiers que le MJ affiche dans sa vue. Une par espace partagé. |
| Vue joueur | — | Ce que voit un joueur, pendant une session ou en dehors : les documents partagés et sa fiche. Pendant une session, elle se met à jour en direct. |

## Mots à éviter

| On n'écrit pas | On écrit | Pourquoi |
|---|---|---|
| « note privée », « note personnelle » | « privé MJ » ou « privé (joueur) » | Deux niveaux différents sous le même mot |
| « personnelle joueur » | « privé (joueur) » | Forme incomplète |
| « membre permanent » | « membre » | L'autre cas s'appelle « invité » |
| « espace de jeu » à l'écran | « campagne » | AR-05 |
| « cloud » à l'écran | « votre compte » | Vaut pour tout texte affiché |
| « étiquette » d'un document | « tag » | Un mot par chose |
| `ScenarioLibrary` | « bibliothèque personnelle » | Elle n'existe pas comme objet |
| `CAMPAIGN` pour la portée d'une invitation | `SPACE` | `CAMPAIGN` est un type d'espace |
| `isDeleted`, `SoftDelete` | `TRASHED` | La corbeille est un état, pas un drapeau posé sur la ligne |

## Écrire un nom dans la documentation

- `PascalCase` pour un objet : `GuestAccess`.
- Majuscules pour une valeur : `GM_ONLY`.
- Minuscules pour l'identifiant technique d'un type de document : `live_note`.

Ces pages décrivent les notions. Le code suit les conventions de C# et de TypeScript.

## Identifiants

Un identifiant ne change jamais et ne se réutilise pas.

| Forme | Désigne | Où le trouver |
|---|---|---|
| UC-NN | Un cas d'utilisation | La feature, voir [la table](../../conception/README.md#où-trouver-un-identifiant) |
| UC-FNN | Une fonctionnalité écartée ou repoussée | [Exclusions](../../conception/vision/exclusions.md) |
| US-NN-NN, US-UC-NN | Une story ; l'ensemble des stories d'un cas d'utilisation | La feature |
| UJ-UC-NN | Le parcours pas à pas d'un cas d'utilisation | La feature |
| RB-NN-NN | Une règle ; le premier nombre est celui de son cas d'utilisation | La feature qui la tient |
| R-XXX-NN | Une règle qui ne vient pas d'un cas d'utilisation ; XXX est le domaine : ACC, LIB, LOC, SEA, SES ou SPA | Le `regles.md` de la feature |
| CR-UCNN-NN, CR-TRANS-NN | Un cas de recette | La feature |
| NFR-XXX-NN | Une exigence de qualité | [Exigences](exigences.md) |
| AR-NN | Un choix d'interface | [Interface](interface.md) |
| H1 à H5 | Une hypothèse que le MVP met à l'épreuve | [Vision](../../conception/vision/vision.md#23-ce-que-le-mvp-doit-démontrer) |

Une règle dont la source est « Décision de décembre 2026 » n'a pas d'autre source : qui l'a choisie, et pourquoi, est
dans [les décisions](../../conception/decisions-produit.md).
