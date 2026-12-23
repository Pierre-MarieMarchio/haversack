---
type: feature
title: Espaces
description: Ce que la feature espaces apportera, créer un espace, y inviter des joueurs et décider qui entre, et où lire son détail.
---

# Espaces

**Seules la création, bornée par une limite, la lecture et la liste des espaces sont codées**, sur le serveur et dans
l'App, où le tableau de bord montre la liste et le compteur de la limite, et la vue campagne ne montre encore que le nom
de l'espace, ses dossiers et leurs documents. Le reste de cette page et celles de son dossier décrivent ce que le code
devra faire ; [le domaine](espaces/domaine.md) dit ce qui existe.

## Ce que cela apporte

Un MJ crée une campagne ou un one-shot, l'archive, le supprime et le restaure. Il invite des joueurs par un
lien, leur associe un personnage et retire un accès. Chaque personne a aussi un espace personnel, créé pour
elle. Seul le propriétaire gère les accès ; un joueur entre comme membre, avec un compte, ou comme invité,
avec ou sans compte, pour une seule session.

| Question | Page |
|---|---|
| Que veut faire l'utilisateur, et dans quel ordre ? | [Besoin](espaces/besoin.md) |
| Quelles règles le code doit tenir ? | [Règles](espaces/regles.md) |
| Comment vérifier que c'est fait ? | [Acceptation](espaces/acceptation.md) |
| Quels objets, états, événements, ports et tables ? | [Domaine](espaces/domaine.md) |
| Que montre chaque écran ? | [Écrans](espaces/ecrans.md) |

## Fonctionnement

La feature prend la [forme riche](../architecture/formes-d-une-feature.md#la-forme-riche), car elle protège des
états. Deux agrégats : `Space`, avec ses membres et ses invitations, et `GuestAccess`, l'accès d'un invité. Chaque
opération a son use case.

`Space` rogne le nom, la description et le système de jeu, et tient absent un texte facultatif vide. Le type se choisit
à la création et ne change plus. Seul le propriétaire lit son espace. La suppression d'un compte efface ses espaces,
leurs dossiers et leurs documents.

Elle garde aussi la porte des autres features. Celles-ci lui demandent, par le port `ISpaceAccess`, ce que l'appelant
peut faire dans un espace ([accès aux espaces](../architecture/acces-aux-espaces.md)). Aujourd'hui, la lecture d'un
espace, celle de ses dossiers, la création, la lecture, la liste et l'enregistrement du contenu des documents passent par
ce port, et il ne reconnaît que le propriétaire.

Elle ne contient ni les documents et dossiers (la feature bibliothèque), ni le déroulement des séances (la feature
sessions), ni les comptes ([Comptes](comptes.md)), ni les noms d'affichage des comptes (la feature
profiles).

## Utilisation

