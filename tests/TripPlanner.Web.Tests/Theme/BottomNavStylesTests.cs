using System.Globalization;
using System.Text.RegularExpressions;

namespace TripPlanner.Web.Tests.Theme;

/// <summary>
/// The bottom tab bar's styling and script contracts (047): tokens and layer order, presence by width,
/// layout and color rules, and the global hooks. Read the files and assert their structure, like the other style tests.
/// </summary>
public sealed class BottomNavStylesTests
{
    private static string Read(params string[] relative) =>
        File.ReadAllText(Path.Combine([WebAssets.WebRoot, .. relative]));

    internal static string Tokens => WebAssets.TokensCss;
    internal static string App => WebAssets.Css("app.css");
    internal static string QuickNavRazor => Read("Components", "Layout", "QuickNav.razor");
    internal static string QuickNavCss => Read("Components", "Layout", "QuickNav.razor.css");
    internal static string NavMenuCss => Read("Components", "Layout", "NavMenu.razor.css");
    internal static string MainLayoutCss => Read("Components", "Layout", "MainLayout.razor.css");
    internal static string ChatCss => Read("Components", "Layout", "TripDataChat.razor.css");
    internal static string FeedbackCss => Read("Components", "Layout", "FeedbackHost.razor.css");
    internal static string QuickNavJs => Read("wwwroot", "js", "quickNavigation.js");
    internal static string SidebarJs => Read("wwwroot", "js", "sidebarNavigation.js");
    internal static string AppRazor => Read("Components", "App.razor");

    private static string TokenValue(string name)
    {
        var match = Regex.Match(Tokens, @"--" + Regex.Escape(name) + @":\s*(?<value>[^;]+);");
        Assert.True(match.Success, $"tokens.css does not declare --{name}.");
        return Regex.Replace(match.Groups["value"].Value.Trim(), @"\s+", " ");
    }

    private static int Layer(string name) => int.Parse(TokenValue(name), CultureInfo.InvariantCulture);

    // ---- Presence, layout, and color -----------------------------------------------------------

    [Fact]
    public void Bar_IsHiddenFromTabletsAndPrintByUtilityClassesAndNotByScript()
    {
        Assert.Contains("d-md-none", QuickNavRazor);
        Assert.Contains("d-print-none", QuickNavRazor);
        Assert.DoesNotMatch(@"innerWidth|matchMedia|resize", QuickNavRazor);
        Assert.DoesNotContain("min-width: 768px", QuickNavCss);
        Assert.DoesNotContain("!important", QuickNavCss);
    }

    [Fact]
    public void Bar_UsesTargetSafeAreaLayerAndWrappingLayoutWithNoFixedHeight()
    {
        Assert.Contains("--tp-target-min", QuickNavCss);
        Assert.Contains("env(safe-area-inset-bottom", QuickNavCss);
        Assert.Contains("z-index: var(--tp-z-bottom-nav)", QuickNavCss);
        Assert.Contains("position: fixed", QuickNavCss);
        Assert.Contains("flex-wrap: wrap", QuickNavCss);
        Assert.DoesNotMatch(@"(?<![-\w])height\s*:", QuickNavCss);
        Assert.DoesNotContain("overflow: hidden", QuickNavCss);
    }

    [Fact]
    public void Labels_WrapAtWordBoundariesAndTheBadgeStaysOnOneLine()
    {
        // "anywhere" would shrink min-content and split "Notifications" mid-word at 360px.
        Assert.DoesNotContain("overflow-wrap: anywhere", QuickNavCss);
        Assert.Contains("overflow-wrap: break-word", QuickNavCss);
        Assert.Matches(@"\.quick-nav-list > li\s*\{[^}]*min-inline-size: min-content;[^}]*max-inline-size: 100%;", QuickNavCss);
        Assert.Matches(@"\.quick-nav-badge\s*\{[^}]*white-space: nowrap;", QuickNavCss);
    }

