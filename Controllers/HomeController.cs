// ================================================================
// PATH: ARS (MVC) ? Controllers ? HomeController.cs
// REPLACE entire file with this
// ================================================================
using System.Diagnostics;
using ARS.Models;
using Microsoft.AspNetCore.Mvc;

namespace ARS.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        // ?? GET /Home/Index ??????????????????????????????????
        public IActionResult Index()
        {
            // ?? Session guard — redirect to login if not authenticated
            if (string.IsNullOrEmpty(HttpContext.Session.GetString("UserEmail")))
                return RedirectToAction("Login", "Auth");

            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}