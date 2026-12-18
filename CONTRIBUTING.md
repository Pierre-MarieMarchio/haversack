# Contributing

What has to be true before a change is done, and where each rule is written.

The project is [source-available](LICENSE), not open source. Issues are welcome; a change from someone else is merged
only after a written agreement with the author on its rights.

## The gate

A change is done when `dotnet cleanarch verify`, then `dotnet cleanarch coverage`,
pass without overrides; [build and CI](docs/guides/build-et-ci.md#la-barrière) says what each step
checks, and [first run](docs/prise-en-main/premier-lancement.md) what the machine needs.

## Rules and where they live

Each rule has one home, and a test holds it wherever a test can.

| Rule | Home |
|---|---|
| How to work here: the commands, where code goes, what done means | [AGENTS.md](AGENTS.md) |
| What may depend on what | [Architecture](docs/architecture/README.md), held by `tests/Architecture` |
| Which project and folder a file goes in, and its name | [Project layout](docs/reference/organisation-du-projet.md) |
| A feature's shape: an aggregate, or a service over a store | [Feature shapes](docs/architecture/formes-d-une-feature.md) |
| The contract every endpoint offers | [HTTP API](docs/architecture/api-http.md) |
| Clean comments: the code reads by itself; a comment only says what the code cannot | [AGENTS.md › Changing code](AGENTS.md#changing-code), [the stack](docs/architecture/README.md#la-pile) |
| Extract an abstraction only once two real cases prove it | [AGENTS.md › Changing code](AGENTS.md#changing-code) |
| How a ticket goes from framing to merge when a coding agent works on it | [Working with agents](docs/guides/travailler-avec-des-agents.md) |
| What well designed and well written code is here, and what a review looks at | [Writing code](docs/guides/ecrire-du-code.md) |
| How tests are written | [Testing › House rules](docs/guides/tester.md#règles-de-la-maison) |
| Adding and removing a feature | [Adding a feature](docs/guides/ajouter-une-feature.md), [Removing features](docs/guides/retirer-une-feature.md) |
| Migrations | [Migrations](docs/guides/migrations.md) |
| Every setting | [Configuration](docs/reference/configuration.md), held by `ConfigurationSurfaceTests` |
| How a page is written, and which pages move with the code | [AGENTS.md › Writing docs](AGENTS.md#writing-docs), [AGENTS.md › Done means](AGENTS.md#done-means) |
| How a ticket moves, from the backlog to the release | [Project management](#project-management) |
| Why a choice was made | [Decisions](docs/decisions/README.md) |
| What a deployment still owes | [SECURITY.md](SECURITY.md) |

## Project management

The work follows Kanban with practices borrowed from Scrum;
[the project page](docs/reference/dossier-projet/gestion-de-projet.md) says why. Tickets live on GitHub only, in French,
and nothing in the repository copies them.

| Term | Here |
|---|---|
| Product backlog | Every open issue, on [the board](https://github.com/users/Pierre-MarieMarchio/projects/7) |
| Epic | A milestone, with its goal and what ends it; no date |
| Ticket | An issue titled `T<n> — <verb and result>`, labelled `story`, `task` or `bug`; `hors-code` marks a task without code |
| Priority | Must, Should or Could, from [the priorities](conception/vision/matrice-de-priorites.md) |
| Size | S, M or L, given when the ticket becomes ready; an L is cut first |

| Column | A ticket enters it when | Limit |
|---|---|---|
| Backlog | it is created | none |
| Ready | it meets [the definition of ready](docs/guides/concevoir-une-feature.md#prêt-à-coder) | 3 |
| In progress | its branch exists and it has an assignee | 1 with code and 1 without, review included |
| In review | its pull request is open | counted above |
| Done | its issue is closed | none |

- **The next ticket** is the first of Ready. A ticket blocked by an open one does not enter it.
- **Done** means [done for the code](AGENTS.md#done-means), each acceptance criterion ticked, and the pull request merged
  into `develop`. A task without code leaves its proof or its decision in the issue, with no private detail.
- **A number** is the highest plus one. It is never changed nor used again.
- **A progress note** is a status update of the board, once per week worked at most: done, in progress, blocked, next.
- **An epic ends** with its last ticket, the review and the retrospective: what was shown, what was not delivered, the
  cycle time, and one change to try. A ticket left over moves to another epic, or is closed as not planned with its reason.
- **`/pm`**, the skill in `.claude/skills/pm/`, does the reading and the writing through `dotnet cleanarch pm`. Its
  `check` refuses a story or a rule without a ticket, and a board that breaks these rules; it runs by hand, at each
  progress note.
- **The board is public**: no name, address, price or secret in an issue.

## Branches

| Branch | What it holds | How it moves |
|---|---|---|
| `develop`, the default | the work of the epic | one pull request per ticket, squashed into one commit |
| `staging` | the version to try before it is released | a pull request from `develop`, at the end of an epic, merged with a merge commit |
| `main` | the released version | a pull request from `staging`, merged with a merge commit, then a `v*.*.*` tag |

- **A ticket** starts from `develop`, on a branch named `<type>/T<n>-<few-words>`, such as `feat/T2-sign-in`. The
  type is the one of [the commit message](#commit-messages). `Closes #<issue>`, with the number GitHub gives, closes the
  issue when the pull request reaches `develop`.
- **Never squash from one of the three branches to another**: the squashed commit would exist on one side only, and the
  two would drift apart.
- **An urgent fix** starts from `main` on a `fix/` branch and returns to it by a pull request, with a merge commit.
  `main` is then merged into `staging`, and `staging` into `develop`, or the next release would lose the fix.
- **GitHub holds the rest**: none of the three takes a direct push, a rewrite or a deletion, and each asks for green
  checks. No approval is asked for, since GitHub lets nobody approve their own pull request.
- **The training copy** of the repository mirrors the three branches, and opens on `develop`. `training-copy.yml`
  updates it after each merge, and nothing is changed there: a copy that has drifted is refused, never forced.

## Pull requests

- One concern per pull request: a refactor and a behaviour change in one diff cannot be reviewed.
- The gate passes, without overrides.
- New behaviour comes with a test you have seen fail: break the code, watch the test go red, restore
  it.
- A constraint you checked by hand becomes a rule in `tests/Architecture`.
- A choice goes on the page it concerns, with its reason; an ADR only as a last resort, as
  [when to write one](docs/decisions/README.md#quand-en-écrire-un) says.
- Commits and pull requests name their human author only, with no `Co-Authored-By` or "Generated
  with" line naming an AI tool; the author answers for every line and can explain it. Where a tool
  wrote code, an `Assisted-by: <tool>:<model>` trailer and the pull request's Assistance section are
  recommended; bots such as Dependabot or release-please keep their own messages as they write them,
  emoji included, since a bot did write them.
- Each commit follows [the commit message form](#commit-messages).

## Commit messages

A commit message is read long after the diff is forgotten, so it says what the diff cannot: the
problem, and why this change solves it.

- **The subject** is `<type>(<scope>): <summary>`, in the imperative, 72 characters at most, with no
  final full stop. The type is one of [Conventional Commits](https://www.conventionalcommits.org/en/v1.0.0/):
  `feat`, `fix`, `docs`, `refactor`, `test`, `build`, `ci`, `chore` and so on. The scope names the
  part touched and may be left out. A `!` after the type or scope, or a `BREAKING CHANGE:` footer,
  marks a change that breaks a caller.
- **The body** comes after a blank line and wraps at 72 characters. It describes the problem first,
  then why this change solves it, then what it does where the diff does not show it. A reader who
  stops after the first paragraph still knows why the commit exists.
- **One concern per commit**, as for a pull request: a refactor and a change of behaviour are two
  commits, and so is a rename and the feature that needed it.
- **Trailers** close the message, one per line, each short:
  - `Fixes: #<n>` or `Closes #<n>` for the issue the commit settles;
  - `Reported-by: <name>` for who found the problem;
  - `Link: <url>` for a discussion or a document the body cannot hold;
  - `Assisted-by: <tool>:<model>` where a tool wrote part of the change.
- **No `Co-Authored-By` naming an AI tool, and no "Generated with" line**: the author answers for
  every line, as [pull requests](#pull-requests) says. This project
  asks for no `Signed-off-by` line.

For example:

```text
fix(<scope>): reject an empty name when a feature is created

An empty name passed validation, so a record with no label reached the
store and showed as a blank row in every list.

The validator now requires one non-blank character, as the other
create commands already do.

Fixes: #<n>
Assisted-by: <tool>:<model>
```
