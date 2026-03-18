using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Text.Json;

namespace ARS.Controllers
{
    public class AuthController : Controller
    {
        private readonly ILogger<AuthController> _logger;

        public AuthController(ILogger<AuthController> logger)
        {
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Login()
        {
            if (!string.IsNullOrEmpty(HttpContext.Session.GetString("UserEmail")))
            {
                var role = HttpContext.Session.GetString("UserRole");
                return role == "Admin"
                    ? RedirectToAction("Index", "Admin")
                    : RedirectToAction("Index", "Home");
            }
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                TempData["Error"] = "Please enter email and password.";
                return View();
            }

            try
            {
                var handler = new HttpClientHandler
                {
                    ServerCertificateCustomValidationCallback =
                        HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
                };
                using var client = new HttpClient(handler);
                client.BaseAddress = new Uri("https://localhost:7088/");

                var payload = JsonSerializer.Serialize(new { email, password });
                var content = new StringContent(payload, Encoding.UTF8, "application/json");

                var response = await client.PostAsync("api/auth/login", content);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(json);
                    var root = doc.RootElement;

                    var userEmail = root.GetProperty("email").GetString() ?? email;
                    var userRole = root.GetProperty("role").GetString() ?? "Customer";
                    var userId = root.GetProperty("userId").GetInt32();

                    HttpContext.Session.SetString("UserEmail", userEmail);
                    HttpContext.Session.SetString("UserRole", userRole);
                    HttpContext.Session.SetInt32("UserId", userId);

                    return userRole == "Admin"
                        ? RedirectToAction("Index", "Admin")
                        : RedirectToAction("Index", "Home");
                }
                else
                {
                    TempData["Error"] = "Invalid email or password.";
                    return View();
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Cannot connect to ARS.API");
                TempData["Error"] = "Cannot connect to API. Make sure ARS.API is running on port 7088.";
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Login error");
                TempData["Error"] = "An unexpected error occurred.";
                return View();
            }
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        [HttpPost]
        public async Task<IActionResult> Register(string fullName, string email, string password, string confirmPassword)
        {
            // Client-side validations
            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                TempData["Error"] = "All fields are required.";
                TempData["AuthTab"] = "register";
                return RedirectToAction("Login");
            }

            if (password != confirmPassword)
            {
                TempData["Error"] = "Passwords do not match.";
                TempData["AuthTab"] = "register";
                return RedirectToAction("Login");
            }

            if (password.Length < 6)
            {
                TempData["Error"] = "Password must be at least 6 characters.";
                TempData["AuthTab"] = "register";
                return RedirectToAction("Login");
            }

            try
            {
                var handler = new HttpClientHandler
                {
                    ServerCertificateCustomValidationCallback =
                        HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
                };
                using var client = new HttpClient(handler);
                client.BaseAddress = new Uri("https://localhost:7088/");

                var payload = JsonSerializer.Serialize(new
                {
                    email = email.Trim().ToLower(),
                    password = password,
                    role = "Customer"
                });
                var content = new StringContent(payload, Encoding.UTF8, "application/json");
                var response = await client.PostAsync("api/auth/register", content);
                var json = await response.Content.ReadAsStringAsync();

                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                var success = root.TryGetProperty("success", out var s) && s.GetBoolean();
                var message = root.TryGetProperty("message", out var m) ? m.GetString() : "";

                if (success)
                {
                    TempData["Success"] = $"Account created successfully! Welcome, {fullName}. Please sign in.";
                    TempData["AuthTab"] = "login";
                }
                else
                {
                    TempData["Error"] = message ?? "Registration failed. Please try again.";
                    TempData["AuthTab"] = "register";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Register error");
                TempData["Error"] = "Could not connect to API. Make sure ARS.API is running.";
                TempData["AuthTab"] = "register";
            }

            return RedirectToAction("Login");
        }
    }
}