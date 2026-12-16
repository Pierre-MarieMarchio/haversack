# Sprint 3 — En production

**La tranche** : mettre les deux premières en ligne, sur le serveur à domicile, pour quelques testeurs prévenus et avec
des données d'essai. Elle apporte P6, une seule machine choisie sur mesure.

Après ce sprint, les six pratiques d'écoconception sont appliquées. Le juriste n'est pas nécessaire ici : aucune vraie
campagne d'une autre personne n'est en ligne
([précautions](../../docs/reference/dossier-projet/dossier-d-architecture.md#déploiement)).

**À prévoir avant de commencer** : le modèle, l'année, le processeur et la mémoire du serveur, un nom de domaine et un
wattmètre ([points ouverts](../../docs/reference/dossier-projet/points-ouverts.md)).

## L'ordre

```mermaid
flowchart LR
    T16["T16<br/>Régler les comptes"] --> T22["T22<br/>Ouvrir<br/>aux testeurs"]
    T17["T17<br/>Mesure d'usage"] --> T22
    T18["T18<br/>Préparer le serveur"] --> T19["T19<br/>Déployer<br/>une version"]
    T19 --> T20["T20<br/>Surveiller"]
    T19 --> T21["T21<br/>Essai de charge"]
    T20 --> T22
    T21 --> T22
```

En texte : régler les comptes et compter l'usage peuvent se faire pendant qu'on prépare le serveur. Une version est
déployée, surveillée et essayée en charge. Les testeurs arrivent en dernier.

## Les tickets

### T16 — Régler les comptes

- **Dépend de** : T2
- **Résultat** : la durée d'une connexion et les mots de passe suivent les règles de Haversack, pas celles du template.
- **Scénarios** : R-ACC-19, R-ACC-20, R-ACC-21 et la durée de RB-10-12, dans
  [les comptes](../../docs/features/comptes/acceptation.md).
- **Contenu** : [les réglages](../../docs/features/comptes/regles.md#mot-de-passe), sans nouveau code attendu. Le nombre
  de tours du hachage se lit chez l'OWASP ce jour-là, et se note avec sa date.
- **Terminé quand** : une connexion inutilisée finit après 14 jours et toute connexion après 30, un mot de passe de 12
  lettres minuscules est accepté, et un de 11 caractères est refusé.

### T17 — Compter l'usage de la préparation

- **Dépend de** : T4
- **Résultat** : on sait combien de MJ préparent vraiment, sans lire ce qu'ils écrivent.
- **Scénarios** : R-LIB-46.
- **Contenu** : la feature `usage`, à concevoir d'abord avec ses cinq pages
  ([guide](../../docs/guides/concevoir-une-feature.md)). Ce qui compte est dans
  [la matrice](../vision/matrice-de-priorites.md#instrumentation-de-validation-du-mvp). Un compte créé sans passer par le
  mode local est compté à part. La vue session et le partage viennent avec leur sprint (T53, T64).
- **À trancher au début** : la durée de conservation et la base légale des compteurs,
  [à valider par le juriste](../../docs/reference/dossier-projet/rgpd/cadrage-validation-pre-lancement-eu.md#questions-liées)
  avant la cohorte. Proposition : calculer depuis les documents déjà en base, sans rien enregistrer de plus.
- **Terminé quand** : le troisième document d'un MJ le fait compter une fois et une seule, le résultat ne contient ni
  titre ni nom, et supprimer le compte efface ce qui le concerne.

### T18 — Préparer le serveur à domicile

- **Dépend de** : rien
- **Résultat** : une machine existante est prête à recevoir Haversack, à l'écart du reste de la maison.
- **Contenu** : [les précautions de l'étape 1](../../docs/reference/dossier-projet/dossier-d-architecture.md#déploiement) ;
  le système, Docker, le proxy HTTPS et son certificat, le nom de domaine.
- **À trancher au début** : un seul environnement, ou un second pour la branche `staging`. Proposition : un seul, qui suit
  `main` ; deux piles coûteraient de la mémoire et fausseraient l'essai de charge.
- **Terminé quand** : seul le HTTPS répond de l'extérieur, la machine n'atteint pas les autres appareils du domicile, et
  une page de la documentation décrit le matériel et les étapes pour la refaire.

### T19 — Déployer une version

- **Dépend de** : T8, T15, T18
- **Résultat** : une version numérotée tourne sur le serveur, et se remplace par la suivante sans geste improvisé.
- **Contenu** : [le guide de déploiement](../../docs/guides/deploiement.md), de l'image à la mise en service ; la partie
  obligatoire de [SECURITY.md](../../SECURITY.md#before-you-deploy) ; les images publiées par le workflow de release
  depuis une étiquette posée sur `main`.
- **Terminé quand** : chaque point obligatoire de `SECURITY.md` est coché avec sa preuve, la provenance des images est
  vérifiée, le parcours du sprint 1 réussit sur l'adresse publique, et une seconde version a été installée, puis la
  première remise.

### T20 — Surveiller le service

- **Dépend de** : T19
- **Résultat** : une panne ou un abus se voit sans attendre qu'un testeur écrive.
- **Contenu** : [l'export des mesures](../../docs/features/observabilite.md#export), la durée des journaux, des alertes sur
  les refus `401` et `429`, sur les tâches de fond arrêtées et sur le service absent.
- **À trancher au début** : où vont les mesures et les alertes. Proposition : le plus léger qui tienne sur la même machine,
  avec sa mémoire comptée dans T21.
- **Terminé quand** : arrêter l'API, puis les tâches de fond, déclenche chaque fois une alerte, et aucune adresse e-mail
  n'est dans les journaux exportés (R-ACC-14).

### T21 — Mesurer la charge et choisir la taille

- **Dépend de** : T7, T19
- **Résultat** : on sait ce qu'une seule machine tient, et quelle taille louer ensuite.
- **Contenu** : [P6](../../docs/reference/dossier-projet/ecoconception/referentiel.md#p6--une-seule-machine-choisie-sur-mesure) ;
  le parcours UF1 ajouté à
  [l'essai de charge](../../docs/guides/tester.md#le-smoke-test-de-charge) ; la consommation à la prise, au repos et
  pendant l'essai.
- **Terminé quand** : le relevé donne la charge tenue pour une limite de processeur et de mémoire connue, la puissance
  mesurée, et la taille retenue avec sa raison. Aucun seuil n'est fixé d'avance.

### T22 — Ouvrir aux testeurs

- **Dépend de** : T16, T17, T20, T21
- **Résultat** : quelques personnes prévenues se connectent avec des données d'essai, et savent à qui écrire.
- **Contenu** : le message qui les prévient, des données d'essai, l'adresse où signaler une faille dans
  [SECURITY.md](../../SECURITY.md#reporting-a-vulnerability), et la marche à suivre pour leurs comptes.
- **À trancher au début** : comment créer un compte et remettre un mot de passe.
  [L'administration](../../docs/features/comptes.md#administration) ne sait faire ni l'un ni l'autre : les deux passent
  par un code ou un lien reçu par e-mail. Le premier administrateur ne se crée seul qu'en développement. Proposition :
  une boîte interne au serveur, en TLS, que seul le porteur lit ; aucun e-mail ne sort, et il n'y a pas de code à écrire.
  Le rôle d'administrateur se donne une fois, à la main, en base.
- **Terminé quand** : le porteur a créé un compte, remis un mot de passe et supprimé le compte en suivant la page, et il
  n'en reste rien en base ni dans les fichiers.

### T23 — Servir la page d'accueil en fichiers fixes

- **Dépend de** : T8
- **Résultat** : la Landing n'est plus calculée à chaque visite.
- **Contenu** : [la décision 1007](../../docs/decisions/1007-angular-pour-les-deux-apps.md), qui demande d'abord de prouver
  une autre protection contre les scripts.
- **Terminé quand** : la page est servie compressée et sans serveur Node, et un test montre qu'un script ajouté à la page
  ne s'exécute pas. Si cette preuve échoue, la Landing garde son serveur et la raison est notée.

T23 n'en bloque aucun autre : c'est le premier à retirer si le temps manque.

## Hors de la tranche

| Laissé pour plus tard | Conséquence pendant la tranche |
|---|---|
| Inscription à l'écran et envoi d'e-mails | Le porteur crée les comptes |
| Sauvegardes et chiffrement du disque | Aucune vraie campagne d'une autre personne ; les données peuvent être perdues, et les testeurs le savent |
| Passage chez OVH | Une coupure à la maison arrête le service |
