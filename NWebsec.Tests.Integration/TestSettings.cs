// Copyright (c) André N. Klingsheim. See License.txt in the project root for license information.

namespace NWebsec.Tests.Integration
{
    /// <summary>
    /// Base URIs of the test sites. Each can be overridden with an environment variable of the same name,
    /// e.g. MvcCoreBaseUri=http://localhost:5000 to run the MvcCore tests against Kestrel.
    /// </summary>
    internal static class TestSettings
    {
        public static string Mvc5BaseUri => "http://localhost/Mvc5";
        public static string Mvc5OwinBaseUri => "http://localhost/Mvc5owin";
        public static string MvcCoreBaseUri => "http://localhost/MvcCore";
    }
}
