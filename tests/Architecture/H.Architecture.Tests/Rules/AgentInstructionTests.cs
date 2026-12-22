using System.Text;
using System.Text.RegularExpressions;
using Haversack.Architecture.Tests.Fixtures;
using Shouldly;
using Xunit;

namespace Haversack.Architecture.Tests.Rules;

/// <summary>
/// What Claude Code alone reads of <c>.claude/</c>: the name of each skill, the frontmatter of each agent and the hook
/// scripts of its settings. The paths and the commands the skills and agent definitions cite are read by
/// <c>DocumentationCitationTests</c>, with every other page.
/// </summary>
public sealed partial class AgentInstructionTests
{
    private static string Root => ProjectReferenceGraph.RepositoryRoot;

    private static string Skills => Path.Combine(Root, ".claude", "skills");

    private static string Agents => Path.Combine(Root, ".claude", "agents");

    private static readonly string[] _declared = ["name", "description", "model", "effort", "tools"];

    private static readonly string[] _editingTools = ["Edit", "Write", "NotebookEdit"];

    private static readonly string[] _readingTools = ["Read", "Grep", "Glob", "Bash"];

    private static readonly string[] _models = ["haiku", "sonnet", "opus", "fable", "inherit"];

    private static readonly string[] _efforts = ["low", "medium", "high", "xhigh", "max"];

    private const string _coder = "codeur";

    private static readonly string[] _skillsStartingFromThePages = ["pm", "second-look", "review-ticket"];

    private const string _readingList = "Les pages à lire";

    private const string _reportLine = "Modèle, effort";
    private const string _runningModel = "<model id>";

    private const string _noSkill = "qui n'a pas de skill";

    private const string _methodPage = "docs/guides/travailler-avec-des-agents.md";

    [Fact]
    public void EverySkill_IsNamedAfterItsFolder()
    {
        string[] skills = [.. Directory.EnumerateDirectories(Skills).Select(folder => Path.GetFileName(folder))];
        skills.ShouldNotBeEmpty();

        string[] broken =
            [.. skills.Where(skill => !IsNamed(skill)).Select(skill => $"{skill}: its SKILL.md does not start with `name: {skill}`")];

        broken.ShouldBeEmpty("Claude Code finds a skill by the name its SKILL.md gives, and another tool by its folder: the two must agree.");
    }

    [Fact]
    public void EveryAgent_DeclaresWhatClaudeCodeReads_UnderItsFileName()
    {
        Agent[] agents = ReadAgents();

        string[] broken =
            [.. agents.SelectMany(agent => _declared
                    .Where(key => !agent.Frontmatter.TryGetValue(key, out string? value) || value.Length == 0)
                    .Select(key => $"{agent.Name}: declares no `{key}`")
                .Concat(agent.Frontmatter.GetValueOrDefault("name") is { } name && name != agent.Name
                    ? [$"{agent.Name}: its `name` is `{name}`"]
                    : []))];

        broken.ShouldBeEmpty("Claude Code runs an agent on the model and effort it declares, and finds it by its name: the file must give both.");
    }

    [Fact]
    public void EveryAgent_DeclaresAModelAndAnEffortThatClaudeCodeAccepts()
    {
        string[] unknown =
            [.. ReadAgents().SelectMany(agent => new[] { ("model", _models), ("effort", _efforts) }
                .Where(setting => !setting.Item2.Contains(agent.Frontmatter.GetValueOrDefault(setting.Item1, string.Empty)))
                .Select(setting => $"{agent.Name}: `{setting.Item1}` is `{agent.Frontmatter.GetValueOrDefault(setting.Item1)}`, not one of {string.Join(", ", setting.Item2)}"))];

        unknown.ShouldBeEmpty("Claude Code runs an agent on a model and an effort it knows: a file, a report line and a page that agree on a value it rejects say nothing true.");
    }

