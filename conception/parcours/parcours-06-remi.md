# Parcours bout-en-bout — Rémi, le MJ papier (hors cible MVP)

> Objet : vérifier la frontière du périmètre produit sur le parcours de Rémi — jusqu'où le MVP
> peut l'atteindre, et à quel point exact il s'arrête.
> Index des parcours → [README](README.md)
> Fiche persona → [persona-06-remi.md](../decouverte/personas/persona-06-remi.md)

**Sommaire**

- [Présentation](#présentation)
- [Étape 1 — Ouvrir l'application sans compte](#étape-1--ouvrir-lapplication-sans-compte)
- [Étape 2 — Explorer la structure documentaire](#étape-2--explorer-la-structure-documentaire)
- [Étape 3 — Utiliser la vue session en mode local](#étape-3--utiliser-la-vue-session-en-mode-local)
- [L'arrêt — Rémi face à la création de compte](#larrêt--rémi-face-à-la-création-de-compte)
- [Limite tracée et condition de retour](#limite-tracée-et-condition-de-retour)
- [Table récapitulative des coutures](#table-récapitulative-des-coutures)

---

## Présentation

Rémi, 48 ans, mène ses sessions depuis 25 ans avec un carnet Leuchtturm, des fiches Bristol
et des stylos à encre. Son refus du numérique est un choix philosophique — la mouvance OSR
qu'il pratique (Old School Essentials, Pendragon) valorise la légèreté des outils et le rejet
des couches d'abstraction. Il utilise un ordinateur tous les jours ; ce n'est pas une question
de compétence.

Son groupe ne sort pas les téléphones à table. Il admet un point de friction concret : retrouver
une information dans ses anciens carnets prend du temps, et ses joueurs aimeraient parfois un
résumé de session. Mais ces frustrations ne le motivent pas à changer.

Ce parcours est documenté bien que Rémi soit hors cible MVP. La frontière du périmètre se
vérifie ici : le mode local sans compte supprime la friction d'entrée numérique, ce qui constitue
la seule fenêtre par laquelle le produit peut l'atteindre. Les limites au-delà de cette fenêtre
sont décrites à la fin de cette page.

---

## Étape 1 — Ouvrir l'application sans compte

**UC porteur :** UC-01 | **UJ porteur :** UJ-UC-01

### Ce que Rémi fait

Rémi entend parler de Haversack — peut-être par un joueur, peut-être par curiosité. Il ouvre
l'application. L'écran d'accueil lui présente deux options équivalentes : « Commencer sans
compte » et « Créer un compte / Se connecter ». Il choisit la première.

### Ce que Rémi obtient (comportements observables)

- Aucun formulaire d'inscription, aucun email demandé.
- Dès l'accueil, un message court lui dit que, sans compte, les données restent dans le navigateur.
- Un bandeau de confidentialité apparaît toujours, et un bandeau de durabilité si le navigateur ne
  garantit pas la conservation. Aucun ne bloque (RB-01-14).
- Les fonctionnalités de partage (UC-08) et d'accès joueur (UC-09) sont visibles mais
  désactivées, avec un appel à l'action vers la création de compte (UC-01 A1, RB-01-06).
- Il atterrit dans son **espace personnel** — le conteneur par défaut disponible dès le mode
  local (UC-01), sans qu'aucune campagne n'existe encore. Il pourrait y
  écrire directement, sans structure de campagne imposée — ce qui rejoint directement sa
  question sur la page vierge (fiche persona : « En quoi c'est mieux
  qu'une page vierge ? »). Il choisit ensuite de créer un espace de jeu pour explorer la
  structure documentaire, un acte distinct et optionnel (UC-02).

### Ce que révèle la fiche persona sur cette étape

Rémi se méfie dès l'ouverture : l'interface lui paraît complexe. Le choix « Commencer sans
compte » est une condition nécessaire mais pas suffisante pour capter un MJ résistant au
numérique par conviction.

### État laissé par l'étape 1

- Rémi est en mode local : aucun `User` instancié, aucune donnée envoyée au serveur.
- Un **espace personnel** (`SpaceType.PERSONAL`) existe déjà comme conteneur par défaut, avec
  son seul dossier virtuel « Non classés ». En mode local, il n'a pas de propriétaire (RB-01-18).

### Couture vers l'étape 2

UC-02 permet de créer un espace de jeu avec ou sans compte, par le même formulaire. **Couture continue.**

---

## Étape 2 — Explorer la structure documentaire

**UC porteurs :** UC-02, UC-04, UC-05 | **UJ porteur :** UJ-UC-02

### Ce que Rémi fait (hypothèse d'exploration)

Rémi crée une campagne. Il découvre les quatre dossiers de départ générés automatiquement
(« Personnages », « Joueurs », « Scénarios », « Notes »). Il constate que ces dossiers sont
renommables et supprimables librement — leur origine est informative, non restrictive (UC-05 E3).

Il crée un ou deux documents libres. Le modèle de blocs génériques lui permet de saisir du texte
libre sans structure imposée. Il peut lier des documents entre eux (`DocumentLink`).

### Ce que Rémi obtient (comportements observables)

- Une campagne avec une arborescence modifiable, persistée dans le navigateur.
- Des `Document` créés avec `visibility = GM_ONLY` par défaut.
- Un espace de travail dont la structure n'est pas plus contrainte qu'une page vierge — si tant
  est que l'interface elle-même ne crée pas d'obstacle perceptuel.

### Le point de friction central de Rémi

La fiche persona pose une question directe au produit : « Le modèle de blocs est-il aussi libre
qu'un carnet, ou y a-t-il une structure implicite qui contraint la pensée ? » Cette question
reste ouverte : elle se vérifie en entretien.

Par ailleurs, la fiche persona pose : « L'app peut-elle être utile en usage très partiel,
seulement pour le partage joueurs, sans reconstruire toute son organisation de campagne dedans ? »
C'est possible (UC-08, section suivante), mais à une condition qui est justement la limite de Rémi.

### État laissé par l'étape 2

- Une `Campagne` existe en mode local avec ses `Folder` et ses `Document`.
- Rémi est toujours en mode local, sans `User`.

### Couture vers l'étape 3

UC-06 demande un espace partagé dont Rémi est le MJ, avec ou sans compte. **Couture continue.**

---

## Étape 3 — Utiliser la vue session en mode local

**UC porteur :** UC-06 | **UJ porteur :** UJ-UC-06

### Ce que Rémi peut faire

Rémi lance une session depuis sa campagne. La `Session` est créée directement en `LIVE`. La vue
session MJ s'ouvre — tableau de bord configurable, panneaux dossiers, prise de notes de session.

Il peut naviguer dans ses documents, épingler des éléments (`pinnedDocumentIds`), prendre des
notes de session avec `visibility = GM_ONLY` par défaut. En fin de session, il ferme (`CLOSED`),
peut ajouter un résumé (`summary`), puis archiver (`ARCHIVED`).

### Comportements observables

- Vue session MJ fonctionnelle en mode local — panneaux configurables, notes de session en privé
  MJ, épingles, recherche par titre (UC-06, UC-14).
- Cycle de vie `Session` : `LIVE → CLOSED → ARCHIVED`.
- En mode local : pas de vue joueur, pas de partage temps réel (RB-01-07).

### L'arrêt : ce que Rémi veut et ne peut pas obtenir en mode local

Ce que Rémi a identifié lui-même comme seul usage envisageable du numérique : « un résumé de
session consultable par les joueurs, si c'est moins de 5 minutes de saisie après la partie »
(fiche persona).

La vue session en mode local permet de saisir un résumé (`summary` en `CLOSED`), mais seul le MJ le
lit. Pour les joueurs, il faut écrire un document et le partager (R-SES-04, UC-08 A4). Et la
consultation par les joueurs — l'acte de partage — est bloquée en mode local : elle demande un compte
(RB-01-06). UJ-UC-01 montre ce moment : le bouton est visible, mais inactif.

Rémi voit le bouton. Il ne peut pas l'utiliser sans créer un compte. C'est ici que le produit
s'arrête pour lui dans le scénario nominal.

### Couture vers l'étape suivante (limite atteinte)

Le parcours de Rémi s'arrête là dans le périmètre MVP. La décision la plus probable est le départ sans
compte.

---

## L'arrêt — Rémi face à la création de compte

Rémi atteint le bouton de partage et constate qu'il est désactivé. Le CTA lui propose de créer
un compte. C'est le point de décision terminal de son parcours MVP.

La fiche persona éclaire ce qui se passe ici : Rémi n'est pas résistant par incompétence, mais
par conviction. Créer un compte pour partager un résumé représente exactement le type d'engagement
numérique qu'il rejette. Son groupe ne sort pas les téléphones à table — demander à ses joueurs
de suivre un lien de session, saisir un nom d'affichage, accéder à une vue joueur numérique,
c'est un changement de pratique de table qu'il n'a pas signalé vouloir.

La [matrice](../vision/matrice-de-priorites.md#uc-08--partager-une-information-aux-joueurs) le formule sans détour :
« Rémi — résistant au numérique par philosophie — ne
considère Haversack que si le partage est simple ». Le partage est
simple dans le produit — mais il nécessite un compte, ce qui constitue la barrière.

---

## Limite tracée et condition de retour

### Limite tracée

**Rémi est hors cible MVP.** La fiche persona conclut sans ambiguïté : « Rémi n'est probablement
pas la cible de Haversack. C'est un choix à assumer clairement. »

La [matrice](../vision/matrice-de-priorites.md#uc-01--mode-local-sans-compte) nomme Rémi parmi les profils que le mode
local vise (« Rémi ne créera pas
de compte sans raison concrète ») — ce qui positionne le mode local sans compte comme fenêtre
d'évaluation, pas comme périmètre d'usage suffisant. La [vision](../vision/vision.md#22-choix-produit-assumés) le cite
aussi
comme profil bénéficiant de la réduction de friction d'onboarding : « pour les profils les plus
résistants (Nadia, Rémi) ». Cette réduction de friction est réelle ; elle ne suffit pas si la
valeur perçue avant le prérequis compte ne justifie pas la création de compte.

### Condition de retour

Rien ne dit aujourd'hui ce qui ferait de Rémi une cible. Pour Sonia, une condition de retour existe (voir
[son parcours](parcours-07-sonia.md#condition-de-retour)).

L'export d'espace, au MVP, le rassure face au numérique ([vision](../vision/vision.md#possession-des-données)).
C'est une question de confiance, pas un déclencheur de conversion.

---

## Table récapitulative des coutures

| # | Couture | Étapes | Statut | Détail |
|---|---|---|---|---|
| C1 | Démarrage sans compte → exploration de l'interface | Entrée → étape 1 | Continue | UC-01 : aucune précondition ; option « Commencer sans compte » disponible à l'écran d'accueil. Rémi se méfie dès l'ouverture. |
| C2 | Mode local → création de campagne | Étape 1 → étape 2 | Continue | UC-02 marche de la même façon avec ou sans compte. |
| C3 | Campagne locale → vue session MJ | Étape 2 → étape 3 | Continue | UC-06 demande une campagne et son MJ, avec ou sans compte : satisfait. |
| C4 | Vue session MJ → partage d'un document de résumé aux joueurs | Étape 3 → partage | Limite assumée | Le partage est désactivé en mode local (RB-01-06). Bouton visible, non actionnable sans compte. C'est le seul usage envisagé par Rémi — c'est la frontière du périmètre. |
| C5 | Création de compte → accès au partage | Hors parcours nominal Rémi | Limite assumée | Si Rémi crée malgré tout un compte, il suit le même passage que [Thomas](parcours-01-thomas.md) (UC-10). Rien de propre à Rémi n'est prévu au-delà : il est hors cible du MVP, et part le plus souvent sans compte. |
