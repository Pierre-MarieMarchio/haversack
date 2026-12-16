# Sprint 2 — Des images

**La tranche** : ajouter une image à un document, et la relire. Elle apporte deux pratiques d'écoconception, la taille
utile (P2) et la revalidation (P3), mesurées avant et après.

Elle commence quand le sprint 1 est fini : l'éditeur, le parcours de bout en bout et l'outil de mesure lui servent.

## L'ordre

```mermaid
flowchart LR
    T9["T9<br/>Déposer et lire<br/>par l'API"] --> T10["T10<br/>L'image<br/>dans l'éditeur"]
    T9 --> T11["T11<br/>Effacer les images<br/>inutiles"]
    T10 --> T12["T12<br/>Mesurer avant"]
    T12 --> T13["T13<br/>Taille utile"]
    T12 --> T14["T14<br/>Ne pas<br/>retélécharger"]
    T13 --> T15["T15<br/>Mesurer après"]
    T14 --> T15
```

En texte : le serveur reçoit et sert l'image, puis l'éditeur l'affiche. L'effacement peut se faire à côté. Une mesure
précède les deux pratiques, une autre les suit.

## Les tickets

### T9 — Déposer et lire une image par l'API

- **Dépend de** : T5
- **Résultat** : l'API reçoit l'image d'un document, la contrôle pendant l'envoi, et ne la sert qu'à qui peut lire ce
  document.
- **Scénarios** : R-LIB-53, et R-LIB-42 pour un membre et un non-membre, dans
  [la bibliothèque](../../docs/features/bibliotheque/acceptation.md) ; R-SPA-42 pour la place, dans
  [les espaces](../../docs/features/espaces/acceptation.md). Les cas d'un joueur attendent le sprint 6.
- **Contenu** : ce que la feature fichiers
  [doit encore apprendre](../../docs/features/fichiers.md#ce-que-haversack-doit-y-ajouter) ; le bloc image dans
  [la liste fermée](../../docs/features/bibliotheque/domaine.md#blocs).
- **Terminé quand** : un texte renommé en `.png` est refusé sans rien laisser, un non-membre reçoit `404` par le
  document comme par l'identifiant du fichier, et deux envois simultanés ne dépassent pas 500 Mo.

### T10 — Voir et ajouter une image dans l'éditeur

- **Dépend de** : T9
- **Résultat** : j'ajoute une image à mon document, et elle s'affiche aussitôt.
- **Scénarios** : US-04-01, pour l'image (R-LIB-53).
- **Contenu** : [l'éditeur de document](../../docs/features/bibliotheque/ecrans.md#éditeur-de-document), avec le bloc
  image et ses messages de refus.
- **À trancher au début** : le texte de remplacement d'une image, pour un lecteur d'écran (NFR-ACC-02). Aucune règle n'en
  parle. Proposition : un champ facultatif sous l'image.
- **Terminé quand** : l'ajout, chaque refus et la relecture sont testés dans un navigateur, au clavier compris
  (NFR-ACC-01), et l'éditeur reste utilisable pendant l'envoi.

### T11 — Effacer les images qui ne servent plus

- **Dépend de** : T9
- **Résultat** : une image que plus rien ne cite disparaît, et sa place est rendue.
- **Scénarios** : R-LIB-54 ; R-LIB-43 pour la suppression du compte. L'effacement d'un document ou d'un espace vient avec
  leur corbeille (T26, T27).
- **Contenu** : un passage régulier, comme [les autres](../../docs/features/fichiers.md#passages-de-fond).
- **Terminé quand** : une image sans document depuis plus de 24 heures est effacée, une image retirée depuis une heure
  ne l'est pas, et supprimer le compte ne laisse aucun fichier.

### T12 — Mesurer la lecture d'une image, avant optimisation

- **Dépend de** : T7, T10
- **Résultat** : un relevé dit ce que coûte la première lecture d'une image, puis la seconde.
- **Contenu** : le jeu de données fictif avec une image de 10 Mio, et la lecture par le MJ. Les cinq passes et les deux
  profils sont ceux de
  [la stratégie](../../docs/reference/dossier-projet/ecoconception/mesures.md#stratégie). La lecture par un joueur (UF2)
  attend le sprint 6.
- **Terminé quand** : le relevé « image, avant optimisation » est dans
  [les mesures](../../docs/reference/dossier-projet/ecoconception/mesures.md#relevés-suivants), avec son commit.

### T13 — Servir une image à sa taille utile

- **Dépend de** : T12
- **Résultat** : le document montre une version réduite, et l'original s'ouvre à la demande.
- **Scénarios** : R-LIB-55.
- **Contenu** : [P2](../../docs/reference/dossier-projet/ecoconception/referentiel.md#p2--servir-une-image-à-sa-taille-utile)
  et NFR-ECO-05.
- **À trancher au début** : la façon de réduire l'image, et sa dépendance s'il en faut une : elle se demande avant.
  Regarder sa licence, son poids dans l'image Docker et sa sûreté face à un fichier piégé.
- **Terminé quand** : une image de 10 Mio arrive à 300 ko au plus et à deux fois sa largeur affichée au plus, la version
  réduite ne compte pas dans les 500 Mo, et elle s'efface avec l'image. Le temps de calcul et la place ajoutée sont
  notés.

### T14 — Ne pas retélécharger une image

- **Dépend de** : T12
- **Résultat** : relire un document ne renvoie pas une image inchangée.
- **Contenu** : [P3](../../docs/reference/dossier-projet/ecoconception/referentiel.md#p3--revalider-au-lieu-de-retélécharger).
- **À trancher au début** : la copie reste dans le navigateur après la perte du droit. Si ce n'est pas acceptable sur un
  appareil prêté, P3 est abandonnée, et la raison notée.
- **Terminé quand** : la seconde lecture répond `304` sans corps, et une personne qui a perdu le droit reçoit `404`, même
  avec le bon `ETag`.

### T15 — Mesurer après, et comparer

- **Dépend de** : T13, T14
- **Résultat** : l'effet de P2 et de P3 est connu, même s'il est faible.
- **Contenu** : le relevé de T12, refait dans les mêmes conditions ; le budget de l'éditeur avec une image, ajouté au
  contrôle (P4).
- **Terminé quand** : les deux relevés sont comparés dans les mesures, et P2 et P3 ont leur état dans
  [la conformité](../../docs/reference/dossier-projet/ecoconception/referentiel.md#conformité).

## Hors de la tranche

| Laissé pour plus tard | Conséquence pendant la tranche |
|---|---|
| Image dans un document partagé | Seul le MJ la voit |
| Image en mode local | L'app demande encore un compte (R-LOC-33 viendra avec le sprint 4) |
| Images dans l'export | L'export arrive au sprint 4 |