    [Fact]
    public void OnlyTheCoder_HasAToolThatEdits()
    {
        Agent[] agents = ReadAgents();
        agents.ShouldContain(agent => agent.Name == _coder, "the coder is the one agent that writes; a scan without it is broken.");
        Agent coder = agents.Single(agent => agent.Name == _coder);

        Tools(coder).Intersect(_editingTools).ShouldNotBeEmpty("The coder is the one agent that writes in a ticket: without an editing tool it cannot.");

        string[] beyondReading =
            [.. agents.Where(agent => agent.Name != _coder)
                .SelectMany(agent => Tools(agent).Where(tool => !_readingTools.Contains(tool)).Select(tool => $"{agent.Name}: `{tool}`"))];

        beyondReading.ShouldBeEmpty($"One agent writes in a ticket, the coder: any other agent that has a tool beyond {string.Join(", ", _readingTools)}, `*` included, can edit a file and contradict it.");
    }

    [Fact]
    public void EveryAgentAndSkill_ThatAnInstructionNames_Exists()
    {
        Agent[] agents = ReadAgents();
        string[] skills = [.. Directory.EnumerateDirectories(Skills).Select(folder => Path.GetFileName(folder))];
        (string Source, string Text)[] instructions =
            [.. agents.Select(agent => (agent.Name, agent.Text)),
                .. skills.Select(skill => (skill, File.ReadAllText(Path.Combine(Skills, skill, "SKILL.md"))))];

        string[] missing =
            [.. instructions.SelectMany(instruction => Named(AgentNamed(), instruction.Text)
                    .Where(name => !agents.Any(agent => agent.Name == name))
                    .Select(name => $"{instruction.Source}: agent `{name}` has no file in .claude/agents")
                .Concat(Named(SkillNamed(), instruction.Text)
                    .Where(name => !skills.Contains(name))
                    .Select(name => $"{instruction.Source}: skill `{name}` has no folder in .claude/skills")))];

        instructions.ShouldContain(instruction => Named(AgentNamed(), instruction.Text).Any(), "an instruction names an agent; a scan that finds none is broken.");
        instructions.ShouldContain(instruction => Named(SkillNamed(), instruction.Text).Any(), "an instruction names a skill; a scan that finds none is broken.");
        missing.ShouldBeEmpty("An instruction hands work to an agent or a skill that does not exist: the work is not done.");
    }

    [Fact]
    public void EveryAgent_IsLaunchedBySkillPm()
    {
        string[] launched = LaunchedAgents(File.ReadAllText(Path.Combine(Skills, "pm", "SKILL.md")));

        string[] unlaunched = [.. ReadAgents().Select(agent => agent.Name).Where(name => !launched.Contains(name))];

        unlaunched.ShouldBeEmpty("The skills of the method launch each agent at its step: an agent that no step launches is never run.");
    }

    [Fact]
    public void TheLaunchReader_IsSensitive()
    {
        const string skill = "### build\n1. Check the gate.\n2. Take a slice, launch the agent `codeur` with it.\n3. What fails goes back to the `reviewer`.\n"
            + "4. Launch the agents of the delivery:\n   - the `garanties` first;\n   - then the `chercheur`.\n\nLaunch the `mesureur` in a paragraph.\n";

        LaunchedAgents(skill).ShouldBe(["codeur", "garanties", "chercheur"], ignoreOrder: true);
        LaunchedAgents(skill.Replace("launch the agent `codeur`", "launch the agent", StringComparison.Ordinal)).ShouldNotContain("codeur");
    }

    [Fact]
    public void EveryInstructionThatStartsFromTheWrittenPages_NamesTheListOfTheMethodPage()
    {
        (string Source, string Text)[] instructions =
            [.. _skillsStartingFromThePages.Select(skill => (skill, File.ReadAllText(Path.Combine(Skills, skill, "SKILL.md")))),
                (_coder, File.ReadAllText(Path.Combine(Agents, $"{_coder}.md")))];

        string[] silent =
            [.. instructions.Where(instruction => !Unwrapped(instruction.Text).Contains(_readingList, StringComparison.Ordinal))
                .Select(instruction => instruction.Source)];

        File.ReadLines(Path.Combine(Root, _methodPage))
            .ShouldContain($"### {_readingList}", $"The instructions send to the list `{_readingList}` of {_methodPage}: without a section of that title, they send nowhere.");
        silent.ShouldBeEmpty($"A ticket starts from the pages already written: an instruction that does not name the list `{_readingList}` leaves them unread.");
    }

