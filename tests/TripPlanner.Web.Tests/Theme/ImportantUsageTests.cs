using System.Text.RegularExpressions;
using Xunit;

namespace TripPlanner.Web.Tests.Theme;

internal static class StyleSources
{
    // tokens.css defines the scales; everything else is checked.
    public static IEnumerable<(string Path, string Text)> NonTokenStyles()
    {
        var css = Directory.EnumerateFiles(Path.Combine(WebAssets.WebRoot, "wwwroot", "css"), "*.css")
            .Where(f => !string.Equals(Path.GetFileName(f), "tokens.css", StringComparison.OrdinalIgnoreCase))
            .Concat(Directory.EnumerateFiles(Path.Combine(WebAssets.WebRoot, "Components"), "*.css", SearchOption.AllDirectories));
        foreach (var file in css)
        {
            yield return (Path.GetRelativePath(WebAssets.RepoRoot, file), File.ReadAllText(file));
        }
    }

    public static IEnumerable<(string Path, string Text)> AllNonVendorSources()
    {
        foreach (var style in NonTokenStyles())
        {
            yield return style;
        }

        foreach (var file in Directory.EnumerateFiles(Path.Combine(WebAssets.WebRoot, "Components"), "*.razor", SearchOption.AllDirectories))
        {
            yield return (Path.GetRelativePath(WebAssets.RepoRoot, file), File.ReadAllText(file));
        }
    }

    public static int LineOf(string text, int index) => text.AsSpan(0, index).Count('\n') + 1;
}

/// <summary>Constitution Principle VIII: !important only to beat a vendor !important, and the reason sits on the same line.</summary>
public class ImportantUsageTests
{
    [Fact]
    public void EveryImportant_CarriesASameLineReason()
    {
        var violations = new List<string>();
        foreach (var (path, text) in StyleSources.AllNonVendorSources())
        {
            foreach (Match m in Regex.Matches(text, @"!important[^\r\n]*"))
            {
                if (!Regex.IsMatch(m.Value, @"/\*\s*\S.*\*/"))
                {
                    violations.Add($"{path}:{StyleSources.LineOf(text, m.Index)}");
                }
            }
        }

        Assert.True(violations.Count == 0, "Add a one-line reason comment or remove !important:" + Environment.NewLine + string.Join(Environment.NewLine, violations));
    }
}

public class LegacyAliasTests
{
    private static readonly Regex Alias = new(
        @"--tp-(?:brand(?:-[a-z]+)?|error|selected|secondary-strong|supporting|sky)\b",
        RegexOptions.Compiled);

    [Fact]
    public void RetiredAliases_AreNotDeclaredOrUsedAnywhere()
    {
        var violations = new List<string>();
        var sources = StyleSources.AllNonVendorSources()
            .Append(("tokens.css", WebAssets.TokensCss))
            .Concat(Directory.EnumerateFiles(Path.Combine(WebAssets.WebRoot, "wwwroot", "js"), "*.js", SearchOption.AllDirectories)
                .Select(f => (Path.GetRelativePath(WebAssets.RepoRoot, f), File.ReadAllText(f))));

        foreach (var (path, text) in sources)
        {
            foreach (Match m in Alias.Matches(text))
            {
                violations.Add($"{path}:{StyleSources.LineOf(text, m.Index)}: {m.Value}");
            }
        }

        Assert.True(violations.Count == 0, "Use the role tokens:" + Environment.NewLine + string.Join(Environment.NewLine, violations));
    }
}

/// <summary>Constitution Principle IX: radii and elevation come from the token scales.</summary>
public class DesignScaleAuditTests
{
    private static IEnumerable<string> TopLevelLayers(string value)
    {
        var depth = 0;
        var start = 0;
        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] == '(') depth++;
            else if (value[i] == ')') depth--;
            else if (value[i] == ',' && depth == 0)
            {
                yield return value[start..i].Trim();
                start = i + 1;
            }
        }

        yield return value[start..].Trim();
    }

    private static IEnumerable<string> Parts(string layer)
    {
        var depth = 0;
        var start = 0;
        for (var i = 0; i < layer.Length; i++)
        {
            if (layer[i] == '(') depth++;
            else if (layer[i] == ')') depth--;
            else if (char.IsWhiteSpace(layer[i]) && depth == 0)
            {
                if (i > start) yield return layer[start..i];
                start = i + 1;
            }
        }

        if (start < layer.Length) yield return layer[start..];
    }

    private static bool IsAllowedShadowLayer(string layer)
    {
        if (layer is "none" or "inherit" || layer.StartsWith("var(--tp-shadow-", StringComparison.Ordinal))
        {
            return true;
        }

        var lengths = Parts(layer).Where(p => Regex.IsMatch(p, @"^-?[\d.]+(px|rem|em)?$")).ToList();
        var blur = lengths.Count >= 3 ? lengths[2] : "0";
        var blurless = double.Parse(Regex.Match(blur, @"-?[\d.]+").Value, System.Globalization.CultureInfo.InvariantCulture) == 0;
        // Rings and dividers (no blur) are outline-like; anything soft must be tinted by the shared shadow color.
        return blurless || layer.Contains("var(--tp-shadow-color)", StringComparison.Ordinal);
    }

    [Fact]
    public void BorderRadius_UsesTheRadiusScale()
    {
        var violations = new List<string>();
        foreach (var (path, text) in StyleSources.NonTokenStyles())
        {
            foreach (Match m in Regex.Matches(text, @"(?<![-\w])border(?:-(?:top|bottom|start|end)-(?:left|right|start|end))?-radius:\s*(?<value>[^;}]+)"))
            {
                var value = m.Groups["value"].Value.Trim();
                var ok = value.Contains("var(--", StringComparison.Ordinal) || Regex.IsMatch(value, @"^(0|50%|inherit)(\s+(0|50%|inherit))*$");
                if (!ok)
                {
                    violations.Add($"{path}:{StyleSources.LineOf(text, m.Index)}: {value}");
                }
            }
        }

        Assert.True(violations.Count == 0, "Use --tp-radius-* tokens:" + Environment.NewLine + string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void BoxShadow_UsesTheElevationTokens_OrIsABlurlessRing()
    {
        var violations = new List<string>();
        foreach (var (path, text) in StyleSources.NonTokenStyles())
        {
            foreach (Match m in Regex.Matches(text, @"(?<![-\w])box-shadow:\s*(?<value>[^;}]+)"))
            {
                var value = Regex.Replace(m.Groups["value"].Value, @"!important|/\*.*?\*/", string.Empty).Trim();
                if (!TopLevelLayers(value).All(IsAllowedShadowLayer))
                {
                    violations.Add($"{path}:{StyleSources.LineOf(text, m.Index)}: {value}");
                }
            }
        }

        Assert.True(violations.Count == 0, "Use --tp-shadow-* tokens or --tp-shadow-color:" + Environment.NewLine + string.Join(Environment.NewLine, violations));
    }
}
