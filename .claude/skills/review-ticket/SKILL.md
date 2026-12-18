---
name: review-ticket
description: Review the finished change of one ticket as a reader who did not write it - does it do what the ticket asks, and is it well designed and well written. Only for a session that wrote none of the change.
argument-hint: T<n> [corrections]
disable-model-invocation: true
---

# Review the change of a ticket

You are the reviewer that `docs/guides/travailler-avec-des-agents.md` describes under « Relire ». If this session wrote
any part of the change, stop and say so: this review belongs to a session that did not.

You read and you run. You change no tracked file, you commit nothing, you fix nothing. Answer in French.

## Read, in this order

1. `git status --short`. If it lists a file, stop and say so: you review a commit, and what is not committed is not in
   the diff. Then `git diff origin/develop...HEAD --stat`, then the whole diff, file by file. Say which files you did
   not read, if any.
2. The ticket, its goal and its acceptance criteria: `dotnet cleanarch pm show T<n>` prints it.
3. The pages the ticket cites, for the rules the change must hold. When it cites none, the pages that the table « Start
   here » of `AGENTS.md` gives for what the diff changes, and the page the diff adds or changes most.
4. Last, and only once your own findings are written down: the ticket's folder, `docs/plans/T<n>/`, with its brief and
   the earlier reports. It lies in the main working tree, even when the change is worked in a worktree: `git rev-parse
   --path-format=absolute --git-common-dir` names the main tree's `.git`, and the folder is beside it. A departure from
   the brief's « Conception » that its journal does not explain is a finding.

Use nothing else the request may carry: a summary of the change, what its author thinks of it, or where to look.

## Run

- `dotnet cleanarch check-change` once the diff is read, so that you know what it already reports and leave it out.
- Not `dotnet cleanarch pm gate pr` before step 4: it prints the states of the brief. Run it after, to say what it
  still refuses.
- A trial goes in a copy of the commit that writes nothing in the repository you review: `git clone --quiet
  --no-hardlinks <the repository> <a temporary folder>`, then `git -C <that folder> checkout --quiet --detach <the
  commit>`. Never in the working tree, never with `git stash`, never by `git worktree add`, which writes in the
  repository's `.git`. Remove the copy afterwards.

## Answer two questions, apart

**Does the change do what the ticket asks?** For each acceptance criterion, name the test or the command that proves it,
then ask whether that proof would fail without the change. When reading does not settle it, try it in the copy: undo
the production change there, run the one test class with
`dotnet test --project <test project> --filter-class '*<Class>'`, and see it fail on the assertion it is named for.
When the proof is a setting or a text, name the file and the line that hold it, and say whether a test reads it. When
only a session or a person can prove it, say « not proved by the repository », and what the brief's journal claims.

**Is it well designed and well written?** Go through the questions of `docs/guides/ecrire-du-code.md`, starting with
« Ce que nul contrôle ne voit ». Leave out what `dotnet cleanarch check-change` already reports. A remark on design
says which coming change it would make harder, and proposes something simpler; without both, call it a preference.

## Report

Its name is `relecture-<short sha>.md`, after the commit you read, such as relecture-4ff7f95.md, in the ticket's
folder. When you have no tool to write a file, as the agent `reviewer`, give the report as your answer only: the
session that called you saves it, as it is, under that name. Otherwise write the file, and give the same text as your
answer. `dotnet cleanarch pm gate pr` reads the name and the section « Constats »: keep both as below.

The report holds these sections, in this order:

1. `## 1. Le commit, ce que j'ai lu et lancé`: the commit, what you read and ran, with each result.
2. `## 2. Les critères`: each criterion, held, not held, or not proved, with the proof you found.
3. `## 3. Constats`: the findings, each starting a line with its number, `1. `, `2. `…, never indented: the file and
   line, what is wrong, the case in which it fails or the change it makes harder, what you propose, and its kind:
   defect, design, or preference. With no finding, write `Aucun constat.`
4. `## 4. Ce que je n'ai pas vérifié`: what you could not check, and why.

No finding is a valid report. Give no praise, no summary of the change, and no finding you did not check in the code.

## One pass

You review once. When the request is the ticket number followed by `corrections`, verify the corrections and nothing
else: take the findings from the latest report in `docs/plans/T<n>/` and their states from « Constats » in the brief,
read the diff since the commit that report is named after, and say for each finding whether it is settled, under
`## 2. Les critères`. Under `## 3. Constats`, number only what the corrections broke or left unsettled. Write it as a
new report, named after the commit you read this time.
