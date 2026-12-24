---
type: feature
title: "Bibliothèque : règles"
description: Ce que la feature bibliothèque permet, refuse et garantit sur les documents, les dossiers, la visibilité et la corbeille.
---

# Bibliothèque : règles

Une règle `RB-NN-NN` vient d'un cas d'utilisation. Une règle `R-LIB-NN` vient du domaine. « À coder » : la
règle n'est encore tenue par aucun code. « MJ » désigne qui peut écrire dans l'espace : au MVP, son
propriétaire. Qui entre dans un espace se lit dans les [règles des espaces](../espaces/regles.md).

## Document

| Règle | Énoncé | Source | État |
|---|---|---|---|
| R-LIB-01 | Le titre est obligatoire, non vide, de 500 caractères au plus, une fois retirés les espaces du début et de la fin. Un titre sans aucun bloc suffit | UC-04 E1 | en partie : à la création, `DocumentTests`, `CreateDocumentCommandValidatorTests`, `DocumentFieldTests`, et le formulaire (`src/Web/apps/App/src/app/features/library/components/new-document/new-document.spec.ts`, et le parcours `src/Web/packages/browser-journeys/journeys/create-document-refusal.spec.ts`) ; au changement de titre, dans l'API (`DocumentTests`, `RenameDocumentCommandValidatorTests`, `DocumentRenameTests`), et à l'écran, qui n'envoie pas un titre refusé et le dit sous le champ (`src/Web/apps/App/src/app/features/library/rules/title.rules.spec.ts`, `src/Web/apps/App/src/app/features/library/stores/document-writing.store.spec.ts` et `src/Web/apps/App/src/app/pages/document/document.spec.ts`), et dans un navigateur, par le parcours `src/Web/packages/browser-journeys/journeys/rename-document-refusal.spec.ts` |
| R-LIB-44 | Créer un document demande d'abord son titre, dans un petit formulaire ; ensuite, l'éditeur s'ouvre. La note rapide garde son titre généré (R-LIB-07). Un document créé depuis un scénario y est lié, et le MJ reste dans le scénario | Décision de décembre 2026 | en partie : le formulaire demande le titre, puis le document s'ouvre dans l'éditeur (`src/Web/apps/App/src/app/features/library/components/new-document/new-document.spec.ts`, `src/Web/apps/App/src/app/app.folder-routes.spec.ts`, `src/Web/apps/App/src/app/pages/document/document.spec.ts` et le parcours `src/Web/packages/browser-journeys/journeys/create-document.spec.ts`) ; la note rapide et le document créé depuis un scénario sont à coder |
| R-LIB-45 | Un document pèse 1 Mio au plus, images à part, à la saisie comme à l'import. Au-delà, l'enregistrement est refusé et le texte reste à l'écran. À vérifier avec un vrai long scénario | Décision de décembre 2026 | en partie : l'écriture refuse par `413` plus de 1 Mio de contenus de blocs, comptés en octets UTF-8 tels que reçus (`DocumentBlockTests`, `SaveDocumentContentTests`, `DocumentContentSaveTests`), et l'écran donne alors la limite et garde le texte (`src/Web/apps/App/src/app/pages/document/components/document-writing/document-writing.spec.ts` et le parcours `src/Web/packages/browser-journeys/journeys/write-document-refusal.spec.ts`) ; essayé avec le [jeu long](../../reference/dossier-projet/ecoconception/mesures.md#le-jeu-long), fictif, et avec aucun vrai scénario ; l'import est à coder |
| R-LIB-02 | Un document appartient à un seul espace et n'en change pas | Domaine | tenue par `DocumentTests` et `DocumentFieldTests` ; aucune écriture ne change l'espace d'un document |
| R-LIB-37 | Ranger un document de l'espace personnel dans une campagne le copie dans la campagne, en `GM_ONLY`, et met l'original à la corbeille, en un seul enregistrement. Les liens qui sortent de l'espace sont abandonnés. En mode local, sans corbeille, l'original est supprimé | RB-01-19 | à coder |
| R-LIB-03 | Un document est toujours dans exactement un dossier de son espace. Sans choix explicite, c'est « Non classés », sauf pour un scénario (R-LIB-41), une note rapide ou de session (R-LIB-08), un document créé depuis l'éditeur de scénario (RB-03-13, R-LIB-57) et un document créé en session (R-SES-19) | UC-04, UC-05 A4 | en partie, à la création : `DocumentPlacementServiceTests`, `DocumentFieldTests`, `DocumentRecordConfigurationTests` ; les exceptions sont à coder |
| R-LIB-41 | Un scénario créé sans choisir de dossier va dans le premier dossier, dans l'ordre affiché, dont le type par défaut est scénario, ou dans « Non classés » s'il n'y en a pas | UC-03 | à coder |
| RB-04-01 | Un document est créé privé, `GM_ONLY` | US-04-01 | tenue par `DocumentTests` et `DocumentFieldTests` |
| RB-04-03 | Un document peut être déplacé dans n'importe quel dossier de son espace, seul ou avec d'autres | US-04-01 | à coder |
| RB-04-04 | Un document peut rester sans type | US-04-01 | en partie : un document se crée sans type (`DocumentTests`, `DocumentFieldTests`) ; les types sont à coder |
| RB-04-05 | Un document typé garde un corps libre en blocs. Choisir, changer ou retirer le type ne touche pas aux blocs | US-04-01 | à coder |
| R-LIB-04 | Les propriétés n'existent qu'avec un type, et suivent son schéma. Une propriété inconnue ou une valeur hors schéma est refusée | Domaine | à coder |
| R-LIB-05 | Les types fournis ne se modifient pas et ne se suppriment pas | Domaine | à coder |
| R-LIB-59 | Deux documents d'un même espace peuvent avoir le même titre | Décision de décembre 2026 | tenue par `DocumentRecordConfigurationTests`, `DocumentFieldTests` et le parcours `src/Web/packages/browser-journeys/journeys/create-document.spec.ts` |
| R-LIB-62 | Un espace a 2 000 documents au plus, corbeille comprise, et 200 dossiers au plus, en mode local aussi : il serait sinon refusé à la migration. Au-delà, la création est refusée, avec la limite. C'est une protection, pas une limite d'offre | Décision de décembre 2026 | en partie : les 2 000 documents, à la création (`SpaceDocumentLimitPolicyTests`, `DocumentRegistrationServiceTests`, `DocumentLimitTests`), et le refus montré dans l'App par le parcours `src/Web/packages/browser-journeys/journeys/create-document-refusal.spec.ts`, dont la réponse est simulée ; la limite de dossiers et le mode local sont à coder |
| R-LIB-07 | Une note rapide a pour titre la date, posée à l'ouverture et jamais changée seule, et le type note. Une note écrite dans la zone de notes de la vue session reçoit de même un titre tiré de la date. L'interface le pose : le serveur ne voit donc jamais un titre vide | US-04-02, décision de décembre 2026 | à coder |
| R-LIB-08 | Une note rapide ou une note de session va dans le dossier de rôle `NOTES`, ou dans « Non classés » s'il n'existe plus ou n'a jamais existé | US-04-02, UC-06 | à coder |

