# Backlog

Le travail avance par **sprints**. Un sprint livre une tranche complète : de l'écran à la base, testée, qui se montre. Il
n'a pas de durée fixe, car la capacité de travail n'est pas connue : il finit quand sa tranche marche.

Chaque sprint porte aussi ses bonnes pratiques d'écoconception, et suit le même cycle : **coder, mesurer, améliorer,
mesurer de nouveau**. On mesure avant d'améliorer : après, la comparaison n'est plus possible.

## Les sprints

| Sprint | La tranche | Bonnes pratiques | Avant l'examen d'écoconception |
|---|---|---|---|
| [1. Un document en ligne](backlog/sprint-1.md) | Se connecter, créer et ouvrir une campagne, y écrire un document, le retrouver et le modifier | P1 compresser ; P4 un budget par écran ; P5 matériel ancien | Oui |
| [2. Des images](backlog/sprint-2.md) | Ajouter une image à un document, et la relire | P2 taille utile ; P3 ne pas retélécharger | Oui |
| [3. En production](backlog/sprint-3.md) | Mettre ces deux tranches en ligne sur le serveur à domicile, pour quelques testeurs avec des données d'essai, et choisir la taille de la machine d'OVH par un essai de charge | P6 une seule machine, sur mesure | Oui |
| [4. Sans compte](backlog/sprint-4.md) | Préparer dans le navigateur, exporter un espace, passer au compte, et pouvoir supprimer ce compte | Le budget s'applique aux nouveaux écrans | Si le temps le permet |
| [5. La partie](backlog/sprint-5.md) | Mener une session, avec sa vue et ses notes, en ligne et sans compte | Le budget de la vue session | Non |
| [6. Les joueurs](backlog/sprint-6.md) | Après la [décision marché](../docs/reference/dossier-projet/note-de-cadrage.md#points-de-décision) : partager, inviter, mettre à jour en direct | Une session calme (NFR-ECO-04) | Non |

Les six pratiques sont dans [le référentiel](../docs/reference/dossier-projet/ecoconception/referentiel.md). Après le
sprint 3, les six sont appliquées : c'est ce que la certification peut demander, pour un examen fin mars ou début avril
2027. Si le temps manque, on coupe dans la tranche, jamais dans les mesures.

Les sprints 4, 5 et 6 sont les jalons J1, J2 et J3 de
[la note de cadrage](../docs/reference/dossier-projet/note-de-cadrage.md#jalons). Le reste du MVP, comme la corbeille ou
l'inscription à l'écran, a ses tickets dans le sprint 4. S'il faut couper, l'ordre vient de
[la matrice de priorités](vision/matrice-de-priorites.md).

## Les tickets

Chaque sprint a sa page. Un ticket livre quelque chose qui se montre, avec ses tests et ses pages à jour.

- **Les sprints 1 à 3 sont détaillés.** Les sprints 4 à 6 ont une ligne par ticket : ce qu'on apprend dans un sprint
  change le suivant. Un ticket se détaille quand son sprint commence.
- **Un numéro ne change pas et ne se réutilise pas**, même si le ticket change de sprint ou disparaît.
- **L'ordre vient des dépendances.** Deux tickets qui ne dépendent pas l'un de l'autre se font dans l'ordre qu'on veut.
- **Chaque story et chaque règle du MVP est dans un ticket.** Citer une story emporte les règles de ses scénarios. `BacklogTests` le contrôle, avec les numéros et les dépendances.
- **Le dépôt dit ce qu'est un ticket, GitHub dit où il en est.** Chaque ticket a son
  [issue](https://github.com/Pierre-MarieMarchio/haversack/issues), rangée dans le jalon de son sprint, et son état se lit
  sur [le tableau](https://github.com/users/Pierre-MarieMarchio/projects/7). T1, fini avant, n'a pas d'issue. Si la page
  et l'issue se contredisent, la page fait foi.
- **Un ticket qui change se corrige ici d'abord**, puis son issue est mise à jour. Un ticket nouveau crée son issue.

La forme d'un ticket, et comment passer d'une idée à un ticket prêt, sont dans
[concevoir une feature](../docs/guides/concevoir-une-feature.md#écrire-un-ticket). Le trajet du code est dans
[les règles de contribution](../CONTRIBUTING.md#branches).
