// Copyright (c) André N. Klingsheim. See License.txt in the project root for license information.

using Microsoft.AspNetCore.Mvc;

namespace MvcCore.Controllers
{
    /// <summary>
    /// Placeholder actions. The Referrer-Policy header is set by the middleware, configured per path in Program.cs.
    /// </summary>
    public class ReferrerPolicyMiddlewareController : Controller
    {
        public ActionResult NoReferrer()
        {
            return View("Index");
        }

        public ActionResult NoReferrerWhenDowngrade()
        {
            return View("Index");
        }

        public ActionResult SameOrigin()
        {
            return View("Index");
        }

        public ActionResult Origin()
        {
            return View("Index");
        }

        public ActionResult StrictOrigin()
        {
            return View("Index");
        }

        public ActionResult OriginWhenCrossOrigin()
        {
            return View("Index");
        }

        public ActionResult StrictOriginWhenCrossOrigin()
        {
            return View("Index");
        }

        public ActionResult UnsafeUrl()
        {
            return View("Index");
        }
    }
}