Les plafonds de R-LIB-62 et R-LIB-63 sont des valeurs de départ, choisies basses : en monter un est simple, en baisser un
bloquerait des gens.

« Note rapide » est le geste de la bibliothèque, sans formulaire. Le panneau de la vue session, qui demande un titre,
s'appelle « création rapide » : c'est UC-07, dans la feature sessions.

Un document créé à la volée pendant une session suit les mêmes règles, avec celles de la feature sessions en
plus. Une note d'une session archivée est figée : c'est R-SES-35, dans les
[règles des sessions](../sessions/regles.md#notes-de-session).

## Tags

| Règle | Énoncé | Source | État |
|---|---|---|---|
| R-LIB-09 | Le MJ pose et retire les tags librement, sans liste imposée. Un document sans tag est complet | US-04-04 | à coder |
| R-LIB-10 | Un tag fait 50 caractères au plus. « PNJ » et « pnj » sont le même tag, enregistré en minuscules | US-04-04 | tenue par le template, `src/Domain/H.Domain/Common/Tagging/Tag.cs` |

Un tag est une valeur portée par le document : il n'a ni portée, ni table de référence.

## Contenu des blocs

| Règle | Énoncé | Source | État |
|---|---|---|---|
| R-LIB-11 | Le contenu d'un bloc est un arbre de nœuds typés, jamais du HTML | Sécurité | tenue, pour les blocs `TEXT`, seuls codés, par `TextBlockPolicyTests` et `DocumentContentSaveTests` : l'écriture refuse ce qui n'est pas un tableau de nœuds |
| R-LIB-12 | Les types de nœuds forment une [liste fermée](domaine.md#blocs), la même pour le serveur et le navigateur. Le serveur refuse un bloc qui contient un nœud ou un attribut inconnu ; il ne le corrige pas | Sécurité | en partie : l'écriture refuse tout nœud, attribut ou propriété hors de la liste d'un bloc `TEXT` (`TextBlockPolicyTests`, `DocumentContentSaveTests`), et l'App reconnaît la même liste (`src/Web/apps/App/src/app/features/library/rules/content.rules.spec.ts`) ; l'éditeur n'écrit que cette liste (`src/Web/apps/App/src/app/features/library/components/document-editor/document-editor.spec.ts`) |
| R-LIB-13 | L'interface construit ses éléments à partir de l'arbre. Elle n'injecte jamais une chaîne comme du HTML : ni script, ni gestionnaire d'événement ne peut passer | Sécurité | tenue, pour les documents : ni l'éditeur au collage ni le composant de lecture n'injectent de HTML (`src/Web/apps/App/src/app/features/library/components/document-editor/document-editor.spec.ts`, `src/Web/apps/App/src/app/features/library/components/document-reader/document-reader.spec.ts`), et le parcours `src/Web/packages/browser-journeys/journeys/paste-document.spec.ts` qu'un collage n'exécute rien |
| R-LIB-14 | Un bloc ne porte pas de visibilité. Ce qui est destiné aux joueurs est un document à part | UC-04 | tenue par `TextBlockPolicyTests` et `DocumentContentSaveTests` : un bloc n'a qu'un type et un contenu, et l'écriture refuse une visibilité dans l'un comme dans l'autre |
| R-LIB-60 | Le texte qui se suit forme un seul bloc. Chaque élément spécial a son bloc, et n'est jamais dans une liste ou un paragraphe. Découper puis recoller un document le rend identique | [Décision 1009](../../decisions/1009-un-editeur-tiptap-decoupe-en-blocs.md) | en partie : une page de texte forme un bloc et se recolle à l'identique (`src/Web/apps/App/src/app/features/library/rules/content.rules.spec.ts`) ; les éléments spéciaux sont à coder |
| R-LIB-61 | Un document qui contient un type de bloc que l'App ne connaît pas s'ouvre en lecture seule, et l'écran propose de recharger | Décision de décembre 2026 | tenue : le serveur rend le format qu'il garde (`DocumentContentTests`), l'App le lit, comme le type de chaque bloc, sans le changer (`src/Web/apps/App/src/app/features/library/online/online-library.spec.ts`) et sait dire qu'elle ne connaît pas un contenu (`src/Web/apps/App/src/app/features/library/rules/content.rules.spec.ts`), et l'écran le montre alors en lecture, sans éditeur ni envoi, et propose de recharger (`src/Web/apps/App/src/app/pages/document/components/document-writing/document-writing.spec.ts` et le parcours `src/Web/packages/browser-journeys/journeys/newer-document.spec.ts`) |
| R-LIB-63 | Un document a 1 000 blocs au plus, et une liste 5 niveaux au plus | Décision de décembre 2026 | en partie : les deux bornes, tenues à l'écriture (`DocumentTests`, `TextBlockPolicyTests`, `DocumentContentSaveTests`) ; l'éditeur ramène une liste à 5 niveaux (`src/Web/apps/App/src/app/features/library/components/document-editor/document-editor.spec.ts` et le parcours `src/Web/packages/browser-journeys/journeys/paste-document.spec.ts`) |
| R-LIB-64 | Un collage garde ce que la liste fermée permet. Le reste devient du texte simple | Décision de décembre 2026 | tenue par l'éditeur (`src/Web/apps/App/src/app/features/library/components/document-editor/document-editor.spec.ts`) ; dans un navigateur, le parcours `src/Web/packages/browser-journeys/journeys/paste-document.spec.ts` |
| R-LIB-47 | La position d'un bloc est sa place dans la liste des blocs du document : deux blocs n'ont donc jamais la même, et la clé de la table le tient | Domaine | tenue par `DocumentBlockRecordConfigurationTests`, `DocumentContentTests` et `DocumentContentSaveTests` |
| R-LIB-48 | Il n'y a conflit que si le même champ, le titre ou le texte, a changé des deux côtés : changés chacun d'un côté, les deux sont gardés. En cas de conflit, rien n'est écrasé sans un choix : « Garder ma version » ou « Prendre la version enregistrée ». La saisie écartée reste affichée jusqu'au choix, pour être copiée | Décision de décembre 2026 | en partie : dans l'API, une version dépassée est refusée par `412`, et rien n'est écrasé (`DocumentContentSaveTests`, `DocumentRenameTests`) ; dans l'App, chaque champ est comparé à part après un refus (`src/Web/apps/App/src/app/features/library/rules/draft.rules.spec.ts`, `src/Web/apps/App/src/app/features/library/stores/document-writing.store.spec.ts`), et le titre comme le texte le disent à l'écran, ce que jouent deux onglets dans les parcours `src/Web/packages/browser-journeys/journeys/rename-document.spec.ts`, `src/Web/packages/browser-journeys/journeys/rename-document-refusal.spec.ts` et `src/Web/packages/browser-journeys/journeys/write-document-refusal.spec.ts` ; le choix entre les deux versions est à coder |
| R-LIB-49 | L'éditeur enregistre deux secondes après la dernière frappe, et quand on quitte le document. Le titre part de même, et aussi quand on sort de son champ | Décision de décembre 2026 | tenue, pour le titre et le texte : l'écran enregistre deux secondes après la dernière frappe (`src/Web/apps/App/src/app/features/library/stores/document-writing.store.spec.ts`), quand le document est quitté, en demandant avant de partir si la saisie ne peut pas l'être (`src/Web/apps/App/src/app/app.document-routes.spec.ts`), quand l'onglet est caché (`src/Web/apps/App/src/app/pages/document/components/document-writing/document-writing.spec.ts`), et le titre quand on sort de son champ (`src/Web/apps/App/src/app/pages/document/document.spec.ts`) ; dans un navigateur, les parcours `src/Web/packages/browser-journeys/journeys/write-document.spec.ts` et `src/Web/packages/browser-journeys/journeys/leave-document.spec.ts` pour le texte, et `src/Web/packages/browser-journeys/journeys/rename-document.spec.ts` pour le titre |
| R-LIB-50 | Si l'onglet se ferme hors ligne avec une saisie non envoyée, le navigateur avertit avant de fermer | Décision de décembre 2026 | à coder |

## Images

| Règle | Énoncé | Source | État |
|---|---|---|---|
| R-LIB-42 | L'image d'un document se lit en passant par ce document. À chaque demande, le serveur vérifie que l'appelant peut lire le document, puis envoie l'image depuis l'adresse de l'application. Retirer le partage coupe donc aussi l'accès à l'image | Décision de décembre 2026 | à coder |
| R-LIB-43 | Effacer définitivement un document, un espace ou un compte efface aussi ses fichiers image, sauf ceux qu'un autre document cite encore : un fichier part avec le dernier document qui le cite. Leur place dans les 500 Mo (R-SPA-42) est alors libérée. En corbeille, une image compte encore | Décision de décembre 2026 | à coder |
| R-LIB-53 | Une image s'envoie par l'API. Pendant l'envoi, le serveur vérifie le droit d'écrire dans l'espace, la taille et le format, lu dans les premiers octets. S'il refuse, la réponse est immédiate et rien n'est gardé. S'il accepte, l'image s'affiche aussitôt, sans état d'attente | Décision de décembre 2026 | à coder |
| R-LIB-54 | Un fichier image que plus aucun document ne cite depuis 24 heures est effacé par un passage régulier. Sa place est alors libérée. Un document en corbeille cite encore ses images | Décision de décembre 2026 | à coder |
| R-LIB-55 | Le serveur fait une version réduite de chaque image. Elle ne compte pas dans les 500 Mo, et s'efface avec l'image | Décision de décembre 2026 | à coder |

## Scénarios et scènes

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-03-01 | Le titre est le seul champ obligatoire d'un scénario. Résumé, contexte et objectif narratif sont facultatifs | US-03-01 | à coder |
| RB-03-02 | Un scénario créé avec un titre seul est valide et utilisable | US-03-01 | à coder |
| RB-03-03 | Les scènes s'affichent dans l'ordre de leurs liens | US-03-02 | à coder |
| RB-03-04 | Retirer une scène d'un scénario supprime le lien, pas la scène | US-03-02 | à coder |
| RB-03-05 | Un scénario peut n'avoir aucune scène | US-03-02 | à coder |
| RB-03-06 | Un scénario libre, sans scène, est valide et utilisable | US-03-03 | à coder |
| RB-03-07 | Ajouter des scènes à un scénario libre ne change pas son contenu | US-03-03 | à coder |
| RB-03-08 | Une scène est privée, `GM_ONLY`, par défaut | US-03-04 | à coder |
| RB-03-09 | Ce qui est destiné aux joueurs est un document à part, lié à la scène, avec sa propre visibilité | US-03-04 | à coder |
| R-LIB-15 | Une révélation est créée `GM_ONLY` et ne devient `PUBLIC` que par un partage explicite | US-03-04 | à coder |
| RB-03-10 | Un scénario a un statut : brouillon, prêt, joué ou archivé. C'est une propriété du type `SCENARIO` | US-03-06 | à coder |
| RB-03-11 | Le statut de départ est « brouillon » | US-03-06 | à coder |
| R-LIB-52 | Un dossier dont le type par défaut est scénario montre le statut de chaque scénario, et sa liste se filtre par statut. Son nom ne compte pas | Décision de décembre 2026 | à coder |
| RB-03-12 | Un document créé depuis l'éditeur est lié aussitôt au scénario ou à la scène en cours | US-03-07 | à coder |
| RB-03-13 | Ce document va dans le premier dossier, dans l'ordre affiché, dont le type par défaut est le sien. Sans dossier de ce type, il va dans celui du document d'où on l'a créé. Exception : une note (R-LIB-57) | US-03-07 | à coder |
| R-LIB-57 | Une note créée depuis un scénario ou une scène va dans le dossier de rôle `NOTES`, comme en session (R-SES-19). Sans lui, elle va dans « Non classés » | Décision de décembre 2026 | à coder |
| R-LIB-16 | « Ajouter une scène » crée toujours une nouvelle scène. Une scène n'est partagée entre plusieurs scénarios que par « lier un document existant » | US-03-02, US-03-05 | à coder |

Le statut « archivé » d'un scénario est un repère du MJ. Il n'empêche aucune écriture, à la différence d'un
espace archivé.

## Liens

| Règle | Énoncé | Source | État |
|---|---|---|---|
| R-LIB-17 | Un lien relie deux documents du même espace, jamais de deux espaces | Domaine | à coder |
| R-LIB-18 | Un document en cite un autre une seule fois, à une place donnée. Il peut citer autant de documents que voulu | US-04-05 | à coder |
| R-LIB-19 | Retirer un lien ne supprime pas le document cité | US-03-05, US-04-05 | à coder |
| R-LIB-20 | Un lien vers un document que l'appelant ne voit pas est absent de la réponse, sans rien qui le signale. Le MJ voit qu'un lien mène à un document en corbeille et peut le restaurer ; un joueur ne voit rien | NFR-CONF-01, décision de décembre 2026 | à coder |

## Dossiers

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-02-03 | Un espace partagé naît avec Personnages, Joueurs, Scénarios, Notes et « Non classés ». Les quatre premiers se renomment et se suppriment | US-02-01 | en partie, à la création : `StarterFolderTests`, `FolderFieldTests` ; renommer et supprimer sont à coder |
| RB-02-20 | Un espace personnel naît avec « Non classés » seul | US-02-00 | à coder |
| RB-05-01 | Le nom d'un dossier est obligatoire et non vide, de 200 caractères au plus | US-05-01 | en partie : `FolderTests` ; la création par le MJ est à coder |
| RB-05-02 | Un dossier appartient à un seul espace | US-05-01 | tenue par `FolderTests` |
| RB-05-03 | Un dossier ne contient pas de dossier | US-05-01 | à coder |
| RB-05-04 | Tous les dossiers se renomment, y compris ceux de départ. Leurs documents ne changent pas | US-05-02 | à coder |
| RB-05-05 | « Non classés » se renomme aussi. Il garde son rôle de repli et reste non supprimable | US-05-02, AR-20 | à coder |
| RB-05-13 | Renommer demande un nom non vide | US-05-02 | à coder |
| RB-05-09 | Supprimer un dossier non vide demande de choisir où vont ses documents : un autre dossier, ou « Non classés ». Ceux de la corbeille et les notes figées (R-SES-35) suivent le même chemin. Aucun document n'est supprimé avec son dossier | US-05-04 | à coder |
| RB-05-10 | Un dossier de départ se supprime comme un autre | US-05-04 | à coder |
| RB-05-11 | « Non classés » ne se supprime pas | US-05-04 | à coder |
| R-LIB-21 | Chaque espace a exactement un « Non classés » | Domaine | tenue, jamais deux : `StarterFolderConcurrencyTests`, `FolderRecordConfigurationTests` ; un espace resté sans dossiers reçoit le sien au passage de maintenance : `FolderRepairPassTests` |
| R-LIB-22 | « Non classés » est masqué quand il est vide. Exception : dans un espace qui n'a pas d'autre dossier, il est toujours affiché | UC-05 A4, AR-16, décision de décembre 2026 | tenue : l'API donne le nombre de documents de chaque dossier (`FolderFieldTests`), et la vue campagne s'en sert (`src/Web/apps/App/src/app/features/library/rules/folder.rules.spec.ts`) |
| R-LIB-23 | Le dossier Notes porte le rôle `NOTES`, fixé à sa création. Le renommer n'y change rien. Supprimé, il n'est pas recréé | UC-05, AR-20 | en partie : `StarterFolderTests`, `StarterFolderServiceTests`, et le rattrapage ne le recrée pas : `FolderRepairPassTests` ; renommer et supprimer sont à coder |
| RB-05-12 | L'ordre des dossiers est enregistré par espace. Un nouveau dossier se place à la fin. « Non classés » ne fait pas partie de cet ordre | US-05-05 | en partie, l'ordre est gardé et lu : `FolderFieldTests` ; ajouter et réordonner sont à coder |
| R-LIB-36 | Seul le MJ lit les dossiers. Un joueur, membre ou invité, ne voit ni leur liste, ni leur nom, ni celui où se trouve un document partagé | [AR-03](../../reference/interface.md#ar-03--surface-joueur-à-part) | tenue par `ListFoldersTests` et `FolderFieldTests` pour la liste des dossiers, par `CreateDocumentTests` et `GetDocumentTests` pour les réponses d'un document, qui donnent son dossier, et par `ListDocumentsTests` et `DocumentListTests` pour les documents d'un dossier : le propriétaire seul les atteint |

## Type et modèle par défaut d'un dossier

| Règle | Énoncé | Source | État |
|---|---|---|---|
| R-LIB-24 | Un dossier peut avoir un type par défaut : il est proposé au MJ, qui reste libre. Au départ : Personnages, PNJ ; Joueurs, personnage joueur ; Scénarios, scénario ; Notes, aucun | UC-05 A6 | à coder |
| RB-05-06 | Un dossier a zéro ou un modèle par défaut | US-05-03 | à coder |
| R-LIB-25 | Seul un document du même espace, marqué comme modèle, peut servir de modèle | UC-05, domaine | à coder |
| R-LIB-26 | Un document créé depuis un dossier qui a un modèle en copie les blocs, le type, les propriétés et les liens. La copie est privée, n'est pas un modèle, et ne suit plus l'original | US-05-03 | à coder |
| R-LIB-56 | Le modèle d'un dossier ne sert qu'à un document créé depuis ce dossier, qui en prend aussi le type, même si le dossier propose un autre type. Il ne sert jamais à une scène, à une révélation, à un document créé depuis un scénario, ni à une note rapide ou de session | Décision de décembre 2026 | à coder |
| RB-05-07 | Changer ou retirer le modèle d'un dossier ne touche pas aux documents déjà présents | US-05-03 | à coder |
| RB-05-08 | Supprimer un modèle, même vers la corbeille, vide le réglage des dossiers qui l'utilisent. Les copies ne changent pas, et le restaurer ne remet pas le réglage | US-05-03 | à coder |

Pourquoi R-LIB-56 : sinon, une scène rangée avec son scénario recevrait le modèle d'un scénario.

## Visibilité et partage

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-06-08 | Le MJ voit tous les documents de l'espace, sauf les `PLAYER_PRIVATE` dont il n'est pas l'auteur | UC-06 | à coder |
| RB-06-09 | Un joueur ne voit que les documents partagés, et l'exception de RB-12-01 | UC-06 | à coder |
| RB-06-25 | Un document `PLAYER_PRIVATE` n'est lisible que par son auteur, quel que soit son type et quel que soit le chemin : lecture, liste, compteur, lien, session ou personnage | UC-06 | à coder |
| RB-12-01 | Le joueur à qui un personnage est associé lit la fiche de ce personnage, même `GM_ONLY`. Une fiche `PLAYER_PRIVATE` reste à son auteur | UC-12 | à coder |
| RB-08-01 | Seul le MJ partage un document | US-08-01 | à coder |
| RB-08-02 | Partager fait passer un document de `GM_ONLY` à `PUBLIC`. Un document `PLAYER_PRIVATE` ne se partage pas ainsi | US-08-01 | à coder |
| RB-08-03 | Un partage dure entre les séances, jusqu'au retrait explicite | US-08-01 | à coder |
| RB-08-04 | Un partage vaut pour tous les membres de l'espace et tous ses invités actifs, sans choix par joueur | US-08-01 | à coder |
| RB-08-05 | Partager un document déjà `PUBLIC` ne change rien. L'interface le signale | US-08-01 | à coder |
| RB-08-06 | Seul le MJ retire un partage | US-08-02 | à coder |
| RB-08-07 | Retirer un partage remet le document en `GM_ONLY`. Les joueurs ne le lisent plus dès cet instant | US-08-02 | à coder |
| RB-08-08 | Retirer le partage d'un document déjà `GM_ONLY` ne change rien | US-08-02 | à coder |
| R-LIB-51 | Dans un espace partagé, chaque ligne de la liste des documents et l'éditeur montrent qui lit le document : « privé MJ », « visible », ou « lu par son joueur » pour une fiche `GM_ONLY` associée à un joueur, membre ou invité (RB-12-01). Dans l'espace personnel, rien ne se partage (R-LIB-27) : aucun repère n'est montré | Décision de décembre 2026 | à coder |
| R-LIB-27 | Un document de l'espace personnel reste `GM_ONLY` : il n'y a personne avec qui le partager, donc le partage y est refusé | Domaine | à coder |

Pourquoi « lu par son joueur » dans R-LIB-51 : « privé MJ » serait faux, et pousserait à écrire un secret que le
joueur lirait.

Les règles d'épinglage (RB-08-08b, RB-08-08c, RB-08-09 à RB-08-11) sont dans la feature sessions. Au MVP,
personne ne peut choisir `PLAYER_PRIVATE` : cette visibilité attend les notes de joueur. Sa protection reste due :
elle arrive avec le partage, au [ticket T56](https://github.com/Pierre-MarieMarchio/haversack/issues/64). Personne
n'écrit non plus dans l'espace d'un autre : R-LIB-33 et R-LIB-34 n'auront d'effet qu'après le MVP, pour la même
raison.

## Corbeille

| Règle | Énoncé | Source | État |
|---|---|---|---|
| RB-04-02 | Le MJ peut supprimer un document. Il quitte les listes aussitôt et va à la corbeille | US-04-01 | à coder |
| R-LIB-28 | Un document en corbeille est introuvable pour tous, sauf pour le MJ, dans la corbeille ou par un lien (R-LIB-20). On ne peut ni le modifier, ni le partager, ni le lier | Décision de décembre 2026 | à coder |
| R-LIB-29 | Pendant 30 jours, le MJ peut le restaurer. Il retrouve ses liens, son dossier et sa visibilité : un document partagé le redevient, et l'interface le rappelle avant de restaurer | Décision de décembre 2026, RB-08-03 | à coder |
| R-LIB-30 | Après 30 jours, le document est effacé, avec ses blocs, ses tags, ses images (R-LIB-43) et les liens qui partent de lui ou y mènent | Décision de décembre 2026 | à coder |

## Espace archivé, espace ou compte supprimé

| Règle | Énoncé | Source | État |
|---|---|---|---|
| R-LIB-31 | Dans un espace archivé, les documents et les dossiers se lisent et rien ne s'y écrit : ni suppression, ni partage, ni restauration d'un document. Ce que le propriétaire peut encore faire de l'espace est dans R-SPA-10. L'effacement de la corbeille des documents continue | UC-02 | à coder |
| R-LIB-32 | Quand un espace est effacé, tous ses documents et dossiers le sont aussi, corbeille et images comprises | UC-02 | en partie : les documents et les dossiers partent avec les espaces d'un compte supprimé, et le passage de maintenance efface ceux d'un espace disparu (`FolderErasureTests`) ; la corbeille et les images sont à coder |
| R-LIB-33 | Quand un compte est supprimé, ses documents `PLAYER_PRIVATE` sont effacés dans tous les espaces, corbeille comprise et quel que soit leur type. Ceux qui se rattachent à un personnage partent aussi ; la fiche du personnage reste | RB-10-18, NFR-CONF-03 | à coder |
| R-LIB-34 | Ses autres documents, dans l'espace d'une autre personne, restent sans nom d'auteur | RB-10-18, décision de décembre 2026 | à coder |
| R-LIB-35 | Un document `PLAYER_PRIVATE` n'est jamais rendu anonyme avant d'être effacé : il resterait en base sans que personne puisse le lire ni le supprimer | Domaine | à coder |

Les espaces du compte supprimé partent avec lui : c'est R-LIB-32. L'ordre complet est dans la feature
comptes.

## Listes

| Règle | Énoncé | Source | État |
|---|---|---|---|
| R-LIB-58 | Une liste de documents montre le plus récemment modifié d'abord. Au MVP, le filtre par type n'existe que dans la recherche, et pour le MJ seulement | Décision de décembre 2026 | en partie : la liste des documents d'un dossier met le plus récemment modifié d'abord, par l'API (`DocumentCollectionPolicyTests`, `DocumentSortMapTests`, `DocumentListTests`), et la vue campagne garde cet ordre (`src/Web/apps/App/src/app/features/library/components/document-list/document-list.spec.ts`), un document neuf en tête (le parcours `src/Web/packages/browser-journeys/journeys/create-document.spec.ts`) ; les autres listes, la recherche et son filtre sont à coder |

Deux listes ont leur propre ordre : les documents liés, celui de leurs liens (R-LIB-18), et les résultats de la
[recherche](../recherche/domaine.md#ordre-et-pages).

## Propriétés et tags au MVP

| Règle | Énoncé | Source | État |
|---|---|---|---|
| R-LIB-38 | Seul le type `SCENARIO` a des propriétés au MVP ([types](domaine.md#types-de-document)). En ajouter aux autres plus tard ne casse rien | Décision de décembre 2026 | à coder |
| R-LIB-39 | Changer de type retire les propriétés que le nouveau type n'a pas. L'écran les nomme avant, et demande de confirmer | Décision de décembre 2026 | à coder |
| R-LIB-40 | Un document porte 50 tags au plus. Le besoin ne veut pas de limite, le `TagSet` du template en demande une : celle-ci ne gêne personne | Décision de décembre 2026 | à coder |

## Mesure d'usage

| Règle | Énoncé | Source | État |
|---|---|---|---|
| R-LIB-46 | On peut constater, sans lire aucun contenu, qu'un MJ prépare vraiment. C'est l'activation « préparation » de la [matrice](../../../conception/vision/matrice-de-priorites.md#instrumentation-de-validation-du-mvp), qui dit ce qui compte | Décision de décembre 2026 | à coder |
