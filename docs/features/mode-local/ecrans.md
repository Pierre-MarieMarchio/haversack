---
type: feature
title: "Mode local : écrans"
description: L'accueil, la migration, les deux bandeaux du mode local et l'invite à créer un compte (AR-13).
---

# Mode local : écrans

Deux écrans appartiennent à cette feature. Les bandeaux et l'invite apparaissent sur toutes les surfaces du
MJ. La navigation, le châssis et les termes de région sont dans [interface](../../reference/interface.md).

## Accueil

Une personne non connectée choisit comment entrer, sans être poussée vers l'inscription. Une personne connectée
qui ouvre l'accueil arrive sur son tableau de bord.

L'accueil est le premier écran de l'App. Ce n'est pas la page de présentation, `Landing`, qui a sa propre adresse : un
navigateur ne partage pas les données d'un site avec un autre, donc seule l'App sait qu'un travail existe sur
l'appareil. La page de présentation ne porte qu'un bouton, « Ouvrir Haversack ».

Maquette : [accueil](../../../conception/ux/maquettes/sv1-transversaux/accueil/accueil.dc.html). Couvre : UC-01,
UC-10, RB-01-02, RB-01-12, AR-13, AR-15.

| Zone | Rôle | Présence | Vue par |
|---|---|---|---|
| Présentation | Dit en quelques mots à quoi sert l'application | Toujours visible | Toute personne non connectée |
| Porte sans compte | Démarre tout de suite, dans l'espace personnel | Toujours visible | Toute personne non connectée |
| Porte avec compte | Mène à l'inscription, ou à la connexion | Toujours visible | Toute personne non connectée |
| Message sur le stockage | Dit que les données restent sur l'appareil, avec un lien vers la FAQ | Toujours visible | Toute personne non connectée |

**Actions**

- Commencer sans compte → espace personnel, prêt à recevoir une première idée (UC-01, AR-15)
- Créer un compte → inscription (UC-10)
- Se connecter → connexion (UC-10)
- Au retour, reprendre son travail → tableau de bord local (UC-01 A2)

**États**

- Première visite : les deux portes, à égalité.
- Retour avec des données : « Un espace de travail local a été trouvé sur cet appareil ». Reprendre est
  l'action principale ; créer un compte et se connecter restent proposés.
- Données introuvables : un message dit que les données précédentes ne sont plus là et pourquoi c'est
  possible, sans alarmer. Recommencer sans compte et se connecter sont proposés (UC-01 A3).
- Sans réseau : l'écran s'affiche et le mode local fonctionne. Créer un compte et se connecter sont désactivés.

**Accessibilité** : aucun changement n'arrive sans action. Ordre de lecture : présentation, porte sans compte,
porte avec compte, message sur le stockage.

## Confirmation de migration

Le MJ voit les espaces trouvés dans son navigateur et confirme avant qu'ils partent vers son compte.

Maquette : [confirmation de migration](../../../conception/ux/maquettes/sv1-transversaux/gate-migration/gate-migration.dc.html).
Couvre : UC-01 A1, UC-10, RB-10-04, RB-10-09, NFR-CONF-02. Espaces : tous.

| Zone | Rôle | Présence | Vue par |
|---|---|---|---|
| Espaces trouvés | Liste à cocher : titre, type, « archivé » s'il l'est, sessions terminées, notes, épinglés, résumés, volume, date | Toujours visible | MJ |
| Places disponibles | Dit combien de campagnes et one-shots actifs le compte peut encore recevoir | Si le choix est limité | MJ |
| Avertissement | La configuration de la vue session n'est pas reprise et sera à refaire. La copie sur l'appareil est effacée dès que l'espace est en ligne (R-LOC-37) | Toujours visible, non bloquant | MJ |
| Confirmation | Rappelle le nombre d'espaces choisis et lance la migration | Toujours visible | MJ |
| Rapport | Le résultat de chaque espace, avec la raison d'un refus | Après la migration | MJ |

**Actions**

- Décocher un espace → il reste sur l'appareil (UC-10)
- Exporter un espace avant de confirmer → un fichier est enregistré sur le poste (RB-01-16)
- Ouvrir un espace bloqué pour terminer sa session → vue session, puis retour ici (R-LOC-28)
- Confirmer → les espaces cochés partent l'un après l'autre, avec une progression par espace (UC-10)
- Plus tard → tableau de bord ; rien n'est envoyé ni effacé. La migration se reprend depuis le tableau de bord ou le
  profil (R-LOC-15)
- Après un refus, réessayer → seuls les espaces refusés repartent (UC-10 E5)
- Voir les espaces déjà importés, puis changés → un rapport à part, ouvert avant la liste s'il y en a
- Espace déjà importé mais modifié depuis, disparu en ligne ou en corbeille → l'exporter, ou l'importer comme un
  nouvel espace (R-LOC-39)