    [Fact]
    public void Bar_TakesEveryValueFromTheAllowedTokens()
    {
        var allowed = new Regex(
            @"^(nav-[a-z-]+|primary|primary-hover|on-primary|danger|on-danger|border|border-width|focus[a-z-]*|space-\d|radius-[a-z]+|text-[a-z]+|weight-[a-z]+|leading-[a-z]+|duration-[a-z]+|ease|target-min|z-bottom-nav)$");
        var used = Regex.Matches(QuickNavCss, @"var\(--tp-(?<name>[a-z0-9-]+)")
            .Select(match => match.Groups["name"].Value)
            .Distinct()
            .ToList();

        Assert.NotEmpty(used);
        Assert.All(used, name => Assert.Matches(allowed, name));
    }

    [Fact]
    public void ContentOffsetIsGatedToTheBarBelow768AndUsedByContentPadding()
    {
        Assert.Matches(
            @"@media \(max-width: 767\.98px\)\s*\{[^@]*?body:has\(\.quick-nav\)\s*\{[^}]*--tp-bottom-nav-offset:\s*var\(--tp-bottom-nav-height\);",
            App);
        Assert.Matches(@"\.app-content\s*\{[^}]*calc\(1\.25rem \+ var\(--tp-bottom-nav-offset\)\)", MainLayoutCss);
    }

    [Fact]
    public void ViewportMeta_IsUnchangedAndDoesNotOptIntoViewportFitCover()
    {
        Assert.Contains("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\" />", AppRazor);
        Assert.DoesNotContain("viewport-fit", AppRazor);
    }

    // ---- Never in the way: measured height, lifted chrome, text-focus hiding -----------------------------

    [Fact]
    public void Banner_UsesItsLayerTokenAndNoLongerALiteral()
    {
        Assert.Matches(@"#blazor-error-ui\s*\{[^}]*z-index:\s*var\(--tp-z-banner\);", MainLayoutCss);
        Assert.DoesNotMatch(@"z-index:\s*1000\b", MainLayoutCss);
    }

    [Fact]
    public void ChatButtonAndNotices_AreLiftedByTheBarOffset()
    {
        Assert.Contains("calc(var(--tp-bottom-nav-offset) + var(--tp-space-3))", ChatCss);
        Assert.Matches(@"\.trip-chat-activator\s*\{[^}]*bottom: max\(1rem, env\(safe-area-inset-bottom\), calc\(var\(--tp-bottom-nav-offset\)", ChatCss);
        Assert.Matches(@"\.feedback-host\s*\{[^}]*inset-block-end: calc\(var\(--tp-space-4\) \+ max\(env\(safe-area-inset-bottom, 0px\), var\(--tp-bottom-nav-offset\)\)\)", FeedbackCss);
    }

    [Fact]
    public void GlobalHooks_ReserveScrollSpaceAndHideTheBarForTextEntryAndTheChatPanel_BelowTheTabletBreakpoint()
    {
        Assert.Single(Regex.Matches(App, @"/\* ===== Bottom navigation \(047\) ===== \*/"));
        var section = App[App.IndexOf("Bottom navigation (047)", StringComparison.Ordinal)..];
        Assert.Single(Regex.Matches(section, @"@media \("));
        Assert.StartsWith("Bottom navigation (047) ===== */\n@media (max-width: 767.98px)", section.Replace("\r\n", "\n"));

        Assert.Contains("scroll-padding-block-end: var(--tp-bottom-nav-height)", section);
        Assert.Contains("body:has(.trip-chat-panel) .quick-nav", section);
        Assert.Contains("visibility: hidden", section);
        Assert.DoesNotContain("!important", section);

        var textEntry = section[section.IndexOf("body:has(:is(", StringComparison.Ordinal)..section.IndexOf(":focus) .quick-nav", StringComparison.Ordinal)];
        foreach (var type in new[] { "text", "search", "email", "url", "tel", "number", "password", "date", "time", "datetime-local", "month", "week" })
        {
            Assert.Contains($"[type=\"{type}\"]", textEntry);
        }

        Assert.Contains(":not([type])", textEntry);
        Assert.Contains("input:is(", textEntry);
        Assert.Contains(":not([readonly])", textEntry);
        Assert.Contains("textarea:not([readonly])", textEntry);
        Assert.Contains("[contenteditable]:not([contenteditable=\"false\"])", textEntry);
        foreach (var neverHidden in new[] { "checkbox", "radio", "button", "submit", "file", "range", "color" })
        {
            Assert.DoesNotContain($"[type=\"{neverHidden}\"]", textEntry);
        }
    }

