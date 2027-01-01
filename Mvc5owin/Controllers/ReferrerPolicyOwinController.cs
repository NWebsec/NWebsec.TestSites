// Copyright (c) André N. Klingsheim. See License.txt in the project root for license information.

using System.Web.Mvc;

namespace Mvc5owin.Controllers
{
    /// <summary>
    /// Placeholder actions. The Referrer-Policy header is set by the Owin middleware, configured per path in Startup.
    /// </summary>
    public class ReferrerPolicyOwinController : Controller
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
