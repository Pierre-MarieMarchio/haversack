---
type: concept
title: Accès aux espaces
description: Comment Haversack décide qui peut lire ou modifier une ressource d'un espace, et ce que l'API répond sinon.
---

# Accès aux espaces

**Seul l'accès du propriétaire à son espace est codé.** Un compte crée un espace, le relit, liste les siens et les
dossiers de chacun, crée un document, le relit, en enregistre le contenu, en change le titre, liste ceux d'un dossier et
cherche un document par son titre. La lecture d'un espace, celle de ses dossiers, la création, la lecture, la liste, la
recherche, l'enregistrement du contenu et le changement de titre des documents passent par le port `ISpaceAccess`, qui
met `ownerId` dans sa requête, et la requête de la liste des espaces porte `ownerId` elle aussi. La requête d'un document, comme celle d'une liste de
documents, porte ensuite son espace. L'espace d'un autre répond `404`,
comme un espace absent, et n'entre ni dans la liste ni dans son total. Il n'y a encore ni appartenance, ni invité, ni
filtre de visibilité, qui arrive avec le [ticket T56](https://github.com/Pierre-MarieMarchio/haversack/issues/64) :
`SpaceCaller`, le reste de `SpaceGrant` et la feature sessions restent à écrire. La page fixe la règle que leur code
devra suivre. Les mots du domaine sont ceux du [glossaire](../reference/glossaire.md).

En bref : un use case demande à la feature espaces ce que l'appelant peut faire dans l'espace, puis
met l'espace et la visibilité dans sa propre requête. Ce que l'appelant ne peut pas voir répond
`404`, comme une ressource absente. Les raisons sont dans
[la décision 1004](../decisions/1004-l-acces-passe-par-l-espace.md), et pour les invités dans
[la 1006](../decisions/1006-un-invite-n-est-pas-un-compte.md).

## L'appelant

| Appelant | Ce qui le reconnaît | Ce qu'il reçoit dans l'espace |
|---|---|---|
| Membre | un compte et une appartenance `ACTIVE` | son rôle : `OWNER`, `GM` ou `PLAYER` |
| Invité | un accès invité `ACTIVE`, non expiré : par son compte si la personne est connectée (RB-09-03), sinon par un cookie réservé aux invités (R-SPA-44) | une seule session |
| Invité converti | un compte relié à un accès invité `CONVERTED` | la même session, jamais le rôle `PLAYER`, tant que son appartenance n'est pas active, et jusqu'à la même échéance |
| Toute autre personne | aucun des trois | rien |

« MJ » désigne `OWNER` ou `GM` ; le rôle `GM` arrive après le MVP. Une appartenance en attente ou
retirée (`PENDING`, `REMOVED`), un accès expiré ou révoqué (`EXPIRED`, `REVOKED`) ne donnent rien.

- Le rôle dépend de l'espace. C'est une donnée lue en base, jamais un rôle ni un claim du jeton : le
  template interdit à un use case de lire un rôle de compte
  ([autorisation](pipeline-des-requetes.md#autorisation)).
- Un accès invité vaut pour une séance, et jusqu'à 24 heures après sa clôture (RB-09-01). Un accès
  durable à l'espace demande un compte (RB-09-11) : le lien d'espace crée un membre, jamais un invité.
- Le [cookie d'invité](#le-cookie-dinvité) n'est accepté que sur les routes ouvertes aux invités ; ailleurs, il est
  ignoré et l'appelant n'est personne (`401`).
- L'invité est porté jusqu'au use case par une abstraction à part : `ICurrentUser` ne connaît qu'un compte.
- Le personnage actif choisi à l'écran ne change aucun droit. Les droits viennent de tous les
  personnages associés à la personne (RB-12-07, RB-11-17).

### Le cookie d'invité

Il est prévu, pas codé.

| Point | Choix |
|---|---|
| Contenu | Un jeton aléatoire. Le serveur n'en garde que l'empreinte |
| Nombre | Un cookie par accès : un navigateur peut donc suivre deux sessions |
| Attributs | `HttpOnly`, que le script de la page ne lit pas ; `Secure` ; `SameSite=Lax` |
| Requête venue d'un autre site | L'origine est vérifiée sur chaque écriture |
| Fin | Le serveur en décide. L'accès est relu à chaque requête, donc une révocation vaut aussitôt |

## Les deux couches

Un document se lit si les deux couches disent oui.

1. **L'appartenance**, dans la feature espaces : cet appelant a-t-il accès à cet espace, avec quel
   rôle ou pour quelle session, et quels personnages lui sont associés ?
2. **La visibilité**, dans la feature bibliothèque : ce document est-il visible pour cet accès ?

| Visibilité | MJ | Joueur membre ou invité |
|---|---|---|
| `PUBLIC` | oui | oui |
| `GM_ONLY`, la valeur par défaut | oui | non, sauf la fiche d'un personnage qui lui est associé |
| `PLAYER_PRIVATE` | non, sauf s'il en est l'auteur | l'auteur seul |

- L'exception de la fiche vaut aussi pour un invité, en lecture seule (RB-12-01). Une fiche
  `PLAYER_PRIVATE` reste à son seul auteur.
- `PLAYER_PRIVATE` n'a aucune exception, pour aucun type de document : ni lecture, ni présence dans
  une liste, ni titre (RB-06-25).
- Épingler un document ne le partage pas. Sa visibilité est vérifiée aussi quand on l'atteint par une
  session (RB-08-08c).

## Le port ISpaceAccess

Une feature en atteint une autre par ses ports ou ses événements, jamais par ses tables
([features et ports](modules-et-frontieres.md#les-features-se-rencontrent-par-des-ports-et-des-événements)). La feature
espaces possède les appartenances et les accès invités : elle déclare donc le port, et sa
persistance l'implémente. Les features bibliothèque et sessions le prennent dans leurs handlers, la recherche dans son
service, et le canal en direct, dans sessions, s'en sert aussi, comme le montre
[le guide](../guides/appeler-une-autre-feature.md#un-port-de-lecture).

Aujourd'hui, `FindAsync` reçoit l'identifiant du compte à la place d'un `SpaceCaller`, et `SpaceGrant` ne porte que le
rôle, `Owner`. La cible, en esquisse :

```csharp
public interface ISpaceAccess
{
    Task<SpaceGrant?> FindAsync(
        SpaceCaller caller, Guid spaceId, CancellationToken cancellationToken = default);
}
```

- `SpaceCaller` nomme un compte ou un accès invité.
- `SpaceGrant` porte le rôle d'un membre ou la session d'un invité, les personnages associés et le type de
  l'espace, et dit si l'espace est en lecture seule. Le type sert à refuser le partage et les sessions dans un espace
  personnel.
- `null` couvre d'un seul coup l'espace absent, l'espace en corbeille et l'appelant sans accès. Le use
  case ne peut pas les distinguer, donc la réponse non plus. `SpaceAccessExtensions.RequireAsync` change ce `null` en
  `space.notFound`.

La feature écrit ensuite une seule requête, qui porte l'identifiant de la ressource, l'espace et la
visibilité. Elle ne charge jamais une ressource pour la refuser après : c'est
[la propriété dans la requête](../decisions/0004-la-propriete-est-dans-la-requete.md), étendue au partage.
L'appartenance, elle, est lue par le port, dans une requête à part, car
[aucune jointure ne relie deux schémas](modele-de-persistance.md#une-seule-base-un-schéma-par-feature).

Trois conséquences :

- La route d'une ressource porte l'espace. Sans lui, il faudrait charger la ressource pour savoir à
  quel espace elle appartient.
- L'appel au port est écrit dans le handler. Aucun comportement commun du médiateur ne le fait à sa
  place, et aucun filtre global ne cache les ressources en corbeille : la corbeille est un état du
  domaine, que chaque requête filtre, car
  [le template n'a pas de suppression logique](modele-de-persistance.md#supprimer-retire-les-lignes).
- La réponse du port ne passe jamais par [le cache](mecanismes-partages.md#cache) : une révocation vaut
  dès la requête suivante.

### Partir du générateur

Le générateur ne connaît que deux accès, `owner` et `shared`, et aucun ne dit « selon l'espace ». Chaque feature de contenu
part de **`--access owner`** :

| Feature | Ensuite |
|---|---|
| Espaces | La lecture d'un espace passe par le port `ISpaceAccess`. Le filtre par propriétaire, dans le port, vaut tant qu'un espace n'a pas de membre |
| Dossiers et documents | Le filtre par propriétaire est remplacé par l'appel au port et l'espace dans la requête |

Oublier ce remplacement ferme trop l'accès, ce qui se voit tout de suite. Partir de `shared` l'ouvrirait à tout compte
connecté, ce qui ne se voit pas. Lancer d'abord le générateur avec `--dry-run`, pour lire ce qu'il écrirait.

## La décision

```mermaid
flowchart TD
    A[Requête sur une ressource d'un espace] --> B{Appelant identifié ?}
    B -- non --> R401[401]
    B -- oui --> C{Espace existant,<br/>hors corbeille ?}
    C -- non --> R404[404]
    C -- oui --> D{Membre actif, ou invité<br/>dont l'accès est valide ?}
    D -- non --> R404
    D -- oui --> E{Ressource dans l'espace,<br/>dans la session d'un invité et visible ?}
    E -- non --> R404
    E -- oui --> F{Action permise à<br/>ce membre ou à cet invité ?}
    F -- non --> R403[403]
    F -- oui --> G{Écriture que la lecture seule<br/>de l'espace refuse ?}
    G -- oui --> R409[409]
    G -- non --> OK[Succès]
```

Les trois questions qui mènent à `404` tiennent dans le port et dans la requête de la feature.

```mermaid
sequenceDiagram
    actor U as Appelant
    participant API
    participant L as Use case (bibliothèque)
    participant S as Port ISpaceAccess (espaces)
    participant Q as Requête de bibliothèque

    U->>API: Lire un document d'un espace
    API->>API: Identifier l'appelant, sinon 401
    API->>L: Requête avec l'espace et le document
    L->>S: FindAsync(appelant, espace)
    alt Espace absent, en corbeille ou sans accès
        S-->>L: null
        L-->>API: introuvable
        API-->>U: 404
    else Accès trouvé
        S-->>L: rôle ou session, personnages associés
        L->>Q: document + espace + hors corbeille + visibilité
        alt Aucune ligne
            Q-->>L: rien
            L-->>API: introuvable
            API-->>U: 404
        else Document visible
            Q-->>L: document
            L-->>API: document
            API-->>U: 200
        end
    end
```

## Qui accède à quoi

Le MJ accède à tout ce tableau, sauf aux documents `PLAYER_PRIVATE` d'autrui. « Non » vaut `404` si
la ressource est invisible, et `403` si seule l'action est refusée.

| Ressource | Joueur membre | Invité |
|---|---|---|
| Espace | nom et type, jamais la description ni le système de jeu (R-SPA-54) | nom et type, de même |
| Document `PUBLIC` | lecture | lecture |
| Fiche du personnage associé | lecture | lecture |
| Autre document `GM_ONLY` | non | non |
| Document `PLAYER_PRIVATE` | l'auteur seul | l'auteur seul |
| Dossiers | non : la vue joueur ne montre pas la structure du MJ (AR-03) | non |
| Sessions | toutes, historique compris | la sienne |
| Documents épinglés d'une session | ceux qui lui sont visibles, sans dire qu'ils sont épinglés | ceux de sa session qui lui sont visibles, de même |
| Vue joueur | lecture | celle de sa session |
| Invitations, accès invités, membres | non | non |
| Types personnalisés | non | non |
| Configuration de la vue session | non | non |
| Association d'un personnage | lecture de la sienne | lecture de la sienne |

- Avant tout accès, l'écran d'un lien utilisable donne le nom de l'espace et celui du MJ, rien d'autre de l'espace
  (R-SPA-49).
- Un invité lit tous les documents `PUBLIC` de l'espace, pas seulement ceux de sa séance. Il
  lui manque l'historique des sessions et les dossiers (RB-12-04).
- Les blocs, les images, les liens et les tags suivent leur document. Une image se lit en passant par lui :
  son droit est vérifié à chaque demande, et retirer le partage coupe l'accès. Un lien vers un document caché est
  absent de la réponse, sans rien qui le signale.
- Un lien ne relie jamais deux espaces.

## Les actions

| Action | Qui |
|---|---|
| Créer, modifier, supprimer ou partager un document | MJ |
| Démarrer et conduire une session, épingler | MJ |
| Inviter, révoquer une invitation, retirer un membre, associer un personnage | `OWNER` seul (RB-11-01, RB-11-07, RB-11-11, RB-11-16) |
| Révoquer un accès invité, accepter un invité comme membre | `OWNER` seul (R-SPA-36, R-SPA-37) |
| Modifier le nom, la description ou le système de jeu, archiver, désarchiver, supprimer, restaurer ou exporter l'espace | `OWNER` seul (R-SPA-48, et RB-01-16 pour l'export) |

Au MVP, un joueur et un invité lisent sans rien écrire. Après le MVP, un invité pourra écrire ses
propres notes de session `PLAYER_PRIVATE`, et rien d'autre. La
[matrice de priorités](../../conception/vision/matrice-de-priorites.md) dit quand.

## Les états de l'espace

| État | Effet |
|---|---|
| Archivé | Se lit, refuse toute écriture, sauf les gestes du propriétaire que R-SPA-10 laisse : désarchiver, mettre en corbeille, retirer un membre, refuser une demande, révoquer un lien ou un accès invité. Son lien d'invitation n'est plus utilisable (RB-11-09) |
| Gelé, après le MVP | Se lit, refuse toute écriture |
| En corbeille | Introuvable pour tous. Seul le propriétaire le retrouve, dans la restauration, pendant 30 jours |
| Personnel | Un seul membre, son propriétaire. Ni invité, ni invitation, ni session |

Restaurer un espace est un use case à part, dans espaces : il ne passe pas par `ISpaceAccess`, qui
ignore la corbeille. Un document en corbeille est introuvable de la même façon, sauf pour le MJ qui le
restaure ; là, `ISpaceAccess` s'applique, et un espace archivé refuse la restauration.

## 404 ou 403

- **`404`** : l'appelant ne peut pas voir la ressource. La réponse est la même que pour un identifiant
  qui n'existe pas, code et texte compris : un `403` confirmerait que la ressource existe
  ([erreurs et codes](api-http.md#erreurs-et-codes)).
- **`403`** : l'appelant voit la ressource, mais l'action lui est interdite. Par exemple, un joueur
  veut modifier un document `PUBLIC`. La réponse ne lui apprend rien. Le template sait la produire :
  une erreur de type `Forbidden` devient `403`, dans
  `src/Presentation/H.Presentation.Core/Http/Errors/ErrorStatuses.cs`.
- **`409`** : l'appelant a le droit d'écrire, mais l'état de l'espace s'y oppose.
- **`401`** : personne n'est identifié. C'est aussi la réponse à un invité sans compte sur une route réservée aux
  comptes.

Le handler vérifie donc la visibilité avant l'action. Un joueur qui veut modifier un document
`GM_ONLY` reçoit `404`, pas `403`.

Un lien d'invitation qui ne sert pas donne toujours la même réponse, quelle que soit la cause, sans nommer
l'espace (RB-09-08, RB-11-09). L'accès existant se vérifie avant l'état du lien : une personne dont l'accès est encore
valide entre par un lien expiré, épuisé, révoqué ou d'un espace archivé (RB-11-06, RB-09-03).

## Les listes

Une liste rend ce que l'appelant peut voir, sans dire que le reste existe : son total, ses filtres et
ses compteurs ignorent aussi les éléments cachés.

- **Dans un espace** : la liste suit la même décision que la lecture. Sans accès à l'espace, elle
  répond `404`, pas une liste vide.
- **Recherche** : elle reste dans l'espace courant (RB-14-01).
- **Sans espace unique**, comme « mes espaces » ou le tableau de bord : la requête part des
  appartenances de l'appelant, dans la feature espaces ; le tableau de bord y ajoute ses accès invités en cours,
  reliés à son compte (RB-09-15). Une autre feature qui en a besoin demande les
  espaces accessibles à un port de la feature espaces. Ces use cases forment une courte liste fermée.
  Faute d'appartenances, « mes espaces » part aujourd'hui du propriétaire de l'espace ; il partira d'elles avec le
  [ticket T57](https://github.com/Pierre-MarieMarchio/haversack/issues/65).

Le test d'architecture `SpaceAccessTests` vérifie que tout autre use case portant sur un espace prend le port : son
message porte un `SpaceId`, ou une donnée d'une feature dont un agrégat en porte un. Qu'il l'appelle, le test unitaire
de son handler le prouve.

Ce test ne lit que les handlers. Le service d'une feature de forme simple qui porte sur un espace, comme
`SearchService`, lui échappe : son test unitaire tient seul l'appel au port, ici `SearchServiceTests`.

## Les cas d'accès direct par identifiant

Chaque cas devient un test d'intégration. Pour un `404`, le test compare la réponse entière avec celle
d'un identifiant absent.

| Cas | Réponse |
|---|---|
| Non-membre, ressource d'un autre espace | `404` |
| Membre de deux espaces, document de l'un demandé par la route de l'autre | `404` |
| Membre retiré, ou invité révoqué ou expiré | `404` |
| Invité, autre session ou dossier de l'espace | `404` |
| Joueur membre ou invité, lecture de l'espace | `200`, avec le nom et le type, sans la description ni le système de jeu |
| Invité converti sans appartenance active, hors de sa session | `404` |
| Ancien invité devenu membre puis retiré, sa session encore dans ses 24 heures | `404` |
| Invité refusé comme membre, sa session avant l'échéance | `200` |
| Joueur ou invité, document `GM_ONLY`, même épinglé | `404` |
| Joueur ou invité, fiche `GM_ONLY` d'un personnage associé à autrui | `404` |
| Joueur ou invité, fiche `GM_ONLY` de son personnage | `200` |
| MJ, document `PLAYER_PRIVATE` d'autrui | `404` |
| Nouvel invité associé au personnage d'un ancien joueur, note de cet ancien joueur | `404` |
| Espace ou document en corbeille, hors de la restauration | `404` |
| Joueur ou invité, modification d'un document `PUBLIC` | `403` |
| Joueur membre, création d'une invitation, changement de nom ou export de l'espace | `403` |
| Joueur membre, action sur une invitation, un accès invité ou un autre membre par son identifiant | `404` |
| Invité avec compte, gestion des invitations ou des membres | `404` |
| Invité sans compte, route réservée aux comptes | `401` |
| MJ, écriture dans un espace archivé, hors des gestes que R-SPA-10 laisse | `409` |
| Propriétaire, retrait d'un membre, refus d'une demande ou révocation dans un espace archivé | succès |

Les autres cas d'un invité supposent une route qui lui est ouverte, ou un invité relié à un compte.

Une écriture sur une ressource invisible répond comme sur une ressource absente : `404` avec un ETag
précis, `412` avec `If-Match: *`
([ETag et If-Match](api-http.md#etag-et-if-match)). Les cas propres à la diffusion sont dans
[le temps réel](temps-reel.md#les-cas-à-tester).