    [Fact]
    public void MeasureScript_ExportsObserveAndDisposeAndStaysOutOfVisibilityAndViewportLogic()
    {
        Assert.Contains("export function observe(", QuickNavJs);
        Assert.Contains("export function dispose(", QuickNavJs);
        Assert.Contains("new ResizeObserver(", QuickNavJs);
        Assert.Contains(".disconnect()", QuickNavJs);
        Assert.Contains("--tp-bottom-nav-height", QuickNavJs);
        Assert.DoesNotMatch(@"matchMedia|[""']resize[""']|focusin|focusout|invokeMethodAsync", QuickNavJs);
        Assert.DoesNotMatch(@"innerWidth|\.matches\b", QuickNavJs);
    }

    [Fact]
    public void QuickNavComponent_ImportsTheModuleInAfterRenderAndDisposesIt()
    {
        Assert.Contains("OnAfterRenderAsync", QuickNavRazor);
        Assert.Contains("\"./js/quickNavigation.js\"", QuickNavRazor);
        Assert.Contains("\"observe\"", QuickNavRazor);
        Assert.Contains("\"dispose\"", QuickNavRazor);
        Assert.Contains("DisposeAsync", QuickNavRazor);
        Assert.Contains("JSDisconnectedException", QuickNavRazor);
        Assert.Contains("d-print-none", QuickNavRazor);
    }

    // ---- Crossing 768px --------------------------------------------------------------------------

    [Fact]
    public void SidebarScript_DeclaresThePhoneQueryRemovesItsListenerAndKeepsTheTabletQuery()
    {
        Assert.Contains("window.matchMedia(\"(max-width: 767.98px)\")", SidebarJs);
        Assert.Contains("window.matchMedia(\"(max-width: 991.98px)\")", SidebarJs);
        Assert.Contains("phoneMedia.addEventListener(\"change\", onPhoneViewportChanged)", SidebarJs);
        Assert.Contains("phoneMedia?.removeEventListener(\"change\", onPhoneViewportChanged)", FunctionBody(SidebarJs, "dispose"));
        Assert.Contains("phoneMedia = undefined;", FunctionBody(SidebarJs, "dispose"));
        Assert.Contains("document.addEventListener(\"focusin\", onFocusIn)", SidebarJs);
        Assert.Contains("document.removeEventListener(\"focusin\", onFocusIn)", FunctionBody(SidebarJs, "dispose"));
        Assert.Contains("OnViewportChanged", FunctionBody(SidebarJs, "onPhoneViewportChanged"));
        Assert.Contains("getElementById(\"main-content\")", FunctionBody(SidebarJs, "onPhoneViewportChanged"));
    }

    [Fact]
    public void TabletRules_AreUnchangedFrom768Up()
    {
        // The only 767.98px block is the additive one; the 991.98px drawer rules are still the sidebar's own.
        var tablet = NavMenuCss[NavMenuCss.IndexOf("@media (max-width: 991.98px) {", StringComparison.Ordinal)..NavMenuCss.IndexOf("/* Signed-in phones", StringComparison.Ordinal)];
        Assert.DoesNotContain("quick-nav", tablet);
        Assert.Contains(".sidebar-drawer-open .sidebar-toggle {", tablet);
        Assert.Contains(".sidebar-responsive-ready:not(.sidebar-drawer-open) .sidebar-content {", tablet);
    }

