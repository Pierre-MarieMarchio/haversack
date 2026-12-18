#!/usr/bin/env python3
"""Reads and moves the tickets of Haversack on GitHub, through `gh`. Standard library only."""

import argparse
import datetime as dt
import json
import re
import statistics
import subprocess
import sys
from pathlib import Path

OWNER, NAME, BOARD = "Pierre-MarieMarchio", "haversack", 7
ROOT = Path(__file__).resolve().parents[4]
TYPES = {"story": "feat", "bug": "fix", "task": None}
PRIORITIES = ["Must", "Should", "Could"]
READY_LIMIT = 3
CURRENT_VIEW = "En ce moment"

TITLE = re.compile(r"^T(\d+) — \S")
CITED_TICKET = re.compile(r"#(\d+) \(T(\d+)\)")
CITED_RULE = re.compile(r"\b((?:US-\d+|RB-\d+|R-[A-Z]+)-)(\d+)(?: à \1(\d+))?")
STORY = re.compile(r"^#+ (US-\d+-\d+) ", re.M)
RULE = re.compile(r"^\| (R(?:B-\d+|-[A-Z]+)-\d+)[a-z]? \|", re.M)
TAGS = re.compile(r"^[ \t]*@[^\r\n]+", re.M)

ISSUES = """query($o:String!,$n:String!,$c:String){repository(owner:$o,name:$n){issues(first:50,after:$c){
pageInfo{hasNextPage endCursor} nodes{id number title body state stateReason closedAt url
labels(first:20){nodes{name}} milestone{number title} assignees(first:5){totalCount}
blockedBy(first:50){nodes{number state}}
timelineItems(first:100,itemTypes:[PROJECT_V2_ITEM_STATUS_CHANGED_EVENT]){nodes{
... on ProjectV2ItemStatusChangedEvent{createdAt status}}}}}}}"""
ITEMS = """query($o:String!,$b:Int!,$c:String){user(login:$o){projectV2(number:$b){id
fields(first:50){nodes{... on ProjectV2SingleSelectField{id name options{id name}}}}
views(first:20){nodes{id name}}
items(first:100,after:$c){pageInfo{hasNextPage endCursor} nodes{id content{... on Issue{number}}
status:fieldValueByName(name:"Status"){... on ProjectV2ItemFieldSingleSelectValue{name}}
priority:fieldValueByName(name:"Priorité"){... on ProjectV2ItemFieldSingleSelectValue{name}}
size:fieldValueByName(name:"Taille"){... on ProjectV2ItemFieldSingleSelectValue{name}}}}}}}"""


def fail(message):
    sys.exit(f"pm: {message}")


def run(*command, stdin=None):
    done = subprocess.run(command, input=stdin, capture_output=True, text=True, cwd=ROOT)
    if done.returncode:
        fail(f"{' '.join(command[:4])} failed: {(done.stderr or done.stdout).strip()}")
    return done.stdout.strip()


def graphql(query, **variables):
    answer = json.loads(run("gh", "api", "graphql", "--input", "-",
                            stdin=json.dumps({"query": query, "variables": variables})))
    if answer.get("errors"):
        fail(answer["errors"][0]["message"])
    return answer["data"]


def rest(path, body=None):
    sent = ["-X", "POST", "--input", "-"] if body else []
    return json.loads(run("gh", "api", f"repos/{OWNER}/{NAME}/{path}", *sent, stdin=json.dumps(body) if body else None))


def pages(query, pick, **variables):
    cursor = None
    while True:
        found = pick(graphql(query, c=cursor, **variables))
        yield found
        if not found["pageInfo"]["hasNextPage"]:
            return
        cursor = found["pageInfo"]["endCursor"]


def when(text):
    return dt.datetime.fromisoformat(text.replace("Z", "+00:00"))


