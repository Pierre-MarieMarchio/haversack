# Sprint 1 — Un document en ligne

**Une tranche complète, avec un compte**, choisie par le porteur du projet le 15 décembre 2026. C'est aussi le parcours
que mesure la démarche d'écoconception (UF1, dans
[les mesures](../../docs/reference/dossier-projet/ecoconception/mesures.md#stratégie)).

## L'ordre

```mermaid
flowchart LR
    T1["T1<br/>Outil de mesure"] --> T2["T2<br/>Se connecter"]
    T2 --> T3["T3<br/>Campagnes"]
    T3 --> T4["T4<br/>Dossiers et documents"]
    T4 --> T5["T5<br/>Éditeur"]
    T4 --> T6["T6<br/>Recherche"]
    T5 --> T7["T7<br/>Parcours complet<br/>et mesure avant"]
    T6 --> T7
    T7 --> T8["T8<br/>Optimiser<br/>et mesure après"]
```

En texte : l'outil de mesure vient d'abord, puis la connexion, les campagnes, les dossiers et documents. L'éditeur et la
recherche peuvent se faire dans n'importe quel ordre. Le parcours complet les réunit et se mesure ; l'optimisation vient
en dernier.

Un ticket livre quelque chose qui se montre, avec ses tests et ses pages à jour. Si un ticket est trop gros pour une
seule demande de fusion, il se coupe entre le serveur et l'écran.

## Les tickets

### T1 — Mesurer une page automatiquement — fait

- **Dépend de** : rien
- **Résultat** : une commande ouvre une page et note requêtes, octets et éléments, en cinq passes.
- **Contenu** : le script Playwright et son fichier de relevé ; un contrôle en CI du budget de premier chargement
  (NFR-ECO-01).
- **Terminé quand** : le relevé de l'App et de la Landing d'aujourd'hui est refait en cinq passes, avec son commit. Le
  contrôle échoue sur la Landing, trop lourde : ce dépassement connu est noté et suivi jusqu'à T8.

### T2 — Se connecter et se déconnecter

- **Dépend de** : T1
- **Résultat** : une personne qui a un compte entre dans l'app et en sort.
- **Scénarios** : [US-10-02](../../docs/features/comptes/acceptation.md), sauf l'arrivée par un lien d'espace.
- **Contenu** : [l'écran de connexion](../../docs/features/comptes/ecrans.md#connexion) et le cadre commun des écrans. Le
  serveur existe déjà. La déconnexion est dans [le profil](../../docs/features/comptes/ecrans.md#profil) (R-ACC-16), réduit
  ici à cette action.
- **Pendant la tranche** : ni l'accueil ni le tableau de bord n'existent encore. Se connecter mène à une page vide, avec
  l'accès au profil ; T3 y met le tableau de bord. Se déconnecter ramène à l'écran de connexion. Google, l'inscription et
  « Mot de passe oublié ? » ne sont pas affichés, même après un refus, et le nom d'affichage n'est pas demandé.
- **Terminé quand** : la connexion, son refus et la déconnexion sont testés dans un navigateur, et tout se fait au
  clavier (NFR-ACC-01).

### T3 — Créer et ouvrir une campagne

- **Dépend de** : T2
- **Résultat** : le tableau de bord liste mes espaces, et j'en crée un.
- **Scénarios** : [US-02-00 et US-02-01](../../docs/features/espaces/acceptation.md), hors mode local ; US-02-03 pour la
  limite de trois espaces. Ce qu'ils disent des dossiers se joue en T4 ; l'archivage attend.
  S'y ajoutent R-SPA-03, pour l'appartenance du contenu, et R-SPA-46, pour l'ordre de la liste.
- **Contenu** : la feature espaces, le port `ISpaceAccess`, la réponse `404`, l'effacement avec le compte ; les écrans
  [Tableau de bord](../../docs/features/espaces/ecrans.md#tableau-de-bord) et
  [Création](../../docs/features/espaces/ecrans.md#création-dun-espace). L'espace créé s'ouvre sur une
  [vue campagne](../../docs/features/espaces/ecrans.md#vue-campagne) réduite à son nom et au retour ; T4 y ajoute les dossiers.
- **Pendant la tranche** : l'espace personnel existe sur le serveur, mais sa carte n'est pas affichée. À la limite, le
  message la donne sans proposer d'archiver, de supprimer ni de voir l'offre Pro : rien de cela n'existe encore. Le
  serveur répond `409`, comme pour [les quotas de fichiers](../../docs/features/fichiers.md#quotas).
- **Générateur** : son accès `owner` ne convient pas, car le droit vient de l'espace (ADR 1004). À regarder au début :
  partir de `owner` et remplacer le filtre, ou écrire la feature à la main.
- **Terminé quand** : une autre personne reçoit pour ma campagne la même réponse que pour un espace qui n'existe pas, et
  deux créations simultanées ne dépassent pas la limite.

### T4 — Ranger des documents

- **Dépend de** : T3
- **Résultat** : une campagne naît avec ses dossiers, et j'y crée un document avec un simple titre.
- **Scénarios** : [US-04-01](../../docs/features/bibliotheque/acceptation.md), pour créer et lire ; les dossiers de départ de
  US-02-00 et US-02-01 ; R-LIB-02, R-LIB-21 et R-LIB-22.
- **Contenu** : la feature bibliothèque, avec dossiers de départ et documents sans type. Les dossiers et leurs documents se
  lisent dans la [vue campagne](../../docs/features/espaces/ecrans.md#vue-campagne) ; l'écran de navigation par dossiers, qui
  sert à les organiser, attend. Le passage de rattrapage crée les dossiers des campagnes faites en T3. Un petit formulaire demande le titre
  (R-LIB-44). Le document s'ouvre en lecture : l'éditeur arrive en T5. Les dossiers n'ont pas encore de type par défaut.
- **Terminé quand** : les accès directs par identifiant
  [prévus](../../docs/architecture/acces-aux-espaces.md#les-cas-daccès-direct-par-identifiant) sont testés pour un
  non-membre, et le test d'architecture sur `ISpaceAccess` a été vu échouer.

### T5 — Écrire dans un document

- **Dépend de** : T4
- **Résultat** : j'écris dans un document, et l'écran me dit que c'est enregistré.
- **Scénarios** : US-04-01, pour modifier, coupure réseau comprise ; R-LIB-11 à R-LIB-13 pour la sûreté du contenu,
  R-LIB-45 pour la taille, R-LIB-47 pour l'ordre des blocs, R-LIB-14 pour un bloc sans visibilité.
- **Contenu** : [l'éditeur de document](../../docs/features/bibliotheque/ecrans.md#éditeur-de-document), avec paragraphe, titre,
  liste, gras et italique.
- **Pendant la tranche** : un document a un seul bloc de texte. La forme JSON des nœuds suit l'éditeur choisi.
- **Décidé** : l'enregistrement (R-LIB-49), le conflit entre deux onglets (R-LIB-48), l'onglet fermé hors ligne
  (R-LIB-50), et la déconnexion avec une saisie non envoyée (R-ACC-18).
- **À vérifier** : 1 Mio avec un vrai long scénario.
- **Terminé quand** : un contenu inconnu est refusé par le serveur, aucun script ne peut s'exécuter, et deux onglets qui
  modifient le même document ne s'écrasent pas en silence.

### T6 — Retrouver un document

- **Dépend de** : T4
- **Résultat** : je tape une partie du titre, et le document apparaît.
- **Scénarios** : [US-14-01](../../docs/features/recherche/acceptation.md), pour le MJ.
- **Contenu** : la feature recherche et [son écran](../../docs/features/recherche/ecrans.md#recherche-en-préparation), sans filtre
  par type. La feature n'a pas de données à elle, mais le test d'isolation lui demande un port de lecture à son nom, dont
  l'adaptateur passe par library ([domaine](../../docs/features/recherche/domaine.md)).
- **Terminé quand** : « foret » trouve « Forêt », et un document d'un autre espace n'apparaît jamais.

### T7 — Jouer le parcours entier, et le mesurer

- **Dépend de** : T5, T6
- **Résultat** : un test de bout en bout joue toute la tranche, et un premier relevé est enregistré.
- **Contenu** : le jeu de données fictif, le test, cinq passes par profil (ordinateur ; matériel lent et réseau à
  512 kbit/s).
- **Terminé quand** : le relevé « UF1, avant optimisation » est dans
  [les mesures](../../docs/reference/dossier-projet/ecoconception/mesures.md#relevés-suivants), avec son commit. **Rien n'est
  optimisé avant.**

### T8 — Optimiser, et mesurer de nouveau

- **Dépend de** : T7
- **Résultat** : les pratiques applicables à la tranche sont en place, et leur effet est connu, même s'il est faible.
- **Contenu** : P1, compresser ; P4, un budget par écran ; P5, un essai sur un ordinateur ancien. P2 et P3 viennent au
  sprint 2, P6 au sprint 3.
- **Terminé quand** : chaque pratique a un test vu échouer une fois, et le relevé « après » est comparé au premier, dans
  les mêmes conditions. Les blocages rencontrés sont notés.

## Hors de la tranche

| Laissé pour plus tard | Conséquence pendant la tranche |
|---|---|
| Inscription à l'écran, Google, mot de passe oublié, nom affiché | Le compte d'essai se crée par l'API |
| Mode local et migration | L'app demande de se connecter |
| Invitations, partage, sessions, temps réel | Le MJ est seul dans sa campagne |
| Espace personnel à l'écran, présentation de l'offre Pro | Seules les campagnes et les one-shots se voient |
| Images | Sprint 2 |
| Types, propriétés, tags, liens, modèles | Un document a un titre et du texte |
| Corbeille, archivage, gestion des dossiers | Rien ne se supprime à l'écran ; l'effacement du compte passe par l'API |

Une règle d'une de ces lignes reste « à coder » dans la page de sa feature.
