#!/bin/sh
# Claude Code runs this each time a turn ends. Exit code 2 hands what is written on the error stream to
# the agent and keeps the turn open; any other failure only shows it to the user. The turn is held on
# the one code by which check-change says "red, and not said yet": a tool that did not start, on a
# machine where it was never restored, must not hold every turn.
#
# Claude Code runs it in the session's folder, which is a worktree of the project when the session works in one,
# while CLAUDE_PROJECT_DIR stays the main tree: the change judged is the one of the session's folder.
cd "$(git rev-parse --show-toplevel 2>/dev/null || printf '%s' "${CLAUDE_PROJECT_DIR:-.}")" || exit 0

output=$(dotnet cleanarch check-change --unattended 2>&1)
case $? in
  0) exit 0 ;;
  3) printf '%s\n' "$output" >&2; exit 2 ;;
  *) printf '%s\n' "$output" >&2; exit 1 ;;
esac