    [Fact]
    public void EveryAgent_HasItsRowInTheTableOfTheTool_NamingTheSkillItsFileCites()
    {
        Dictionary<string, string> followed = ReadFollowedTable(File.ReadAllText(Path.Combine(Root, _methodPage)));

        string[] divergent =
            [.. ReadAgents().Select(agent => (agent.Name, Cited: Named(SkillNamed(), agent.Text).ToArray(), Row: followed.GetValueOrDefault(agent.Name)))
                .Select(agent => agent switch
                {
                    { Row: null } => $"{agent.Name}: has no row in the table `Ce que la session suit` of {_methodPage}",
                    { Cited: [] } when !agent.Row.Contains(_noSkill, StringComparison.Ordinal) => $"{agent.Name}: cites no skill, and its row does not say `{_noSkill}`",
                    { Cited: [] } => string.Empty,
                    _ => Named(SkillNamed(), agent.Row).Order(StringComparer.Ordinal).SequenceEqual(agent.Cited.Order(StringComparer.Ordinal))
                        ? string.Empty
                        : $"{agent.Name}: its file cites {string.Join(", ", agent.Cited)}, its row names {string.Join(", ", Named(SkillNamed(), agent.Row))}",
                })
                .Where(problem => problem.Length > 0)];

        divergent.ShouldBeEmpty("A session of another tool follows the row of its agent in the table: it must name the skill the file of the agent follows.");
    }

    [Fact]
    public void TheFollowedTableReader_IsSensitive()
    {
        Dictionary<string, string> table = ReadFollowedTable(
            "| Agent | Quand | Modèle | Effort |\n|---|---|---|---|\n| `chercheur` | always | `haiku` | `low` |\n\n"
            + "| Agent | Ce que la session suit |\n|---|---|\n| `chercheur` | `.claude/agents/chercheur.md`, qui n'a pas de skill |\n| `reviewer` | `.claude/skills/review-ticket/SKILL.md` |\n\ntext\n");

        table.Keys.ShouldBe(["chercheur", "reviewer"]);
        table["chercheur"].ShouldContain(_noSkill);
        Named(SkillNamed(), table["reviewer"]).ShouldBe(["review-ticket"]);
    }

    [Fact]
    public void EveryReportForm_AsksForTheModelAndEffortOnItsFirstLine()
    {
        (string Source, string Text)[] instructions =
            [.. ReadAgents().Select(agent => (agent.Name, agent.Text)),
                .. Directory.EnumerateDirectories(Skills).Select(folder => (Path.GetFileName(folder), File.ReadAllText(Path.Combine(folder, "SKILL.md"))))];

        instructions.ShouldContain(instruction => ReportSection().IsMatch(instruction.Text), "an instruction gives a report form; a scan that finds none is broken.");

        string[] without =
            [.. instructions
                .Where(instruction => ReportSection().Match(instruction.Text) is { Success: true } form
                    && !form.Groups["form"].Value.Contains(_reportLine, StringComparison.Ordinal))
                .Select(instruction => instruction.Source)];

        without.ShouldBeEmpty($"The gate reads the first line `{_reportLine} : <model id> (déclaré : <model>), <effort>` of a report, to know what produced it: its form must ask for it.");
    }

    [Fact]
    public void EverySkillAskingForTheModelLine_AsksForTheModelThatRuns()
    {
        string line = $"`{_reportLine} : {_runningModel} (déclaré : <model>), <effort>`";

        string[] wrong =
            [.. Directory.EnumerateDirectories(Skills)
                .Select(folder => (Name: Path.GetFileName(folder), Form: ReportSection().Match(File.ReadAllText(Path.Combine(folder, "SKILL.md"))).Groups["form"].Value))
                .Where(skill => skill.Form.Contains(_reportLine, StringComparison.Ordinal) && !skill.Form.Contains(line, StringComparison.Ordinal))
                .Select(skill => skill.Name)];

        wrong.ShouldBeEmpty($"The first line of a report names the model that ran: a skill that asks for the line must give it as {line}.");
    }

