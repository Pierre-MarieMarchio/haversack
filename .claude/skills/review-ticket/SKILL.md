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
3. The pages the ticket cites, for the rules the change must hold.
4. Last, and only once your own findings are written down: the brief, `docs/plans/T<n>/brief.md`,
   if it exists. A departure from its « Conception » that its journal does not explain is a finding.

Use nothing else the request may carry: a summary of the change, what its author thinks of it, or where to look.

## Answer two questions, apart

**Does the change do what the ticket asks?** For each acceptance criterion, name the test or the command that proves it,
then ask whether that proof would fail without the change. When reading does not settle it, try it in a copy made with
`git worktree add --detach <a temporary folder>`: undo the production change there, run the one test class with
`dotnet test --project <test project> --filter-class '*<Class>'`, and see it fail on the assertion it is named for.
Never try it in the working tree, and never with `git stash`. Remove the copy afterwards.

**Is it well designed and well written?** Go through the questions of `docs/guides/ecrire-du-code.md`, starting with
« Ce que nul contrôle ne voit ». Leave out what `dotnet cleanarch check-change` already reports. A remark on design
says which coming change it would make harder, and proposes something simpler; without both, call it a preference.

## Report

Write the report in `docs/plans/T<n>/`, as a file named after the commit you read, and give
the same text as your answer. It holds, in this order:

1. the commit and what you read and ran, with each result;
2. each criterion: held, not held, or not proved, with the proof you found;
3. the findings, numbered: the file and line, what is wrong, the case in which it fails or the change it makes harder,
   what you propose, and its kind: defect, design, or preference;
4. what you could not check, and why.

No finding is a valid report. Give no praise, no summary of the change, and no finding you did not check in the code.

## One pass

You review once. When the request is the ticket number followed by `corrections`, verify the corrections and nothing
else: take the findings from the earlier report in `docs/plans/T<n>/` and their states from « Constats » in the brief,
read the diff since the commit that report is named after, and say for each finding whether it is settled. Write it
as a new report, named after the commit you read this time.
