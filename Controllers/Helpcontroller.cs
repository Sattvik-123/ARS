// ================================================================
// PATH: ARS (MVC) → Controllers → HelpController.cs
// Right-click Controllers → Add → Class → HelpController.cs
// ================================================================
using Microsoft.AspNetCore.Mvc;

namespace ARS.Controllers
{
    public class HelpController : Controller
    {
        private bool IsLoggedIn =>
            !string.IsNullOrEmpty(HttpContext.Session.GetString("UserEmail"));

        public IActionResult Index()
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Auth");
            ViewBag.UserEmail = HttpContext.Session.GetString("UserEmail");
            return View();
        }
    }
}