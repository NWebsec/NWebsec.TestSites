// Copyright (c) André N. Klingsheim. See License.txt in the project root for license information.


namespace NWebsec.Tests.Integration
{
    public class MvcCoreTests : MvcTestsBase
    {
        protected override string BaseUri => TestSettings.MvcCoreBaseUri;

        protected override bool SupportsClassicAspNetFeatures => false;
    }
}