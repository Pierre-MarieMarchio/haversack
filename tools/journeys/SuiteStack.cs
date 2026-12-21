using System.Buffers.Binary;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace Haversack.Tools.Journeys;

/// <summary>
/// The variables that put the journeys' stack beside a development stack: each port the Compose files publish, moved
/// by <see cref="Offset"/>, each value that names one of those ports on the loopback, moved with it, and each fixed
/// subnet, moved to the next block of its size, since Docker refuses two networks that overlap. Each starts from its
/// value in <c>.env.example</c>, which the stack is started with, or else from its default in Compose. A variable the
/// environment already defines is left to it, and the values naming its port follow that port. Compose and
/// the suite read the environment before <c>.env.example</c>, so these variables move the stack and its clients
/// together; its project name already gives it a network and volumes of its own.
/// </summary>
internal static partial class SuiteStack
{
    public const int Offset = 10000;

    [GeneratedRegex(@"\$\{STACK_PUBLISH_ADDRESS:-[^}]*\}:\$\{(?<variable>[A-Z0-9_]+):-\d+\}:\d+", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex PublishedPort();

    [GeneratedRegex(@"subnet:\s*\$\{(?<variable>[A-Z0-9_]+):-", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Subnet();

    [GeneratedRegex(@"\$\{(?<variable>[A-Z0-9_]+):-(?<value>[^}]*)\}", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Default();

    [GeneratedRegex(@"\b(?<host>localhost|127\.0\.0\.1):(?<port>\d+)(?!\d)", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Loopback();

    [GeneratedRegex(@"^\s*(?:- path|file):\s*(?<file>\S+\.ya?ml)\s*$", RegexOptions.CultureInvariant | RegexOptions.Multiline, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Reference();

    /// <summary><c>docker-compose.yml</c> and each file it includes or extends a service from.</summary>
    public static IEnumerable<string> ComposeFiles(string root)
    {
        string main = Path.Combine(root, "docker-compose.yml");
        var referenced = Reference().Matches(File.ReadAllText(main)).Select(match => Path.Combine(root, match.Groups["file"].Value));

        return referenced.Prepend(main).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal);
    }

    public static IReadOnlyDictionary<string, string> Environment(string root, IReadOnlyDictionary<string, string>? defined = null) =>
        Environment(ComposeFiles(root).Select(File.ReadAllText), Example(Path.Combine(root, ".env.example")), defined);

    public static IReadOnlyDictionary<string, string> Environment(
        IEnumerable<string> composeTexts,
        IReadOnlyDictionary<string, string>? example = null,
        IReadOnlyDictionary<string, string>? defined = null)
    {
        defined ??= new Dictionary<string, string>();
        string[] texts = [.. composeTexts];

        var values = texts
            .SelectMany(text => Default().Matches(text))
            .DistinctBy(match => match.Groups["variable"].Value)
            .ToDictionary(match => match.Groups["variable"].Value, match => match.Groups["value"].Value, StringComparer.Ordinal);
        foreach (var (name, value) in example ?? new Dictionary<string, string>())
        {
            values[name] = value;
        }

        var published = Variables(texts, PublishedPort())
            .ToDictionary(variable => variable, variable => int.Parse(values[variable], CultureInfo.InvariantCulture), StringComparer.Ordinal);

        var suitePorts = published.ToDictionary(
            port => port.Value,
            port => defined.TryGetValue(port.Key, out string? kept) ? kept : Moved(port.Key, port.Value));

        var moved = published.ToDictionary(port => port.Key, port => suitePorts[port.Value], StringComparer.Ordinal);

        foreach (var (name, value) in values.Where(value => !published.ContainsKey(value.Key)))
        {
            string suite = Loopback().Replace(
                value,
                address => suitePorts.TryGetValue(int.Parse(address.Groups["port"].Value, CultureInfo.InvariantCulture), out string? port)
                    ? $"{address.Groups["host"].Value}:{port}"
                    : address.Value);
            if (suite != value)
            {
                moved[name] = suite;
            }
        }

        foreach (string subnet in Variables(texts, Subnet()))
        {
            moved[subnet] = NextSubnet(values[subnet]);
        }

        return moved.Where(variable => !defined.ContainsKey(variable.Key)).ToDictionary(StringComparer.Ordinal);
    }

    private static IEnumerable<string> Variables(IEnumerable<string> texts, Regex pattern) =>
        texts.SelectMany(text => pattern.Matches(text)).Select(match => match.Groups["variable"].Value).Distinct(StringComparer.Ordinal);

    private static Dictionary<string, string> Example(string file) =>
        File.ReadLines(file)
            .Where(line => line.Contains('=', StringComparison.Ordinal))
            .Select(line => line.Split('=', 2))
            .ToDictionary(pair => pair[0].Trim(), pair => pair[1].Trim(), StringComparer.Ordinal);

    private static string NextSubnet(string subnet)
    {
        string[] parts = subnet.Split('/');
        int prefix = int.Parse(parts[1], CultureInfo.InvariantCulture);
        uint start = BinaryPrimitives.ReadUInt32BigEndian(IPAddress.Parse(parts[0]).GetAddressBytes());
        uint size = 1u << (32 - prefix);
        if (start % size != 0 || start > uint.MaxValue - size)
        {
            throw new InvalidOperationException($"The subnet {subnet} does not start a block of its size, or has none after it: write the first address of a block.");
        }

        var next = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(next, start + size);
        return $"{new IPAddress(next)}/{prefix}";
    }

    private static string Moved(string variable, int port) =>
        port + Offset <= ushort.MaxValue
            ? (port + Offset).ToString(CultureInfo.InvariantCulture)
            : throw new InvalidOperationException($"{variable} publishes {port}, which leaves no room to move by {Offset}: publish it below {ushort.MaxValue - Offset + 1}.");
}