    // ---- More, the drawer, and the phone sidebar ----------------------------------------------------

    private static string FunctionBody(string script, string name)
    {
        var start = script.IndexOf($"function {name}(", StringComparison.Ordinal);
        Assert.True(start >= 0, $"No function {name}.");
        var next = script.IndexOf("\nfunction ", start + 1, StringComparison.Ordinal);
        var nextExport = script.IndexOf("\nexport function ", start + 1, StringComparison.Ordinal);
        var end = new[] { next, nextExport }.Where(index => index > 0).DefaultIfEmpty(script.Length).Min();
        return script[start..end];
    }

    [Fact]
    public void PhoneSidebarRules_AreScopedToTheQuickNavRootAndSitBelow768WithTheTabletRulesUntouched()
    {
        var block = Regex.Match(
            NavMenuCss,
            @"@media \(max-width: 767\.98px\)\s*\{(?<body>(?:[^{}]*\{[^{}]*\}\s*)+)\}").Groups["body"].Value;

        Assert.NotEmpty(block);
        Assert.Matches(@"\.sidebar-has-quick-nav \.sidebar-toggle\s*\{\s*display: none;", block);
        Assert.Matches(@"\.sidebar-has-quick-nav:not\(\.sidebar-drawer-open\)\s*\{\s*visibility: hidden;", block);
        foreach (var selector in Regex.Matches(block, @"(?<sel>[^{}]+)\{").Select(match => match.Groups["sel"].Value.Trim()))
        {
            Assert.StartsWith(".sidebar-has-quick-nav", selector);
        }

        Assert.Contains("@media (max-width: 991.98px) {", NavMenuCss);
        Assert.Contains(".sidebar-responsive-ready:not(.sidebar-drawer-open) .sidebar-content {", NavMenuCss);
        Assert.Single(Regex.Matches(NavMenuCss, @"@media \(max-width: 767\.98px\)"));
    }

    [Fact]
    public void PendingMore_HasADisabledLookThatClearsOnReady()
        => Assert.Matches(@"\.quick-nav-tab\[aria-disabled=""true""\]\s*\{[^}]*cursor: default;[^}]*opacity: \.65;", QuickNavCss);

    [Fact]
    public void FocusReturn_LooksUpMoreAtCallTimeAndNeverCachesItAtInitialize()
    {
        Assert.Contains("getElementById(\"quick-nav-more\")", SidebarJs);
        Assert.Contains("getElementById(\"quick-nav-more\")", FunctionBody(SidebarJs, "setOpen"));
        Assert.DoesNotContain("quick-nav-more", FunctionBody(SidebarJs, "initialize"));
        Assert.DoesNotMatch(@"^(let|const|var)\s.*quick-nav-more", SidebarJs);
    }

    // ---- Current-tab state, motion, and forced colors ---------------------------------------------

    [Fact]
    public void CurrentTab_DiffersByWeightAndTopEdgeAsWellAsColor()
    {
        var rule = Regex.Match(QuickNavCss, @"\.quick-nav-tab\[aria-current\]\s*\{(?<body>[^}]*)\}").Groups["body"].Value;

        Assert.Contains("var(--tp-nav-active-bg)", rule);
        Assert.Contains("var(--tp-weight-semibold)", rule);
        Assert.Matches(@"box-shadow:\s*inset 0 3px var\(--tp-nav-active-edge\)", rule);
        Assert.DoesNotMatch(@"\.quick-nav-primary\[aria-current\]", QuickNavCss);
    }

