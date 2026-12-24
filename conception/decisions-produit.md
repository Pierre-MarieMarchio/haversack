# Décisions de décembre 2026

Les choix du produit : qui a décidé, quand, et pourquoi. Les règles citées « Décision de décembre 2026 » viennent
d'ici. L'énoncé exact d'une règle reste dans la page `regles.md` de sa feature ; un choix d'architecture coûteux à
défaire a sa page dans `docs/decisions/`, à partir de 1000.

**Cette page ne garde que le choix en vigueur.** Quand un choix change, sa ligne est remplacée, dans le même commit que les
règles et les pages qu'il touche. L'historique est dans git.

## Qui a décidé

« Validé » veut dire que le porteur du projet l'a choisi, ou a accepté cette proposition précise.

L'assistant de rédaction a proposé une partie de ces choix pour combler un manque. Le porteur les a acceptés en bloc le
15 décembre, d'après ce tableau. Une règle peut encore changer avant d'être codée.

## Offres et espaces

| Choix | Règles | Pourquoi | État |
|---|---|---|---|
| Une offre payante existe. Ses limites ne touchent que les espaces en ligne | RB-02-10 | Le mode local reste libre | Validé le 15 décembre |
| Gratuit : 3 espaces partagés, 500 Mo. Pro : environ 7 € par mois. Le paiement et le gel attendent | RB-02-10 | Raison non notée ; les offres sont dans [la vision](vision/vision.md#3-modèle-de-monétisation) | Validé le 15 décembre |
| Gratuit : 6 joueurs par session, au lieu de 4. Le chiffre se revoit quand Pro sera vendu | RB-09-21 | [Thomas](decouverte/personas/persona-01-thomas.md), le persona principal, a six joueurs, et personne ne peut acheter Pro pendant le MVP | Validé le 15 décembre |
| Les 500 Mo comptent les fichiers déposés, corbeille comprise, pas le texte | R-SPA-42 | Le texte pèse peu, et un compteur qui monte en écrivant inquiète | Validé le 15 décembre |
| Un espace ne se supprime pas pendant une session `LIVE` | R-SPA-40 | Personne ne doit perdre sa partie en cours | Validé le 15 décembre |
| Les espaces d'un compte supprimé partent avec lui. L'écran avertit, le serveur ne bloque pas | RB-10-17, R-SPA-17 | Aucun espace sans propriétaire ; le transfert vient après le MVP | Validé le 15 décembre |
| Les autres membres sont prévenus par e-mail | R-SPA-45 | Sinon la campagne disparaît pour les joueurs sans un mot. Bloquer la suppression a été écarté : c'est un droit | Validé le 15 décembre |

## Corbeille

| Choix | Règles | Pourquoi | État |
|---|---|---|---|
| 30 jours pour un espace comme pour un document, puis effacement | R-SPA-11, R-LIB-28 à R-LIB-30 | Réparer une erreur | Validé le 15 décembre |
| Pas de corbeille en mode local | R-LOC-34 | Aucune tâche de fond ne peut la vider dans un navigateur fermé | Validé le 15 décembre |

## Invités et comptes

| Choix | Règles | Pourquoi | État |
|---|---|---|---|
| Le lien est une invitation. Ouvert sans compte, il crée un accès personnel, révocable seul | R-SPA-28, R-SPA-36 | Retirer une personne sans toucher aux autres | Validé le 15 décembre |
| Un invité qui devient membre garde son personnage | R-SPA-41 | Ne pas perdre le travail de la table | Validé le 15 décembre |
| Le lien de session ne porte pas de personnage : le MJ l'associe à l'arrivée | R-SPA-43 | Toute la table partage le même lien. Un lien par personnage attend l'après-MVP | Validé le 15 décembre |
| Seul le propriétaire accepte un invité comme membre | R-SPA-37 | Il répond de sa table | Validé le 15 décembre |
| Un seul nom d'affichage pour tous les espaces | RB-10-16 | Plus simple à comprendre et à effacer | Validé le 15 décembre |
| Le lien de réinitialisation dure 15 minutes | RB-10-12 | Raison non notée | Validé le 15 décembre |
| L'attestation des 16 ans est aussi demandée avec Google | R-ACC-15 | Même règle pour tous | Validé le 15 décembre |

## Sessions

| Choix | Règles | Pourquoi | État |
|---|---|---|---|
| Une session oubliée se termine seule | R-SES-32 | Sinon les accès des invités n'expirent jamais | Validé le 15 décembre |
| Le délai est de 24 heures après la dernière action du MJ, et non après le lancement | R-SES-32 | Une partie jouée sur un week-end n'est pas coupée | Validé le 15 décembre |
| La zone de notes de la vue session ne crée que des notes de session. Un document durable passe par la création à la volée | R-SES-34 | Deux objets différents ne doivent pas naître du même geste | Validé le 15 décembre |
| Le titre se corrige ; une session ne se supprime pas au MVP | R-SES-33 | Garder l'historique de la campagne | Validé le 15 décembre |

## Bibliothèque et mode local

| Choix | Règles | Pourquoi | État |
|---|---|---|---|
| Seul le type `SCENARIO` a des propriétés au MVP | R-LIB-38 | Les autres se remplissent en texte libre ; en ajouter plus tard ne casse rien. On perd le résumé par propriété d'un personnage non joueur | Validé le 15 décembre |
| Changer de type retire les propriétés en trop, après confirmation | R-LIB-39 | Pas de donnée cachée que personne ne voit | Validé le 15 décembre |
| 50 tags au plus par document | R-LIB-40 | Le socle demande une limite | Validé le 15 décembre |
| Pas d'image en mode local | R-LOC-33 | La place d'un navigateur est comptée, et la migration n'a pas de fichier à envoyer | Validé le 15 décembre |
| Un espace importé pèse 30 Mio au plus | R-LOC-35 | Borner une requête. 10 Mio au départ : trop peu pour un espace au plafond de documents | Changé le 17 décembre |
| Deux titres identiques s'importent | R-LOC-36 | Un doublon de titre n'est pas une erreur | Validé le 15 décembre |
| La copie locale est effacée après un import confirmé | R-LOC-37 | L'appareil peut être partagé | Validé le 15 décembre |
| Le serveur garde l'empreinte de chaque import. Si la copie locale a changé depuis, elle n'est pas effacée | R-LOC-39 | Une reprise après coupure effaçait sinon les derniers ajouts | Validé le 15 décembre |
| Un scénario sans dossier choisi va dans le premier dossier prévu pour les scénarios | R-LIB-41 | Demandé par UC-03 | Validé le 15 décembre |
| Effacer un document efface ses images, sauf celles qu'un autre document cite encore | R-LIB-43 | Sinon la place ne se libère jamais | Validé le 15 décembre |
| Un espace archivé arrive archivé | R-LOC-38 | Ne pas l'ajouter à la limite par surprise | Validé le 15 décembre |

## Choix du 16 décembre

L'assistant a proposé ces réponses ; le porteur les a acceptées ce jour-là.

| Choix | Règles | Pourquoi |
|---|---|---|
| Les notes d'une session archivée sont figées : ni titre, ni texte, ni type, ni tags, ni liens, ni partage, ni corbeille ne changent. Seul leur dossier peut changer | R-SES-35 | Archiver promet une trace qui ne bouge plus. Sans cette exception, on ne pourrait plus supprimer le dossier |
| Le mode local et le passage au compte viennent avant la session. L'export d'un espace est dans la même epic que le mode local | [Epics](https://github.com/Pierre-MarieMarchio/haversack/milestones) | Une partie se prépare avant de se mener. On accepte de tester la vue session plus tard |
| On se déconnecte depuis le profil, et on revient à l'accueil | R-ACC-16 | Un seul endroit pour ce qui touche au compte |
| Un document naît d'un petit formulaire qui demande son titre, puis l'éditeur s'ouvre | R-LIB-44 | Le titre est le seul champ obligatoire, et l'éditeur se code après |
| Au départ, l'éditeur propose paragraphe, titre, liste, gras et italique | R-LIB-12 | Assez pour écrire ; la liste s'allonge sans rien casser |
| Deux niveaux de titre, listes à puces et numérotées | R-LIB-12 | Assez pour structurer une page |
| Si deux onglets changent le même champ, le titre ou le texte, le MJ garde sa version ou prend celle enregistrée ; la saisie écartée reste affichée jusqu'au choix. Le titre changé d'un côté et le texte de l'autre sont gardés tous les deux | R-LIB-48 | Rien ne se perd en silence, sans écrire une fusion |
| L'enregistrement part deux secondes après la dernière frappe, et en quittant le document | R-LIB-49 | Peu de requêtes, et peu à perdre |
| Le navigateur avertit avant de fermer un onglet dont la saisie n'est pas partie | R-LIB-50 | La saisie vit dans l'onglet tant que rien ne la garde sur l'appareil |
| Un document pèse 1 Mio au plus, images à part | R-LIB-45 | Borner une requête. Le chiffre est une proposition, à vérifier avec un vrai long scénario |
| Les espaces se trient par dernière modification, et non par dernier accès | R-SPA-46 | La date existe déjà ; noter chaque visite serait une donnée personnelle de plus |
| À la limite d'espaces, « Nouvelle campagne » reste actif et explique la limite | RB-02-12 | Un bouton éteint n'explique rien |
| Un membre retiré ne revient pas non plus par un ancien lien de session | R-SPA-25 | Retirer quelqu'un doit suffire |
| Le temps réel prévient aussi le MJ | [1005](../docs/decisions/1005-le-temps-reel-n-envoie-qu-un-signal.md) | Sa vue montre les joueurs qui entrent |
| La mesure d'usage est un ticket à part, avant les premiers testeurs | R-LIB-46, R-SES-31, R-SES-36 | Un usage non compté ne se rattrape pas |
| Voir et fermer ses sessions de connexion attend l'après-MVP | — | Aucun écran ne le permet, donc aucune page ne le promet |
| L'écran d'un lien montre l'espace et le MJ ; un lien inutilisable ne dit rien | R-SPA-49, R-ACC-09 | Le joueur reconnaît sa table et sait qui l'invite |
| L'invite à créer un compte a un seul texte, et dit « votre compte », jamais « cloud » | [AR-13](../docs/features/mode-local/ecrans.md#ar-13--invite-à-créer-un-compte) | Un texte, un endroit ; un mot que tout le monde comprend |
| Un compte Google resté sans nom ni attestation est supprimé après 7 jours | R-ACC-17 | Ne pas garder de données inutiles |
| Se déconnecter avec une saisie non envoyée : rester, ou partir et la perdre | R-ACC-18 | L'appareil peut être partagé |
| Une connexion dure 30 jours au plus, et finit après 14 jours sans usage | R-ACC-19 | 14 jours sans usage laissent jouer chaque semaine. 30 jours bornent l'usage d'un jeton volé, au prix d'une connexion par mois |
| Mot de passe de 12 caractères, sans règle de composition, haché par PBKDF2 | R-ACC-20, R-ACC-21 | Le NIST déconseille ces règles ; aucune dépendance de plus |
| Un compte inactif est prévenu après 24 mois, puis effacé 30 jours plus tard | R-ACC-22 | Ne pas garder de données sans fin. Durée à valider par le juriste |
| Le propriétaire modifie le nom, la description et le système de jeu d'un espace partagé, dans ses paramètres | R-SPA-48 | Une faute de frappe ne doit pas rester |
| Dans un espace archivé, le propriétaire peut encore retirer un accès | R-SPA-10 | Fermer un accès doit toujours être possible |
| Si l'espace est archivé quand un invité crée son compte, l'accès est relié au compte, sans demande, et la personne est prévenue | R-SPA-10 | Rien ne s'ajoute à une archive |
| Un ancien invité retrouve sa session au tableau de bord | RB-09-15 | Il n'a pas à garder le lien |
| Retirer un membre coupe aussi son accès d'invité ; refuser un invité, non | RB-11-12, R-SPA-51 | Retirer veut dire retirer. Refuser n'est pas exclure |
| Un invité qui a déjà un compte se connecte depuis l'écran du lien | R-SPA-50 | Éviter deux identités |
| Un espace n'a pas de nom court | — | Les adresses portent son identifiant |
| Dans un espace partagé, la liste des documents et l'éditeur montrent « privé MJ », « visible » ou, pour la fiche privée d'un personnage joué, « lu par son joueur » | R-LIB-51 | Éviter de révéler un secret par erreur. « Privé MJ » serait faux pour une fiche que son joueur lit |
| Un document créé depuis un scénario laisse le MJ dans son scénario | R-LIB-44 | Il ne perd pas le fil |
| Les scénarios et leur statut se voient dans tout dossier dont le type par défaut est scénario | R-LIB-52 | Pas d'écran de plus, et un nom de dossier peut changer |
| Une image passe par l'API, qui la contrôle pendant l'envoi : refusée, rien n'est gardé ; acceptée, elle s'affiche aussitôt. Les autres fichiers gardent l'inspection différée | R-LIB-53 | Pas d'état d'attente à l'écran |
| Un fichier que rien ne cite est effacé après 24 heures | R-LIB-54 | Laisser le temps d'annuler |
| La version réduite d'une image est faite sur le serveur, et hors quota. La façon de la faire se choisit avec son ticket | R-LIB-55 | Ne compter que ce que le MJ dépose |
| Le MJ voit un lien vers un document en corbeille et peut le restaurer ; le joueur ne voit rien | R-LIB-20 | Une scène ne perd pas son PNJ en silence |
| La date d'un partage n'est pas gardée | — | Une seule date ne fait pas un historique |
| Le joueur ne sait pas ce qui est épinglé, ni par l'écran, ni par l'ordre d'une recherche | R-SES-21, RB-14-08 | L'épinglage est un outil du MJ |
| Un invité se révoque encore après l'archivage de la session | R-SES-37 | Même raison que pour un espace archivé |
| Une session locale oubliée finit 24 heures après la dernière action | R-SES-32 | La même règle qu'en ligne |
| `Alt+N` ouvre la création rapide, à tester | RB-07-09 | Une lettre seule gênerait la saisie |
| L'export d'un espace en ligne est un ZIP, images jointes | R-LOC-14 | Un export sans images est incomplet |
| L'import garde l'ordre des notes, n'écrase rien, et tient un espace en corbeille pour absent | R-LOC-39 à R-LOC-41 | Ne jamais perdre la dernière bonne copie |
| Les compteurs d'usage auront leur propre feature | [Ticket T17](https://github.com/Pierre-MarieMarchio/haversack/issues/25) | Ce sujet n'appartient à aucune autre |
| L'ouverture se fait d'abord en France ; le juriste est saisi pendant J2 | [Points ouverts](../docs/reference/dossier-projet/points-ouverts.md) | Une langue et un seul cadre à valider |
| On dit « tag », jamais « étiquette » | [Glossaire](../docs/reference/glossaire.md) | Un mot par chose |
| Une note créée depuis un scénario va dans le dossier qui a le rôle `NOTES`, comme en session ; sans lui, dans « Non classés » | R-LIB-57 | Une note se range au même endroit, d'où qu'elle vienne |
| Le modèle d'un dossier ne sert qu'à un document créé depuis ce dossier, qui en prend aussi le type. Il ne sert jamais à une scène, une révélation, un document créé depuis un scénario, ni une note | R-LIB-56 | Sinon une scène recevrait le modèle d'un scénario |
| Une note rapide a la date pour titre, posée à l'ouverture et jamais changée seule, et le type note. Une note écrite dans la zone de notes d'une session tire aussi son titre de la date. « Création rapide » ne désigne que le panneau d'UC-07 | R-LIB-07 | Le geste reste immédiat, et chaque geste a un seul nom |
| Une liste de documents montre le plus récemment modifié d'abord. Le filtre par type n'existe que dans la recherche, pour le MJ seulement au MVP | R-LIB-58 | Le MJ retrouve d'abord ce qu'il vient d'écrire ; un seul endroit pour filtrer |
| Il n'y a pas de bloc « description » | R-LIB-12 | Rien ne le distingue d'un texte |
| « Non classés » se voit dans tout espace qui n'a pas d'autre dossier | [Écrans de la bibliothèque](../docs/features/bibliotheque/ecrans.md) | Sans lui, l'espace paraîtrait n'avoir aucun dossier |
| Une table complète donne le même refus qu'un lien inutilisable. L'écran du lien a déjà montré le nom de l'espace et celui du MJ | RB-09-08 | Le refus n'apprend rien de plus |
| « Créer un compte », depuis la vue joueur, envoie une demande au MJ, que le compte soit neuf ou retrouvé. Se connecter ou s'inscrire depuis l'écran du lien n'en envoie pas | R-SPA-53 | Le geste compte, pas l'âge du compte. Le client fait donc deux demandes distinctes au serveur |
| Quand une personne a deux accès à une session, le personnage de l'accès révoqué passe à l'accès gardé, s'il n'en a pas déjà un ; sinon, il est libéré | R-SPA-52 | Ne pas perdre le travail de la table |
| D'un espace, un joueur ou un invité reçoit le nom et le type, jamais la description ni le système de jeu | R-SPA-54 | Le MJ peut les croire privés |
| La gestion des membres liste tous les liens actifs, chacun avec « Copier » et « Révoquer ». Les paramètres y renvoient et montrent le plus récent | R-SPA-55 | Un lien qu'on ne voit pas ne se révoque pas |
| Un lien expiré, épuisé, révoqué ou d'un espace archivé laisse entrer une personne dont l'accès est encore valide. Un lien mal formé, ou d'un espace en corbeille, refuse toujours | RB-11-06, RB-09-03 | C'est l'accès qui donne le droit, et il se vérifie avant l'état du lien |
| Un nom d'espace fait 100 caractères au plus, un système de jeu 100, une description 1 000 | R-SPA-56 | Le socle demande une limite |
| Une adresse ouvre au plus 60 liens par minute, valeur réglable | R-SPA-20 | Freiner les essais en série, sans bloquer une table qui partage la même adresse |
| Écrire ou modifier une note de session, et retirer un partage, comptent comme actions du MJ. Le message de fin automatique reste affiché tant que la session est `CLOSED` | R-SES-32 | Un MJ qui prend des notes mène encore sa partie. La bibliothèque prévient sessions par un événement |
| Une note de session ne s'épingle jamais, même à la main : le serveur refuse, et l'écran ne le propose pas | RB-06-17 | Elle est déjà dans la zone de notes de la session |
| La vue se relit toutes les 2 minutes, jamais dans un onglet caché, et une fois au retour. Le mode de secours, toutes les 10 secondes, n'est pas soumis aux 60 requêtes par heure | [Réglages](../docs/architecture/temps-reel.md#les-réglages), [NFR-ECO-04](../docs/reference/exigences.md#écoconception) | Une relecture par minute atteindrait déjà 60 requêtes par heure |
| En mode local, le message sur le stockage ne se montre que sur l'accueil. Deux bandeaux le rappellent ensuite | [Écrans du mode local](../docs/features/mode-local/ecrans.md) | Le dire avant le choix, sans le répéter à chaque étape |
| Le témoin de connexion se retire aussi quand le serveur refuse de renouveler la connexion, et après la suppression du compte. Il reste si l'échec vient du réseau | R-LOC-03 | Une panne de réseau ne déconnecte personne |
| La limite d'espaces, à la migration, ne touche que les espaces actifs. Un espace archivé reste coché et affiche « archivé » | R-LOC-38, RB-02-13 | Un espace archivé ne compte pas dans la limite |
| Les testeurs de l'epic 3 n'ont que des données d'essai. Le porteur crée et supprime leurs comptes, et remet un mot de passe, par l'API. Les codes et les liens arrivent dans une boîte interne au serveur, que lui seul lit | [Ticket T22](https://github.com/Pierre-MarieMarchio/haversack/issues/30) | Aucun e-mail ne sort, et aucun écran n'est à écrire |
| La cohorte de 20 MJ attend l'avis du juriste, les sauvegardes et le chiffrement du disque | [Plan de recrutement](decouverte/plan-de-recrutement.md#la-cohorte-pilote) | Elle joue de vraies parties |
| Avant J3, H5 ne mesure que le besoin de sauvegarde en ligne ; le reste se mesure après. La cohorte est suivie jusqu'à 90 jours | [H5](vision/vision.md#23-ce-que-le-mvp-doit-démontrer) | Le partage avec un membre n'existe qu'en J3, et H5 se lit à 90 jours |
| L'activation « préparation » demande trois documents, espace personnel compris | R-LIB-46 | Un dossier vide ne prouve rien |
| Le dépôt ne contient ni citation ni pseudonyme des personnes interrogées | [Entretiens](decouverte/entretiens/README.md) | Le dépôt sera public |
| La demande d'un invité sur ses données est confirmée par le MJ, jamais par le navigateur | [Procédure](../docs/reference/dossier-projet/rgpd/procedure-droits-invites.md#vérifier-lidentité) | L'application n'a pas d'envoi de demande. À valider par le juriste |
| À la suppression du compte, l'écran dit qu'une copie peut rester 30 jours dans les sauvegardes, et renvoie à la politique | [NFR-CONF-03](../docs/reference/exigences.md#confidentialité) | Ne pas promettre plus que ce qui est fait. À valider par le juriste |
| L'essai de charge mesure ce que la machine tient, sans chiffre fixé d'avance | [Déploiement](../docs/reference/dossier-projet/dossier-d-architecture.md#déploiement) | Aucune mesure ne fonde encore un chiffre |
| Attendent l'après-MVP : le raccourci clavier de la recherche, les documents récents proposés, la proposition des documents de même titre, et la barre vide qui propose les documents de la session | — | Aucun n'est nécessaire pour mener une partie |

## Choix du 17 décembre

Décidés par le porteur avant de coder le premier écran. Les choix techniques du même jour sont dans les pages
d'architecture et les décisions 1008 et 1009.

| Choix | Règles | Pourquoi |
|---|---|---|
| L'accueil est dans l'App. La page de présentation a sa propre adresse, et un seul bouton | [Accueil](../docs/features/mode-local/ecrans.md#accueil) | Un site ne voit pas les données d'un autre |
| Un document n'a pas de slug. Deux titres identiques restent permis | R-LIB-59 | Un titre dans une adresse peut révéler une intrigue |
| Le MJ écrit dans une seule page, que l'App découpe en blocs | R-LIB-60, R-LIB-61 | Le moins de gêne possible, sans fermer la porte à de nouveaux blocs |
| Un espace a 2 000 documents et 200 dossiers au plus | R-LIB-62, R-LIB-63 | Protéger le serveur. Des valeurs basses, car monter un plafond est simple |
| Un collage garde la mise en forme permise, et rien d'autre | R-LIB-64 | Ni style étranger, ni script |
| La saisie hors ligne d'un document reste dans l'onglet | R-LIB-50 | Rien ne traîne sur un appareil partagé. Un navigateur qui plante la perd |
| L'application dit « vous » | [Messages](../docs/reference/interface.md#châssis-commun) | Le ton des textes déjà écrits |
| Le logo, la palette et la police attendent l'ouverture au public | [Identité visuelle](../docs/reference/interface.md#identité-visuelle) | Le style se change sans toucher aux composants |

## Choix du 23 décembre

Décidés par le porteur.

| Choix | Règles | Pourquoi |
|---|---|---|
| Une liste de documents, celle d'un dossier comme celle d'une recherche, a des pages numérotées : ni suite qui s'ajoute, ni défilement infini | RB-14-10 | Une suite qui s'ajoute, comme un défilement infini, est une pagination cachée |

## Choix techniques

Validés le 15 décembre. Les solutions écartées et leurs raisons sont dans les décisions liées.

| Question | Choix | Règle |
|---|---|---|
| Reconnaître un invité sans compte | Un cookie `HttpOnly` réservé aux invités, révocable aussitôt ([1006](../docs/decisions/1006-un-invite-n-est-pas-un-compte.md)) | R-SPA-44 |
| Ouvrir le temps réel sans jeton dans l'adresse | Un cookie `HttpOnly` limité au canal, avec contrôle de l'origine ([1005](../docs/decisions/1005-le-temps-reel-n-envoie-qu-un-signal.md)) | [Temps réel](../docs/architecture/temps-reel.md#le-jeton-et-le-navigateur) |
| Montrer l'image d'un document partagé | Passer par le document : le serveur vérifie le droit, puis envoie l'image ([1004](../docs/decisions/1004-l-acces-passe-par-l-espace.md)) | R-LIB-42 |

## Socle du projet

Choisi le 14 décembre, avant de générer le projet. Les valeurs et la version du template sont dans
[la vue d'ensemble](../docs/prise-en-main/vue-d-ensemble.md#comment-ce-projet-a-été-généré) ; voici pourquoi.

| Choix | Pourquoi |
|---|---|
| Repartir d'un template, et le suivre par défaut | Comptes, fichiers, e-mails, tests et contrôles existent déjà. Le temps va au métier |
| Comptes locaux | L'adresse vérifiée et la rotation des jetons y sont déjà, et Google y est prévu. Discord vient après le MVP |
| PostgreSQL | La base déjà retenue pour le projet |
| Aucune feature d'exemple | On code le métier de Haversack, pas des exemples à retirer |
| Le module de fichiers | Un document contient des images (UC-04) |
| Les tâches de fond dans l'API, sans programme à part | Seules des purges sont prévues ; une seule instance suffit |
| Docker Compose, sans Aspire | Une seule façon de lancer le projet ; Aspire peut s'ajouter |
| GitHub, avec l'analyse Sonar | Le dépôt sera public, et Sonar est gratuit dans ce cas. Une mesure de qualité sert au dossier de formation |
| Trois branches : `develop` pour l'epic en cours, `staging` pour l'essai, `main` pour la version publiée ([trajet](../CONTRIBUTING.md#branches)) | Essayer une version avant de la publier. Tant qu'aucun serveur ne suit `staging`, l'essai se fait sur la machine du porteur |
| Code visible, tous droits réservés : la [licence](../LICENSE) laisse lire et essayer le projet, pas le réutiliser | Le projet reste la propriété de son auteur, et l'offre Pro est protégée. Passer plus tard à l'open source reste possible ; l'inverse ne reprend pas ce qui est déjà publié |
| Les tickets vivent sur GitHub seulement, en Kanban avec des pratiques de Scrum ([gestion de projet](../docs/reference/dossier-projet/gestion-de-projet.md)) | Un ticket ne s'écrit qu'une fois. Une seule personne, à la capacité variable, ne tient pas des sprints de durée fixe |
| Deux apps Angular : `App` et `Landing` | [La décision 1007](../docs/decisions/1007-angular-pour-les-deux-apps.md) |

## Hébergement

| Choix | Pourquoi | État |
|---|---|---|
| Un serveur au domicile du porteur d'abord, puis OVH | Essayer sans abonnement, avec quelques testeurs, avant de louer une machine à la bonne taille ([déploiement](../docs/reference/dossier-projet/dossier-d-architecture.md#déploiement)) | Choisi le 15 décembre. La raison est celle comprise par l'assistant, à corriger si besoin |