def ticket(issue, card, rank):
    title = TITLE.match(issue["title"])
    epic = re.match(r"Epic (\d+) ", (issue["milestone"] or {}).get("title", ""))
    started = [e["createdAt"] for e in issue["timelineItems"]["nodes"] if e.get("status") == "In progress"]
    return {
        "id": issue["id"], "number": issue["number"], "title": issue["title"], "body": issue["body"],
        "url": issue["url"], "t": int(title[1]) if title else None, "open": issue["state"] == "OPEN",
        "dropped": issue["stateReason"] == "NOT_PLANNED", "closed": issue["closedAt"],
        "labels": [label["name"] for label in issue["labels"]["nodes"]],
        "epic": int(epic[1]) if epic else None, "epicTitle": (issue["milestone"] or {}).get("title"),
        "assigned": issue["assignees"]["totalCount"] > 0,
        "blockers": [b["number"] for b in issue["blockedBy"]["nodes"] if b["state"] == "OPEN"],
        "started": min(started) if started else None, "card": card["id"] if card else None, "rank": rank,
        **{key: ((card or {}).get(key) or {}).get("name") for key in ("status", "priority", "size")},
    }


def load():
    cards, board = {}, None

    def project(data):
        nonlocal board
        board = data["user"]["projectV2"]
        return board["items"]

    for page in pages(ITEMS, project, o=OWNER, b=BOARD):
        for card in page["nodes"]:
            if card["content"]:
                cards[card["content"]["number"]] = (card, len(cards))
    board["fields"] = {f["name"]: {"id": f["id"], "options": {o["name"]: o["id"] for o in f["options"]}}
                       for f in board["fields"]["nodes"] if f}
    issues = [issue for page in pages(ISSUES, lambda d: d["repository"]["issues"], o=OWNER, n=NAME)
              for issue in page["nodes"]]
    return board, [ticket(i, *cards.get(i["number"], (None, len(cards)))) for i in issues]


def name(one):
    return f"{one['title']} (#{one['number']})"


def short(number, tickets):
    return next((f"T{x['t']} (#{number})" for x in tickets if x["number"] == number and x["t"]), f"#{number}")


def find(tickets, reference):
    wanted = re.fullmatch(r"T?(\d+)", reference.upper())
    if not wanted:
        fail(f"{reference} is no ticket number: write T12.")
    return next((x for x in tickets if x["t"] == int(wanted[1])), None) or fail(f"T{wanted[1]} does not exist.")


def started_beside(one, tickets):
    """The tickets already started in the same family: with code, or without."""
    return [x for x in tickets if x["open"] and x["status"] in ("In progress", "In review") and x["t"] != one["t"]
            and ("hors-code" in x["labels"]) == ("hors-code" in one["labels"])]


def current_epic(tickets):
    return min((x["epic"] for x in tickets if x["open"] and x["epic"]), default=None)


def cited(text):
    for prefix, first, last in CITED_RULE.findall(text):
        for number in range(int(first), int(last or first) + 1):
            yield f"{prefix}{number:02d}"


def uncovered(bodies, acceptance, rules):
    """The stories and the rules no ticket carries. A cited story brings the rules its scenarios are tagged with."""
    planned = {one for body in bodies for one in cited(body)}
    tagged = [set(cited(line)) for page in acceptance for line in TAGS.findall(page)]
    carried = {one for tags in tagged if any(t.startswith("US-") and t in planned for t in tags) for one in tags}
    stated = [s for page in acceptance for s in STORY.findall(page)] + [r for page in rules for r in RULE.findall(page)]
    return [one for one in dict.fromkeys(stated) if one not in planned | carried]


def ready_problems(one, tickets):
    found = []
    criteria = len(re.findall(r"^- \[[ xX]\]", one["body"], re.M))
    if not 2 <= criteria <= 5:
        found.append(f"has {criteria} acceptance criteria, not two to five")
    if "## But" not in one["body"] and "bug" not in one["labels"]:
        found.append("has no « But »")
    if one["size"] not in ("S", "M"):
        found.append("is an L: cut it" if one["size"] == "L" else "has no size")
    if one["blockers"]:
        found.append("is blocked by " + ", ".join(short(b, tickets) for b in one["blockers"]))
    return found


