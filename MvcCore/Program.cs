var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

// Paths with their own NWebsec configuration. The global configuration further down
// does not apply to them (e.g. the global redirect validation).
app.UseNWebsecFor("/RedirectHttps/DefaultHttpsAllowed", b => b.UseRedirectValidation(options => options.AllowSameHostRedirectsToHttps()));
app.UseNWebsecFor("/RedirectHttps/CustomHttpsDisallowed", b => b.UseRedirectValidation(options => options.AllowSameHostRedirectsToHttps()));
app.UseNWebsecFor("/RedirectHttps/CustomHttpsAllowed", b => b.UseRedirectValidation(options => options.AllowSameHostRedirectsToHttps(4444)));

// Redirect validation disabled.
app.UseNWebsecFor("/Redirect/ValidationDisabledDangerousSite", _ => { });

app.UseNWebsecFor("/Hsts/Index", b => b.UseHsts(options => options.MaxAge(days: 30).IncludeSubdomains()));
app.UseNWebsecFor("/Hsts/NoHttpsOnly", b => b.UseHsts(options => options.MaxAge(days: 30).IncludeSubdomains().AllResponses()));
app.UseNWebsecFor("/Hsts/UpgradeInsecureRequests", b => b.UseHsts(options => options.MaxAge(days: 30).UpgradeInsecureRequests()));

app.UseNWebsecFor("/CspUpgradeInsecureRequests", b => b.UseCsp(options => options.UpgradeInsecureRequests()));

app.UseNWebsecFor("/CspFullConfig", b => b.UseCsp(opts =>
{
    opts.BaseUris(o => o.CustomSources("https://w-w.üüüüüü.de/baseuri?p=a;b,"));
    opts.ChildSources(o => o.CustomSources("childsrcconfig"));
    opts.ConnectSources(o => o.CustomSources("connectsrcconfig"));
    opts.DefaultSources(o => o.CustomSources("defaultsrcconfig"));
    opts.FontSources(o => o.CustomSources("fontsrcconfig"));
    opts.FormActions(o => o.CustomSources("formactionconfig"));
    opts.FrameAncestors(o => o.CustomSources("frameancestorsconfig"));
    opts.FrameSources(o => o.CustomSources("framesrcconfig"));
    opts.ImageSources(o => o.CustomSources("imgsrcconfig"));
    opts.MediaSources(o => o.CustomSources("mediasrcconfig"));
    opts.ObjectSources(o => o.CustomSources("objectsrcconfig"));
    opts.Sandbox(o => o.AllowForms().AllowPointerLock().AllowPopups().AllowSameOrigin().AllowScripts().AllowTopNavigation());
    opts.ScriptSources(o => o.CustomSources("scriptsrcconfig"));
    opts.StyleSources(o => o.CustomSources("stylesrcconfig"));
    opts.ReportUris(o => o.Uris("/reporturi", "https://w-w.üüüüüü.de/réport?p=a;b,"));
}));

app.UseNWebsecFor("/CspConfig", b => b.UseCsp(opts =>
{
    opts.DefaultSources(o => o.Self());
    opts.ScriptSources(o => o.CustomSources("configscripthost"));
    opts.MediaSources(o => o.CustomSources("fromconfig"));
}));

app.UseNWebsecFor("/ReferrerPolicyMiddleware/NoReferrer", b => b.UseReferrerPolicy(options => options.NoReferrer()));
app.UseNWebsecFor("/ReferrerPolicyMiddleware/NoReferrerWhenDowngrade", b => b.UseReferrerPolicy(options => options.NoReferrerWhenDowngrade()));
app.UseNWebsecFor("/ReferrerPolicyMiddleware/SameOrigin", b => b.UseReferrerPolicy(options => options.SameOrigin()));
app.UseNWebsecFor("/ReferrerPolicyMiddleware/Origin", b => b.UseReferrerPolicy(options => options.Origin()));
app.UseNWebsecFor("/ReferrerPolicyMiddleware/StrictOrigin", b => b.UseReferrerPolicy(options => options.StrictOrigin()));
app.UseNWebsecFor("/ReferrerPolicyMiddleware/OriginWhenCrossOrigin", b => b.UseReferrerPolicy(options => options.OriginWhenCrossOrigin()));
app.UseNWebsecFor("/ReferrerPolicyMiddleware/StrictOriginWhenCrossOrigin", b => b.UseReferrerPolicy(options => options.StrictOriginWhenCrossOrigin()));
app.UseNWebsecFor("/ReferrerPolicyMiddleware/UnsafeUrl", b => b.UseReferrerPolicy(options => options.UnsafeUrl()));

app.UseWhen(context => !SeparatelyConfiguredPaths.Matches(context), b =>
{
    b.UseReferrerPolicy(options => options.NoReferrerWhenDowngrade());
    b.UseXContentTypeOptions();
    b.UseXDownloadOptions();
    b.UseXfo(options => options.SameOrigin());
    b.UseXRobotsTag(options => options.NoIndex().NoFollow());
    b.UseXXssProtection(options => options.EnabledWithBlockMode());
    b.UseRedirectValidation(options => options.AllowedDestinations("https://www.nwebsec.com", "https://nwebsec.codeplex.com/path"));
});

app.UseRouting();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

internal static class SeparatelyConfiguredPaths
{
    private static readonly List<PathString> Paths = new();

    public static void Add(PathString path) => Paths.Add(path);

    public static bool Matches(HttpContext context) =>
        Paths.Any(p => context.Request.Path.StartsWithSegments(p, StringComparison.OrdinalIgnoreCase));
}

internal static class ApplicationBuilderExtensions
{
    /// <summary>
    /// Runs the given middleware for requests below <paramref name="path"/>, which then continue
    /// through the main pipeline (to MVC) without the globally configured NWebsec middleware.
    /// </summary>
    public static IApplicationBuilder UseNWebsecFor(this IApplicationBuilder app, string path, Action<IApplicationBuilder> configure)
    {
        SeparatelyConfiguredPaths.Add(path);
        return app.UseWhen(
            context => context.Request.Path.StartsWithSegments(path, StringComparison.OrdinalIgnoreCase),
            configure);
    }
}