    [Fact]
    public void EveryAgent_StatesTheModelAndEffortItDeclares()
    {
        string[] wrong =
            [.. ReadAgents().Select(agent => (agent, Stated: StatedLine().Match(agent.Text)))
                .Where(pair => !pair.Stated.Success
                    || pair.Stated.Groups["model"].Value != pair.agent.Frontmatter.GetValueOrDefault("model")
                    || pair.Stated.Groups["effort"].Value != pair.agent.Frontmatter.GetValueOrDefault("effort"))
                .Select(pair => pair.agent.Name)];

        wrong.ShouldBeEmpty("An agent cannot see its own settings: its file gives the first line of its report, and it must say what the file declares.");
    }

    [Fact]
    public void EveryAgent_AsksForTheModelThatRuns()
    {
        string[] wrong =
            [.. ReadAgents().Where(agent => StatedLine().Match(agent.Text).Groups["running"].Value != _runningModel)
                .Select(agent => agent.Name)];

        wrong.ShouldBeEmpty($"The first line of a report names the model that ran, which the agent reads in its own context: its file must give `{_runningModel}` where that model goes.");
    }

    [Fact]
    public void TheMethodPage_CopiesTheModelAndEffortOfEachAgentFile()
    {
        Dictionary<string, Setting> copied = ReadAgentTable(File.ReadAllText(Path.Combine(Root, _methodPage)));
        Dictionary<string, Setting> declared = ReadAgents().ToDictionary(
            agent => agent.Name,
            agent => new Setting(agent.Frontmatter.GetValueOrDefault("model", string.Empty), agent.Frontmatter.GetValueOrDefault("effort", string.Empty)));

        string[] divergent =
            [.. declared.Keys.Union(copied.Keys).Order(StringComparer.Ordinal)
                .Select(name => (Name: name, File: declared.GetValueOrDefault(name), Page: copied.GetValueOrDefault(name)))
                .Where(agent => agent.File != agent.Page)
                .Select(agent => $"{agent.Name}: its file gives {Describe(agent.File)}, the table of {_methodPage} gives {Describe(agent.Page)}")];

        divergent.ShouldBeEmpty("The file of an agent is the reference, and the table of the method page copies it: change the page to say what the file declares.");
    }

    [Fact]
    public void TheStepOfEachAgent_IsOneWhereTheTableOfTheStepsNamesIt()
    {
        string page = File.ReadAllText(Path.Combine(Root, _methodPage));
        (string[] heading, string[][] agents) = ReadTable(page, columns => columns is ["Agent", ..] && columns.Contains("Étape"), "of agents, with the columns Agent and Étape");
        int stepColumn = Array.IndexOf(heading, "Étape");

        string[] divergent =
            [.. agents.Select(cells => (Name: Unquoted(cells[0]), Step: cells[stepColumn]))
                .Where(agent => !StepsNaming(page, agent.Name).Contains(agent.Step))
                .Select(agent => $"{agent.Name}: its row says step {agent.Step}, the table of the steps names it at {DescribeSteps(StepsNaming(page, agent.Name))}")];

        agents.ShouldNotBeEmpty();
        StepsNaming(page, _coder).ShouldNotBeEmpty("the table of the steps names the coder; a scan that finds none is broken.");
        divergent.ShouldBeEmpty("The table of the agents says the step of each agent, and the table of the steps names who acts at each: they must agree.");
    }

    [Fact]
    public void TheStepsReader_IsSensitive()
    {
        const string page = "| Étape | Qui | Avec quoi |\n|---|---|---|\n| 3. Cadrer | d'abord les `chercheur`, puis `mesureur` | le brief |\n| 4. Construire | `codeur` | un skill `pm` |\n\n";

        StepsNaming(page, "mesureur").ShouldBe(["3"]);
        StepsNaming(page, "codeur").ShouldBe(["4"]);
        StepsNaming(page, "pm").ShouldBeEmpty();
    }

    [Fact]
    public void TheAgentTableReader_IsSensitive()
    {
        Dictionary<string, Setting> table = ReadAgentTable(
            "# Page\n\n| Agent | Quand | Modèle | Effort |\n|---|---|---|---|\n| `chercheur` | always | `haiku` | `low` |\n| `codeur` | each slice | `sonnet` | `high` |\n\n"
            + "| Agent | Ce que la session suit |\n|---|---|\n| `other` | a skill |\n");

        table.Keys.ShouldBe(["chercheur", "codeur"]);
        table["codeur"].ShouldBe(new Setting("sonnet", "high"));
        new Setting("sonnet", "high").ShouldNotBe(new Setting("sonnet", "medium"));
    }

