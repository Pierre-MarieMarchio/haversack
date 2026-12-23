---
type: feature
title: "Espaces : écrans"
description: Ce que montrent et permettent le tableau de bord, la création d'un espace, la vue campagne, ses paramètres et l'espace personnel, avec les arbitrages AR-10, 14, 15, 17, 21 et 22.
---

# Espaces : écrans

Six écrans, presque tous du côté du MJ, pour grand écran et tablette ; le tableau de bord sert aussi le joueur
qui a un compte. Ce que tous les écrans partagent est dans
[l'interface](../../reference/interface.md#châssis-commun). Quand une maquette et cette page divergent, cette
page fait foi.

## Tableau de bord

Le MJ y retrouve tous ses espaces et passe de l'un à l'autre.

Maquette : [tableau de bord](../../../conception/ux/maquettes/sv2-entree-espace/tableau-de-bord/tableau-de-bord.dc.html).
Couvre : UC-02, UC-06 (A5), US-02-00, US-02-03, AR-15, AR-17, AR-22. Espaces : tous.

Le tableau de bord est codé à `/`, pour une personne connectée : « Mes espaces », le compteur, « Nouvelle campagne » et
une carte par campagne ou one-shot dont elle est propriétaire, le plus récemment modifié d'abord, les 100 premiers au
plus, sans dire qu'il y en aurait d'autres. L'espace personnel, « session en cours », les sessions d'invité, les espaces
de l'appareil, les espaces où l'on joue, les espaces archivés, la corbeille, « Voir l'offre Pro » et le mode local sont à
coder.

**Textes livrés**

- Titre « Mes espaces » ; lien « Nouvelle campagne », au même endroit dans tous les états
- Compteur « 2 / 3 », caché au lecteur d'écran, qui lit « 2 campagnes ou one-shots actifs sur 3 », au singulier pour 0
  ou 1 : « 1 campagne ou one-shot actif sur 3 »
- À la limite, atteinte ou dépassée, « Nouvelle campagne » n'ouvre pas le formulaire et le focus reste sur le lien. Le
  clic montre, sous l'en-tête et annoncé sans déplacer le focus : « La limite de 3 campagnes ou one-shots actifs est
  atteinte. Vous ne pouvez pas en créer d'autre pour l'instant. », avec la limite du compte. Il ne propose ni d'archiver,
  ni de supprimer, ni l'offre Pro, que rien ne permet encore
- Limite non lue : pas de compteur, et « Nouvelle campagne » ouvre le formulaire
- En attente : « Chargement de vos espaces… »
- Sur chaque carte : le nom de l'espace, qui l'ouvre, puis « Campagne » ou « One-shot »
- Aucun espace : « Aucune campagne pour l'instant », puis « Un nom suffit pour en créer une. », sans second bouton
- Lecture en échec : « Haversack ne répond pas pour l'instant. Réessayez dans un instant. », avec « Réessayer », qui
  redemande la liste et la limite
- Pour un lecteur d'écran seulement, une fois la liste chargée : « Espaces chargés : 3 », avec le nombre de cartes, 0
  compris

**Disposition livrée**

- Fenêtre plus large que 48rem (768 px) : le compteur puis « Nouvelle campagne » à droite du titre, sur la même ligne, et
  les cartes sur deux colonnes égales, qui se lisent de gauche à droite
- À 48rem et en dessous : une colonne, le compteur à droite du titre, et « Nouvelle campagne » en dessous, sur toute la
  largeur
- Le bouton ne bouge pas quand le compteur arrive
- Sur chaque carte, dans les deux cas : le type sous le nom

Ce qui diffère de la maquette, pour ce qui est codé : le contenu reste au centre, sur 48rem au plus ; le bandeau du haut
se réduit au lien « Profil » ; le bouton ne porte pas de « + » ; les cartes n'ont pas de hauteur minimale ; le texte de
l'écran vide n'a pas d'encadré ; le compteur non plus ; le message de la limite ne propose rien ; et l'écran vide
dessiné étroit garde le bouton sur la ligne du titre, alors qu'il passe dessous comme dans les autres états.

| Zone | Rôle | Présence | Vue par |
|---|---|---|---|
| Espace personnel | Carte en tête, distincte, marquée « hors quota », avec « Vos notes et contenus, hors campagne » | Toujours visible, jamais grisée | Propriétaire |
| Espaces partagés | Une carte par espace actif, nom et type, triées par dernière modification (R-SPA-46) | Toujours visible | MJ ; un joueur membre y voit aussi les espaces où il joue |
| Session en cours | Repère sur la carte, pour reprendre en un clic | Quand une session est `LIVE` | MJ |
| Session d'invité | Une carte par session ouverte en invité et reliée au compte, avec le nom de l'espace (RB-09-15) | Jusqu'à l'échéance de l'accès | Invité relié à un compte, nouveau ou existant |
| Compteur | Espaces partagés actifs sur la limite, par exemple « 2 / 3 » | Avec un compte gratuit | MJ |
| Espaces sur cet appareil | Une carte par espace local pas encore migré, marquée « sur cet appareil » | Avec un compte, s'il en reste | MJ |
| Nouvelle campagne | Ouvre la création ou, à la limite, explique la limite | Toujours visible et active | MJ |
| Espaces archivés | Liste à part, repliée | S'il y en a au moins un | MJ ; un joueur membre, pour les espaces où il joue |
| Corbeille | Espaces supprimés, avec leur date d'effacement | S'il y en a au moins un | Propriétaire |

**Actions**

- Ouvrir une carte → l'espace s'ouvre, sur la préparation ou sur la vue joueur selon le rôle (UC-02)
- Reprendre une session → la vue session s'ouvre en `LIVE`, sans réglage (UC-06, A5)
- Ouvrir une session d'invité → la [vue joueur](../sessions/ecrans.md) s'ouvre, avec les mêmes droits (R-SPA-31)
- Créer, sous la limite → le formulaire de création s'ouvre (UC-02)
- Créer, à la limite → un message non bloquant s'affiche, et le formulaire ne s'ouvre pas (RB-02-12). Le message visé,
  une fois qu'archiver ou supprimer libèrent une place, est « La limite de 3 campagnes ou one-shots actifs est atteinte.
  Archivez ou supprimez un espace. », avec le lien « Voir l'offre Pro » à côté (AR-21). D'ici là, c'est celui des textes
  livrés, plus haut
- Lancer ou reprendre la migration d'un espace de l'appareil → la
  [confirmation de migration](../mode-local/ecrans.md) s'ouvre (R-LOC-15)
- Ouvrir un espace archivé → il s'ouvre en lecture seule ; son propriétaire le désarchive dans ses
  paramètres (AR-22)
- Restaurer un espace supprimé → il revient dans l'état où il était, si la limite le permet (R-SPA-13)

**États**

- Vide : l'espace personnel, « Nouvelle campagne », et le compteur « 0 / 3 ».
- Chargé : les cartes, les espaces partagés par dernière modification.
- Limite atteinte : « Nouvelle campagne » explique la limite ; archiver ou supprimer un espace libère une place.

**Accessibilité** : la fin du chargement de la liste et l'apparition de « session en cours » sont annoncées sans déplacer
le focus (NFR-ACC-02).

**Mode local** : aucune limite, donc aucun compteur. Pas de corbeille non plus : supprimer efface aussitôt,
après confirmation (R-LOC-34).

La corbeille a sa propre [maquette](../../../conception/ux/maquettes/sv3-preparation/corbeille/corbeille.dc.html).

## Création d'un espace

Le MJ crée une campagne ou un one-shot.

Maquette : [création d'un espace](../../../conception/ux/maquettes/sv2-entree-espace/creation-espace/creation-espace.dc.html).
Couvre : UC-02, US-02-01. Espaces : `CAMPAIGN`, `ONE_SHOT`.

Le formulaire est codé à `/spaces/new`, et « Nouvelle campagne » y mène depuis le [tableau de bord](#tableau-de-bord).
La [vue campagne](#vue-campagne) qu'il ouvre ne montre encore que le nom de l'espace, la recherche, ses
dossiers et leurs documents. Le mode local est à coder.

| Zone | Rôle | Présence | Vue par |
|---|---|---|---|
| Formulaire | Nom obligatoire, description et système facultatifs, type campagne ou one-shot | Toujours visible | MJ |

**Textes**

- Titre « Créer une campagne », puis « Un espace partagé pour préparer et mener votre table. »
- Champs « Nom de la campagne », « Description (facultatif) », « Système de jeu (facultatif) » et « Type », à
  « Campagne » par défaut ou « One-shot » ; aucun ne montre d'exemple
- Bouton « Créer la campagne » ; lien « Retour au tableau de bord »

**Actions**

- Valider avec un nom → l'espace est créé et s'ouvre sur sa vue campagne (UC-02), qui remplace le formulaire dans
  l'historique : « Précédent » ne rouvre pas un formulaire vide
- Valider sans nom → sous le champ : « Donnez un nom à votre campagne pour continuer. » ; rien n'est perdu (E1)
- Valider un texte trop long → sous le champ : « 100 caractères au plus. », ou « 1 000 caractères au plus. » pour la
  description ; rien n'est perdu (R-SPA-56)

**États**

- Vide : le curseur est dans le champ du nom ; « Créer la campagne » est toujours actif.
- Envoi en cours : un second envoi est ignoré. Si la personne quitte l'écran avant la réponse, l'espace ne s'ouvre pas.
- Erreur : « La création n'a pas abouti. Vos informations sont conservées — vous pouvez réessayer. » La saisie
  reste (E2).
- Limite atteinte depuis l'ouverture du formulaire, par exemple dans un autre onglet : le serveur refuse, et le
  [message du tableau de bord](#tableau-de-bord), avec la limite du compte, prend la place et le ton de celui de
  l'erreur. La saisie reste et peut être renvoyée : si une place s'est libérée, l'espace est créé.
- Nombre de la limite : l'App le lit après le refus. Le formulaire reste en cours d'envoi jusqu'à la réponse, et aucun
  message ne s'affiche avant elle. S'il ne peut pas être lu, c'est le message de l'erreur qui s'affiche.
- Place de ces deux messages : juste au-dessus de « Créer la campagne ». Après un envoi qui laisse le formulaire ouvert,
  le message et le bouton sont amenés ensemble dans la vue, sans déplacer le focus : sur une petite fenêtre, le message
  serait sinon hors de la vue, et rien ne semblerait changer. La maquette, elle, dessine le message d'erreur en tête.

**Accessibilité** : quitter un champ en erreur annonce le message sans déplacer le focus (NFR-ACC-02). Un envoi refusé
place le focus sur le premier champ en erreur ([les formulaires](../../architecture/front.md#les-formulaires)).

**Mode local** : l'écran est complet sans compte.

Les dossiers ne se règlent pas ici. Ils se renomment ensuite, dans l'espace.

## Vue campagne

Le MJ atteint depuis un seul endroit tout ce qui prépare sa table.

Maquette : [vue campagne](../../../conception/ux/maquettes/sv3-preparation/vue-campagne/vue-campagne.dc.html).
Couvre : UC-02, UC-04, UC-05, UC-06, UC-08, UC-11, AR-01, AR-09, AR-10, AR-11, AR-18. Espaces : `CAMPAIGN`,
`ONE_SHOT`.

La vue est codée à `/spaces/<spaceId>`, réduite au nom de l'espace, à la
[recherche](../recherche/ecrans.md#ce-qui-est-livré), à ses dossiers, aux titres des documents du dossier ouvert et au
retour. Elle crée un document dans ce dossier et ouvre ceux de la liste ; la liste ne montre ni
type ni repère. Les autres zones, les actions, les états et le mode local ci-dessous sont à coder.

**Adresse livrée**

- Le dossier ouvert est dans l'adresse, `/spaces/<spaceId>/folders/<folderId>`. Sans dossier dans l'adresse, une fois les
  dossiers lus, elle est remplacée par celle du premier dossier montré : « Précédent » ne revient pas à l'adresse sans
  dossier
- La page de la liste y est `?page=2`, absente pour la première. Une valeur qui n'est pas un entier positif vaut la
  première ; une page au-delà de la dernière remplace l'adresse par celle de la dernière

**Textes livrés**

- Titre : le nom de l'espace une fois ouvert ; tant qu'il ne l'est pas, « Haversack », caché à la vue et lu par un
  lecteur d'écran
- Lien « Retour au tableau de bord », dans tous les états
- En attente : « Chargement de la campagne… »
- Espace absent ou à un autre compte : « Cette campagne est introuvable. Elle n'existe pas, ou vous n'y avez pas
  accès. »
- Lecture en échec : « Haversack ne répond pas pour l'instant. Réessayez dans un instant. », avec « Réessayer », qui
  redemande le même espace
- Une fois l'espace ouvert, sous son nom, la barre de recherche, dont les textes et le comportement sont sur [ses
  écrans](../recherche/ecrans.md#ce-qui-est-livré)
- Une fois l'espace ouvert, le titre « Dossiers », puis leurs noms dans l'ordre gardé ; chacun est un lien qui ouvre le
  dossier. Le dossier ouvert est en gras, et dit « page courante » à un lecteur d'écran. « Non classés » est caché tant
  qu'il est vide, sauf s'il est le seul dossier (R-LIB-22)
- Après chaque nom, hors du lien, son nombre de documents : « 3 » à l'œil, et « 3 documents », « 1 document » ou « aucun
  document » pour un lecteur d'écran
- Dossiers en attente : « Chargement des dossiers… »
- Liste vide : « Les dossiers de cette campagne ne sont pas encore prêts. Réessayez un peu plus tard. », avec
  « Réessayer »
- Lecture des dossiers en échec : « Haversack ne répond pas pour l'instant. Réessayez dans un instant. », avec
  « Réessayer »
- « Réessayer » sous les dossiers les redemande et place le focus sur le titre « Dossiers » ; l'App ne les redemande
  pas d'elle-même

**Liste des documents livrée**

Sous les dossiers, une fois qu'ils sont lus : le nom du dossier ouvert, puis les titres de ses documents, 20 par page, le
plus récemment modifié d'abord (R-LIB-58). La liste est relue à chaque ouverture d'un dossier ou d'une page.

- En attente : « Chargement des documents… »
- Sous le nom du dossier, « Nouveau document », qui ouvre le
  [formulaire](../bibliotheque/ecrans.md#formulaire-dun-nouveau-document)
- Chaque titre est un lien vers l'[écran du document](../bibliotheque/ecrans.md#écran-dun-document), d'où « Retour au
  dossier » revient à la même page, relue une fois l'enregistrement du document répondu
- Dossier vide : « Ce dossier est vide. », puis « Un titre seul suffit pour créer un premier document. »
- Dossier que la campagne n'a pas : « Ce dossier est introuvable. Il n'existe pas, ou vous n'y avez pas accès. »
- Lecture en échec : « Haversack ne répond pas pour l'instant. Réessayez dans un instant. », avec « Réessayer », qui
  redemande la même page et place le focus sur le nom du dossier
- S'il y a plus d'une page : « Précédente », les numéros et « Suivante », des liens, nommés ensemble « Pages de la
  liste ». Les numéros montrés sont le premier, le dernier, le courant et ses deux voisins ; « … » marque un trou, et un
  trou d'un seul numéro le montre. La première page n'a pas « Précédente », la dernière pas « Suivante »
- Pour un lecteur d'écran seulement, une fois la page lue : « Page 2 sur 7 », ou « Documents chargés : 12 » s'il n'y a
  qu'une page
- Changer de page place le focus sur le nom du dossier ; changer de dossier le laisse sur le lien choisi

| Zone | Rôle | Présence | Vue par |
|---|---|---|---|
| Zone de navigation par dossiers | Parcourir l'espace | Toujours visible | MJ |
| Liste des documents | Documents du dossier courant : titre, type, et un repère « privé MJ », « visible » ou « lu par son joueur » (R-LIB-51) ; le plus récemment modifié d'abord (R-LIB-58) | Toujours visible | MJ |
| Zone d'accès à la vue session | Lancer, configurer ou reprendre la session | Toujours visible | MJ |
| Sessions passées | Les sessions terminées : titre, dates et état, la plus récente d'abord | S'il y en a au moins une | MJ |
| Zone d'accès aux paramètres | Archiver, inviter, exporter | Secondaire | MJ |

**Actions**

- Lancer la session → son titre est demandé (RB-06-01), puis la vue session s'ouvre en `LIVE` (UC-06)
- Configurer la vue → la vue session s'ouvre en configuration, sans rien lancer (AR-18)
- Reprendre la session en cours → retour en `LIVE` (AR-09)
- Ouvrir une session passée → la [vue session](../sessions/ecrans.md) s'ouvre en `CLOSED`, ou en lecture pour une
  session `ARCHIVED`
- Créer un document → un petit formulaire demande son titre, puis l'éditeur s'ouvre ; le document va dans le dossier
  courant (UC-04, R-LIB-44)
- Inviter des joueurs → les paramètres s'ouvrent sur le lien ; cette vue ne crée aucun lien (AR-10)

**États**

- Vide : les quatre dossiers sont là ; une invitation propose un premier document ou une session.
- Chargé : dossiers et documents, avec le repère « session en cours » s'il y a lieu.
- Archivé : tout se lit, rien ne se modifie ; un bandeau mène aux paramètres, où le propriétaire peut
  désarchiver, supprimer, ou retirer un accès (R-SPA-10).
- Erreur de réseau : un message non bloquant, « Connexion perdue. Vous pouvez continuer à lire ce qui est déjà
  chargé. » (NFR-OFF-05).

**Accessibilité** : le repère « session en cours » et l'état de synchronisation sont annoncés sans déplacer le
focus (NFR-ACC-02).

**Mode local** : inviter et partager sont visibles mais désactivés, avec
l'[invite à créer un compte](../mode-local/ecrans.md#ar-13--invite-à-créer-un-compte). Lancer une session reste
possible.

## Paramètres de campagne

Le propriétaire renomme, invite, archive, supprime et exporte.

Maquette : [paramètres de campagne](../../../conception/ux/maquettes/sv3-preparation/parametres-campagne/parametres-campagne.dc.html).
Couvre : UC-02, UC-06, UC-11, US-11-01, AR-10, AR-18, AR-22. Espaces : `CAMPAIGN`, `ONE_SHOT`.

| Zone | Rôle | Présence | Vue par |
|---|---|---|---|
| Nom, description et système de jeu | Les modifier (R-SPA-48) | Toujours visible | `OWNER` |
| Vue session | Aperçu des dossiers mis en avant, et renvoi vers leur réglage | Toujours visible | MJ |
| Lien d'invitation | Créer et copier un lien d'espace, avec expiration et nombre d'utilisations. Montre le plus récent des liens d'espace actifs, et renvoie aux autres (R-SPA-55) | Toujours visible | `OWNER` |
| Membres | Ouvre la [gestion des membres](#gestion-des-membres) | Toujours visible | `OWNER` |
| Archivage | Archiver ou désarchiver | Repliée | `OWNER` |
| Suppression | Mettre l'espace en corbeille | Repliée | `OWNER` |
| Export | Télécharger l'espace dans un format ouvert (RB-01-16) | Secondaire | `OWNER` |

**Actions**

- Modifier le nom, la description ou le système de jeu, puis valider → l'espace les porte aussitôt ; sans nom, ou avec
  un texte trop long, le message de la [création](#création-dun-espace) s'affiche sous le champ, et la saisie reste
- Créer un lien → il s'affiche et se copie en un clic, avec un retour discret (UC-11)
- Voir tous les liens actifs → la [gestion des membres](#gestion-des-membres) s'ouvre sur les invitations (R-SPA-55)
- Archiver → l'écran dit les conséquences, puis demande confirmation, sans case à cocher, car archiver se défait
  (RB-02-22) : l'espace passe en lecture seule, ses documents et ses notes restent consultables, et il se désarchive.
  « Les liens d'invitation ne marchent plus tant que l'espace est archivé. »
- Désarchiver → l'espace redevient actif, ou le [message de la limite](#tableau-de-bord) s'affiche (RB-02-23)
- Supprimer → l'écran demande confirmation (R-SPA-11, R-SPA-16) : « L'espace disparaît pour tous, joueurs compris.
  Vous pouvez le restaurer jusqu'au 15 janvier 2027, depuis le tableau de bord. », avec la date réelle
- Archiver ou supprimer pendant une session `LIVE` → l'action est désactivée, avec « Une session est en cours :
  terminez-la d'abord. » et l'accès à la session (RB-02-21, R-SPA-40)
- Exporter → un fichier est téléchargé

**Modes**

| | Espace actif | Espace archivé |
|---|---|---|
| Bandeau | Aucun | « Espace archivé, lecture seule », avec « Désarchiver » |
| Nom, description et système de jeu | Modifiables | Affichés, non modifiables |
| Vue session | Renvoi vers la configuration | Consultable, non modifiable |
| Lien d'invitation | Actif | Inutilisable, et aucun ne se crée ; désarchiver le réactive |
| Membres | Tous les gestes | Retirer un membre, refuser une demande ou révoquer un lien, rien d'autre (R-SPA-10) |
| Archivage | Désactivé pendant une session `LIVE`, avec l'explication (RB-02-21) | Remplacé par « Désarchiver » |
| Suppression | Désactivée pendant une session `LIVE`, avec l'explication et l'accès à la session (R-SPA-40) | Disponible |
| Export | Disponible | Disponible |

**Partage** : un lien ouvre l'espace, il ne change la visibilité d'aucun document.

**États**

- Vide : aucun lien ; le formulaire indique « illimité » pour les utilisations.
- Chargé : le lien d'espace actif le plus récent, avec son échéance et ses utilisations restantes, et l'accès à
  tous les liens actifs.
- Erreur : un message non bloquant, et la saisie est gardée. Pour un lien : « Le lien n'a pas été créé. Vos réglages
  sont gardés : vous pouvez réessayer. »

**Accessibilité** : le lien créé, le nouveau nom, l'archivage et le désarchivage sont annoncés sans déplacer le
focus (NFR-ACC-02).

**Mode local** : le lien est désactivé, avec
l'[invite à créer un compte](../mode-local/ecrans.md#ar-13--invite-à-créer-un-compte). Renommer, archiver, désarchiver
et exporter marchent sans compte et sans limite.

### Gestion des membres

Maquette : [membres](../../../conception/ux/maquettes/sv3-preparation/membres/membres.dc.html). UC-11 et ses quatre
stories en ont besoin pour révoquer un lien, retirer un membre, associer un personnage et accepter un invité devenu
titulaire d'un compte. Il doit montrer :

- les membres, avec leur nom, leur état et leurs personnages ; un membre peut en avoir plusieurs ;
- les demandes `PENDING`, à accepter ou refuser ;
- les invitations, d'espace et de session, avec leur état et leurs utilisations restantes ; chaque lien actif a
  « Copier » et « Révoquer » (R-SPA-55), ou « Révoquer » seul dans un espace archivé ;
- les membres retirés, à réinviter.

Retirer un membre affiche : « Le personnage de ce joueur reste dans l'espace. Seul l'accès est retiré. » Si un
lien actif existe encore, l'écran propose aussi de le révoquer (R-SPA-23).

Refuser une demande affiche : « Mehdi ne devient pas membre, mais garde sa session jusqu'à l'échéance de son accès. »
(R-SPA-51)

Accepter une demande au-delà de la limite affiche : « La limite de 6 joueurs par session est atteinte. » La demande
reste en attente. L'écran dit « Retirez un membre. », avec le lien « Voir l'offre Pro » à côté (RB-09-21).

Cet écran fait partie du MVP : il s'ouvre depuis les paramètres. Un lien se crée dans les paramètres, pas ici.

## Espace personnel

La personne capture et range son contenu hors campagne.

Maquette : [espace personnel](../../../conception/ux/maquettes/sv4-espace-personnel/vue-espace-personnel/vue-espace-personnel.dc.html).
Couvre : UC-01, UC-04, UC-05, US-02-00, AR-11, AR-14, AR-15, AR-16, AR-17, AR-20. Espaces : `PERSONAL`.

| Zone | Rôle | Présence | Vue par |
|---|---|---|---|
| Phrase d'intention | « Vos notes et contenus, hors campagne » | Toujours visible | Propriétaire |
| Zone de navigation par dossiers | « Non classés » au départ, puis les dossiers de la personne | Toujours visible | Propriétaire |
| Liste des documents | Documents du dossier courant, titre et type, le plus récemment modifié d'abord (R-LIB-58). Aucun repère de visibilité : rien ne se partage ici | Toujours visible | Propriétaire |
| Export | Télécharger l'espace dans un format ouvert (RB-01-16) | Secondaire | Propriétaire |

**Actions**

- Capturer une idée → un petit formulaire demande son titre, puis l'éditeur s'ouvre (R-LIB-44) ; sans dossier choisi,
  elle va dans « Non classés »
- Ranger → créer, renommer ou supprimer un dossier, déplacer un document (UC-05)
- Ranger un document dans une campagne → l'écran demande confirmation (R-LIB-37) : « Ses liens ne suivent pas. Il
  arrive en privé MJ. L'original va à la corbeille. » En mode local, l'original est effacé, et l'écran le dit
- Exporter → un fichier est téléchargé

**États**

- Vide : « Non classés » seul, visible même vide, et une invitation à écrire.
- Chargé : l'arborescence de la personne.
- Erreur de réseau : « Connexion perdue. Votre saisie est gardée et partira au retour du réseau. » (NFR-OFF-05)

**Accessibilité** : la création et le déplacement d'un document sont annoncés sans déplacer le focus
(NFR-ACC-02).

**Absents** : vue session, partage, invitation, membres, archivage et suppression (AR-14).

**Après le MVP** : « Mes scénarios », un raccourci vers les scénarios réutilisables (UC-13).

## Arbitrages

### AR-10 — Place du lien d'invitation

**Décision** : un lien se crée là où l'acte a lieu. Le lien de session est dans la vue session : on l'envoie en
jouant. Le lien d'espace est dans les paramètres de campagne : on l'envoie en préparant. Il demande un compte et
crée un membre ; seul le lien de session fait entrer un invité. L'écran des membres s'ouvre
depuis les paramètres ; il copie et révoque les liens, sans en créer. La vue de l'invité et celle du membre sont au
MVP ; seules les notes du joueur viennent après.

**Raison** : partager avec des joueurs (UC-08, UC-09) demande au moins un lien et une vue joueur de base. Révoquer
et associer un personnage demandent l'écran des membres. Un seul endroit par lien évite deux écrans qui se
contredisent.

**Écarté** : tout dessiner d'emblée, sans avoir validé l'essentiel ; ne rien dessiner, car le partage ne
marcherait pas ; créer le même lien à plusieurs endroits.

**Condition de retour** : quand les notes du joueur entrent en réalisation.

### AR-14 — Surface réduite de l'espace personnel

**Décision** : l'espace personnel est une vraie destination dès le MVP, avec dossiers, éditeur et recherche. La
vue session, les joueurs, le partage et les membres en sont absents, pas grisés.

**Raison** : une seule personne y entre. Une fonction grisée laisserait croire qu'on peut la débloquer.

**Écarté** : préparer le modèle et n'ouvrir l'espace qu'après le MVP ; la même surface qu'une campagne, avec
des fonctions grisées.

**Condition de retour** : aucune.

### AR-15 — Capture immédiate à la première ouverture

**Décision** : une personne qui entre sans compte arrive là où elle peut écrire tout de suite. Ce qu'elle écrit
va dans son espace personnel. Créer une campagne est proposé, jamais imposé. Un nouveau compte sans donnée
locale arrive, lui, sur la création d'une campagne (UC-10), ou dans l'espace dont il a ouvert le lien.

**Raison** : Nadia et Rémi veulent essayer sans étape préalable. Celui qui crée un compte d'emblée a déjà un
projet de partie.

**Écarté** : un tableau de bord vide, qui remet une étape avant l'usage ; un choix « capturer ou créer » à
l'arrivée.

**Condition de retour** : les entretiens, qui diront si ce premier écran convient.

### AR-17 — Espace personnel hors du compteur

**Décision** : le compteur ne porte que sur les espaces partagés actifs. L'espace personnel est à part,
visiblement hors quota, jamais bloqué ni grisé.

**Raison** : le compter ferait croire au MJ qu'il lui reste une place de moins (RB-02-19).

**Écarté** : l'espace personnel dans le compteur ; la même liste sans aucune marque.

**Condition de retour** : aucune sur le principe. La forme est une carte en tête, marquée « hors quota ».

### AR-21 — Libellé « Pro »

**Décision** : l'offre payante s'appelle « Pro » à l'écran, partout.

Au MVP, « Voir l'offre Pro » ouvre une page qui décrit l'offre et dit qu'elle n'est pas encore en vente. Elle ne
demande ni adresse, ni paiement.

**Raison** : c'est déjà le mot de la vision. `PRO` est un nom de code.

**Écarté** : « Premium », un second mot pour la même chose ; « Payant », peu engageant.

**Condition de retour** : aucune.

### AR-22 — Espaces archivés

**Décision** : on retrouve un espace archivé au tableau de bord, et on le désarchive dans ses paramètres, là où
on l'a archivé. Le refus à la limite reprend le message de la création.

**Raison** : seul le tableau de bord montre tous les espaces. Un geste et son inverse sont au même endroit. Un
espace archivé se lit encore, donc ses paramètres restent accessibles.

**Écarté** : désarchiver depuis le tableau de bord, un second endroit pour le même geste ; lister les archives
dans les paramètres, qui sont ceux d'un espace déjà trouvé ; fermer l'accès à un espace archivé.

**Condition de retour** : aucune.