    [Fact]
    public void Bar_HasAForcedColorsBlockWithSystemColorsAndOnlyReducedMotionAwareTransitions()
    {
        var forced = Regex.Match(QuickNavCss, @"@media \(forced-colors: active\)\s*\{(?<body>.*)\}\s*$", RegexOptions.Singleline).Groups["body"].Value;
        Assert.Contains("CanvasText", forced);
        Assert.Contains("Highlight", forced);
        Assert.Contains("ButtonText", forced);
        Assert.DoesNotContain("var(--tp-", forced.Replace("var(--tp-border-width)", string.Empty));

        var withoutMotionBlock = Regex.Replace(
            QuickNavCss, @"@media \(prefers-reduced-motion: no-preference\)\s*\{.*?\n\}", string.Empty, RegexOptions.Singleline);
        Assert.DoesNotContain("transition", withoutMotionBlock);
        Assert.Contains("var(--tp-duration-fast)", QuickNavCss);
    }

    [Fact]
    public void Bar_UsesLogicalProperties()
    {
        Assert.Contains("inset-inline", QuickNavCss);
        Assert.Contains("inset-block-end", QuickNavCss);
        Assert.Contains("min-inline-size", QuickNavCss);
        Assert.DoesNotMatch(@"(?<![-\w])(left|right|bottom)\s*:", QuickNavCss);
    }

    // ---- Tokens and layers ------------------------------------------------------------------

    [Fact]
    public void Tokens_DeclareTheBarLayersAndHeightWithTheDocumentedValues()
    {
        Assert.Equal("1010", TokenValue("tp-z-bottom-nav"));
        Assert.Equal("1020", TokenValue("tp-z-banner"));
        Assert.Equal("calc(var(--tp-space-8) + env(safe-area-inset-bottom, 0px))", TokenValue("tp-bottom-nav-height"));
        Assert.Equal("0px", TokenValue("tp-bottom-nav-offset"));
    }

    [Fact]
    public void Layers_AreOrderedTopbarSidebarBottomNavBannerDrawerToast()
    {
        var order = new[] { "tp-z-topbar", "tp-z-sidebar", "tp-z-bottom-nav", "tp-z-banner", "tp-z-drawer", "tp-z-toast" }
            .Select(Layer)
            .ToArray();

        Assert.Equal(order.OrderBy(value => value), order);
        Assert.Equal(order.Distinct().Count(), order.Length);
    }

    [Fact]
    public void ChatLayers_SitAboveTheBarAndBelowTheDrawer()
    {
        var activator = Regex.Match(ChatCss, @"\.trip-chat-activator\s*\{[^}]*z-index:\s*(?<z>\d+);");
        var panel = Regex.Match(ChatCss, @"\.trip-chat-panel\s*\{[^}]*z-index:\s*(?<z>\d+);");
        Assert.True(activator.Success && panel.Success);

        foreach (var chat in new[] { activator, panel })
        {
            var z = int.Parse(chat.Groups["z"].Value, CultureInfo.InvariantCulture);
            Assert.True(z > Layer("tp-z-bottom-nav"));
            Assert.True(z > Layer("tp-z-banner"));
            Assert.True(z < Layer("tp-z-drawer"));
        }

        Assert.Equal(1040, int.Parse(activator.Groups["z"].Value, CultureInfo.InvariantCulture));
        Assert.Equal(1045, int.Parse(panel.Groups["z"].Value, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void ContractTokens_AllExistInTokensCss()
    {
        var contract = File.ReadAllText(Path.Combine(
            WebAssets.RepoRoot, "specs", "047-mobile-bottom-nav", "contracts", "bottom-navigation.md"));
        var section = Regex.Match(contract, @"## 6\. Tokens and custom properties(?<body>.*?)\n## 7\.", RegexOptions.Singleline).Groups["body"].Value;
        var names = Regex.Matches(section, @"`--(?<name>tp-[a-z0-9-]+)`").Select(match => match.Groups["name"].Value).Distinct().ToList();

        Assert.NotEmpty(names);
        foreach (var name in names)
        {
            Assert.Matches(@"--" + Regex.Escape(name) + @"\s*:", Tokens);
        }
    }
}
