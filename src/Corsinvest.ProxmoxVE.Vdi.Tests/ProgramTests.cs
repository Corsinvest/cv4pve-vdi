using System.Text;
using Xunit;

namespace Corsinvest.ProxmoxVE.Vdi.Tests;

// Value: protects=startup creates and wires the application with Name cv4pve-vdi,
// the value macOS copies into the process name for the menu bar title (#84);
// fails_when=the Name initializer is dropped from CreateApplication or Main stops
// configuring via CreateApplication; why_new=no test project existed in this
// solution; seam=none (CreateApplication is the factory Main passes to
// AppBuilder.Configure); no_claim=macOS menu bar rendering itself, and wiring is
// source-inspected here, not platform-launched (manual launches in the PR).
public sealed class ProgramTests
{
    [Fact]
    public void CreateApplication_SetsNameToCv4pveVdi()
    {
        var app = Program.CreateApplication();

        Assert.Equal("cv4pve-vdi", app.Name);
    }

    [Fact]
    public void Main_ConfiguresApplicationViaCreateApplication()
    {
        var normalized = string.Concat(StripComments(ReadProgramSource()).Where(c => !char.IsWhiteSpace(c)));
        var configureIndex = normalized.IndexOf("Configure(", StringComparison.Ordinal);
        var factoryIndex = normalized.IndexOf("CreateApplication", Math.Max(configureIndex, 0));
        var platformIndex = normalized.IndexOf(".UsePlatformDetect()", StringComparison.Ordinal);
        var lifetimeIndex = normalized.IndexOf(".SetupWithLifetime(", StringComparison.Ordinal);

        Assert.True(configureIndex >= 0 && factoryIndex > configureIndex, "Main must configure the application through CreateApplication.");
        Assert.True(
            normalized.Contains("Configure(()=>CreateApplication())", StringComparison.Ordinal)
            || normalized.Contains("Configure(CreateApplication)", StringComparison.Ordinal),
            "Main must pass CreateApplication to Configure as its factory argument.");
        Assert.True(platformIndex > factoryIndex, "UsePlatformDetect must come after the Configure factory.");
        Assert.True(lifetimeIndex > platformIndex, "SetupWithLifetime must come after UsePlatformDetect.");
    }

    private static string ReadProgramSource()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "src", "Corsinvest.ProxmoxVE.Vdi", "Program.cs");
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            dir = dir.Parent;
        }

        Assert.Fail("Program.cs not found above the test output directory.");
        return string.Empty;
    }

    // Removes // and /* */ comments so only real code reaches the wiring
    // asserts. String and char literal contents stay intact.
    private static string StripComments(string source)
    {
        var result = new StringBuilder(source.Length);
        var i = 0;
        while (i < source.Length)
        {
            var c = source[i];
            var next = i + 1 < source.Length ? source[i + 1] : '\0';
            if (c == '/' && next == '/')
            {
                while (i < source.Length && source[i] != '\n')
                {
                    i++;
                }
            }
            else if (c == '/' && next == '*')
            {
                i += 2;
                while (i + 1 < source.Length && !(source[i] == '*' && source[i + 1] == '/'))
                {
                    i++;
                }

                i += 2;
            }
            else if (c == '@' && next == '"')
            {
                result.Append(c).Append(next);
                i += 2;
                while (i < source.Length)
                {
                    result.Append(source[i]);
                    if (source[i] == '"')
                    {
                        if (i + 1 < source.Length && source[i + 1] == '"')
                        {
                            result.Append(source[++i]);
                        }
                        else
                        {
                            i++;
                            break;
                        }
                    }

                    i++;
                }
            }
            else if (c == '"' || c == '\'')
            {
                var quote = c;
                result.Append(c);
                i++;
                while (i < source.Length)
                {
                    result.Append(source[i]);
                    if (source[i] == '\\' && i + 1 < source.Length)
                    {
                        result.Append(source[++i]);
                    }
                    else if (source[i] == quote)
                    {
                        i++;
                        break;
                    }

                    i++;
                }
            }
            else
            {
                result.Append(c);
                i++;
            }
        }

        return result.ToString();
    }
}
