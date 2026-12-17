"""What `dotnet cleanarch check-change` decides: which checks a change calls for, when two runs judge the same change,
and on which exit code the tool that called it holds a turn.

`tools/check-change.cs` is a single-file app, which no test project can reference: these tests run it for real, in a
repository of their own. That repository has no project tool, so every check it starts is red, which is all a test
needs to follow the count and the exit codes. What a green leaves behind is not tested here."""

import re
import shutil
import subprocess
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
HOLD, RED, GREEN = 3, 1, 0
FIX, STOP = "Fix the cause", "Do not try another fix"


class CheckChange(unittest.TestCase):
    def setUp(self):
        # The SDK is chosen from the folder a command runs in: the same global.json, above the repository, picks the same one.
        above = Path(tempfile.mkdtemp(prefix="check-change-"))
        self.addCleanup(shutil.rmtree, above)
        shutil.copy(ROOT / "global.json", above)
        self.folder = above / "repository"
        self.folder.mkdir()
        self.git("init", "--quiet", "--initial-branch", "feat/T1-first")
        self.write(".gitignore", "artifacts/\n")
        self.write("README.md", "The start.\n")
        self.write(".agents/skills/gone/scripts/gone.py", "")
        self.commit("start")

    def git(self, *arguments):
        identity = ["-c", "user.name=Test", "-c", "user.email=test@example.org", "-c", "commit.gpgsign=false"]
        subprocess.run(["git", *identity, *arguments], cwd=self.folder, check=True, capture_output=True)

    def commit(self, subject):
        """Commits everything and makes it what origin/develop holds."""
        self.git("add", "--all")
        self.git("commit", "--quiet", "--message", subject)
        self.git("update-ref", "refs/remotes/origin/develop", "HEAD")

    def write(self, path, text):
        (self.folder / path).parent.mkdir(parents=True, exist_ok=True)
        (self.folder / path).write_text(text, "utf-8")

    def check(self, *arguments):
        done = subprocess.run(["dotnet", "run", str(ROOT / "tools" / "check-change.cs"), "--", *arguments],
                              cwd=self.folder, capture_output=True, text=True)
        return done.returncode, done.stdout

    def at_turn_end(self):
        return self.check("--unattended")

    def assert_answer(self, expected_code, expected_text, answer):
        code, said = answer
        self.assertEqual(expected_code, code, said)
        self.assertIn(expected_text, said)

    def test_a_red_is_held_three_states_in_a_row_then_let_go(self):
        for state, advice in enumerate([FIX, FIX, STOP]):
            self.write("README.md", f"State {state}.\n")
            self.assert_answer(HOLD, advice, self.at_turn_end())
        self.write("README.md", "A fourth state, against the advice.\n")
        self.assert_answer(RED, STOP, self.at_turn_end())

    def test_a_turn_that_ends_on_a_red_already_said_is_let_go_and_starts_the_count_again(self):
        for state in range(3):
            self.write("README.md", f"State {state}.\n")
            self.at_turn_end()
        self.assertEqual((GREEN, ""), self.at_turn_end())
        self.write("README.md", "The try the owner asked for.\n")
        self.assert_answer(HOLD, FIX, self.at_turn_end())

    def test_a_run_by_hand_answers_red_and_counts_once_the_state_it_judges_again(self):
        self.write("README.md", "Changed.\n")
        for _ in range(3):
            self.assert_answer(RED, FIX, self.check())

    def test_another_branch_starts_from_nothing(self):
        self.write("README.md", "Changed.\n")
        self.assert_answer(HOLD, FIX, self.at_turn_end())
        self.git("switch", "--quiet", "--create", "feat/T2-second")
        self.assert_answer(HOLD, FIX, self.at_turn_end())

    def test_a_change_taken_back_is_forgotten(self):
        self.assert_answer(GREEN, "nothing to check", self.at_turn_end())
        self.write("README.md", "Changed.\n")
        self.assert_answer(HOLD, FIX, self.at_turn_end())
        self.write("README.md", "The start.\n")
        self.assert_answer(GREEN, "nothing to check", self.at_turn_end())
        self.write("README.md", "Changed.\n")
        self.assert_answer(HOLD, FIX, self.at_turn_end())

    def test_the_same_files_on_another_base_are_judged_again(self):
        self.write("README.md", "Changed.\n")
        self.assert_answer(HOLD, FIX, self.at_turn_end())
        self.write("README.md", "The start.\n")
        self.write("NOTES.md", "What develop received meanwhile.\n")
        self.commit("move the base")
        self.write("README.md", "Changed.\n")
        self.assert_answer(HOLD, FIX, self.at_turn_end())

    def checks_started(self, *changed):
        """The checks that a run by hand starts for these changed files, then whether it says it left tests out."""
        for path in changed:
            self.write(path, "changed\n")
        code, said = self.check()
        self.assertEqual(RED, code, said)
        return re.findall(r"^(?:ok  |RED ) (.+?) \(", said, re.M), "not run: the tests under tests/Integration" in said

    def test_a_change_calls_for_the_checks_of_what_it_touches(self):
        docs, check = "dotnet cleanarch docs-index --check", "dotnet cleanarch check"
        skill, tool = "python3 -m unittest discover -s .agents/skills/pm/scripts", "python3 -m unittest discover -s tests/Tools"
        migrations, openapi, web = "dotnet cleanarch migrations add --check", "dotnet cleanarch openapi --check", "pnpm check"
        cases = {
            ("README.md",): [check],
            ("src/Web/packages/api-client/src/generated/schema.ts",): [check, openapi, web],
            ("docs/guides/tester.md", ".agents/skills/pm/SKILL.md", ".agents/skills/pm/scripts/pm.py", ".agents/skills/review-ticket/SKILL.md",
             "src/Presentation/H.Api/Files/FilesController.cs", "src/Web/apps/App/src/main.ts", "tools/check-change.cs"):
                [docs, skill, tool, check, migrations, openapi, web],
        }
        for changed, expected in cases.items():
            with self.subTest(changed=changed):
                self.git("stash", "--quiet", "--include-untracked")
                self.assertEqual(expected, self.checks_started(*changed)[0])

    def test_a_skill_that_the_change_deletes_has_no_test_to_run(self):
        shutil.rmtree(self.folder / ".agents/skills/gone")
        self.assertEqual(["dotnet cleanarch check"], self.checks_started()[0])

    def test_a_change_that_reaches_tests_which_need_docker_is_told_they_did_not_run(self):
        cases = {"README.md": False, "tests/Domain/H.Domain.UnitTests/Files/StoredFileTests.cs": False,
                 "src/Application/H.Application/Files/RenameStoredFile.cs": True,
                 "tests/Integration/H.Api.IntegrationTests/Files/StoredFileOwnershipTests.cs": True}
        for changed, told in cases.items():
            with self.subTest(changed=changed):
                self.git("stash", "--quiet", "--include-untracked")
                self.assertEqual(told, self.checks_started(changed)[1])


if __name__ == "__main__":
    unittest.main()
