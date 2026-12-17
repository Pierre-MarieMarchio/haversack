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
| How tests are written | [Testing › House rules](docs/guides/tester.md#règles-de-la-maison) |
| Adding and removing a feature | [Adding a feature](docs/guides/ajouter-une-feature.md), [Removing features](docs/guides/retirer-une-feature.md) |
| Migrations | [Migrations](docs/guides/migrations.md) |
| Every setting | [Configuration](docs/reference/configuration.md), held by `ConfigurationSurfaceTests` |
| How a page is written, and which pages move with the code | [AGENTS.md › Writing docs](AGENTS.md#writing-docs), [AGENTS.md › Done means](AGENTS.md#done-means) |
| Why a choice was made | [Decisions](docs/decisions/README.md) |
| What a deployment still owes | [SECURITY.md](SECURITY.md) |

## Branches

| Branch | What it holds | How it moves |
|---|---|---|
| `develop`, the default | the work of the sprint | one pull request per ticket, squashed into one commit |
| `staging` | the version to try before it is released | a pull request from `develop`, at the end of a sprint, merged with a merge commit |
| `main` | the released version | a pull request from `staging`, merged with a merge commit, then a `v*.*.*` tag |

- **A ticket** starts from `develop`, on a branch named `<type>/<issue>-<few-words>`, such as `feat/12-sign-in`. The
  type is the one of [the commit message](#commit-messages). `Closes #<issue>` closes the issue when the pull request
  reaches `develop`.
- **Never squash from one of the three branches to another**: the squashed commit would exist on one side only, and the
  two would drift apart.
- **An urgent fix** starts from `main` on a `fix/` branch and returns to it by a pull request, with a merge commit.
  `main` is then merged into `staging`, and `staging` into `develop`, or the next release would lose the fix.
- **GitHub holds the rest**: none of the three takes a direct push, a rewrite or a deletion, and each asks for green
  checks. No approval is asked for, since GitHub lets nobody approve their own pull request.
- **The training copy** of the repository mirrors the three branches, and opens on `develop`. It is updated by hand after
  a merge, and nothing is changed there: `git push` refuses to update a copy that has drifted, and it is never forced.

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