    [Fact]
    public void TheAgentMatchers_AreSensitive()
    {
        Named(AgentNamed(), "as the agent `reviewer`, and .claude/agents/codeur.md").ShouldBe(["reviewer", "codeur"]);
        Named(SkillNamed(), "the skill `pm`, and .claude/skills/review-ticket/SKILL.md").ShouldBe(["pm", "review-ticket"]);
        Named(AgentNamed(), "an agent definition, and `reviewer`").ShouldBeEmpty();

        ReportSection().Match("## Report\n\nAnswer.\n\n## Other\n\nModèle, effort").Groups["form"].Value.ShouldNotContain(_reportLine);
        ReportSection().Match("# T\n\n## Report\n\nModèle, effort\n").Groups["form"].Value.ShouldContain(_reportLine);
        ReportSection().IsMatch("# T\n\nModèle, effort\n").ShouldBeFalse();

        Match stated = StatedLine().Match("first line is `Modèle, effort : <model id> (déclaré : haiku), low`.");
        stated.Groups["running"].Value.ShouldBe("<model id>");
        stated.Groups["model"].Value.ShouldBe("haiku");
        stated.Groups["effort"].Value.ShouldBe("low");
        StatedLine().IsMatch("first line is `Modèle, effort : haiku, low`.").ShouldBeFalse();
    }

    [Fact]
    public void EveryHookOfTheSettings_RunsAScriptThatExists()
    {
        string settings = File.ReadAllText(Path.Combine(Root, ".claude", "settings.json"));

        string[] missing = [.. HookScript().Matches(settings).Select(match => match.Value).Where(path => !File.Exists(Path.Combine(Root, path)))];

        missing.ShouldBeEmpty("The settings of Claude Code run a hook script that does not exist: the hook fails at each turn.");
    }

    [Fact]
    public void TheHookMatcher_IsSensitive() =>
        HookScript().Match("\"command\": \"\\\"$CLAUDE_PROJECT_DIR\\\"/.claude/hooks/check-change.sh\"").Value
            .ShouldBe(".claude/hooks/check-change.sh");

    /// <summary>The agents a skill names, in backticks, in a list item that launches: the item of a list, its continuation and its nested items.</summary>
    private static string[] LaunchedAgents(string skill)
    {
        List<StringBuilder> items = [];
        StringBuilder? current = null;

        foreach (string line in skill.ReplaceLineEndings("\n").Split('\n'))
        {
            if (ListItem().IsMatch(line))
            {
                current = new StringBuilder();
                items.Add(current);
            }
            else if (line.Length == 0 || !char.IsWhiteSpace(line[0]))
            {
                current = null;
            }

            current?.AppendLine(line);
        }

        return [.. items.Select(item => item.ToString())
            .Where(item => item.Contains("launch", StringComparison.OrdinalIgnoreCase))
            .SelectMany(item => QuotedName().Matches(item).Select(match => match.Groups["name"].Value))
            .Distinct(StringComparer.Ordinal)];
    }

    private static Agent[] ReadAgents()
    {
        Agent[] agents = [.. Directory.EnumerateFiles(Agents, "*.md").Order(StringComparer.Ordinal).Select(file => new Agent(Path.GetFileNameWithoutExtension(file), File.ReadAllText(file)))];
        agents.ShouldNotBeEmpty();

        return agents;
    }

    private static Dictionary<string, Setting> ReadAgentTable(string page)
    {
        (string[] heading, string[][] rows) = ReadTable(page, columns => columns is ["Agent", ..] && columns.Contains("Modèle") && columns.Contains("Effort"), "of agents, with the columns Agent, Modèle and Effort");
        int model = Array.IndexOf(heading, "Modèle");
        int effort = Array.IndexOf(heading, "Effort");

        return rows.ToDictionary(cells => Unquoted(cells[0]), cells => new Setting(Unquoted(cells[model]), Unquoted(cells[effort])));
    }

    private static (string[] Heading, string[][] Rows) ReadTable(string page, Func<string[], bool> isHeading, string what)
    {
        string[] lines = [.. page.ReplaceLineEndings("\n").Split('\n')];
        int header = Array.FindIndex(lines, line => line.StartsWith('|') && isHeading(Cells(line)));
        header.ShouldBeGreaterThanOrEqualTo(0, $"{_methodPage} has no table {what}.");

        return (Cells(lines[header]), [.. lines.Skip(header + 2).TakeWhile(line => line.StartsWith('|')).Select(Cells)]);
    }

