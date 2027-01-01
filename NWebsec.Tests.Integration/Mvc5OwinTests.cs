// Copyright (c) André N. Klingsheim. See License.txt in the project root for license information.

using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace NWebsec.Tests.Integration
{
    public class Mvc5OwinTests : IDisposable
    {
        protected const string ReqFailed = "Request failed: ";
        protected HttpClient HttpClient;
        protected TestHelper Helper;
        private HttpClientHandler _handler;

        protected string BaseUri => TestSettings.Mvc5OwinBaseUri;

        public Mvc5OwinTests()
        {
            _handler = new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false };
            HttpClient = new HttpClient(_handler);
            Helper = new TestHelper();
        }

        public void Dispose()
        {
            HttpClient.Dispose();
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
        public async Task RedirectValidation_DefaultHttpsAllowed_Ok()
        {
            const string path = "/RedirectHttps/DefaultHttpsAllowed";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);
            await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal("https", response.Headers.Location.GetComponents(UriComponents.Scheme, UriFormat.UriEscaped));
        }

        [Fact]
        public async Task RedirectValidation_DefaultHttpsDenied_500()
        {
            const string path = "/RedirectHttps/DefaultHttpsDenied";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);
            var body = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.True(body.Contains("RedirectValidationException"), "RedirectValidationException not found in body.");
        }

        [Fact]
        public async Task RedirectValidation_CustomHttpsAllowed_Ok()
        {
            const string path = "/RedirectHttps/CustomHttpsAllowed";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);
            await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal("https", response.Headers.Location.GetComponents(UriComponents.Scheme, UriFormat.UriEscaped));
            Assert.Equal("4443", response.Headers.Location.GetComponents(UriComponents.Port, UriFormat.UriEscaped));
        }

        [Fact]
        public async Task RedirectValidation_CustomHttpsDenied_500()
        {
            const string path = "/RedirectHttps/CustomHttpsDenied";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);
            var body = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.True(body.Contains("RedirectValidationException"), "RedirectValidationException not found in body.");
        }

        [Fact]
        public async Task Hsts_EnabledOverHttp_NoHeader()
        {
            const string path = "/Hsts/Index";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            Assert.False(response.Headers.Contains("Strict-Transport-Security"), testUri.ToString());
        }

        [Fact]
        public async Task Hsts_EnabledOverHttps_SetsHeader()
        {
            const string path = "/Hsts/Index";
            var testUri = Helper.GetHttpsUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            Assert.True(response.Headers.Contains("Strict-Transport-Security"), testUri.ToString());
        }

        [Fact]
        public async Task Hsts_EnabledNoHttpsOnly_SetsHeader()
        {
            const string path = "/Hsts/NoHttpsOnly";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            Assert.True(response.Headers.Contains("Strict-Transport-Security"), testUri.ToString());
        }

        [Fact]
        public async Task Hsts_EnabledNoHttpsOnlyOverHttps_SetsHeader()
        {
            const string path = "/Hsts/NoHttpsOnly";
            var testUri = Helper.GetHttpsUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            Assert.True(response.Headers.Contains("Strict-Transport-Security"), testUri.ToString());
        }

        [Fact]
        public async Task HstsUpgradeInsecureRequests_ConformantUa_SetsHeader()
        {
            const string path = "/Hsts/UpgradeInsecureRequests";
            var testUri = Helper.GetHttpsUri(BaseUri, path);
            HttpClient.DefaultRequestHeaders.Add("Upgrade-Insecure-Requests", "1");

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            Assert.True(response.Headers.Contains("Strict-Transport-Security"), testUri.ToString());
        }

        [Fact]
        public async Task HstsUpgradeInsecureRequests_OldUa_NoHeader()
        {
            const string path = "/Hsts/UpgradeInsecureRequests";
            var testUri = Helper.GetHttpsUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            Assert.False(response.Headers.Contains("Strict-Transport-Security"), testUri.ToString());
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
        public async Task XRobotsTag_Enabled_SetsHeader()
        {
            const string path = "/XRobotsTag";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            Assert.True(response.Headers.Contains("X-Robots-Tag"), testUri.ToString());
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
        public async Task CspConfig_Enabled_SetsHeaders()
        {
            const string path = "/CspConfig";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var value = response.Headers.Single(h => h.Key.Equals("Content-Security-Policy")).Value.Single();
            Assert.Equal("default-src 'self';script-src configscripthost;media-src fromconfig", value);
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
        public async Task CspFullConfig_EnabledInConfig_SetsHeaders()
        {
            const string path = "/CspFullConfig";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);

            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);
            var cspHeader = response.Headers.GetValues("Content-Security-Policy").Single();
            const string expectedHeader = "default-src defaultsrcconfig;script-src scriptsrcconfig;object-src objectsrcconfig;style-src stylesrcconfig;img-src imgsrcconfig;media-src mediasrcconfig;frame-src framesrcconfig;font-src fontsrcconfig;connect-src connectsrcconfig;base-uri https://w-w.xn--tdaaaaaa.de/baseuri?p=a%3Bb%2C;child-src childsrcconfig;form-action formactionconfig;frame-ancestors frameancestorsconfig;plugin-types application/pdf;sandbox allow-forms allow-pointer-lock allow-popups allow-same-origin allow-scripts allow-top-navigation;report-uri /reporturi https://w-w.xn--tdaaaaaa.de/r%C3%A9port?p=a%3Bb%2C";
            Assert.Equal(expectedHeader, cspHeader);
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
        public async Task ReferrerPolicyOwin_NoReferrer_SetsHeader()
        {
            const string path = "/ReferrerPolicyOwin/NoReferrer";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);

            Assert.True(response.Headers.Contains("Referrer-Policy"), testUri.ToString());
            Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
        }

        [Fact]
        public async Task ReferrerPolicyOwin_NoReferrerWhenDowngrade_SetsHeader()
        {
            const string path = "/ReferrerPolicyOwin/NoReferrerWhenDowngrade";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);

            Assert.True(response.Headers.Contains("Referrer-Policy"), testUri.ToString());
            Assert.Equal("no-referrer-when-downgrade", response.Headers.GetValues("Referrer-Policy").Single());
        }

        [Fact]
        public async Task ReferrerPolicyOwin_SameOrigin_SetsHeader()
        {
            const string path = "/ReferrerPolicyOwin/SameOrigin";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);

            Assert.True(response.Headers.Contains("Referrer-Policy"), testUri.ToString());
            Assert.Equal("same-origin", response.Headers.GetValues("Referrer-Policy").Single());
        }

        [Fact]
        public async Task ReferrerPolicyOwin_Origin_SetsHeader()
        {
            const string path = "/ReferrerPolicyOwin/Origin";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);

            Assert.True(response.Headers.Contains("Referrer-Policy"), testUri.ToString());
            Assert.Equal("origin", response.Headers.GetValues("Referrer-Policy").Single());
        }

        [Fact]
        public async Task ReferrerPolicyOwin_StrictOrigin_SetsHeader()
        {
            const string path = "/ReferrerPolicyOwin/StrictOrigin";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);

            Assert.True(response.Headers.Contains("Referrer-Policy"), testUri.ToString());
            Assert.Equal("strict-origin", response.Headers.GetValues("Referrer-Policy").Single());
        }

        [Fact]
        public async Task ReferrerPolicyOwin_OriginWhenCrossOrigin_SetsHeader()
        {
            const string path = "/ReferrerPolicyOwin/OriginWhenCrossOrigin";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);

            Assert.True(response.Headers.Contains("Referrer-Policy"), testUri.ToString());
            Assert.Equal("origin-when-cross-origin", response.Headers.GetValues("Referrer-Policy").Single());
        }

        [Fact]
        public async Task ReferrerPolicyOwin_StrictOriginWhenCrossOrigin_SetsHeader()
        {
            const string path = "/ReferrerPolicyOwin/StrictOriginWhenCrossOrigin";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);

            Assert.True(response.Headers.Contains("Referrer-Policy"), testUri.ToString());
            Assert.Equal("strict-origin-when-cross-origin", response.Headers.GetValues("Referrer-Policy").Single());
        }

        [Fact]
        public async Task ReferrerPolicyOwin_UnsafeUrl_SetsHeader()
        {
            const string path = "/ReferrerPolicyOwin/UnsafeUrl";
            var testUri = Helper.GetUri(BaseUri, path);

            var response = await HttpClient.GetAsync(testUri);
            Assert.True(response.IsSuccessStatusCode, ReqFailed + testUri);

            Assert.True(response.Headers.Contains("Referrer-Policy"), testUri.ToString());
            Assert.Equal("unsafe-url", response.Headers.GetValues("Referrer-Policy").Single());
        }
    }
}