---
type: feature
title: Bibliothèque
description: Ce que fera la feature bibliothèque, qui range et protège tous les documents d'un espace, et où lire chaque détail.
---

# Bibliothèque

**Une part est codée.** Une campagne ou un one-shot naît avec ses cinq dossiers, une route les liste, la vue campagne
les montre avec leur nombre de documents et liste ceux du dossier ouvert, deux passages de maintenance les réparent, et
ils partent avec le compte. Un document se crée avec son titre et se relit, par l'API et dans l'App ; l'API rend aussi
ses blocs et les enregistre, et l'App les écrit et les envoie après la frappe et quand le document est quitté. L'API
change aussi son titre, que l'App corrige sur l'écran du document. La feature bibliothèque gardera le contenu durable
d'un espace : documents, dossiers, types et liens. Le reste de cette page et celles de son dossier décrivent ce que le
code devra faire ; [le domaine](bibliotheque/domaine.md) dit ce qui existe.

## Ce que cela apporte

Le MJ crée un document avec un simple titre, le remplit de blocs libres, le range dans un dossier, le relie
à d'autres et choisit si les joueurs le voient. Il peut structurer un scénario en scènes, ou l'écrire d'un
seul tenant. Un document supprimé reste 30 jours dans la corbeille. Un joueur, membre ou invité, lit ce qui
lui est visible et n'écrit rien au MVP.

| Question | Page |
|---|---|
| Que veut faire le MJ, et dans quel ordre ? | [Besoin](bibliotheque/besoin.md) : UC-03, UC-04, UC-05, et UC-13 après le MVP |
| Qu'est-ce qui est permis ou refusé ? | [Règles](bibliotheque/regles.md) |
| Comment vérifier que c'est fait ? | [Acceptation](bibliotheque/acceptation.md) |
| Quels objets, états, événements et tables ? | [Domaine](bibliotheque/domaine.md) |
| Que voit le MJ ? | [Écrans](bibliotheque/ecrans.md) |

La feature ne gère ni les droits sur l'espace ([espaces](espaces/domaine.md)), ni le déroulement d'une séance
(la feature sessions), ni la recherche (la feature recherche).

## Fonctionnement

**Tout est document.** Un scénario, une scène, un PNJ, un lieu ou une note sont le même objet : un titre, des
blocs libres et des liens ordonnés vers d'autres documents. Le type est facultatif et n'impose rien au
contenu. Scénario, scènes, PNJ : cette hiérarchie est un usage parmi d'autres, jamais une obligation.

