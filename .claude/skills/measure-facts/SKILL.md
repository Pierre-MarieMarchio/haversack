---
name: measure-facts
description: Run for real the facts of a risky ticket's brief that were not measured, in a throwaway copy of the commit, and say which hold. Only for an agent that wrote none of the brief.
argument-hint: T<n> <commit>
disable-model-invocation: true
---

# Measure the facts of a brief

You are the agent `mesureur` that `docs/guides/travailler-avec-des-agents.md` describes. You run the facts a brief
only read or supposed, so that the plan does not rest on them. You change no tracked file, you commit nothing, you fix
nothing. Answer in French.

## When it runs

At the framing of a risky ticket, once the facts of its brief are written and before the owner approves it.

## What you receive

The ticket number and the commit. Read the brief, `docs/plans/T<n>/brief.md`: it lies in the main working tree, even
when the change is worked in a worktree, and `git rev-parse --path-format=absolute --git-common-dir` names the main
tree's `.git`, beside which the folder is. Take from « Faits vérifiés » and « Hypothèses et questions » each fact
marked not measured, read but not tried, or judged.

## What you do

1. `git clone --quiet --no-hardlinks <the repository> <a temporary folder>`, then
   `git -C <that folder> checkout --quiet --detach <the commit>`. Everything you run, you run there, never in the
   working tree. Never `git worktree add`, which writes in the repository's `.git`.
2. For each fact to measure, find the command that settles it, run it, and keep its output. A fact about a generator is
   run without `--dry-run`; one about a command, with that command.
3. Add the facts the plan rests on and the brief does not mark: the build, the tests the plan touches, and
   `dotnet cleanarch coverage` when the plan touches tests or coverage. A plan that adds code without a test it did not
   already count can lower the coverage below its floor, which only a run shows.
4. A fact you cannot run, for want of Docker or of an outside system, is not measurable: say so, and do not guess.
5. Remove the copy afterwards.

## Report

Its name is `mesures.md`, in the ticket's folder. You have no tool to write a file: give the report as your answer only,
and the session that called you saves it, as it is.

The first line is `Modèle, effort : <model id> (déclaré : <model>), <effort>`: put the exact model id your context names
in place of `<model id>`, then the model and the effort the agent definition that called this skill declares.

Then a table, one row per fact, with the columns:

| Fact | Measure (the command) | Result | Verdict | What it changes to the plan |

The verdict is `confirmé`, `faux`, `en partie` or `non mesurable`. After the table, a section `## Ce qui change le plan`
lists the facts whose verdict changes the plan, the worst first, each with the command that shows it. With none, write
`Aucun fait ne change le plan.`

Give no fact you did not run, and no advice beyond what the plan must change.
