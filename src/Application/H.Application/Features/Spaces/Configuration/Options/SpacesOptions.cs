using Microsoft.Extensions.Options;

namespace Haversack.Application.Features.Spaces.Configuration.Options;

public sealed class SpacesOptions
{
    public const string SectionName = "Spaces";

    public int MaxActiveSpaces { get; set; } = 3;
}

internal sealed class SpacesOptionsValidator : IValidateOptions<SpacesOptions>
{
    public ValidateOptionsResult Validate(string? name, SpacesOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var failures = new List<string>();
        string section = SpacesOptions.SectionName;

        if (options.MaxActiveSpaces is < 2 or > 1000)
        {
            failures.Add($"'{section}:MaxActiveSpaces' must be between 2 and 1000.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