Les routes demandent un appelant connecté et suivent le contrat de [l'API HTTP](../architecture/api-http.md).

- `GET /api/v1/spaces` répond une page des espaces dont l'appelant est propriétaire, chacun avec son `id`, son `name` et
  son `type` ; ni les espaces des autres ni leur nombre n'y paraissent. Le seul tri est `lastModifiedAt`, par défaut
  `lastModifiedAt:desc` : la dernière modification de l'espace, ou sa création tant qu'il n'a pas changé. La
  [pagination](../architecture/api-http.md#pagination-par-décalage) est par décalage seulement, à 20 espaces par défaut
  et 100 au plus. Un tri refusé répond `400` `sort.invalid`, une page hors de ces bornes `400` `paging.invalid`, et
  `paging=cursor` `400` `cursor.invalid`.
- `POST /api/v1/spaces` crée un espace pour l'appelant et répond `201` avec l'espace, son `Location` et son `ETag`.
  [`Idempotency-Key`](../architecture/api-http.md#idempotency-key) accepté. Un champ refusé répond `400`
  `request.validationFailed`, avec son nom dans `errors`. Un compte qui a déjà `Spaces:MaxActiveSpaces` espaces actifs,
  ou plus, reçoit `409` `space.limitReached` ; les espaces qu'il a restent. Deux créations d'un même compte ne passent
  pas la limite ensemble : elles comptent et écrivent l'une après l'autre, et celle qui attend plus de 10 secondes reçoit
  `409` `space.limitBusy`. Un refus n'écrit rien.
- `GET /api/v1/spaces/limit` répond `200` avec `active`, le nombre d'espaces actifs de l'appelant, et `limit`, la
  valeur de `Spaces:MaxActiveSpaces`. `active` peut dépasser `limit`. La réponse n'a pas d'`ETag`.
- `GET /api/v1/spaces/{spaceId}`, et `HEAD` pour les seuls en-têtes, répond l'espace et son `ETag`. Un espace absent,
  ou à un autre appelant, répond `404` `space.notFound`.

```http
POST /api/v1/spaces

{ "name": "Les Cendres de Vael", "description": null, "gameSystem": null, "type": "CAMPAIGN" }
```

| Champ | Attendu |
|---|---|
| `name` | Obligatoire, 100 caractères au plus une fois rogné |
| `description` | Facultatif, 1 000 caractères au plus une fois rogné |
| `gameSystem` | Facultatif, 100 caractères au plus une fois rogné |
| `type` | Obligatoire : `CAMPAIGN` ou `ONE_SHOT` |

Dans l'App, `src/Web/apps/App/src/app/features/spaces/` porte le port `SpacesPort`, son adaptateur `OnlineSpaces`, les
stores `NewSpaceStore`, `OpenSpaceStore`, `SpaceListStore` et `SpaceLimitStore` ([les données du
front](../architecture/front.md#les-données)), le formulaire `SpaceForm` et le message de la limite,
`LimitReachedMessage`. Le [tableau de bord](espaces/ecrans.md#tableau-de-bord), à `/`, montre la liste et le compteur
de la limite. L'écran `/spaces/new`
montre le formulaire ([ses textes et ses états](espaces/ecrans.md#création-dun-espace)), et `/spaces/<spaceId>` ouvre un
espace ([la vue campagne](espaces/ecrans.md#vue-campagne)).

## Réglages

`Spaces:MaxActiveSpaces` borne le nombre d'espaces actifs d'un compte, 3 par défaut
([la configuration](../reference/configuration.md#spaces)). Tout espace est actif aujourd'hui. Les règles demandent sept
autres réglages, à créer avec le code : le nombre de joueurs et le volume de fichiers de l'offre gratuite, la durée de
la corbeille, la durée de grâce d'un invité, le délai d'effacement de son nom et celui de ses journaux, et le débit
d'ouverture des liens. Leurs valeurs sont dans [les règles](espaces/regles.md).

## Tests

Les tests de ce qui est codé sont sous `Features/Spaces` dans chaque projet de tests ; la suite d'intégration est dans
`tests/Integration/H.Api.IntegrationTests/Features/Spaces/`. Ceux de l'App sont à côté de leur code. Les scénarios à
couvrir sont dans [l'acceptation](espaces/acceptation.md), et les cas d'accès direct par identifiant dans
[l'accès aux espaces](../architecture/acces-aux-espaces.md#les-cas-daccès-direct-par-identifiant).

## Décisions

- [0001](../decisions/0001-le-domaine-n-est-pas-mappe-par-ef.md) : le domaine est séparé des lignes de la base.
- [0002](../decisions/0002-les-evenements-apres-le-commit-sans-outbox.md) : un événement peut se perdre, un
  passage régulier rattrape ses effets.
- [0004](../decisions/0004-la-propriete-est-dans-la-requete.md) : ce que l'appelant ne peut pas voir répond `404`.
- [1004](../decisions/1004-l-acces-passe-par-l-espace.md) : l'accès à un contenu passe par son espace ; elle
  étend 0004.
- [1006](../decisions/1006-un-invite-n-est-pas-un-compte.md) : un invité est reconnu par un cookie à lui, sans compte.