def board_problems(tickets):
    found = []
    numbers = [x["t"] for x in tickets if x["t"]]
    found += [f"T{n} is given to {numbers.count(n)} tickets" for n in sorted(set(numbers)) if numbers.count(n) > 1]
    by_number = {x["number"]: x["t"] for x in tickets}
    for x in sorted(tickets, key=lambda x: x["number"]):
        wrong = []
        if not x["t"]:
            wrong.append("has no number: its title must read « T<n> — <verb and result> »")
        kinds = [label for label in x["labels"] if label in TYPES]
        if len(kinds) != 1:
            wrong.append(f"has {len(kinds)} types: one of story, task or bug")
        if not x["card"]:
            wrong.append("is not on the board")
        if x["open"]:
            wrong += [f"has no {what}" for what, value in (("epic", x["epic"]), ("priority", x["priority"])) if not value]
            if x["card"] and not x["status"]:
                wrong.append("is in no column")
            if x["status"] == "Done":
                wrong.append("is in Done but open")
            if x["status"] in ("In progress", "In review") and not x["assigned"]:
                wrong.append("is started and assigned to nobody")
            if x["status"] == "Ready":
                wrong += ready_problems(x, tickets)
        elif x["card"] and x["status"] != "Done":
            wrong.append(f"is closed but in {x['status'] or 'no column'}")
        wrong += [f"cites #{n} as T{t}, which is wrong" for n, t in CITED_TICKET.findall(x["body"])
                  if by_number.get(int(n)) != int(t)]
        found += [f"{name(x)} {one}" for one in wrong]
    for family, without_code in (("with code", False), ("without code", True)):
        started = [x for x in tickets if x["open"] and x["status"] in ("In progress", "In review")
                   and ("hors-code" in x["labels"]) == without_code]
        if len(started) > 1:
            found.append(f"more than one ticket {family} is started: " + ", ".join(name(x) for x in started))
    ready = sum(x["open"] and x["status"] == "Ready" for x in tickets)
    if ready > READY_LIMIT:
        found.append(f"Ready holds {ready} tickets, over its limit of {READY_LIMIT}")
    return found


def check(tickets):
    features = ROOT / "docs" / "features"
    acceptance, rules = ([p.read_text("utf-8") for p in sorted(features.rglob(f))]
                         for f in ("acceptation.md", "regles.md"))
    if not acceptance or not rules:
        fail("docs/features/ holds no acceptance page or no page of rules.")
    bodies = [x["body"] for x in tickets if not x["dropped"]]
    return [f"{one} is in no ticket" for one in uncovered(bodies, acceptance, rules)] + board_problems(tickets)


def candidates(tickets):
    epic = current_epic(tickets)
    waiting = [x for x in tickets if x["open"] and x["epic"] == epic and x["status"] == "Backlog" and not x["blockers"]]
    return sorted(waiting, key=lambda x: (PRIORITIES.index(x["priority"]) if x["priority"] else 9, x["t"] or 9999))


def show_next(tickets):
    def section(title, found):
        if found:
            print(title)
            for x in found:
                print(f"- {name(x)} [{x['priority']}, {x['size'] or 'no size'}] {x['url']}")

    section("Started, to finish first:", [x for x in tickets if x["open"] and x["status"] in ("In progress", "In review")])
    ready = sorted((x for x in tickets if x["open"] and x["status"] == "Ready"), key=lambda x: x["rank"])
    section("Ready, in the order of the board:", ready)
    section(f"Not blocked in epic {current_epic(tickets)}, to refine:", candidates(tickets))
    section("Without code, not blocked:", [x for x in tickets if x["open"] and "hors-code" in x["labels"]
                                            and not x["blockers"] and x["epic"] != current_epic(tickets)])


def cycle_days(tickets):
    """Days from the first move to In progress to the close; a ticket never started on the board has none."""
    return {x["t"]: (when(x["closed"]) - when(x["started"])).total_seconds() / 86400
            for x in tickets if x["closed"] and x["started"] and not x["dropped"]}


def show_status(tickets, days, now):
    since = now - dt.timedelta(days=days)
    done = [x for x in tickets if x["closed"] and not x["dropped"]]
    print(f"Done in the last {days} days:")
    for x in (x for x in done if when(x["closed"]) >= since):
        print(f"- {name(x)}")
    print("Started:")
    for x in (x for x in tickets if x["open"] and x["status"] in ("In progress", "In review")):
        age = f", {(now - when(x['started'])).days} days" if x["started"] else ""
        print(f"- {name(x)}: {x['status']}{age}")
    epic = current_epic(tickets)
    print(f"Blocked in epic {epic}:")
    for x in (x for x in tickets if x["open"] and x["epic"] == epic and x["blockers"]):
        print(f"- {name(x)}: by {', '.join(short(b, tickets) for b in x['blockers'])}")
    print("Epics, done on total:")
    for title in sorted({x["epicTitle"] for x in tickets if x["epicTitle"]}):
        inside = [x for x in tickets if x["epicTitle"] == title and not x["dropped"]]
        print(f"- {title}: {sum(not x['open'] for x in inside)} / {len(inside)}")
    cycles = cycle_days(tickets)
    print("Cycle time: " + (f"median {statistics.median(cycles.values()):.1f} days over {len(cycles)} tickets"
                            if cycles else "not measured yet, no ticket went from In progress to closed"))


