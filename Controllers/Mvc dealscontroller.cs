// ================================================================
// PATH: ARS (MVC) → Controllers → DealsController.cs
// ================================================================
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace ARS.Controllers
{
    public class DealsController : Controller
    {
        private readonly ILogger<DealsController> _logger;

        public DealsController(ILogger<DealsController> logger)
        {
            _logger = logger;
        }

        private bool IsLoggedIn =>
            !string.IsNullOrEmpty(HttpContext.Session.GetString("UserEmail"));

        private HttpClient MakeClient()
        {
            var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback =
                    HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
            };
            var client = new HttpClient(handler);
            client.BaseAddress = new Uri("https://localhost:7088/");
            return client;
        }

        public async Task<IActionResult> Index()
        {
            if (!IsLoggedIn) return RedirectToAction("Login", "Auth");
            ViewBag.UserEmail = HttpContext.Session.GetString("UserEmail");

            try
            {
                using var client = MakeClient();

                // Fetch deals and coupons in parallel
                var dealsTask = client.GetAsync("api/deals");
                var couponsTask = client.GetAsync("api/deals/coupons");
                await Task.WhenAll(dealsTask, couponsTask);

                var dealsRes = await dealsTask;
                var couponsRes = await couponsTask;

                var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

                if (dealsRes.IsSuccessStatusCode)
                {
                    var json = await dealsRes.Content.ReadAsStringAsync();
                    ViewBag.Deals = JsonSerializer.Deserialize<List<Dictionary<string, JsonElement>>>(json, opts)
                                    ?? new List<Dictionary<string, JsonElement>>();
                }
                else ViewBag.Deals = new List<Dictionary<string, JsonElement>>();

                if (couponsRes.IsSuccessStatusCode)
                {
                    var json = await couponsRes.Content.ReadAsStringAsync();
                    ViewBag.Coupons = JsonSerializer.Deserialize<List<Dictionary<string, JsonElement>>>(json, opts)
                                      ?? new List<Dictionary<string, JsonElement>>();
                }
                else ViewBag.Coupons = new List<Dictionary<string, JsonElement>>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to fetch deals/coupons");
                ViewBag.Deals = new List<Dictionary<string, JsonElement>>();
                ViewBag.Coupons = new List<Dictionary<string, JsonElement>>();
            }

            return View();
        }
    }
}