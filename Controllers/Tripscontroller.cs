using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace ARS.Controllers
{
    public class TripsController : Controller
    {
        private readonly IHttpClientFactory _httpFactory;
        private readonly ILogger<TripsController> _logger;

        public TripsController(IHttpClientFactory httpFactory, ILogger<TripsController> logger)
        {
            _httpFactory = httpFactory;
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
            var userId = HttpContext.Session.GetInt32("UserId") ?? 0;

            try
            {
                using var client = MakeClient();
                var response = await client.GetAsync($"api/bookings/user/{userId}");
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var bookings = JsonSerializer.Deserialize<List<Dictionary<string, JsonElement>>>(json,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    ViewBag.Bookings = bookings ?? new List<Dictionary<string, JsonElement>>();
                }
                else
                {
                    ViewBag.Bookings = new List<Dictionary<string, JsonElement>>();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to fetch bookings");
                ViewBag.Bookings = new List<Dictionary<string, JsonElement>>();
            }

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Cancel(int id)
        {
            if (!IsLoggedIn) return Unauthorized();
            try
            {
                using var client = MakeClient();
                var res = await client.PutAsync($"api/bookings/{id}/cancel", null);
                if (res.IsSuccessStatusCode)
                    return Ok(new { message = "Cancelled" });
                return StatusCode(500, "Cancel failed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Cancel failed");
                return StatusCode(500, ex.Message);
            }
        }
    }
}