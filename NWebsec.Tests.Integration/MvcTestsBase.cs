// Copyright (c) André N. Klingsheim. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace NWebsec.Tests.Integration
{
    public abstract class MvcTestsBase : IDisposable
    {
        protected const string ReqFailed = "Request failed: ";
        protected HttpClient HttpClient;
        protected TestHelper Helper;
        private HttpClientHandler _handler;
        protected abstract string BaseUri { get; }

        /// <summary>
        /// False for sites where the classic ASP.NET-only features (built-in CSP report handler,
        /// session fixation protection) are not available, i.e. ASP.NET Core.
        /// </summary>
        protected virtual bool SupportsClassicAspNetFeatures => true;

        private void SkipIfClassicAspNetOnly()
        {
            if (!SupportsClassicAspNetFeatures)
            {
                Assert.Skip("Only supported on classic ASP.NET.");
            }
        }

        protected MvcTestsBase()
        {
            _handler = new HttpClientHandler { AllowAutoRedirect = false, UseCookies = true };
            HttpClient = new HttpClient(_handler);
            Helper = new TestHelper();
        }

        public void Dispose()
        {
            HttpClient.Dispose();
        }

        [Fact]
        public async Task MvcVersionHeader_NoHeaders()
        {
            var testUri = TestHelper.Log(new Uri(BaseUri));

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            Assert.DoesNotContain(response.Headers, x => x.Key.Equals("X-AspNetMvc-Version", StringComparison.InvariantCultureIgnoreCase));
        }

        [Fact]
        public async Task NoCacheHeaders_Enabled_SetsHeaders()
        {
            const string path = "/NoCacheHeaders";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cacheControlHeader = response.Headers.CacheControl;
            var pragmaHeader = response.Headers.Pragma;
            var expiresHeader = response.Content.Headers.GetValues("Expires").Single();
            Assert.True(cacheControlHeader.NoCache, testUri.ToString());
            Assert.True(cacheControlHeader.NoStore, testUri.ToString());
            Assert.True(cacheControlHeader.MustRevalidate, testUri.ToString());
            Assert.Equal("no-cache", pragmaHeader.Single().Name);
            Assert.Equal("-1", expiresHeader);
        }

        [Fact]
        public async Task NoCacheHeaders_Disabled_NoHeaders()
        {
            IEnumerable<string> values;
            const string path = "/NoCacheHeaders/Disabled";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cacheControlHeader = response.Headers.CacheControl;
            var pragmaHeader = response.Headers.Pragma;
            if (cacheControlHeader != null)
            {
                Assert.False(cacheControlHeader.NoCache, testUri.ToString());
                Assert.False(cacheControlHeader.NoStore, testUri.ToString());
                Assert.False(cacheControlHeader.MustRevalidate, testUri.ToString());
            }
            Assert.Empty(pragmaHeader);
            Assert.False(response.Content.Headers.TryGetValues("Expires", out values), testUri.ToString());
        }

        [Fact]
        public async Task RedirectValidation_EnabledAndRelative_Ok()
        {
            const string path = "/Redirect/Relative";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        }

        [Fact]
        public async Task RedirectValidation_EnabledAndSameSite_Ok()
        {
            const string path = "/Redirect/SameSite";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        }

        [Fact]
        public async Task RedirectValidation_EnabledAndWhitelistedSite_Ok()
        {
            const string path = "/Redirect/WhitelistedSite";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        }

        [Fact]
        public async Task RedirectValidation_EnabledAndDangerousSite_500()
        {
            const string path = "/Redirect/DangerousSite";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);
            var body = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.True(body.Contains("RedirectValidationException"), "RedirectValidationException not found in body.");
        }

        [Fact]
        public async Task RedirectValidation_DisabledAndDangerousSite_Ok()
        {
            const string path = "/Redirect/ValidationDisabledDangerousSite";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        }
        [Fact]
        public async Task XContentTypeOptions_Enabled_SetsHeaders()
        {
            const string path = "/XContentTypeOptions";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            Assert.True(response.Headers.Contains("X-Content-Type-Options"), testUri.ToString());
        }

        [Fact]
        public async Task XContentTypeOptions_Disabled_NoHeaders()
        {
            const string path = "/XContentTypeOptions/Disabled";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            Assert.False(response.Headers.Contains("X-Content-Type-Options"), testUri.ToString());
        }

        [Fact]
        public async Task XDownloadOptions_Enabled_SetsHeaders()
        {
            const string path = "/XDownloadOptions";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            Assert.True(response.Headers.Contains("X-Download-Options"), testUri.ToString());
        }

        [Fact]
        public async Task XDownloadOptions_Disabled_NoHeaders()
        {
            const string path = "/XDownloadOptions/Disabled";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            Assert.False(response.Headers.Contains("X-Download-Options"), testUri.ToString());
        }

        [Fact]
        public async Task XFrameOptions_Enabled_SetsHeaders()
        {
            const string path = "/XFrameOptions";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            Assert.True(response.Headers.Contains("X-Frame-Options"), testUri.ToString());
        }

        [Fact]
        public async Task XFrameOptions_Disabled_NoHeaders()
        {
            const string path = "/XFrameOptions/Disabled";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            Assert.False(response.Headers.Contains("X-Frame-Options"), testUri.ToString());
        }

        [Fact]
        public async Task XXssProtection_Enabled_SetsHeaders()
        {
            const string path = "/XXssProtection";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            Assert.True(response.Headers.Contains("X-Xss-Protection"), testUri.ToString());
        }

        [Fact]
        public async Task XXssProtection_Disabled_NoHeaders()
        {
            const string path = "/XXssProtection/Disabled";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            Assert.False(response.Headers.Contains("X-Xss-Protection"), testUri.ToString());
        }

        [Fact]
        public async Task Csp_Enabled_SetsHeaders()
        {
            const string path = "/Csp";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var value = response.Headers.Single(h => h.Key.Equals("Content-Security-Policy")).Value.Single();
            Assert.Equal("default-src 'self'", value);
        }

        //TODO Have a look at this for the next version
        //[Fact]
        public async Task Csp_EnabledAndRedirect_NoHeaders()
        {
            const string path = "/Csp/Redirect";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.StatusCode == HttpStatusCode.Redirect, ReqFailed + testUri);
            Assert.False(response.Headers.Contains("Content-Security-Policy"), testUri.ToString());
        }

        [Fact]
        public async Task Csp_UpgradeInsecureRequestsOldUa_NoRedirect()
        {
            const string path = "/CspUpgradeInsecureRequests";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var headerValue = response.Headers.Single(h => h.Key.Equals("Content-Security-Policy")).Value.Single();
            Assert.Equal("upgrade-insecure-requests", headerValue);
        }

        [Fact]
        public async Task Csp_UpgradeInsecureRequestsConformantUa_RedirectsToHttps()
        {
            const string path = "/CspUpgradeInsecureRequests";
            var testUri = Helper.GetUri(BaseUri, path);
            var expectedLocationUri = new UriBuilder(testUri) { Scheme = "https", Port = 443 }.Uri.AbsoluteUri;
            HttpClient.DefaultRequestHeaders.Add("Upgrade-Insecure-Requests", "1");

            var response = await HttpClient.GetAsync(testUri);

            Assert.Equal(HttpStatusCode.RedirectKeepVerb, response.StatusCode);
            Assert.Equal("Upgrade-Insecure-Requests", response.Headers.Vary.Single());
            Assert.Equal(expectedLocationUri, response.Headers.Location.AbsoluteUri);
        }

        [Fact]
        public async Task Csp_Disabled_NoHeaders()
        {
            const string path = "/Csp/Disabled";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            Assert.False(response.Headers.Contains("Content-Security-Policy"), testUri.ToString());
        }

        [Fact]
        public async Task CspReportOnly_Enabled_SetsHeaders()
        {
            const string path = "/CspReportOnly";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            Assert.True(response.Headers.Contains("Content-Security-Policy-Report-Only"), testUri.ToString());
        }

        [Fact]
        public async Task CspReportOnly_Disabled_NoHeaders()
        {
            const string path = "/CspReportOnly/Disabled";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            Assert.False(response.Headers.Contains("Content-Security-Policy-Report-Only"), testUri.ToString());
        }

        [Fact]
        public async Task CspFullConfig_EnabledInConfig_SetsHeaders()
        {
            const string path = "/CspFullConfig";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            const string expectedHeader = "default-src defaultsrcconfig;script-src scriptsrcconfig;object-src objectsrcconfig;style-src stylesrcconfig;img-src imgsrcconfig;media-src mediasrcconfig;frame-src framesrcconfig;font-src fontsrcconfig;connect-src connectsrcconfig;base-uri https://w-w.xn--tdaaaaaa.de/baseuri?p=a%3Bb%2C;child-src childsrcconfig;form-action formactionconfig;frame-ancestors frameancestorsconfig;sandbox allow-forms allow-pointer-lock allow-popups allow-same-origin allow-scripts allow-top-navigation;report-uri /reporturi https://w-w.xn--tdaaaaaa.de/r%C3%A9port?p=a%3Bb%2C";
            Assert.Equal(expectedHeader, cspHeader);
        }

        [Fact]
        public async Task CspConfig_EnabledInConfig_SetsHeaders()
        {
            const string path = "/CspConfig";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.True(cspHeader.Contains("media-src fromconfig"), testUri.ToString());
        }

        [Fact]
        public async Task CspConfig_SourcesInConfigAndInAttributeWithInheritSources_CombinesSources()
        {
            const string path = "/CspConfig/AddSource";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.True(cspHeader.Contains("script-src configscripthost attributescripthost;"), testUri.ToString());
        }

        [Fact]
        public async Task CspConfig_SourcesInConfigAndInAttributeWithInheritSourcesDisabled_OverridesSources()
        {
            const string path = "/CspConfig/OverrideSource";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.True(cspHeader.Contains("script-src attributescripthost;"), testUri.ToString());
        }

        [Fact]
        public async Task CspConfig_DisabledOnAction_NoHeader()
        {
            const string path = "/CspConfig/DisableCsp";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            Assert.DoesNotContain(response.Headers, h => h.Key.Equals("Content-Security-Policy"));
        }

        [Fact]
        public async Task CspConfig_ScriptSrcAllowInlineUnsafeEval_OverridesAllowInlineUnsafeEval()
        {
            const string path = "/CspConfig/ScriptSrcAllowInlineUnsafeEval";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            Assert.True(response.Headers.Contains("Content-Security-Policy"), testUri.ToString());
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.True(cspHeader.Contains("script-src 'unsafe-inline' 'unsafe-eval' configscripthost;"), testUri.ToString());
        }

        [Fact]
        public async Task CspDirectives_DefaultSrcEnabled_SetsHeader()
        {
            const string path = "/CspDirectives/DefaultSrc";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Equal("default-src 'self'", cspHeader);
        }

        [Fact]
        public async Task CspDirectives_DefaultSrcWithCustomIdnSourceEnabled_SetsHeader()
        {
            const string path = "/CspDirectives/DefaultSrcCustom";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Equal("default-src 'self' https://xn--tdaaaaaa.de", cspHeader);
        }

        [Fact]
        public async Task CspDirectives_ScriptSrcEnabled_SetsHeader()
        {
            const string path = "/CspDirectives/ScriptSrc";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Equal("script-src 'self'", cspHeader);
        }

        [Fact]
        public async Task CspDirectives_StyleSrcEnabled_SetsHeader()
        {
            const string path = "/CspDirectives/StyleSrc";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Equal("style-src 'self'", cspHeader);
        }

        [Fact]
        public async Task CspDirectives_ImgSrcEnabled_SetsHeader()
        {
            const string path = "/CspDirectives/ImgSrc";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Equal("img-src 'self'", cspHeader);
        }

        [Fact]
        public async Task CspDirectives_ConnectSrcEnabled_SetsHeader()
        {
            const string path = "/CspDirectives/ConnectSrc";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Equal("connect-src 'self'", cspHeader);
        }

        [Fact]
        public async Task CspDirectives_FontSrcEnabled_SetsHeader()
        {
            const string path = "/CspDirectives/FontSrc";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Equal("font-src 'self'", cspHeader);
        }

        [Fact]
        public async Task CspDirectives_FrameSrcEnabled_SetsHeader()
        {
            const string path = "/CspDirectives/FrameSrc";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Equal("frame-src 'self'", cspHeader);
        }

        [Fact]
        public async Task CspDirectives_MediaSrcEnabled_SetsHeader()
        {
            const string path = "/CspDirectives/MediaSrc";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Equal("media-src 'self'", cspHeader);
        }

        [Fact]
        public async Task CspDirectives_ObjectSrcEnabled_SetsHeader()
        {
            const string path = "/CspDirectives/ObjectSrc";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Equal("object-src 'self'", cspHeader);
        }

        [Fact]
        public async Task CspDirectives_FrameAncestorsEnabled_SetsHeader()
        {
            const string path = "/CspDirectives/FrameAncestors";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Equal("frame-ancestors 'self'", cspHeader);
        }

        [Fact]
        public async Task CspDirectives_BaseUriEnabled_SetsHeader()
        {
            const string path = "/CspDirectives/BaseUri";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Equal("base-uri 'self'", cspHeader);
        }

        [Fact]
        public async Task CspDirectives_ChildSrcEnabled_SetsHeader()
        {
            const string path = "/CspDirectives/ChildSrc";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Equal("child-src 'self'", cspHeader);
        }

        [Fact]
        public async Task CspDirectives_FormActionEnabled_SetsHeader()
        {
            const string path = "/CspDirectives/FormAction";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Equal("form-action 'self'", cspHeader);
        }

        [Fact]
        public async Task CspDirectives_PluginTypes_SetsHeader()
        {
            const string path = "/CspDirectives/PluginTypes";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Equal("plugin-types application/cspattribute", cspHeader);
        }

        [Fact]
        public async Task CspDirectives_PluginTypesHtmlHelperAndAttribute_SetsHeader()
        {
            const string path = "/CspDirectives/PluginTypesHtmlHelperAndAttribute";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var body = await response.Content.ReadAsStringAsync();

            var pluginTypeCaptures = Regex.Match(body, @"<embed type=""(.+)"" />").Groups;
            Assert.Equal(2, pluginTypeCaptures.Count);
            var pluginType = pluginTypeCaptures[1].Value;

            Assert.Equal("application/htmlhelper", pluginType);

            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Equal("plugin-types application/cspattribute application/htmlhelper", cspHeader);
        }

        [Fact]
        public async Task CspDirectives_PluginTypesHtmlHelper_SetsHeader()
        {
            const string path = "/CspDirectives/PluginTypesHtmlHelper";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Equal("plugin-types application/htmlhelper", cspHeader);
        }

        [Fact]
        public async Task CspDirectives_Sandbox_SetsHeader()
        {
            const string path = "/CspDirectives/Sandbox";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Equal("sandbox", cspHeader);
        }

        [Fact]
        public async Task CspDirectives_SandboxAllowScripts_SetsHeader()
        {
            const string path = "/CspDirectives/SandboxAllowScripts";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Equal("sandbox allow-scripts", cspHeader);
        }

        [Fact]
        public async Task CspDirectives_NoncesEnabled_SetsHeader()
        {
            const string path = "/CspDirectives/Nonces";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var body = await response.Content.ReadAsStringAsync();

            var scriptCaptures = Regex.Match(body, @"<script nonce=""(.+)"">").Groups;
            Assert.Equal(2, scriptCaptures.Count);
            var bodyScriptNonce = WebUtility.HtmlDecode(scriptCaptures[1].Value);

            var styleCaptures = Regex.Match(body, @"<style nonce=""(.+)"">").Groups;
            Assert.Equal(2, styleCaptures.Count);
            var bodyStyleNonce = WebUtility.HtmlDecode(styleCaptures[1].Value);

            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            var expectedDirective = String.Format("script-src 'nonce-{0}';style-src 'nonce-{1}'", bodyScriptNonce, bodyStyleNonce);
            Assert.Equal(expectedDirective, cspHeader);
        }

        [Fact]
        public async Task CspDirectives_ReportUriBuiltinEnabled_SetsHeader()
        {
            SkipIfClassicAspNetOnly();

            const string path = "/CspDirectives/ReportUriBuiltin";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.True(cspHeader.Contains("report-uri") && cspHeader.Contains("WebResource.axd"), testUri.ToString());
        }

        [Fact]
        public async Task CspDirectives_CustomReportUriEnabled_SetsHeader()
        {
            const string path = "/CspDirectives/ReportUriCustom";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Equal("default-src 'self';report-uri /reporturi", cspHeader);
        }

        [Fact]
        public async Task CspDirectives_CustomReportUriAbsolute_SetsHeader()
        {
            const string path = "/CspDirectives/ReportUriCustomAbsolute";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Equal("default-src 'self';report-uri https://cspreport.nwebsec.com/report", cspHeader);
        }

        [Fact]
        public async Task CspDirectives_CustomReportUriIdnAbsolute_SetsHeader()
        {
            const string path = "/CspDirectives/ReportUriCustomAbsoluteIdn";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Equal("default-src 'self';report-uri https://w-w.xn--tdaaaaaa.de/r%C3%A9port?p=a%3Bb%2C", cspHeader);
        }

        [Fact]
        public async Task CspDirectives_ReportUriOnly_NoHeader()
        {
            const string path = "/CspDirectives/ReportUriOnly";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            Assert.DoesNotContain(response.Headers, h => h.Key.Equals("Content-Security-Policy"));
        }

        [Fact]
        public async Task Csp_ViolationReportPost_Returns204()
        {
            SkipIfClassicAspNetOnly();

            const string path = "/WebResource.axd";
            var testUri = Helper.GetUri(BaseUri, path, "cspReport=true");
            var content =
                new StringContent(
                    "{\"csp-report\":{\"document-uri\":\"http://localhost:8000/DemoSiteWebForms/\",\"referrer\":\"\",\"violated-directive\":\"default-src 'none'\",\"original-policy\":\"default-src 'none'; report-uri /DemoSiteWebForms/WebResource.axd?cspReport=true\",\"blocked-uri\":\"http://localhost:8000/DemoSiteWebForms/Styles/Site.css\",\"status-code\":200}}");

            var response = await HttpClient.PostAsync(testUri, content);

            //var result = await response.Content.ReadAsStringAsync();
            //Assert.Fail(result);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }

        [Fact]
        public async Task Csp_GetOnViolationReportHandler_Returns400()
        {
            SkipIfClassicAspNetOnly();

            const string path = "/WebResource.axd?cspReport=true ";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task XRobotsTag_Disabled_NoHeader()
        {
            const string path = "/XRobotsTag/Disabled";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            Assert.DoesNotContain(response.Headers, h => h.Key.Equals("X-Robots-Tag"));
        }

        [Fact]
        public async Task XRobotsTag_NoIndex()
        {
            const string path = "/XRobotsTag/NoIndex";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var header = response.Headers.SingleOrDefault(h => h.Key.Equals("X-Robots-Tag"));
            Assert.True(header.Key != null, "X-Robots-Tag header not set in response.");
            Assert.Equal("noindex", header.Value.Single());
        }

        [Fact]
        public async Task XRobotsTag_NoFollow()
        {
            const string path = "/XRobotsTag/NoFollow";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var header = response.Headers.SingleOrDefault(h => h.Key.Equals("X-Robots-Tag"));
            Assert.True(header.Key != null, "X-Robots-Tag header not set in response.");
            Assert.Equal("nofollow", header.Value.Single());
        }

        [Fact]
        public async Task XRobotsTag_NoSnippet()
        {
            const string path = "/XRobotsTag/NoSnippet";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var header = response.Headers.SingleOrDefault(h => h.Key.Equals("X-Robots-Tag"));
            Assert.True(header.Key != null, "X-Robots-Tag header not set in response.");
            Assert.Equal("nosnippet", header.Value.Single());
        }

        [Fact]
        public async Task XRobotsTag_NoArchive()
        {
            const string path = "/XRobotsTag/NoArchive";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var header = response.Headers.SingleOrDefault(h => h.Key.Equals("X-Robots-Tag"));
            Assert.True(header.Key != null, "X-Robots-Tag header not set in response.");
            Assert.Equal("noarchive", header.Value.Single());
        }

        [Fact]
        public async Task XRobotsTag_NoOdp()
        {
            const string path = "/XRobotsTag/NoOdp";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var header = response.Headers.SingleOrDefault(h => h.Key.Equals("X-Robots-Tag"));
            Assert.True(header.Key != null, "X-Robots-Tag header not set in response.");
            Assert.Equal("noodp", header.Value.Single());
        }

        [Fact]
        public async Task XRobotsTag_NoTranslate()
        {
            const string path = "/XRobotsTag/NoTranslate";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var header = response.Headers.SingleOrDefault(h => h.Key.Equals("X-Robots-Tag"));
            Assert.True(header.Key != null, "X-Robots-Tag header not set in response.");
            Assert.Equal("notranslate", header.Value.Single());
        }

        [Fact]
        public async Task XRobotsTag_NoImageIndex()
        {
            const string path = "/XRobotsTag/NoImageIndex";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var header = response.Headers.SingleOrDefault(h => h.Key.Equals("X-Robots-Tag"));
            Assert.True(header.Key != null, "X-Robots-Tag header not set in response.");
            Assert.Equal("noimageindex", header.Value.Single());
        }

        [Fact]
        public async Task XRobotsTag_NoIndexNoFollow()
        {
            const string path = "/XRobotsTag/NoIndexNoFollow";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var header = response.Headers.SingleOrDefault(h => h.Key.Equals("X-Robots-Tag"));
            Assert.True(header.Key != null, "X-Robots-Tag header not set in response.");
            Assert.Equal("noindex, nofollow", header.Value.Single());
        }

        [Fact]
        public async Task SessionFixation_ReIssuesCookiesAfterAuthentication()
        {
            SkipIfClassicAspNetOnly();

            const string sessionPath = "/SessionFixation/SetSessionValue";
            var sessionTestUri = Helper.GetUri(BaseUri, sessionPath);

            //Anonymous user
            var response = await HttpClient.GetAsync(sessionTestUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + sessionTestUri);
            var sessionCookie = _handler.CookieContainer.GetCookies(new Uri(BaseUri))["ASP.NET_SessionId"];
            Assert.NotNull(sessionCookie);
            Assert.Equal(24, sessionCookie.Value.Length);

            const string path = "/SessionFixation/BecomeUserOne";
            var testUri = Helper.GetUri(BaseUri, path);

            //Become user1
            response = await HttpClient.GetAsync(testUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);

            var authCookieUser1 = _handler.CookieContainer.GetCookies(new Uri(BaseUri))[".ASPXAUTH"];
            Assert.NotNull(authCookieUser1);

            //Make request to trigger authenticated session id.
            response = await HttpClient.GetAsync(sessionTestUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + sessionTestUri);

            var sessionCookieUser1 = _handler.CookieContainer.GetCookies(new Uri(BaseUri))["ASP.NET_SessionId"];
            Assert.NotNull(sessionCookieUser1);
            Assert.True(24 < sessionCookieUser1.Value.Length, "Cookie length was not longer than 24, hence not an authenticated session id.");
        }

        [Fact]
        public async Task SessionFixation_ReIssuesCookiesWhenSwitchingUsers()
        {
            SkipIfClassicAspNetOnly();

            const string sessionPath = "/SessionFixation/SetSessionValue";
            var sessionTestUri = Helper.GetUri(BaseUri, sessionPath);

            var path = "/SessionFixation/BecomeUserOne";
            var testUri = Helper.GetUri(BaseUri, path);

            //Become user1
            var response = await HttpClient.GetAsync(testUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);

            var authCookieUser1 = _handler.CookieContainer.GetCookies(new Uri(BaseUri))[".ASPXAUTH"];
            Assert.NotNull(authCookieUser1);

            //Make request to trigger authenticated session id.
            response = await HttpClient.GetAsync(sessionTestUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + sessionTestUri);

            var sessionCookieUser1 = _handler.CookieContainer.GetCookies(new Uri(BaseUri))["ASP.NET_SessionId"];

            Assert.NotNull(sessionCookieUser1);
            Assert.True(24 < sessionCookieUser1.Value.Length, "Cookie length was not longer than 24, hence not an authenticated session id.");

            path = "/SessionFixation/BecomeUserTwo";
            testUri = Helper.GetUri(BaseUri, path);

            //Become user2
            response = await HttpClient.GetAsync(testUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);

            var authCookieUser2 = _handler.CookieContainer.GetCookies(new Uri(BaseUri))[".ASPXAUTH"];
            Assert.NotNull(authCookieUser2);
            Assert.NotEqual(authCookieUser1.Value, authCookieUser2.Value);

            //Make request to trigger authenticated session id for user 2.
            response = await HttpClient.GetAsync(sessionTestUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + sessionTestUri);

            var sessionCookieUser2 = _handler.CookieContainer.GetCookies(new Uri(BaseUri))["ASP.NET_SessionId"];
            Assert.NotNull(sessionCookieUser2);
            Assert.True(24 < sessionCookieUser2.Value.Length, "Cookie length was not longer than 24, hence not an authenticated session id.");
            Assert.NotEqual(sessionCookieUser1.Value, sessionCookieUser2.Value);
        }

        [Fact]
        public async Task SessionFixation_ReIssuesCookiesAfterLogout()
        {
            SkipIfClassicAspNetOnly();

            const string sessionPath = "/SessionFixation/SetSessionValue";
            var sessionTestUri = Helper.GetUri(BaseUri, sessionPath);

            const string path = "/SessionFixation/BecomeUserTwo";
            var testUri = Helper.GetUri(BaseUri, path);

            //Become user2
            var response = await HttpClient.GetAsync(testUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);

            var authCookieUser2 = _handler.CookieContainer.GetCookies(new Uri(BaseUri))[".ASPXAUTH"];
            Assert.NotNull(authCookieUser2);

            //Make request to trigger authenticated session id for user 2.
            response = await HttpClient.GetAsync(sessionTestUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + sessionTestUri);

            var sessionCookieUser2 = _handler.CookieContainer.GetCookies(new Uri(BaseUri))["ASP.NET_SessionId"];
            Assert.NotNull(sessionCookieUser2);
            Assert.True(24 < sessionCookieUser2.Value.Length, "Cookie length was not longer than 24, hence not an authenticated session id.");

            //Make request as anonymous user with authenticated session id.
            _handler = new HttpClientHandler { AllowAutoRedirect = false, UseCookies = true };
            _handler.CookieContainer.Add(sessionCookieUser2);
            HttpClient = new HttpClient(_handler);

            response = await HttpClient.GetAsync(sessionTestUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + sessionTestUri);

            var finalSessionCookie = _handler.CookieContainer.GetCookies(new Uri(BaseUri))["ASP.NET_SessionId"];
            Assert.NotNull(finalSessionCookie);
            Assert.Equal(24, finalSessionCookie.Value.Length);
        }

        [Fact]
        public async Task ReferrerPolicyMetaTag_NoReferrer_SetsMetatag()
        {
            const string path = "/ReferrerPolicyMetaTag/NoReferrer";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var body = await response.Content.ReadAsStringAsync();

            Assert.True(body.Contains(@"<meta name=""referrer"" content=""no-referrer"" />"), testUri.ToString());
        }

        [Fact]
        public async Task ReferrerPolicyMetaTag_NoReferrerWhenDowngrade_SetsMetatag()
        {
            const string path = "/ReferrerPolicyMetaTag/NoReferrerWhenDowngrade";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var body = await response.Content.ReadAsStringAsync();

            Assert.True(body.Contains(@"<meta name=""referrer"" content=""no-referrer-when-downgrade"" />"), testUri.ToString());
        }

        [Fact]
        public async Task ReferrerPolicyMetaTag_SameOrigin_SetsMetatag()
        {
            const string path = "/ReferrerPolicyMetaTag/SameOrigin";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var body = await response.Content.ReadAsStringAsync();

            Assert.True(body.Contains(@"<meta name=""referrer"" content=""same-origin"" />"), testUri.ToString());
        }

        [Fact]
        public async Task ReferrerPolicyMetaTag_Origin_SetsMetatag()
        {
            const string path = "/ReferrerPolicyMetaTag/Origin";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var body = await response.Content.ReadAsStringAsync();

            Assert.True(body.Contains(@"<meta name=""referrer"" content=""origin"" />"), testUri.ToString());
        }

        [Fact]
        public async Task ReferrerPolicyMetaTag_StrictOrigin_SetsMetatag()
        {
            const string path = "/ReferrerPolicyMetaTag/StrictOrigin";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var body = await response.Content.ReadAsStringAsync();

            Assert.True(body.Contains(@"<meta name=""referrer"" content=""strict-origin"" />"), testUri.ToString());
        }

        [Fact]
        public async Task ReferrerPolicyMetaTag_OriginWhenCrossOrigin_SetsMetatag()
        {
            const string path = "/ReferrerPolicyMetaTag/OriginWhenCrossOrigin";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var body = await response.Content.ReadAsStringAsync();

            Assert.True(body.Contains(@"<meta name=""referrer"" content=""origin-when-cross-origin"" />"), testUri.ToString());
        }

        [Fact]
        public async Task ReferrerPolicyMetaTag_StrictOriginWhenCrossOrigin_SetsMetatag()
        {
            const string path = "/ReferrerPolicyMetaTag/StrictOriginWhenCrossOrigin";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var body = await response.Content.ReadAsStringAsync();

            Assert.True(body.Contains(@"<meta name=""referrer"" content=""strict-origin-when-cross-origin"" />"), testUri.ToString());
        }

        [Fact]
        public async Task ReferrerPolicyMetaTag_UnsafeUrl_SetsMetatag()
        {
            const string path = "/ReferrerPolicyMetaTag/UnsafeUrl";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var body = await response.Content.ReadAsStringAsync();

            Assert.True(body.Contains(@"<meta name=""referrer"" content=""unsafe-url"" />"), testUri.ToString());
        }
    }
}
