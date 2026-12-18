using System.Globalization;

namespace Haversack.Tools.Pm;

internal enum OptionKind
{
    Text,
    Number,
    Repeated,
    Flag,
}

/// <param name="IsNumber">Accepted only when it reads as an integer.</param>
/// <param name="Choices">The only words it accepts, when it names one of a group of commands, such as <c>gate code</c>.</param>
internal sealed record Positional(string Name, bool Required = true, bool IsNumber = false, IReadOnlyList<string>? Choices = null)
{
    public string Usage
    {
        get
        {
            var shown = Choices is { Count: > 0 } ? "{" + string.Join(',', Choices) + "}" : Name;
            return Required ? shown : $"[{shown}]";
        }
    }
}

internal sealed record Option(string Name, OptionKind Kind, IReadOnlyList<string> Choices, bool Required = false)
{
    public static Option Text(string name, params IReadOnlyList<string> choices) => new(name, OptionKind.Text, choices);

    public static Option Number(string name) => new(name, OptionKind.Number, []);

    public static Option Repeated(string name) => new(name, OptionKind.Repeated, []);

    public static Option Flag(string name) => new(name, OptionKind.Flag, []);

    public static readonly Option DryRun = Flag("dry-run");

    public Option Mandatory() => this with { Required = true };

    public string Usage
    {
        get
        {
            var placeholder = Choices.Count > 0 ? "{" + string.Join(',', Choices) + "}" : Name.ToUpperInvariant();
            var usage = Kind == OptionKind.Flag ? $"--{Name}" : $"--{Name} {placeholder}";
            return Required ? usage : $"[{usage}]";
        }
    }
}

/// <summary>
/// What a command accepts. Only whole option names are read, as <c>--name value</c> or <c>--name=value</c>; a
/// repeated option keeps every value, any other keeps the last one.
/// </summary>
internal sealed record Syntax(IReadOnlyList<Positional> Positionals, IReadOnlyList<Option> Options)
{
    public static readonly Syntax None = new([], []);

    public string Usage(string command) =>
        string.Join(' ', ["usage: dotnet cleanarch pm", command, .. Positionals.Select(p => p.Usage), .. Options.Select(o => o.Usage)]);

    public Arguments Parse(IReadOnlyList<string> tokens)
    {
        var positionals = new List<string>();
        var values = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        for (var index = 0; index < tokens.Count; index++)
        {
            var token = tokens[index];
            if (!LooksLikeAnOption(token))
            {
                positionals.Add(token);
                continue;
            }

            var (name, inline) = token.Split('=', 2) is [var key, var value] ? (key, value) : (token, null);
            var option = Options.FirstOrDefault(o => "--" + o.Name == name) ?? throw new WrongUsageException($"unrecognized argument: {name}");
            var given = option.Kind == OptionKind.Flag
                ? Flag(option, inline)
                : inline ?? ValueAfter(option, tokens, ref index);
            Check(option, given);
            if (option.Kind != OptionKind.Repeated || !values.TryGetValue(option.Name, out var kept))
            {
                kept = [];
                values[option.Name] = kept;
            }

            kept.Add(given);
        }

        if (positionals.Count > Positionals.Count)
        {
            throw new WrongUsageException($"unrecognized argument: {positionals[Positionals.Count]}");
        }

        foreach (var (positional, given) in Positionals.Zip(positionals))
        {
            Check(positional, given);
        }

        var missing = Positionals.Skip(positionals.Count).Where(p => p.Required).Select(p => p.Name)
            .Concat(Options.Where(o => o.Required && !values.ContainsKey(o.Name)).Select(o => "--" + o.Name))
            .ToList();
        if (missing.Count > 0)
        {
            throw new WrongUsageException("the following arguments are required: " + string.Join(", ", missing));
        }

        return new Arguments(positionals, values.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<string>)pair.Value, StringComparer.Ordinal));
    }

    private static bool LooksLikeAnOption(string token) => token.Length > 1 && token[0] == '-' && !char.IsAsciiDigit(token[1]);

    private static string Flag(Option option, string? inline) =>
        inline is null ? "" : throw new WrongUsageException($"argument --{option.Name}: takes no value");

    private static string ValueAfter(Option option, IReadOnlyList<string> tokens, ref int index)
    {
        if (index + 1 >= tokens.Count || LooksLikeAnOption(tokens[index + 1]))
        {
            throw new WrongUsageException($"argument --{option.Name}: expected one argument");
        }

        index++;
        return tokens[index];
    }

    private static void Check(Positional positional, string given)
    {
        if (positional.IsNumber && !Integer.TryParse(given, out _))
        {
            throw new WrongUsageException($"argument {positional.Name}: invalid int value: '{given}'");
        }

        if (positional.Choices is { Count: > 0 } choices && !choices.Contains(given, StringComparer.Ordinal))
        {
            throw new WrongUsageException($"argument {positional.Name}: invalid choice: '{given}' (choose from {string.Join(", ", choices)})");
        }
    }

    private static void Check(Option option, string given)
    {
        if (option.Choices.Count > 0 && !option.Choices.Contains(given, StringComparer.Ordinal))
        {
            throw new WrongUsageException($"argument --{option.Name}: invalid choice: '{given}' (choose from {string.Join(", ", option.Choices)})");
        }

        if (option.Kind == OptionKind.Number && !Integer.TryParse(given, out _))
        {
            throw new WrongUsageException($"argument --{option.Name}: invalid int value: '{given}'");
        }
    }
}

/// <summary>The arguments a <see cref="Syntax"/> accepted.</summary>
internal sealed class Arguments(IReadOnlyList<string> positionals, IReadOnlyDictionary<string, IReadOnlyList<string>> options)
{
    public string? Positional(int index) => index < positionals.Count ? positionals[index] : null;

    public string? Value(string name) => options.TryGetValue(name, out var values) ? values[^1] : null;

    public IReadOnlyList<string> Values(string name) => options.TryGetValue(name, out var values) ? values : [];

    public bool Flag(string name) => options.ContainsKey(name);

    public int Number(string name, int fallback) => Value(name) is { } text ? Parsed(text) : fallback;

    /// <summary>A number the syntax requires, as an option or as a positional, so that it is always there.</summary>
    public int Number(string name) => Parsed(Value(name) ?? throw new InvalidOperationException($"--{name} is no required option."));

    public int NumberAt(int index) => Parsed(Positional(index) ?? throw new InvalidOperationException($"No positional {index} is required."));

    private static int Parsed(string text) => Integer.TryParse(text, out var number) ? number : throw new InvalidOperationException($"'{text}' passed the syntax as no integer.");
}

internal static class Integer
{
    public static bool TryParse(string text, out int number) =>
        int.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite, CultureInfo.InvariantCulture, out number);
}