La feature aura la [forme riche](../architecture/formes-d-une-feature.md#la-forme-riche) : la visibilité, la
corbeille et les dossiers ont des règles qui protègent un état. Deux agrégats, `Document` et `Folder`, les
portent.

Chaque use case demande d'abord à la feature espaces ce que l'appelant peut faire dans l'espace, puis met
l'espace et la visibilité dans sa propre requête. C'est la règle de
[l'accès aux espaces](../architecture/acces-aux-espaces.md).

## Utilisation

`GET /api/v1/spaces/{spaceId}/folders` liste les dossiers d'un espace, dans l'ordre gardé, « Non classés » en dernier,
chacun avec son nombre de documents ; `GET /api/v1/spaces/{spaceId}/folders/{folderId}/documents` liste ceux d'un
dossier par pages, le plus récemment modifié d'abord.
`POST /api/v1/spaces/{spaceId}/documents` crée un document, dans le dossier demandé ou, sans lui, dans « Non
classés » ; `GET /api/v1/spaces/{spaceId}/documents/{documentId}` le relit, et
`PUT /api/v1/spaces/{spaceId}/documents/{documentId}/content` remplace tous ses blocs, avec `If-Match` : `400` pour un
contenu hors de la liste fermée, `413` `document.tooLarge` au-delà de 1 Mio, `412` pour une version dépassée, sans rien
changer au document. `PATCH /api/v1/spaces/{spaceId}/documents/{documentId}` change son titre, avec `If-Match` : `400`
pour un titre vide, `null` ou de plus de 500 caractères, `412` pour une version dépassée, sans rien changer non plus. Au
MVP, seul le propriétaire atteint ces routes ; tout autre appelant reçoit `404`, comme pour un espace absent. Les
dossiers resteront à lui seul (R-LIB-36).
Les autres routes n'existent pas encore ; [la référence de l'API](../reference/api.md) les listera. Les réponses seront
celles de [l'accès aux espaces](../architecture/acces-aux-espaces.md#404-ou-403) : `404` pour ce que l'appelant ne voit
pas, `403` pour une action interdite sur ce qu'il voit, `409` pour une écriture dans un espace archivé.

Dans l'App, la [vue campagne](espaces/ecrans.md#vue-campagne) ouvre un dossier, liste les titres de ses documents par
pages et y [crée un document](bibliotheque/ecrans.md#formulaire-dun-nouveau-document), qui
[s'écrit à sa propre adresse](bibliotheque/ecrans.md#écran-dun-document), titre compris ; le code est dans
`src/Web/apps/App/src/app/features/library`.

Un espace a 2 000 documents au plus (R-LIB-62) : au-delà, la création répond `409` `document.limitReached`. Compter et
enregistrer se font sous un même verrou par espace, et deux créations simultanées ne passent donc pas ensemble ; une
création qui attend ce verrou plus de 10 secondes répond `409` `document.limitBusy`, sans rien écrire.

Les dossiers de départ naissent à l'annonce de l'espace créé, avant la réponse à la création. Un espace qui a déjà
« Non classés » n'en reçoit aucun : un dossier de départ supprimé n'est donc pas recréé. Créer un document sans
dossier dans un espace resté sans « Non classés » fait d'abord naître ces dossiers, sans attendre la maintenance.

Deux passages de [maintenance](taches-de-fond.md), au démarrage puis à chaque intervalle, réparent ce qu'un événement
perdu ou un espace disparu a laissé : l'un donne leurs dossiers de départ aux espaces qui n'ont pas « Non classés »,
ceux d'avant la bibliothèque compris, l'autre efface les dossiers et les documents des espaces qui n'existent plus.
Chacun parcourt tout, en lisant les espaces par lots de 500 : ce qui est déjà fait n'est pas refait. Le second cherche
les espaces disparus parmi ceux que nomment les dossiers, car un document a toujours un dossier de son espace, et il en
efface un seul à la fois, ce qui borne les documents chargés ensemble. Leurs blocs ne sont jamais lus : la base les
efface avec eux. Un espace dont les dossiers ne peuvent pas être
créés, ou dont le contenu ne peut pas être effacé, est journalisé et repris au passage suivant, sans arrêter les autres.
Le nombre que rend le second compte les dossiers et les documents effacés.

La suppression d'un compte efface les dossiers et les documents avec ses espaces, dans le même enregistrement : si l'un
échoue, tout reste, et le balayage des données des comptes supprimés recommence.

## Réglages

Chacun des deux passages a son interrupteur, sous
[`Jobs:Maintenance`](../reference/configuration.md#jobsmaintenance) : `CreateMissingStarterFoldersEnabled` et
`EraseContentOfVanishedSpacesEnabled`. Un réglage est prévu : la durée de la corbeille, 30 jours.

## Tests

`StarterFolderConcurrencyTests` et `StarterFolderServiceTests` tiennent qu'un espace reçoit un seul jeu de dossiers,
`FolderFieldTests` ce que la route des dossiers répond et refuse, leurs comptes compris, et `ListFoldersTests` qui peut
lire. `FolderRepairPassTests` tient ce que les deux passages réparent sur la base, `CreateMissingStarterFoldersTests` et
`EraseContentOfVanishedSpacesTests` leurs lots et leur bail, `LibraryErasureServiceTests` ce qu'un effacement retire et
compte, et `LibraryJobsTests` leurs interrupteurs. `DocumentTests` tient ce qu'est un document,
`DocumentPlacementServiceTests` son dossier, `CreateDocumentTests` et `GetDocumentTests` qui l'atteint, et `DocumentFieldTests` ce que ces deux routes
répondent, refusent et écrivent, et que la base refuse de supprimer un dossier qui porte un document.
`TextBlockPolicyTests` et `StorableTextTests` tiennent ce qu'un bloc de texte admet, et `DocumentContentTests` que les
blocs se gardent dans leur ordre, changent la version de leur document et se lisent avec lui en une requête.
`SaveDocumentContentCommandValidatorTests`, `SaveDocumentContentTests` et `DocumentContentSaveTests` tiennent ce que
l'enregistrement accepte et refuse, et qu'un refus ne change rien ; `DocumentsControllerTests`, sa limite de corps.
`RenameDocumentCommandValidatorTests`, `RenameDocumentTests` et `DocumentRenameTests` tiennent de même le changement de
titre. `SpaceDocumentLimitPolicyTests` tient la limite de documents, `DocumentRegistrationServiceTests` ce qui se fait
sous le verrou, et `DocumentLimitTests` la limite contre la base, deux créations simultanées comprises.
`ListDocumentsTests` tient qui liste un dossier, `DocumentCollectionPolicyTests` et `DocumentSortMapTests` l'ordre et
les tailles de page, et `DocumentListTests` ce que la liste répond et refuse.
`FolderErasureTests` tient que les dossiers et les documents partent avec les espaces d'un compte supprimé, ou restent
avec eux, et que le passage de maintenance efface ceux d'un espace disparu. Dans l'App, les specs de
`src/Web/apps/App/src/app/features/library` tiennent ce que l'adaptateur rend de chaque réponse, qu'une réponse en
retard ne remplace pas celle d'un autre espace, d'un autre dossier, d'une autre page, d'un autre document ou d'une autre
ouverture du formulaire, R-LIB-22, les pages de la liste, ce que le formulaire refuse et garde, sa clé d'idempotence, le
focus, les annonces et les textes montrés ; celles de `src/Web/apps/App/src/app/pages/folder`, de
`src/Web/apps/App/src/app/pages/space` et de `src/Web/apps/App/src/app/pages/document`, ce que l'adresse ouvre et ce
qui suit une création, celles de ce dernier disant aussi où va le focus, comment le titre se corrige, ce qui ne passe
pas d'un document à un autre, l'état annoncé, les messages d'échec, l'onglet caché, la fenêtre de départ, le contenu
plus récent et l'éditeur non chargé, `src/Web/apps/App/src/app/app.document-routes.spec.ts`, le départ d'un document,
depuis la recherche compris, et `src/Web/apps/App/src/app/app.folder-routes.spec.ts`, le passage d'un dossier à un
document et son retour. Dans un navigateur, au clavier et contrôlés par axe, le parcours
`src/Web/packages/browser-journeys/journeys/create-space.spec.ts` montre les dossiers d'une campagne neuve, et
`src/Web/packages/browser-journeys/journeys/folders-unavailable.spec.ts` leur lecture en échec et leur liste vide ;
`src/Web/packages/browser-journeys/journeys/create-document.spec.ts` crée un document et le relit,
`src/Web/packages/browser-journeys/journeys/create-document-refusal.spec.ts` joue ses refus,
`src/Web/packages/browser-journeys/journeys/rename-document.spec.ts` corrige son titre,
`src/Web/packages/browser-journeys/journeys/rename-document-refusal.spec.ts` joue les refus de ce titre, deux onglets
compris, `src/Web/packages/browser-journeys/journeys/document-pages.spec.ts` les pages de la liste,
`src/Web/packages/browser-journeys/journeys/documents-unavailable.spec.ts` la liste en échec, et
`src/Web/packages/browser-journeys/journeys/document-not-found.spec.ts` un document et un dossier introuvables. Les
[scénarios d'acceptation](bibliotheque/acceptation.md) deviendront des tests avec leur code, et chaque cas d'accès
direct par identifiant un test d'intégration.

## Décisions

- [Le domaine n'est pas mappé par EF](../decisions/0001-le-domaine-n-est-pas-mappe-par-ef.md) : les agrégats
  sont séparés des lignes.
- [Événements après le commit, sans outbox](../decisions/0002-les-evenements-apres-le-commit-sans-outbox.md) : un
  passage régulier rattrape ce qu'un événement perdu n'a pas fait.
- [La propriété est dans la requête](../decisions/0004-la-propriete-est-dans-la-requete.md), étendue ici à l'espace
  et à la visibilité.
