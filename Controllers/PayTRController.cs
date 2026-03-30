using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using MyWebApp.Models;
using MyWebApp.Services;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;

namespace MyWebApp.Controllers
{
    public class PaymentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly OrderService _orderService;
        private readonly UserManager<User> _userManager;

        public PaymentController(ApplicationDbContext context, OrderService orderService, UserManager<User> userManager)
        {
            _context = context;
            _orderService = orderService;
            _userManager = userManager;
        }
        private string GetCartKey()
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            string? cartKey = Request.Cookies["CartKey"];

            if (string.IsNullOrEmpty(cartKey))
            {
                var rng = new Random();
                cartKey = new string(Enumerable.Repeat(chars, 10)
                    .Select(s => s[rng.Next(s.Length)]).ToArray());

                Response.Cookies.Append("CartKey", cartKey, new CookieOptions
                {
                    Expires = DateTimeOffset.Now.AddDays(30),
                    IsEssential = true
                });
            }

            return cartKey;
        }
        [HttpGet]
        public async Task<IActionResult> PaytrCheckout(string orderId = null)
        {
            // ⏱ Zaman aşımı kontrolü (1 dakikayı geçmişse session temizlenir)
            string startedAtStr = HttpContext.Session.GetString("PaymentStartedAt");
            if (!string.IsNullOrEmpty(startedAtStr) &&
                DateTime.TryParse(startedAtStr, out var startedAt))
            {
                var now = DateTime.UtcNow;
                var elapsed = now - startedAt;
                if (elapsed.TotalMinutes > 1)
                {
                    HttpContext.Session.SetString("PaymentStarted", "0");
                    HttpContext.Session.Remove("PaymentStartedAt");
                    HttpContext.Session.Remove("MerchantOid");
                }
            }

            // ✅ Eğer hala ödeme devam ediyor görünüyorsa engelle
            if (HttpContext.Session.GetString("PaymentStarted") == "1")
            {
                return Content("Ödeme işlemi zaten başlatılmış. Lütfen bekleyiniz...");
            }

            // Yeni ödeme başlatılıyor
            HttpContext.Session.SetString("PaymentStarted", "1");
            HttpContext.Session.SetString("PaymentStartedAt", DateTime.UtcNow.ToString("O")); // ISO datetime format

            // 🔒 PayTR API bilgileri
            string merchant_id = "585741";
            string merchant_key = "Bg3LWrrAPCFciE43";
            string merchant_salt = "ZFEJ1JiUUGQc1sm6";

            string? userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int? userId = null;
            if (int.TryParse(userIdStr, out var parsed))
                userId = parsed;

            string sessionId = GetCartKey();
            string user_ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
            string email = userId.HasValue
                ? (await _userManager.FindByIdAsync(userIdStr))?.Email ?? "misafir@example.com"
                : "misafir@example.com";
            string user_name = userId.HasValue
                ? (await _userManager.FindByIdAsync(userIdStr))?.UserName ?? "Kullanıcı"
                : "Misafir Kullanıcı";

            string user_address = "Türkiye";
            string user_phone = "905551234567";
            int selectedAddressId = HttpContext.Session.GetInt32("SelectedAddressId") ?? 0;

            string merchant_oid = HttpContext.Session.GetString("MerchantOid");
            if (string.IsNullOrEmpty(merchant_oid))
            {
                merchant_oid = $"{Guid.NewGuid():N}{(userId.HasValue ? $"U{userId}" : "")}A{selectedAddressId}";
                HttpContext.Session.SetString("MerchantOid", merchant_oid);
            }

            Console.WriteLine($"🔑 Merchant OID: {merchant_oid}");

            var cartItems = _context.CartItems
                .Include(ci => ci.Product)
                .Where(ci => (userId.HasValue && ci.UserId == userId) || (!userId.HasValue && ci.SessionId == sessionId))
                .ToList();

            int payment_amount = (int)(cartItems.Sum(ci => ci.Product.Price * ci.Quantity) * 100);
            if (payment_amount == 0)
                return Content("Ödeme tutarı sıfır olamaz.");

            string user_basket = JsonSerializer.Serialize(cartItems.Select(ci => new[] {
        ci.Product.Name,
        ci.Product.Price.ToString("F2", System.Globalization.CultureInfo.InvariantCulture),
        ci.Quantity.ToString()
    }));

            string success_url = "https://www.fersque.com/Orders/success";
            string fail_url = "https://www.fersque.com/Orders/fail";

            string hash_str = merchant_id + user_ip + merchant_oid + email + payment_amount.ToString()
                              + user_basket + "0" + "0" + "TL" + "1" + merchant_salt;

            string paytr_token = Convert.ToBase64String(
                new HMACSHA256(System.Text.Encoding.UTF8.GetBytes(merchant_key))
                .ComputeHash(System.Text.Encoding.UTF8.GetBytes(hash_str)));

            var postData = new Dictionary<string, string>
    {
        {"merchant_id", merchant_id},
        {"user_ip", user_ip},
        {"merchant_oid", merchant_oid},
        {"email", email},
        {"payment_amount", payment_amount.ToString()},
        {"paytr_token", paytr_token},
        {"user_basket", user_basket},
        {"debug_on", "1"},
        {"no_installment", "0"},
        {"max_installment", "0"},
        {"currency", "TL"},
        {"test_mode", "1"},
        {"user_name", user_name},
        {"user_address", user_address},
        {"user_phone", user_phone},
        {"merchant_ok_url", success_url},
        {"merchant_fail_url", fail_url}
    };

            using var client = new HttpClient();
            var response = await client.PostAsync("https://www.paytr.com/odeme/api/get-token", new FormUrlEncodedContent(postData));
            var result = await response.Content.ReadAsStringAsync();

            Console.WriteLine($"🧾 PayTR API Yanıtı: {result}");

            var json = JsonDocument.Parse(result);
            if (json.RootElement.GetProperty("status").GetString() == "success")
            {
                string token = json.RootElement.GetProperty("token").GetString();
                ViewBag.Token = token;
                return View("Checkout");
            }

            // ❌ Token alınamadıysa session'ları sıfırla
            HttpContext.Session.SetString("PaymentStarted", "0");
            HttpContext.Session.Remove("PaymentStartedAt");
            HttpContext.Session.Remove("MerchantOid");

            return Content("Token alınamadı: " + result);
        }
        [HttpPost]
        public async Task<IActionResult> Callback(
            [FromForm] string merchant_oid,
            [FromForm] string status,
            [FromForm] string payment_id,
            [FromForm] string payment_type,
            [FromForm] string total_amount)
        {
            try
            {
                Console.WriteLine("🔔 PAYTR CALLBACK GİRDİ");
                Console.WriteLine($"Merchant OID     : {merchant_oid}");
                Console.WriteLine($"Status           : {status}");

                // ⚠️ Zaten işlenmiş mi kontrol et
                bool alreadyProcessed = await _context.Payments.AnyAsync(p => p.MerchantOid == merchant_oid);
                if (alreadyProcessed)
                {
                    Console.WriteLine("⚠️ Bu merchant_oid zaten işlendi.");
                    return Content("OK");
                }

                if (status != "success")
                {
                    Console.WriteLine("❌ Ödeme başarısız.");
                    return Content("FAILED");
                }

                // Veritabanına kaydet
                var payment = Payment.FromPayTRCallback(
                    merchant_oid, payment_id, payment_type, status, total_amount,
                    JsonSerializer.Serialize(new { merchant_oid, status, payment_id, payment_type, total_amount })
                );
                _context.Payments.Add(payment);
                await _context.SaveChangesAsync();
                Console.WriteLine("💾 Ödeme veritabanına kaydedildi.");

                // merchant_oid'den userId ve addressId ayrıştır
                int? userId = null;
                int selectedAddressId = 0;
                int aIndex = merchant_oid.LastIndexOf("A");
                if (aIndex == -1)
                    return Content("selectedAddressId bilgisi yok.");

                string addressPart = merchant_oid[(aIndex + 1)..];
                if (!int.TryParse(addressPart, out selectedAddressId))
                    return Content("selectedAddressId parse hatası.");

                int uIndex = merchant_oid.LastIndexOf("U");
                if (uIndex != -1 && uIndex < aIndex)
                {
                    string userPart = merchant_oid[(uIndex + 1)..aIndex];
                    if (int.TryParse(userPart, out int parsedUserId))
                        userId = parsedUserId;
                }

                Console.WriteLine($"👤 userId: {(userId.HasValue ? userId.ToString() : "misafir")}");
                Console.WriteLine($"📦 selectedAddressId: {selectedAddressId}");
                Console.WriteLine($"📦 gönderilen merchant_oid: {merchant_oid}");

                await _orderService.TamamlaSiparisAsync(userId, selectedAddressId, merchant_oid);

                Console.WriteLine("✅ Sipariş tamamlandı.");

                return Content("OK");
            }
            catch (Exception ex)
            {
                Console.WriteLine("🔥 Hata oluştu: " + ex.Message);
                return Content("OK"); // her durumda OK dön ki tekrar gönderilmesin
            }
        }
        [HttpGet]
        public IActionResult Success()
        {
            return RedirectToAction("Success", "Orders");
        }

        [HttpGet]
        public IActionResult Fail()
        {
            return RedirectToAction("Fail", "Orders");
        }
    }
}