using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace Haversack.Tools.Pm;

internal interface IShell
{
    /// <summary>Runs a program from the repository and returns its output without the blanks at its ends.</summary>
    /// <exception cref="RefusalException">The program did not start, or ended with another exit code than 0.</exception>
    string Run(string program, IReadOnlyList<string> arguments, string? input = null);
}

internal sealed class ProcessShell(string folder) : IShell
{
    // Encoding.UTF8 would send a byte order mark ahead of the input, which gh reads as part of the JSON.
    private static readonly UTF8Encoding _utf8 = new(encoderShouldEmitUTF8Identifier: false);

    public string Run(string program, IReadOnlyList<string> arguments, string? input = null)
    {
        var start = new ProcessStartInfo(program)
        {
            WorkingDirectory = folder,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = _utf8,
            StandardOutputEncoding = _utf8,
            StandardErrorEncoding = _utf8,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Started(start);
        var error = new StringBuilder();
        process.ErrorDataReceived += (_, received) =>
        {
            if (received.Data is not null)
            {
                error.AppendLine(received.Data);
            }
        };
        process.BeginErrorReadLine();
        process.StandardInput.Write(input ?? "");
        process.StandardInput.Close();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            var command = string.Join(' ', arguments.Prepend(program).Take(4));
            throw new RefusalException($"{command} failed: {(error.Length > 0 ? error.ToString() : output).Trim()}");
        }

        return output.Trim();
    }

    private static Process Started(ProcessStartInfo start)
    {
        try
        {
            return Process.Start(start)!;
        }
        catch (Win32Exception missing)
        {
            throw new RefusalException($"{start.FileName} did not start: {missing.Message}");
        }
    }
}