    private static Dictionary<string, string> ReadFollowedTable(string page)
    {
        string[] lines = [.. page.ReplaceLineEndings("\n").Split('\n')];
        int header = Array.FindIndex(lines, line => line.StartsWith('|') && Cells(line) is ["Agent", "Ce que la session suit"]);
        header.ShouldBeGreaterThanOrEqualTo(0, $"{_methodPage} has no table of what a session follows, with the columns Agent and Ce que la session suit.");

        return lines.Skip(header + 2).TakeWhile(line => line.StartsWith('|')).Select(Cells).ToDictionary(cells => Unquoted(cells[0]), cells => cells[1]);
    }

    private static string[] StepsNaming(string page, string agent)
    {
        (string[] heading, string[][] steps) = ReadTable(page, columns => columns is ["Étape", "Qui", ..], "of the steps, with the columns Étape and Qui");
        int who = Array.IndexOf(heading, "Qui");

        return [.. steps.Where(cells => cells[who].Contains($"`{agent}`", StringComparison.Ordinal)).Select(cells => cells[0].Split('.')[0])];
    }

    private static string DescribeSteps(string[] steps) => steps.Length == 0 ? "no step" : $"step {string.Join(", ", steps)}";

    private static string Unwrapped(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string[] Cells(string row) => [.. row.Trim().Trim('|').Split('|').Select(cell => cell.Trim())];

    private static string Unquoted(string cell) => cell.Trim('`');

    private static string Describe(Setting? setting) => setting is null ? "no entry" : $"`{setting.Model}`, `{setting.Effort}`";

    private static string[] Tools(Agent agent) =>
        [.. agent.Frontmatter.GetValueOrDefault("tools", string.Empty).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)];

    private static IEnumerable<string> Named(Regex pattern, string text) =>
        pattern.Matches(text).Select(match => match.Groups["name"].Value).Distinct(StringComparer.Ordinal);

    private static bool IsNamed(string skill)
    {
        string file = Path.Combine(Skills, skill, "SKILL.md");

        return File.Exists(file) && File.ReadLines(file).Take(2).SequenceEqual(["---", $"name: {skill}"]);
    }

    [GeneratedRegex(@"^(?:\d+\.|-) ")]
    private static partial Regex ListItem();

    [GeneratedRegex(@"`(?<name>[\w\-]+)`")]
    private static partial Regex QuotedName();

    [GeneratedRegex(@"\.claude/hooks/[\w.\-]+")]
    private static partial Regex HookScript();

    [GeneratedRegex(@"\.claude/agents/(?<name>[\w\-]+)\.md|\bagents?\s+`(?<name>[\w\-]+)`")]
    private static partial Regex AgentNamed();

    [GeneratedRegex(@"\.claude/skills/(?<name>[\w\-]+)/SKILL\.md|\bskills?\s+`(?<name>[\w\-]+)`")]
    private static partial Regex SkillNamed();

    [GeneratedRegex(@"^## Report[ \t]*\r?\n(?<form>.*?)(?=^## |\z)", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex ReportSection();

    [GeneratedRegex(@"`Modèle, effort : (?<running>[^`(]+?) \(déclaré : (?<model>\w+)\), (?<effort>\w+)`")]
    private static partial Regex StatedLine();

    private sealed record Setting(string Model, string Effort);

    private sealed record Agent(string Name, string Text)
    {
        public Dictionary<string, string> Frontmatter { get; } = ReadFrontmatter(Text);

        private static Dictionary<string, string> ReadFrontmatter(string text)
        {
            string[] lines = text.ReplaceLineEndings("\n").Split('\n');
            Dictionary<string, string> declared = [];

            foreach (string[] parts in lines.Skip(1).TakeWhile(line => line != "---").Select(line => line.Split(':', 2)).Where(parts => parts.Length == 2))
            {
                declared[parts[0].Trim()] = parts[1].Trim();
            }

            return lines[0] == "---" ? declared : [];
        }
    }
}
