// Copyright (c) André N. Klingsheim. See License.txt in the project root for license information.

using System.Configuration;
using NUnit.Framework;

namespace NWebsec.Tests.Integration
{
    [TestFixture]
    public class MvcCoreTests : MvcTestsBase
    {
        protected override string BaseUri => ConfigurationManager.AppSettings["MvcCoreBaseUri"];

        protected override bool SupportsClassicAspNetFeatures => false;
    }
}