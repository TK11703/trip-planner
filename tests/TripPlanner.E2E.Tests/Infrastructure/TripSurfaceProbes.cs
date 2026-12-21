using System.Text.Json;
using Microsoft.Playwright;

namespace TripPlanner.E2E.Tests.Infrastructure;

/// <summary>Shared measurement helpers for the trip surface cases (feature 049). They assert nothing themselves.</summary>
public static class TripSurfaceProbes
{
    public static readonly string[] Themes = ["light", "dark"];

    /// <summary>The Day or Night theme as the app resolves it: the cookie plus the matching color scheme.</summary>
    public static async Task SetThemeAsync(IBrowserContext context, IPage page, string theme)
    {
        await context.AddCookiesAsync([new Cookie { Name = "tp-theme", Value = theme, Url = E2EEnvironment.BaseUrl! }]);
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ColorScheme = theme == "dark" ? ColorScheme.Dark : ColorScheme.Light });
    }

    /// <summary>Doubles the root font size, the way a user's 200% text setting does.</summary>
    public static Task ScaleTextAsync(IPage page) => page.AddStyleTagAsync(new PageAddStyleTagOptions { Content = "html { font-size: 200%; }" });

    public sealed record Overflow(int ScrollWidth, int ClientWidth, IReadOnlyList<string> Offenders)
    {
        public bool Overflows => ScrollWidth > ClientWidth;

        public override string ToString() => $"scrollWidth {ScrollWidth} > clientWidth {ClientWidth}; offenders: {string.Join(", ", Offenders)}";
    }

    /// <summary>
    /// The page's horizontal overflow and the first elements that reach past the right edge (the off-canvas sidebar excluded).
    /// With a scope selector only that subtree is judged, so a skeleton on a shared page is not blamed for the page around it.
    /// </summary>
    public static async Task<Overflow> MeasureOverflowAsync(IPage page, string? scope = null)
    {
        var json = await page.EvaluateAsync<string>("""
            scope => {
                const d = document.documentElement;
                const reaches = e => {
                    const r = e.getBoundingClientRect();
                    if (!(r.right > d.clientWidth + 1 && r.width > 0)) return false;
                    // An ancestor that clips or scrolls its own overflow keeps the page from scrolling sideways.
                    for (let p = e.parentElement; p && p !== document.body; p = p.parentElement) {
                        const o = getComputedStyle(p).overflowX;
                        if (o !== 'visible' && p.getBoundingClientRect().right <= d.clientWidth + 1) return false;
                    }
                    return true;
                };
                const found = [...document.querySelectorAll(scope ? scope + ' *' : 'body *')]
                    .filter(e => !e.closest('.sidebar-shell') && reaches(e));
                const offenders = found
                    .slice(0, 6)
                    .map(e => e.tagName.toLowerCase() + (e.id ? '#' + e.id : '') + '.' + String(e.className?.baseVal ?? e.className).slice(0, 40) + '@' + Math.round(e.getBoundingClientRect().right));
                const scrollWidth = scope
                    ? Math.max(d.clientWidth, ...found.map(e => Math.ceil(e.getBoundingClientRect().right)))
                    : d.scrollWidth;
                return JSON.stringify({ scrollWidth, clientWidth: d.clientWidth, offenders });
            }
            """, scope);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        return new Overflow(
            root.GetProperty("scrollWidth").GetInt32(),
            root.GetProperty("clientWidth").GetInt32(),
            root.GetProperty("offenders").EnumerateArray().Select(e => e.GetString() ?? string.Empty).ToList());
    }

    public sealed record TargetBox(string Description, double Width, double Height);

    /// <summary>The rendered size of every visible element matching the selector.</summary>
    public static async Task<IReadOnlyList<TargetBox>> MeasureTargetsAsync(IPage page, string selector)
    {
        var json = await page.EvaluateAsync<string>("""
            sel => JSON.stringify([...document.querySelectorAll(sel)]
                .map(e => ({ e, b: e.getBoundingClientRect() }))
                .filter(x => x.b.width > 0 && x.b.height > 0)
                .map(x => ({ d: x.e.tagName.toLowerCase() + (x.e.id ? '#' + x.e.id : '') + ' ' + (x.e.getAttribute('aria-label') ?? x.e.textContent.trim().slice(0, 30)), w: x.b.width, h: x.b.height })))
            """, selector);
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.EnumerateArray()
            .Select(e => new TargetBox(e.GetProperty("d").GetString() ?? string.Empty, e.GetProperty("w").GetDouble(), e.GetProperty("h").GetDouble()))
            .ToList();
    }

    /// <summary>The page's <c>--tp-target-min</c> in pixels (44px at the default text size).</summary>
    public static Task<double> TargetMinPxAsync(IPage page) => page.EvaluateAsync<double>("""
        () => {
            const probe = document.createElement('div');
            probe.style.cssText = 'position:absolute;visibility:hidden;width:var(--tp-target-min)';
            document.body.appendChild(probe);
            const w = probe.getBoundingClientRect().width;
            probe.remove();
            return w;
        }
        """);

    public readonly record struct Rgba(double R, double G, double B, double A)
    {
        public override string ToString() => $"rgba({R:0},{G:0},{B:0},{A:0.##})";
    }

    /// <summary>A computed color of the first element matching the selector, normalized through a canvas so any CSS color form resolves.</summary>
    public static async Task<Rgba> ResolveColorAsync(IPage page, string selector, string cssProperty)
    {
        var c = await page.EvaluateAsync<double[]>("""
            ([sel, prop]) => {
                const el = document.querySelector(sel);
                if (!el) throw new Error('No element matches ' + sel);
                const canvas = document.createElement('canvas');
                canvas.width = canvas.height = 1;
                const ctx = canvas.getContext('2d', { willReadFrequently: true });
                ctx.clearRect(0, 0, 1, 1);
                ctx.fillStyle = '#000';
                ctx.fillStyle = getComputedStyle(el)[prop];
                ctx.fillRect(0, 0, 1, 1);
                const d = ctx.getImageData(0, 0, 1, 1).data;
                return [d[0], d[1], d[2], d[3] / 255];
            }
            """, new object[] { selector, cssProperty });
        return new Rgba(c[0], c[1], c[2], c[3]);
    }

    public static Rgba CompositeOver(Rgba top, Rgba bottom)
    {
        var a = top.A + (bottom.A * (1 - top.A));
        if (a <= 0)
        {
            return new Rgba(0, 0, 0, 0);
        }

        double Mix(double t, double b) => ((t * top.A) + (b * bottom.A * (1 - top.A))) / a;
        return new Rgba(Mix(top.R, bottom.R), Mix(top.G, bottom.G), Mix(top.B, bottom.B), a);
    }

    /// <summary>WCAG 2.x contrast ratio between two opaque colors.</summary>
    public static double Contrast(Rgba a, Rgba b)
    {
        static double Channel(double v)
        {
            var s = v / 255;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }

        static double Luminance(Rgba c) => (0.2126 * Channel(c.R)) + (0.7152 * Channel(c.G)) + (0.0722 * Channel(c.B));
        var la = Luminance(a);
        var lb = Luminance(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    public sealed record AxNode(string NodeId, string Role, string Name, bool Ignored, IReadOnlyList<string> ChildIds);

    /// <summary>The browser's full accessibility tree, read over the DevTools protocol.</summary>
    public static async Task<IReadOnlyList<AxNode>> ReadAccessibilityTreeAsync(IPage page)
    {
        var session = await page.Context.NewCDPSessionAsync(page);
        var result = await session.SendAsync("Accessibility.getFullAXTree");
        var nodes = new List<AxNode>();
        foreach (var node in result!.Value.GetProperty("nodes").EnumerateArray())
        {
            string? Value(string property) =>
                node.TryGetProperty(property, out var p) && p.TryGetProperty("value", out var v) ? v.ToString() : null;

            var children = node.TryGetProperty("childIds", out var ids)
                ? ids.EnumerateArray().Select(i => i.GetString() ?? string.Empty).ToList()
                : [];
            nodes.Add(new AxNode(
                node.GetProperty("nodeId").GetString() ?? string.Empty,
                Value("role") ?? string.Empty,
                Value("name") ?? string.Empty,
                node.TryGetProperty("ignored", out var ignored) && ignored.GetBoolean(),
                children));
        }

        return nodes;
    }

    /// <summary>
    /// Opens the visitor home page (so the real stylesheets and Blazor are present without signing in) and adds a
    /// skeleton fragment at the top of the body. The fragment must be a constant string owned by the test.
    /// </summary>
    public static async Task InjectSkeletonAsync(IPage page, string html)
    {
        await page.GotoAsync(E2EEnvironment.Url("/"));
        await page.WaitForFunctionAsync("() => !!window.Blazor");
        await page.EvaluateAsync("""
            fragment => {
                const host = document.createElement('div');
                host.id = 'probe-skeleton';
                host.innerHTML = fragment;
                document.body.prepend(host);
            }
            """, html);
    }
}