- Espace personnel déjà importé mais modifié depuis → l'exporter, ou le verser dans un dossier `Import du <date>` de
  l'espace personnel en ligne ; l'écran dit que rien n'y est écrasé (R-LOC-41)
- Terminer → tableau de bord

**États**

- Tout est possible : chaque espace est coché au départ.
- Session en cours : l'espace est désactivé, avec le motif « Session à terminer ». Les autres peuvent partir.
- Plus d'espaces actifs que de places : les campagnes et les one-shots actifs sont décochés au départ, et le MJ
  choisit. L'espace personnel et les espaces archivés restent cochés : ils ne prennent pas de place (R-LOC-38).
  Au-delà de la limite, les cases restantes sont désactivées, avec la raison.
- Espace trop lourd : au-delà de 30 Mio, il est désactivé, avec la raison. Il reste sur l'appareil et s'exporte (R-LOC-35).
- Rien à envoyer : la confirmation est inactive tant qu'aucun espace n'est coché.
- Migration en cours : quitter l'écran n'annule rien ; le tableau de bord rappelle ce qui reste.
- Terminé : le rapport distingue les espaces en ligne et les espaces refusés, et rappelle que ces derniers sont
  intacts sur l'appareil, et que la copie locale des premiers est effacée.

**Accessibilité** : la progression et l'arrivée du rapport sont annoncées sans déplacer le focus
(NFR-ACC-02). Le motif d'un espace désactivé se lit avec son titre. Ordre de lecture : espaces, avertissement,
confirmation.

**Après le MVP** : réimporter un fichier de sauvegarde (US-01-08).

## Bandeaux du mode local

Deux bandeaux, sur toute surface du MJ sans compte. Ils ne se fusionnent jamais (RB-01-14), car ils parlent de
deux risques différents.

| | Durabilité | Confidentialité |
|---|---|---|
| Affiché | Si le navigateur ne garantit pas la conservation | Toujours |
| Risque | Les données peuvent disparaître | Une autre personne peut les lire sur cet appareil |
| Texte | « Vos données sont en mode éphémère — elles peuvent être supprimées par le navigateur. Créez un compte pour les sécuriser. » | « Toute personne qui utilise ce navigateur peut lire vos données. Créez un compte pour les protéger. » |
| Action | Créer un compte, ou exporter | Créer un compte |
| Exigence | NFR-OFF-03 | NFR-CONF-04 |

- Ils ne bloquent rien et ne couvrent ni la zone de notes ni la recherche, en vue session comprise (AR-04).
- Le bandeau de durabilité est annoncé quand il apparaît (NFR-ACC-02).
- Un stockage plein n'est pas un bandeau : c'est un message d'échec, au moment de l'enregistrement (UC-01 E1).
- Le message sur le stockage n'est que sur l'[accueil](#accueil) ; ensuite, ces deux bandeaux le rappellent.
- L'état de synchronisation n'existe qu'avec un compte et ne les remplace pas.

Après une première lecture, le bandeau de confidentialité se réduit à une ligne. Il ne disparaît pas
(NFR-CONF-04).

## AR-13 — Invite à créer un compte

**Décision** : le passage du mode local au compte se propose au moment où une fonction le demande : partager,
accueillir des joueurs, changer d'appareil. Les fonctions en ligne sont visibles et désactivées, avec une
invite claire. L'invite met en avant la connexion avec Google, en un geste. Elle n'apparaît jamais quand le MJ
capture une idée : celle-ci va tout de suite dans l'espace personnel, sans compte ni espace à créer. Aucun
filigrane ne marque le contenu.

**Raison** : la valeur se voit avant l'engagement. UC-01 A1 demande l'invite au moment de l'action, et l'entrée
sans friction est le premier différenciant de la
[vision](../../../conception/vision/vision.md#3-modèle-de-monétisation).

**Écarté** :

- imposer un compte au démarrage : c'est le contraire d'UC-01 ;
- cacher les fonctions en ligne, ou marquer le contenu d'un filigrane : le MJ ne saurait pas ce qu'il gagne ;
- proposer le compte à la capture : le premier geste ne doit rencontrer aucun frein.

**Condition de retour** : aucune.

L'invite dit : « Cette fonctionnalité nécessite un compte. Vos données locales pourront être migrées vers votre
compte. » Ce texte est le même partout où l'invite s'affiche. La fermer ramène au travail en cours, sans rien perdre.

| Fonction désactivée en mode local | Où elle apparaît |
|---|---|
| Partager un document avec les joueurs (UC-08) | Éditeur de document, vue session |
| Créer un lien d'invitation (UC-09, UC-11) | Vue campagne, paramètres de campagne, vue session |
| Retrouver ses espaces sur un autre appareil (UC-10) | Accès au compte |

Désactivé ne veut pas dire absent. L'espace personnel n'a ni vue session ni partage, avec ou sans compte : ces
fonctions n'y apparaissent pas (AR-14).