def set_field(board, card, field, value):
    options = board["fields"][field]["options"]
    if value not in options:
        fail(f"{field} has no {value}: one of {', '.join(options)}.")
    graphql("""mutation($p:ID!,$i:ID!,$f:ID!,$o:String!){updateProjectV2ItemFieldValue(input:{projectId:$p,itemId:$i,
fieldId:$f,value:{singleSelectOptionId:$o}}){clientMutationId}}""",
            p=board["id"], i=card, f=board["fields"][field]["id"], o=options[value])


def start_problems(one, tickets):
    found = []
    if one["status"] != "Ready" or not one["open"]:
        found.append(f"is in {one['status'] or 'no column'}, not in Ready")
    found += ready_problems(one, tickets)
    found += [f"waits for {name(x)}, already started" for x in started_beside(one, tickets)]
    return found


def start(board, tickets, args):
    one = find(tickets, args.ticket)
    if problems := start_problems(one, tickets):
        fail(f"{name(one)} cannot start:\n" + "\n".join(f"- it {p}" for p in problems))
    if "hors-code" in one["labels"]:
        branch = None
    else:
        kind = args.type or next(TYPES[label] for label in one["labels"] if label in TYPES)
        if not kind:
            fail("a task needs --type, such as test, docs or build.")
        if not re.fullmatch(r"[a-z0-9]+(-[a-z0-9]+){0,3}", args.words or ""):
            fail("give one to four lowercase words without accents, such as sign-in.")
        branch = f"{kind}/T{one['t']}-{args.words}"
        if run("git", "status", "--porcelain"):
            fail("the working tree holds changes: commit or stash them first.")
    print(f"{name(one)}\n- branch: {branch or 'none, a task without code'}\n- assigned to: you\n- column: In progress")
    if args.dry_run:
        return
    if branch:
        run("git", "fetch", "origin", "develop")
        run("git", "switch", "--no-track", "-c", branch, "origin/develop")
    run("gh", "issue", "edit", str(one["number"]), "-R", f"{OWNER}/{NAME}", "--add-assignee", "@me")
    set_field(board, one["card"], "Status", "In progress")
    print(f"Started. The pull request closes it with: Closes #{one['number']}")


def create(board, tickets, args):
    number = max(x["t"] for x in tickets if x["t"]) + 1
    epic = next((x for x in tickets if x["epic"] == args.epic), None) or fail(f"epic {args.epic} has no ticket to find it by.")
    blockers = [find(tickets, b) for b in args.blocked_by]
    title, body = f"T{number} — {args.title}", Path(args.body_file).read_text("utf-8")
    labels = [args.type, *args.label]
    print(f"{title}\n- {epic['epicTitle']}\n- labels: {', '.join(labels)}\n- priority: {args.priority}\n"
          f"- blocked by: {', '.join(name(b) for b in blockers) or 'nothing'}\n\n{body}")
    if args.dry_run:
        return
    url = run("gh", "issue", "create", "-R", f"{OWNER}/{NAME}", "--title", title, "--body-file", "-",
              "--milestone", epic["epicTitle"], *(part for label in labels for part in ("--label", label)), stdin=body)
    made = rest(f"issues/{url.rsplit('/', 1)[1]}")
    for blocker in blockers:
        rest(f"issues/{made['number']}/dependencies/blocked_by", {"issue_id": rest(f"issues/{blocker['number']}")["id"]})
    card = graphql("mutation($p:ID!,$c:ID!){addProjectV2ItemById(input:{projectId:$p,contentId:$c}){item{id}}}",
                   p=board["id"], c=made["node_id"])["addProjectV2ItemById"]["item"]["id"]
    set_field(board, card, "Status", "Backlog")
    set_field(board, card, "Priorité", args.priority)
    print(f"Created: {made['html_url']}")


