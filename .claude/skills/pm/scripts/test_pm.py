import unittest

import pm

BODY = "## But\n\nX\n\n- [ ] one\n- [ ] two\n"


def ticket(t, **changes):
    return {"id": t, "number": t + 8, "title": f"T{t} — Faire", "body": BODY, "url": "", "t": t, "open": True,
            "dropped": False, "closed": None, "labels": ["story"], "epic": 1, "epicTitle": "Epic 1 — A", "assigned": False,
            "blockers": [], "started": None, "card": "c", "rank": t, "status": "Backlog", "priority": "Must",
            "size": None} | changes


class Coverage(unittest.TestCase):
    acceptance = ["### US-01-01 — A\n@US-01-01 @R-LOC-01\n### US-01-02 — B\n@US-01-02 @R-LOC-02\n### US-01-03 — C\n"]
    rules = ["| R-LOC-01 | A |\n| R-LOC-02 | B |\n| R-LOC-03 | C |\n"]

    def test_a_range_and_the_rules_of_a_cited_story_count(self):
        self.assertEqual([], pm.uncovered(["US-01-01 à US-01-03", "R-LOC-03"], self.acceptance, self.rules))

    def test_a_forgotten_story_and_rule_are_named(self):
        self.assertEqual(["US-01-02", "R-LOC-02", "R-LOC-03"],
                         pm.uncovered(["US-01-01, US-01-03"], self.acceptance, self.rules))


class Board(unittest.TestCase):
    def test_a_coherent_board_has_no_problem(self):
        self.assertEqual([], pm.board_problems([
            ticket(1, open=False, status="Done"), ticket(2, status="In progress", assigned=True, size="M"),
            ticket(3, status="Ready", size="S"), ticket(4, blockers=[10])]))

    def test_each_incoherence_is_named(self):
        cases = {
            "T1 is given to 2 tickets": [ticket(1), ticket(1, number=99)],
            "has no number": [ticket(1) | {"t": None, "title": "Faire"}],
            "has 2 types": [ticket(1, labels=["story", "bug"])],
            "is not on the board": [ticket(1, card=None, status=None)],
            "has no epic": [ticket(1, epic=None)],
            "has no priority": [ticket(1, priority=None)],
            "is in no column": [ticket(1, status=None)],
            "is in Done but open": [ticket(1, status="Done")],
            "is closed but in Backlog": [ticket(1, open=False)],
            "assigned to nobody": [ticket(1, status="In review")],
            "more than one ticket with code is started": [ticket(n, status="In progress", assigned=True) for n in (1, 2)],
            "more than one ticket without code is started": [
                ticket(n, status="In progress", assigned=True, labels=["task", "hors-code"]) for n in (1, 2)],
            "Ready holds 4 tickets": [ticket(n, status="Ready", size="S") for n in range(1, 5)],
            "cites #9 as T7": [ticket(1, body="#9 (T7)")],
        }
        for expected, tickets in cases.items():
            with self.subTest(expected):
                self.assertIn(expected, "\n".join(pm.board_problems(tickets)))


class Ready(unittest.TestCase):
    def test_what_keeps_a_ticket_out_of_ready(self):
        cases = {"has no size": {}, "is an L": {"size": "L"}, "is blocked by T2 (#10)": {"blockers": [10]},
                 "has 1 acceptance criteria": {"body": "## But\n- [ ] one"}, "has no « But »": {"body": "- [ ] a\n- [ ] b"}}
        for expected, changes in cases.items():
            with self.subTest(expected):
                self.assertIn(expected, "\n".join(pm.ready_problems(ticket(1, **changes), [ticket(2)])))

    def test_only_a_ready_ticket_starts_and_alone(self):
        one = ticket(1, status="Ready", size="M")
        self.assertEqual([], pm.start_problems(one, [one]))
        self.assertIn("not in Ready", pm.start_problems(ticket(1, size="M"), [])[0])
        self.assertIn("waits for T2", pm.start_problems(one, [one, ticket(2, status="In review")])[0])


    def test_a_ticket_without_code_does_not_hold_back_the_code(self):
        one = ticket(1, status="Ready", size="M")
        other = ticket(2, status="In progress", assigned=True, size="M", labels=["task", "hors-code"])
        self.assertEqual([], pm.start_problems(one, [one, other]))
        self.assertEqual([], pm.board_problems([one | {"status": "In progress", "assigned": True}, other]))


class Flow(unittest.TestCase):
    def test_the_current_epic_is_the_first_still_open(self):
        self.assertEqual(2, pm.current_epic([ticket(1, open=False), ticket(2, epic=3), ticket(3, epic=2)]))

    def test_candidates_are_unblocked_and_ordered_by_priority_then_number(self):
        found = pm.candidates([ticket(1, blockers=[9]), ticket(2, priority="Could"), ticket(4), ticket(3)])
        self.assertEqual([3, 4, 2], [x["t"] for x in found])

    def test_the_cycle_time_leaves_out_what_never_started_or_was_dropped(self):
        dates = {"started": "2027-01-04T08:00:00Z", "closed": "2027-01-06T20:00:00Z", "open": False}
        self.assertEqual({1: 2.5}, pm.cycle_days([
            ticket(1, **dates), ticket(2, **dates | {"started": None}), ticket(3, **dates, dropped=True)]))


if __name__ == "__main__":
    unittest.main()
