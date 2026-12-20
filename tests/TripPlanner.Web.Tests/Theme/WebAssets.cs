using System.Globalization;
using System.Text.RegularExpressions;

namespace TripPlanner.Web.Tests.Theme;

/// <summary>Locates and parses the Web project's stylesheets for theme tests.</summary>
internal static class WebAssets
{
    public static string RepoRoot { get; } = FindRepoRoot();

    public static string WebRoot => Path.Combine(RepoRoot, "src", "TripPlanner.Web");

    public static string Css(string relative) => File.ReadAllText(Path.Combine(WebRoot, "wwwroot", "css", relative));

    public static string TokensCss => Css("tokens.css");

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "TripPlanner.slnx")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate the repository root (TripPlanner.slnx) from the test output directory.");
    }

    /// <summary>Role tokens declared as <c>light-dark(#day, #night)</c>, keyed by name without the leading dashes.</summary>
    public static IReadOnlyDictionary<string, (string Day, string Night)> LightDarkHexTokens()
    {
        var result = new Dictionary<string, (string, string)>();
        foreach (Match m in Regex.Matches(
            TokensCss,
            @"--(?<name>[a-z0-9-]+):\s*light-dark\(\s*(?<day>#[0-9A-Fa-f]{6})\s*,\s*(?<night>#[0-9A-Fa-f]{6})\s*\)\s*;"))
        {
            result[m.Groups["name"].Value] = (m.Groups["day"].Value.ToUpperInvariant(), m.Groups["night"].Value.ToUpperInvariant());
        }

        return result;
    }

    /// <summary>Single-value hex tokens (for example item swatches), keyed by name.</summary>
    public static IReadOnlyDictionary<string, string> PlainHexTokens()
    {
        var result = new Dictionary<string, string>();
        foreach (Match m in Regex.Matches(TokensCss, @"--(?<name>[a-z0-9-]+):\s*(?<hex>#[0-9A-Fa-f]{6})\s*;"))
        {
            result[m.Groups["name"].Value] = m.Groups["hex"].Value.ToUpperInvariant();
        }

        return result;
    }

    /// <summary>RGB companion triplets by theme ("light" or "dark") from the [data-bs-theme] blocks.</summary>
    public static IReadOnlyDictionary<string, string> RgbCompanions(string theme)
    {
        var block = Regex.Match(TokensCss, @"\[data-bs-theme=""" + theme + @"""\]\s*\{(?<body>[^}]*)\}");
        if (!block.Success)
        {
            throw new InvalidOperationException($"tokens.css has no [data-bs-theme=\"{theme}\"] block.");
        }

        return Regex.Matches(block.Groups["body"].Value, @"--(?<name>[a-z0-9-]+):\s*(?<rgb>\d+,\s*\d+,\s*\d+)\s*;")
            .ToDictionary(m => m.Groups["name"].Value, m => Regex.Replace(m.Groups["rgb"].Value, @"\s+", string.Empty));
    }

    public static string HexToRgbTriplet(string hex)
    {
        var h = hex.TrimStart('#');
        return string.Join(",", Enumerable.Range(0, 3).Select(i => int.Parse(h.AsSpan(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture)));
    }
}

internal static class Wcag
{
    public static double Luminance(string hex)
    {
        var h = hex.TrimStart('#');
        double Channel(int i)
        {
            var c = int.Parse(h.AsSpan(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Channel(0) + 0.7152 * Channel(1) + 0.0722 * Channel(2);
    }

    /// <summary>Hue (0-360), saturation (0-1), and lightness (0-1) of a <c>#RRGGBB</c> value.</summary>
    public static (double Hue, double Saturation, double Lightness) Hsl(string hex)
    {
        var h = hex.TrimStart('#');
        double Channel(int i) => int.Parse(h.AsSpan(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;

        var (r, g, b) = (Channel(0), Channel(1), Channel(2));
        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        var l = (max + min) / 2;
        var d = max - min;
        if (d == 0)
        {
            return (0, 0, l);
        }

        var s = l > 0.5 ? d / (2 - max - min) : d / (max + min);
        double hue;
        if (max == r)
        {
            hue = (g - b) / d + (g < b ? 6 : 0);
        }
        else if (max == g)
        {
            hue = (b - r) / d + 2;
        }
        else
        {
            hue = (r - g) / d + 4;
        }

        return (hue * 60, s, l);
    }

    public static double Ratio(string a, string b)
    {
        var x = Luminance(a);
        var y = Luminance(b);
        var (hi, lo) = x >= y ? (x, y) : (y, x);
        return (hi + 0.05) / (lo + 0.05);
    }

    /// <summary>sRGB mix of <paramref name="a"/> at <paramref name="percent"/> over <paramref name="b"/>, like CSS color-mix.</summary>
    public static string Mix(string a, string b, double percent)
    {
        var x = a.TrimStart('#');
        var y = b.TrimStart('#');
        var parts = Enumerable.Range(0, 3).Select(i =>
        {
            var ca = int.Parse(x.AsSpan(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            var cb = int.Parse(y.AsSpan(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return ((int)Math.Round(ca * percent + cb * (1 - percent))).ToString("X2", CultureInfo.InvariantCulture);
        });
        return "#" + string.Concat(parts);
    }
}
