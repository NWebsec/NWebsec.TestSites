// Copyright (c) André N. Klingsheim. See License.txt in the project root for license information.

namespace NWebsec.Tests.Integration
{
    public class TestHelper
    {
        internal Uri GetUri(string baseUri, string path, string query = "")
        {
            var absoluteUri = new UriBuilder(baseUri);

            if (absoluteUri.Path.Equals("/")) absoluteUri.Path = path;
            else absoluteUri.Path += path;

            absoluteUri.Query = query;

            return Log(absoluteUri.Uri);
        }

        internal Uri GetHttpsUri(string baseUri, string path, string query = "")
        {
            var absoluteUri = new UriBuilder(baseUri);
            absoluteUri.Scheme = "https";
            absoluteUri.Port = 443;

            if (absoluteUri.Path.Equals("/")) absoluteUri.Path = path;
            else absoluteUri.Path += path;

            absoluteUri.Query = query;
            return Log(absoluteUri.Uri);
        }

        /// <summary>
        /// Writes the URI to the test output, which xUnit shows for failing tests.
        /// </summary>
        internal static Uri Log(Uri uri)
        {
            TestContext.Current.TestOutputHelper?.WriteLine($"Test URI: {uri}");
            return uri;
        }
    }
}