def move(board, tickets, args):
    one = find(tickets, args.ticket)
    if args.status == "Ready" and (problems := ready_problems({**one, "size": args.size or one["size"]}, tickets)):
        fail(f"{name(one)} is not ready:\n" + "\n".join(f"- it {p}" for p in problems))
    wanted = {"Status": args.status, "Priorité": args.priority, "Taille": args.size}
    for field, value in wanted.items():
        if value:
            print(f"{name(one)}: {field} -> {value}")
            if not args.dry_run:
                set_field(board, one["card"], field, value)


def note(board, args):
    body = Path(args.body_file).read_text("utf-8")
    print(f"{args.state}\n\n{body}")
    if not args.dry_run:
        graphql("""mutation($p:ID!,$b:String!,$s:ProjectV2StatusUpdateStatus!){createProjectV2StatusUpdate(input:{
projectId:$p,body:$b,status:$s}){clientMutationId}}""", p=board["id"], b=body, s=args.state)
        print("Published on the board.")


def view(board, tickets, args):
    title = next((x["epicTitle"] for x in tickets if x["epic"] == args.epic), None) or fail(f"epic {args.epic} does not exist.")
    target = next((v["id"] for v in board["views"]["nodes"] if v["name"] == CURRENT_VIEW), None) or fail(f"no view {CURRENT_VIEW}.")
    print(f"{CURRENT_VIEW} -> {title}")
    if not args.dry_run:
        graphql("mutation($v:ID!,$f:String!){updateProjectV2View(input:{viewId:$v,filter:$f}){clientMutationId}}",
                v=target, f=f'milestone:"{title}"')


def arguments():
    parser = argparse.ArgumentParser(prog="pm.py", description=__doc__)
    commands = parser.add_subparsers(dest="command", required=True)
    commands.add_parser("check", help="every story has a ticket, and the board is coherent")
    commands.add_parser("next", help="what to do next")
    commands.add_parser("status", help="done, started, blocked, epics, cycle time").add_argument("--days", type=int, default=7)
    writing = {key: commands.add_parser(key, help=text) for key, text in {
        "start": "branch, assign and move to In progress", "create": "create a ticket in Backlog",
        "set": "change the column, priority or size", "note": "publish a status update", "view": "show another epic"}.items()}
    for one in writing.values():
        one.add_argument("--dry-run", action="store_true", help="say what would change, and change nothing")
    writing["start"].add_argument("ticket")
    writing["start"].add_argument("words", nargs="?")
    writing["start"].add_argument("--type")
    writing["create"].add_argument("--title", required=True)
    writing["create"].add_argument("--type", choices=TYPES, required=True)
    writing["create"].add_argument("--epic", type=int, required=True)
    writing["create"].add_argument("--priority", choices=PRIORITIES, required=True)
    writing["create"].add_argument("--body-file", required=True)
    writing["create"].add_argument("--label", action="append", default=[])
    writing["create"].add_argument("--blocked-by", action="append", default=[])
    writing["set"].add_argument("ticket")
    writing["set"].add_argument("--status", choices=["Backlog", "Ready"])
    writing["set"].add_argument("--priority", choices=PRIORITIES)
    writing["set"].add_argument("--size", choices=["S", "M", "L"])
    writing["note"].add_argument("--state", choices=["ON_TRACK", "AT_RISK", "OFF_TRACK", "COMPLETE", "INACTIVE"], required=True)
    writing["note"].add_argument("--body-file", required=True)
    writing["view"].add_argument("epic", type=int)
    return parser.parse_args()


def main():
    args = arguments()
    board, tickets = load()
    if args.command == "check":
        problems = check(tickets)
        print("\n".join(f"- {p}" for p in problems) or f"{len(tickets)} tickets: nothing to report.")
        sys.exit(1 if problems else 0)
    actions = {
        "next": lambda: show_next(tickets),
        "status": lambda: show_status(tickets, args.days, dt.datetime.now(dt.timezone.utc)),
        "start": lambda: start(board, tickets, args), "create": lambda: create(board, tickets, args),
        "set": lambda: move(board, tickets, args), "note": lambda: note(board, args),
        "view": lambda: view(board, tickets, args),
    }
    actions[args.command]()


if __name__ == "__main__":
    main()
