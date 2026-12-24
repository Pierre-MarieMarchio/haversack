---
type: feature
title: "Bibliothèque : écrans"
description: Ce que le MJ voit et peut faire dans la navigation par dossiers, l'éditeur de document et l'éditeur de scénario.
---

# Bibliothèque : écrans

La [vue campagne](../espaces/ecrans.md#vue-campagne) ouvre déjà un dossier, liste les titres de ses documents par pages,
et [crée un document](#formulaire-dun-nouveau-document), qui s'écrit sur [son écran](#écran-dun-document). De ces trois
écrans, seul l'[éditeur de document](#éditeur-de-document) est codé en partie ; ranger un document, le reste de la
navigation par dossiers et l'éditeur de scénario sont à coder. Les trois écrans sont tous côté MJ, en préparation. Ce
qu'ils partagent avec les autres est dans [l'interface](../../reference/interface.md). Un joueur lit les documents dans la
vue joueur, décrite par la feature sessions, sans jamais voir les dossiers (AR-03).

## Navigation par dossiers

Le MJ parcourt les dossiers de son espace, voit les documents de chacun et en crée de nouveaux.

Maquette : [navigation par dossiers](../../../conception/ux/maquettes/sv3-preparation/navigation-dossiers/navigation-dossiers.dc.html),
et [corbeille](../../../conception/ux/maquettes/sv3-preparation/corbeille/corbeille.dc.html).
Couvre : UC-05, UC-04, AR-11, AR-16, AR-20. Espaces : `CAMPAIGN`, `ONE_SHOT`, `PERSONAL`.

| Zone | Rôle | Présence | Vue par |
|---|---|---|---|
| Zone de navigation par dossiers | Les dossiers de l'espace, dans l'ordre choisi. « Non classés » y est un dossier comme un autre, placé à la fin | toujours visible ; « Non classés » masqué s'il est vide, sauf s'il est le seul dossier de l'espace (R-LIB-22) | MJ |
| Liste des documents | Titre et type des documents du dossier choisi, le plus récemment modifié d'abord (R-LIB-58). Dans un espace partagé, chaque ligne montre « privé MJ », « visible » ou « lu par son joueur » (R-LIB-51). Dans un dossier dont le type par défaut est scénario, elle montre aussi le statut, avec un filtre par statut (R-LIB-52) | toujours visible | MJ |
| Corbeille | Documents supprimés, avec le temps qu'il leur reste | à la demande | MJ |

**Actions**

- Ouvrir un dossier → ses documents s'affichent (UC-05)
- Créer un document dans le dossier ouvert → un petit formulaire demande son titre, puis l'éditeur s'ouvre ; le
  document est dans ce dossier. S'il a un modèle, le document en part et en prend le type (R-LIB-44, R-LIB-56)
- Créer une note rapide → l'éditeur s'ouvre aussitôt, avec la date pour titre et le type note
  (R-LIB-07)
- Ouvrir un document → l'éditeur s'ouvre (UC-04)
- Filtrer les scénarios par statut → seuls ceux de ce statut restent dans la liste (R-LIB-52, US-03-06)
- Créer un dossier, avec un nom et, si le MJ le veut, un type et un modèle par défaut → il apparaît en fin de liste
  (UC-05)
- Renommer un dossier, quel qu'il soit → le nom change, les documents restent (UC-05 A1, AR-20)
- Changer l'ordre d'un dossier, par son numéro → l'ordre est gardé (UC-05 A2)
- Régler le type et le modèle par défaut d'un dossier → les prochains documents en tiennent compte (UC-05)
- Supprimer un dossier vide → il disparaît. S'il contient des documents, une surface de confirmation donne
  leur nombre et demande leur destination, sans choix fait d'avance (UC-05 E2, E3)
- Déplacer un document par sa ligne, ou plusieurs en cochant leurs lignes → ils quittent le dossier pour le dossier
  choisi (UC-05, AR-11)
- Ranger un document de l'espace personnel dans une campagne → le MJ choisit la campagne ; l'écran dit que les liens
  vers d'autres documents seront abandonnés, puis le document est copié dans la campagne, privé MJ, et l'original part
  à la corbeille (R-LIB-37)
- Supprimer un document → il part à la corbeille, d'où on peut le restaurer pendant 30 jours (UC-04 A7)
- Restaurer un document depuis la corbeille → il retrouve son dossier, ses liens et sa visibilité. S'il était
  partagé, l'écran rappelle d'abord que les joueurs le verront de nouveau, et demande de confirmer (R-LIB-29)

**États**

- Vide : le dossier n'a pas de document ; une invite propose d'en créer un, avec un titre seul.
- Chargé : la liste montre le titre et le type de chaque document, et sa visibilité dans un espace partagé.
- Aucun scénario du statut choisi : la liste le dit et propose de retirer le filtre.
- Espace archivé : tout se lit, rien ne se modifie. La corbeille reste visible, mais rien ne s'y restaure
  (R-LIB-31).
- Erreur : sans réseau, une notification non bloquante le signale. Les dossiers et les documents déjà
  chargés restent lisibles ([NFR-OFF-05](../../reference/exigences.md#nfr-off-05--perte-de-réseau-pendant-la-préparation-en-ligne)).

**Accessibilité** : l'ajout et le déplacement d'un document sont annoncés sans déplacer le focus
(NFR-ACC-02). Tout se fait au clavier (NFR-ACC-01). Ordre de lecture : dossiers, puis documents.

**Mode local** : tout fonctionne sans compte, sauf la corbeille : supprimer efface aussitôt, après confirmation
(R-LOC-34).

**Après le MVP** : réordonner les dossiers par glisser-déposer.

## Formulaire d'un nouveau document

Le bouton « Nouveau document » est sous le nom du dossier ouvert, que le dossier soit vide ou non. Il ouvre une fenêtre
(R-LIB-44). Un dossier que la campagne n'a pas ne le montre pas. Une [recherche sans
résultat](../recherche/ecrans.md#ce-qui-est-livré) ouvre la même fenêtre, le titre cherché déjà rempli, dans le dossier
ouvert ou, depuis un document, dans celui de ce document.

**Textes livrés**

- Titre de la fenêtre : « Nouveau document », puis « Dans le dossier Personnages. », avec le nom du dossier où le
  document sera créé
- Champ « Titre » ; boutons « Annuler » et « Créer »
- Sans titre : sous le champ, « Donnez un titre à votre document pour continuer. »
- Titre trop long : sous le champ, « 500 caractères au plus. » ; les espaces du début et de la fin ne comptent pas
  (R-LIB-01)
- Document de trop : « Cette campagne a atteint sa limite de 2 000 documents. Ce document n'a pas été créé. », pour le
  refus `document.limitReached` (R-LIB-62)
- Création en échec, quelle qu'en soit l'autre cause : « La création n'a pas abouti. Votre titre est conservé — vous
  pouvez réessayer. »

**Comportement**

- À l'ouverture, le curseur est dans « Titre » ; fermée par « Annuler » ou Échap, la fenêtre rend le focus au bouton
  qui l'a ouverte
- Chaque ouverture part sans message : d'un champ vide par « Nouveau document », du titre cherché depuis la recherche
- Après un refus, la fenêtre reste ouverte et la saisie reste ; on peut renvoyer. Deux envois du même formulaire ne
  créent qu'un document
- Réussite : la fenêtre se ferme et le document s'ouvre dans l'éditeur. « Précédent » ramène à l'écran d'où l'on vient,
  le dossier ou le document
- La fenêtre fermée pendant l'envoi n'annule pas la création : le document ne s'ouvre pas, la liste du dossier ouvert est
  relue et les nombres des dossiers aussi. Il en va de même si un autre dossier est ouvert avant la réponse : la fenêtre
  se ferme, et le document n'est pas ouvert. Depuis un document, l'écran reste tel quel, et la recherche affichée est
  redemandée
- L'écran quitté avant la réponse, rien ne se passe

## Écran d'un document

Un document s'ouvre à `/spaces/<spaceId>/documents/<documentId>`, pour une personne connectée, et s'y écrit. De
l'[éditeur de document](#éditeur-de-document), il a le titre, qui se corrige sur place, et le contenu, avec la [page de
texte et sa barre](#la-page-de-texte-et-sa-barre).

**Textes livrés**

- Titre : celui du document une fois lu ; d'ici là, « Haversack », caché à la vue et lu par un lecteur d'écran. Une
  fois l'éditeur là, le titre est aussi un champ, nommé « Titre » pour un lecteur d'écran seulement, souligné d'un filet
- Sous le champ du titre, au moment où le titre serait parti : « Donnez un titre à votre document pour continuer. »,
  « 500 caractères au plus. », ou « Ce titre a changé ailleurs. Le vôtre n'est pas enregistré : copiez-le, puis
  rechargez la page. »
- En attente du document, puis de l'éditeur pour un document vide : « Chargement du document… »
- Une fois le document lu, sous son titre, la [barre de recherche](../recherche/ecrans.md#ce-qui-est-livré)
- État de la saisie, titre et texte, sous la barre de recherche, avec le texte : « Enregistrement… », « Enregistré »,
  « Non enregistré ». Un titre refusé ou changé ailleurs ne se dit que sous son champ
- Sous l'état, tant que la saisie n'est pas enregistrée, le message de la cause :
  - trop lourd : « Ce document dépasse 1 Mio : il n'est pas enregistré. Votre texte reste à l'écran. » ;
  - texte changé ailleurs : « Ce document a changé ailleurs. Votre saisie n'est pas enregistrée : copiez-la, puis
    rechargez la page. » ;
  - autre échec, du titre ou du texte : « Votre saisie n'est pas enregistrée. Elle reste à l'écran — vous pouvez
    réessayer. », avec « Réessayer »
- Départ d'un document dont la saisie n'est pas enregistrée, refusée, en échec ou toujours en route après 30 secondes,
  dans une fenêtre : « Votre saisie n'est pas enregistrée. », avec « Rester » et « Partir et perdre la saisie »
- Contenu plus récent que l'App : « Ce document vient d'une version plus récente d'Haversack. Rechargez la page pour le
  modifier. », avec « Recharger »
- Éditeur non chargé : « L'éditeur n'a pas pu s'ouvrir. Vous pouvez lire le document, ou réessayer. », avec
  « Réessayer »
- Document que la campagne n'a pas : « Ce document est introuvable. Il n'existe pas, ou vous n'y avez pas accès. »
- Lecture en échec : « Haversack ne répond pas pour l'instant. Réessayez dans un instant. », avec « Réessayer », qui
  relit le même document et place le focus sur le titre
- Une fois le document lu, « Retour au dossier » : son dossier, à la page de la liste d'où l'on vient, ou la première si
  l'écran s'ouvre autrement
- Tant que le document n'est pas lu, introuvable ou en échec : « Retour à la campagne »

**Comportement**

- L'éditeur est chargé à part, quand un document s'ouvre. En attendant, un document qui a du texte se lit
- Le titre et le texte partent deux secondes après la dernière frappe (R-LIB-49), et aussitôt quand le document est
  quitté, que l'onglet est caché ou qu'on sort du champ du titre. La fermeture de l'onglet avec une saisie non envoyée
  est à coder (R-LIB-50)
- Ils partagent la version du document : un envoi à la fois, le texte puis le titre, et un titre qui échoue ne retient
  pas le texte
- Le champ du titre passe à la ligne quand le titre est long, mais un titre enregistré tient sur une ligne : Entrée,
  avec ou sans Maj, sauf pendant la composition d'un accent ou d'un idéogramme, met le focus dans le texte, ce qui envoie
  le titre. Un saut de ligne collé ou déposé reste visible tant qu'on est dans le champ, et devient une espace dans le
  titre enregistré, puis à l'écran en sortant du champ
- Le titre part sans les espaces du début et de la fin, que le champ montre jusqu'à ce qu'on en sorte
- Un titre vide ou trop long n'est pas envoyé : le dernier titre valide reste enregistré, et le message sous le champ
  disparaît dès que le titre redevient valide
- Quand le titre enregistré change, la [recherche](../recherche/ecrans.md#ce-qui-est-livré) affichée est redemandée
- Un document se quitte par un lien, « Retour », « Précédent » du navigateur ou le passage à un autre document : l'écran
  envoie la saisie et attend la réponse, puis part. « Retour » relit donc la liste une fois l'enregistrement répondu.
  Sans rien à envoyer, le départ est immédiat
- Si le titre ou le texte n'a pas pu être enregistré, la fenêtre de départ s'ouvre. « Rester » ou Échap ne change rien :
  ni l'adresse, ni la saisie, ni « Annuler ». Un second départ, avant que le premier soit réglé, le remplace : il n'y a
  qu'une fenêtre, et « Partir et perdre la saisie » suit le dernier
- La [recherche](../recherche/ecrans.md#ce-qui-est-livré) ne touche ni à l'éditeur ni à « Annuler ». Choisir un autre
  résultat et « Ouvrir les dossiers » depuis elle sont des départs comme les autres ; choisir le document déjà ouvert
  n'en est pas un
- « Créer » depuis la recherche règle la saisie comme un départ, avant la fenêtre de création : elle est envoyée
  d'abord, et la fenêtre de départ s'ouvre si elle ne peut pas l'être. Après « Rester », rien n'est créé. « Partir et
  perdre la saisie » n'abandonne encore rien : la création annulée ou refusée, la saisie est toujours là, à modifier et à
  enregistrer, et le départ suivant redemande. Le document créé, l'écran l'ouvre sans redemander, et la saisie est alors
  abandonnée. Un autre départ demandé avant que la saisie soit réglée remplace la création
- Si ce qui avait le focus s'est refermé avec la recherche, « Rester » le met sur le titre
- Un départ attend 30 secondes au plus pour tout ce qui reste à envoyer, un conflit et sa relecture compris ; un second
  départ pendant l'attente ne la prolonge pas. Passé ce délai, la fenêtre s'ouvre sans couper l'envoi en route, et
  « Rester » le laisse aboutir
- « Partir et perdre la saisie » coupe l'envoi en route, avec la relecture et le renvoi qui l'attendaient, et plus rien
  n'est envoyé du document quitté. Ni la fenêtre, ni la fin de la session, ni l'onglet caché ne coupent un envoi. Si le
  serveur l'avait déjà reçu en entier et l'écrit après que le document a été relu, la frappe suivante le dit changé
  ailleurs, et n'écrase rien
- Si tout finit par être enregistré pendant que la fenêtre est ouverte, par l'envoi resté en route, par la saisie faite
  pendant l'attente ou par l'onglet caché, elle se ferme et le dernier départ demandé se poursuit
- Une session finie ne retient pas le départ : la saisie non envoyée est perdue, et l'App revient à l'accueil. La garder
  est à coder (R-ACC-23)
- Un envoi, comme la relecture qui suit un conflit, sans réponse au bout de 3 minutes est abandonné, renouvellement de
  la session compris. La saisie reste à envoyer : elle part à la frappe suivante, à « Réessayer », au départ, quand
  l'onglet est caché ou qu'on sort du champ du titre
- Un message d'échec reste jusqu'à ce que la saisie soit enregistrée, même pendant un nouvel envoi. « Réessayer » envoie
  aussitôt et met le focus dans le texte. Dans tous les cas, on peut continuer à écrire
- Après un refus de version, l'écran relit le document et compare le titre et le texte séparément (R-LIB-48). Un titre
  changé ailleurs s'affiche s'il n'est pas en cours de correction ici ; un texte changé ailleurs n'est jamais écrasé, et
  l'écran le dit dès qu'il y a une saisie à perdre, au plus tard à la frappe suivante. Le champ changé ailleurs n'est
  plus envoyé tant que l'écran reste ouvert, et l'autre continue de s'enregistrer. Le choix entre les deux versions est
  à coder
- L'état, le message et la barre restent en vue ensemble au-dessus du texte quand la page défile
- Un contenu plus récent que l'App se lit sans se modifier : l'éditeur n'est pas chargé et rien n'est envoyé (R-LIB-61).
  « Recharger » recharge la page
- Le titre ne se corrige que quand le texte s'écrit : sans éditeur, qu'il soit attendu, non chargé ou exclu par un
  contenu plus récent, le titre se lit seulement
- L'éditeur non chargé laisse lire. Son « Réessayer » vérifie que le serveur répond, puis recharge la page ; sans réponse,
  le message et la lecture restent
- D'un document à un autre, rien ne passe : ni la saisie en attente, titre compris, ni un envoi refusé, ni « Annuler »

**Accessibilité**

- À l'ouverture, le focus va sur le titre, sans entrer dans son champ, et il y reste quand le champ arrive. Pour un
  document vide, le curseur passe ensuite dans le texte, dès que l'éditeur est là, sauf si le focus a été mis ailleurs ;
  la maquette le met dans le titre. Ni un enregistrement ni un titre relu ne le déplacent
- L'ordre au clavier est « Retour au dossier », le titre, la recherche, la barre, puis le texte : le champ du titre est
  un arrêt de tabulation
- Le titre de l'écran garde pour nom le titre enregistré, même pendant sa correction. Le message sous le champ est
  annoncé sans déplacer le focus
- Un lecteur d'écran n'annonce que « Enregistré » et « Non enregistré », quand l'un remplace l'autre : une pause
  d'écriture suivie d'un envoi réussi ne dit rien
- Un message d'échec est annoncé quand il apparaît, et pas à chaque envoi qui échoue de la même façon. La fenêtre de
  départ s'ouvre sur « Rester », et fermée par « Rester » ou Échap, rend le focus où il était

## Éditeur de document

Le MJ crée ou modifie un document : un titre, des blocs libres, et le reste s'il le veut.

Maquette : [éditeur de document](../../../conception/ux/maquettes/sv3-preparation/editeur-document/editeur-document.dc.html).
Couvre : UC-04, UC-07, AR-11, AR-19. Espaces : `CAMPAIGN`, `ONE_SHOT`, `PERSONAL`.

| Zone | Rôle | Présence | Vue par |
|---|---|---|---|
| En-tête du document | Titre, seul champ obligatoire, et type, « Aucun type » au départ | toujours visible | MJ |
| Contenu libre | Les blocs, les uns sous les autres | toujours visible, jamais repliée (AR-19) | MJ |
| Propriétés | Champs du type choisi | seulement si le type en a ; repliée par défaut. Au MVP, seul le scénario en a, et elles sont dans [son éditeur](#éditeur-de-scénario) | MJ |
| Visibilité et métadonnées | Privé MJ ou visible par les joueurs, avec « lu par son joueur » sur une fiche privée associée à un joueur (R-LIB-51) ; dossier, tags, « Utiliser comme modèle » | configurable | MJ |
| Documents liés | Titres des documents cités, cliquables, et champ « + lier un document ». Un document en corbeille y est marqué, avec « Restaurer » (R-LIB-20) | repliée par défaut | MJ |

Rester sans type est un choix normal, pas un document incomplet.

**Actions**

- Corriger le titre → il est enregistré comme le texte, et en sortant de son champ ; un titre vide ou trop long est
  refusé, et le dernier titre valide reste (UC-04 E1, R-LIB-01, R-LIB-49)
- Choisir un type → ses propriétés apparaissent ; les blocs ne changent pas (UC-04 A2)
- Changer ou retirer le type d'un scénario dont des propriétés sont remplies → l'écran nomme celles qui seront
  perdues et demande de confirmer ; annuler ne change rien (R-LIB-39)
- Écrire → le document s'enregistre deux secondes après la dernière frappe, et quand on le quitte (R-LIB-49)
- Mettre en forme un texte, par la [barre](#la-page-de-texte-et-sa-barre) au-dessus de lui → deux niveaux de titre,
  listes à puces et numérotées, gras et italique, retrait d'un élément de liste ; annuler et rétablir ce qui y est écrit
- Ajouter un bloc, à la fin ou entre deux autres → un menu propose texte, liste, image et séparateur ;
  checklist et tableau viennent ensuite, [dans le MVP](domaine.md#blocs) (UC-04). Le « + » entre deux
  blocs et la poignée d'un bloc apparaissent au survol ou au focus ; le « + » de fin reste visible. Taper « / » ouvre le
  même menu
- Écrire, sélectionner et annuler d'un bout à l'autre du document, sans choisir de bloc. On peut toujours écrire avant et
  après une image (R-LIB-60)
- Monter, descendre ou supprimer un paragraphe, une liste, une image ou un séparateur, à la souris ou au clavier → l'ordre change, et le changement est
  annoncé (NFR-ACC-01, NFR-ACC-02)
- Ajouter ou retirer un tag → le document le porte ou non (UC-04)
- Lier un document, en cherchant son titre → il apparaît dans les documents liés (UC-04)
- Restaurer un document lié qui est en corbeille → il redevient un lien ordinaire, avec le même rappel que dans la
  [navigation par dossiers](#navigation-par-dossiers) s'il était partagé (R-LIB-20, R-LIB-29)
- Ajouter une image → elle part par l'API, contrôlée pendant l'envoi ; l'éditeur reste utilisable. Acceptée, elle
  s'affiche aussitôt (R-LIB-53)
- Changer de dossier → le document quitte l'ancien (UC-05). Depuis l'espace personnel, le ranger dans une campagne
  suit la [navigation par dossiers](#navigation-par-dossiers) (R-LIB-37)
- Utiliser comme modèle → le document devient proposé dans les réglages des dossiers (UC-05)
- Supprimer → le document part à la corbeille, et l'éditeur se ferme (UC-04 A7)

**États**

- Vide : le titre, et un texte prêt à écrire. Le document est déjà enregistré, privé MJ.
- Chargé : tout ce qui a été enregistré, avec la mention « Enregistré ».
- Depuis un modèle : une mention dit que le document part d'une copie.
- Note d'une session archivée : elle se lit, et une mention dit pourquoi rien ne s'y modifie. Seul son dossier peut
  changer (R-SES-35).
- Espace archivé : tout se lit, rien ne se modifie, et une mention dit pourquoi. Désarchiver se fait dans les
  paramètres de l'espace, par son propriétaire.
- Erreur : sans réseau, une notification non bloquante le signale. Le MJ continue d'écrire ; tout part au
  retour, dans l'ordre de saisie
  ([NFR-OFF-05](../../reference/exigences.md#nfr-off-05--perte-de-réseau-pendant-la-préparation-en-ligne)).
- Document trop lourd : l'enregistrement est refusé, un message donne la limite, et le texte reste à l'écran
  (R-LIB-45).
- Contenu plus récent que l'application : le document se lit sans se modifier, et l'écran propose de recharger (R-LIB-61).
- Image refusée, trop lourde, d'un format non permis ou sans place : un message dit aussitôt pourquoi, et le document
  ne change pas (R-LIB-53, R-SPA-42).
- Onglet fermé hors ligne avec une saisie non envoyée : le navigateur avertit avant de fermer (R-LIB-50).
- Conflit : le même champ, le titre ou le texte, a changé ailleurs. Le MJ choisit « Garder ma version » ou « Prendre la
  version enregistrée ». La saisie écartée reste affichée jusqu'au choix, pour être copiée (R-LIB-48).

**Accessibilité** : l'ajout, le retrait et le déplacement d'un bloc, et le changement de visibilité, sont
annoncés sans déplacer le focus (NFR-ACC-02). Ordre de lecture : titre, contenu, propriétés, visibilité.

**Partage**

- Partager demande une confirmation : « visible par tous les membres et les invités actifs » (UC-08). Le
  document le reste jusqu'au retrait.
- Retirer le partage le rend privé aussitôt.
- L'éditeur partage, il n'épingle pas : épingler est un geste de la vue session, et les deux sont
  indépendants (AR-12).
- Dans un espace personnel, le partage est absent : il n'y a pas de joueurs.

**Mode local** : écrire, typer, ranger et lier marchent sans compte. Le partage et l'image y sont désactivés : ils
demandent un compte, et une invite contextuelle le dit (RB-01-06, R-LOC-33, AR-13).

**Après le MVP** : la zone « Référencé par », sous les documents liés, repliée, en lecture seule (AR-11,
US-04-06) ; les types personnalisés.

### La page de texte et sa barre

**Textes livrés**

- Zone d'écriture, nommée pour un lecteur d'écran : « Texte du document »
- Document vide : « Écrivez ici. Votre texte s'enregistre tout seul. »
- Barre, nommée « Mise en forme ». De gauche à droite, en quatre groupes : « Annuler » et « Rétablir » ; le menu de
  style ; « Gras » et « Italique » ; « Liste à puces », « Liste numérotée », « Diminuer le retrait » et « Augmenter le
  retrait »
- Menu de style, nommé pour un lecteur d'écran « Style du texte : » suivi du style en cours, et en infobulle « Style du
  texte » : « Texte », « Titre 1 » avec « # », « Titre 2 » avec « ## ». Sur une sélection qui en mêle, il montre
  « Plusieurs styles »
- Les autres boutons sont des icônes. Chacune a son nom, et en infobulle ce nom avec son raccourci :

| Nom | Raccourci | Sur un Mac ou un iPad |
|---|---|---|
| « Annuler » | Ctrl+Z | ⌘Z |
| « Rétablir » | Ctrl+Y | ⇧⌘Z |
| « Gras » | Ctrl+B | ⌘B |
| « Italique » | Ctrl+I | ⌘I |
| « Liste à puces » | Ctrl+Maj+8 | ⇧⌘8 |
| « Liste numérotée » | Ctrl+Maj+7 | ⇧⌘7 |
| « Diminuer le retrait » | Alt+Maj+← | ⌥⇧← |
| « Augmenter le retrait » | Alt+Maj+→ | ⌥⇧→ |

**Comportement**

- La barre reste au-dessus du texte, en vue quand la page défile. La maquette en dessine une par bloc, en toutes
  lettres : « Titre 1 », « Titre 2 », « • Liste », « 1. Liste », « G » et « I ». La page a une seule barre, car le MJ ne
  choisit jamais un bloc pour écrire, avec un menu de style, des icônes, « Annuler » et « Rétablir »
- À la largeur d'un document, `48rem`, la barre tient sur une ligne, ses groupes séparés d'un trait. Plus étroite, elle
  passe à la ligne par groupes entiers, et tient sur deux lignes à 360 px. Le bouton du menu a une largeur fixe : aucun bouton ne bouge quand le style change
- La barre est une seule étape de tabulation, menu compris ; les flèches gauche et droite vont d'un bouton à l'autre, et
  tournent aux deux bouts. Échap depuis la barre ramène au texte, sélection gardée, sans rien fermer de la recherche
- Le menu s'ouvre par Entrée, Espace ou ↓, sur le style en cours ; ↑ et ↓ y avancent. Un style choisi, au clavier ou à la
  souris, ramène au texte. Échap ferme le menu et garde le focus sur son bouton ; Tab le ferme et va au texte
- Un bouton garde le focus, pour être pressé plusieurs fois. Il dit s'il est enfoncé ; sans effet, comme « Annuler » sur
  un document qu'on vient d'ouvrir, il le dit et garde le focus. Un clic dans la barre garde la sélection du texte
- Une infobulle se montre quand le pointeur reste 500 ms sur un bouton, et aussitôt à son focus au clavier, pas quand son
  menu est ouvert ; Échap la ferme, un appui du pointeur aussi
- « Annuler » et « Rétablir » défont et refont ce qui est écrit dans le texte, pas une correction du titre
- Un style s'applique à toute la sélection. Celui qui est en cours, rechoisi, ne change rien, et « Annuler » n'a rien à
  défaire. « Texte » ne change que les titres : un élément de liste reste dans sa liste, qu'il quitte par son bouton. Un
  titre choisi sur une sélection qui contient une liste en fait des titres, hors de la liste, qu'un seul « Annuler » rend
- Tab et Maj+Tab sortent du texte. Alt+Maj+→ et Alt+Maj+← changent le retrait d'un élément de liste
- Maj+Entrée fait un paragraphe, comme Entrée
- « # » et « ## » suivis d'une espace font un titre 1 ou 2, « - » une liste à puces, « 3. » une liste numérotée à partir
  de 3 ; « 0. » la commence à 1
- Retour arrière au début d'un titre, sans sélection, le ramène en « Texte », gras et italique gardés. Un second joint la
  ligne à ce qui la précède, comme pour un paragraphe : après une liste, il en fait un élément. Juste après « # » ou
  « ## » suivis d'une espace, le premier rend ces signes. Retour arrière avec Maj ou Ctrl (⌘ sur un Mac ou un iPad) fait
  de même, et sur ces deux-ci ⌥⌫ et Ctrl+H
- Ctrl+Alt+0, 1 et 2 (⌥⌘ sur un Mac ou un iPad) donnent « Texte », « Titre 1 » et « Titre 2 » comme le menu, sauf que 1
  et 2 rendent en « Texte » un titre déjà de ce niveau. Ils agissent là où le clavier le permet et ne sont pas affichés :
  sous Windows, un clavier français se sert de ces touches pour écrire un caractère, comme « @ », qui s'écrit sans
  changer le style. C'est pourquoi le menu montre « # » et « ## », qui marchent sur tous les claviers
- Une liste a 5 niveaux au plus (R-LIB-63) : plus profonde au collage, elle y est ramenée, sans perdre de texte
- Un collage garde les titres, les listes, le gras et l'italique ; le reste devient du texte (R-LIB-64). Un `h1` ou un
  `h2` venu d'ailleurs donne un titre 1 ou 2, chacune de ses lignes aussi, sauf celles d'une liste qu'il contient ; un
  saut de ligne donne un paragraphe. Un texte brut se colle tel quel. Une liste copiée de Word sur poste, qui n'est pas
  écrite comme une liste, devient des paragraphes avec leur puce
- Un saut de ligne est celui que la source montre : un `<br>`, un retour à la ligne d'un texte préformaté (`<pre>`, ou
  un style `white-space` qui le garde), ou un élément que le navigateur met en bloc, par sa balise ou par son style
  `display`. Ailleurs, un retour à la ligne reste une espace. Entre deux paragraphes, un seul `<br>` n'ajoute pas de
  ligne vide : leur espacement la montre déjà
- Un collage garde les lignes de texte de la source, dans leur ordre ; chaque cellule d'un tableau en fait une. Les
  lignes vides ne sont pas toutes fidèles. Il peut s'en ajouter une pour un paragraphe, un titre ou un élément de liste
  vide, pour un élément de liste qui commence par un titre, et pour une liste qui contient autre chose que des éléments.
  Il peut en manquer une pour une cellule qui ne contient qu'un saut de ligne, ou pour un texte préformaté fait de
  blancs seuls. Des éléments que `flex` ou `grid` range côte à côte se suivent ligne après ligne. Une ligne que la
  source montre d'un seul tenant est coupée par un `div` en `display: inline` ou `inline-block`, et par un `<output>`
- Le titre 1 se montre sous le titre du document, en `h2`, et le titre 2 en `h3`, en écriture comme en lecture

## Éditeur de scénario

Le MJ structure un scénario : informations générales, scènes, documents liés. C'est l'éditeur de document,
avec ce qui suit en plus.

Maquette : [éditeur de scénario](../../../conception/ux/maquettes/sv3-preparation/editeur-scenario/editeur-scenario.dc.html).
Couvre : UC-03, AR-19. Espaces : `CAMPAIGN`, `ONE_SHOT`, `PERSONAL`.

| Zone | Rôle | Présence | Vue par |
|---|---|---|---|
| Informations générales | Titre, résumé, contexte, objectif narratif et statut | toujours visible | MJ |
| Scènes | Liste numérotée, à gauche. Choisir une scène l'ouvre au centre | dès qu'une scène existe ; absente sinon (UC-03 A1) | MJ |
| Édition de la scène | Titre et blocs de la scène, ses documents liés et ses révélations | quand une scène est choisie ; sinon, le contenu du scénario | MJ |
| Révélations joueurs | Les documents préparés pour les joueurs, liés à la scène, avec leur visibilité | dans la scène ouverte | MJ |

Le scénario et la scène partagent le même écran. Un fil d'Ariane, « Scénario › Scène 2 », dit où l'on écrit et
ramène au scénario.

**Actions**

- Saisir les informations générales → elles sont enregistrées avec le scénario (UC-03)
- Choisir un statut → il est enregistré avec le scénario (US-03-06). La liste qui le montre et le filtre est
  dans la [navigation par dossiers](#navigation-par-dossiers) (R-LIB-52)
- Ajouter une scène par « + scène », sous les informations générales, en donnant son titre → elle est créée, liée et
  ouverte (UC-03)
- Monter ou descendre une scène → son numéro change (RB-03-03)
- Retirer une scène → elle quitte le scénario mais reste dans l'espace ; le message le dit (RB-03-04)
- Lier un document au scénario ou à la scène, y compris une scène existante (UC-03 A2)
- Créer un document depuis le scénario ou la scène, en donnant son titre → il est lié aussitôt, et le MJ reste dans
  le scénario (R-LIB-44, UC-03 A3). Une note va dans le dossier de rôle `NOTES` (R-LIB-57)
- Ajouter une révélation, en donnant son titre → un document privé est créé et lié. Le MJ n'a pas à savoir que
  c'est un document à part (US-03-04)
- Partager une révélation, d'ici ou de la vue session → les joueurs la voient ; la scène reste privée (UC-08)

**États**

- Vide : le titre seul, sans liste de scènes.
- Chargé : informations générales et scènes dans leur ordre.
- Erreur : comme l'éditeur de document.

**Accessibilité** : l'ajout, le retrait et le déplacement d'une scène sont annoncés sans déplacer le focus
(NFR-ACC-02). Ordre de lecture : informations générales, scènes, scène ouverte.

**Mode local** : comme l'éditeur de document.

**Après le MVP** : « Marquer comme réutilisable » et « Rejouer » (UC-13).

## Arbitrages

### AR-08 — Place des scénarios réutilisables

**Décision** : l'espace personnel est le foyer des scénarios réutilisables, visible au tableau de bord dès le
MVP. La bibliothèque « Mes scénarios », avec « Rejouer » et l'historique, vient après le MVP, dans l'espace
personnel. Depuis le tableau de bord, « Mes scénarios » sera un raccourci vers cette vue filtrée, pas un nouvel
écran de premier rang.

**Raison** : la bibliothèque est l'espace personnel lui-même (UC-13). La navigation n'aura donc rien à ajouter.

**Écarté** : garder une place vide au tableau de bord, alors que l'espace personnel y est déjà ; dessiner la
bibliothèque dès le MVP.

**Condition de retour** : quand UC-13 entre en réalisation.

### AR-16 — Dossiers de l'espace personnel

**Décision** : un espace personnel naît avec « Non classés » seul. Le propriétaire crée ses dossiers. « Non
classés » suit la même règle que dans tout espace : affiché même vide tant qu'il est le seul dossier, puis masqué s'il
est vide (R-LIB-22).

**Raison** : « Personnages » et « Joueurs » supposent une table de jeu. Et sans aucun dossier affiché, un espace
n'aurait aucun repère.

**Écarté** : les quatre dossiers de départ, sans objet pour une personne seule ; aucun dossier, car un document
doit toujours en avoir un.

**Condition de retour** : aucune.

### AR-20 — Dossiers par défaut modifiables

**Décision** : Personnages, Joueurs, Scénarios et Notes sont un point de départ. Le MJ peut les renommer et les
supprimer. Leur nom n'a aucun sens pour Haversack. Une seule exception : Notes porte le rôle `NOTES`, qui reçoit
les notes rapides et les notes de session. Ce rôle survit à un renommage ; si le dossier est supprimé, ces notes
vont dans « Non classés ». « Non classés » se renomme, mais ne se supprime jamais.

**Raison** : Thomas range par acte, Antoine par catégorie, Nadia ne range pas. Une arborescence figée gênerait
ceux qui ont déjà la leur. Il suffit d'un seul repli garanti pour qu'aucun document ne se perde.

**Écarté** : des dossiers de départ renommables mais non supprimables ; aucun dossier au départ, trop coûteux
pour qui n'a pas d'habitude ; plusieurs dossiers intouchables.

**Condition de retour** : aucune sur le principe. La liste et les noms proposés peuvent changer.
