using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using MyWebApp.Models;
using System.Threading.Tasks;
using MyWebApp.Services;

namespace MyWebApp.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly IEmailSender _emailSender;

        public AccountController(UserManager<User> userManager, SignInManager<User> signInManager, IEmailSender emailSender)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _emailSender = emailSender;
        }

        public IActionResult LoginRegister()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(string email, string password, string fullName)
        {
            var user = new User
            {
                Id = 0, // EF Core kendisi otomatik verecekse bu şekilde
                UserName = email,
                Email = email,
                FullName = fullName
            };

            var result = await _userManager.CreateAsync(user, password);
            if (result.Succeeded)
            {
                await _signInManager.SignInAsync(user, isPersistent: false);
                return RedirectToAction("Index", "Home");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            return View("LoginRegister");
        }

        [HttpPost]
        public async Task<IActionResult> Login(string email, string password)
        {
            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                ViewBag.LoginError = "Geçersiz e-posta veya şifre.";
                return View("LoginRegister");
            }

            var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
            var passwordValid = await _userManager.CheckPasswordAsync(user, password);

            if (!passwordValid)
            {
                ViewBag.LoginError = "Geçersiz e-posta veya şifre.";
                return View("LoginRegister");
            }

            if (isAdmin)
            {
                // 6 haneli rastgele kod oluştur
                var code = new Random().Next(100000, 999999).ToString();

                // TempData ile bilgileri geçici sakla
                TempData["Email"] = email;
                TempData["Password"] = password;
                TempData["VerificationCode"] = code;
                TempData["SentTime"] = DateTime.UtcNow.ToString("o");

                // Mail gönder
                string htmlBody = $@"
            <h2>Yönetici Girişi Doğrulama</h2>
            <p>Giriş işlemini tamamlamak için aşağıdaki doğrulama kodunu kullanın:</p>
            <h3>{code}</h3>
            <br/>
            <img src='cid:logoImage' alt='Logo' width='150'/>
        ";

                await _emailSender.SendEmailAsync(user.Email, "Admin Giriş Doğrulama Kodu", htmlBody);

                return RedirectToAction("VerifyCode");
            }

            // Admin değilse direkt giriş
            await _signInManager.SignInAsync(user, isPersistent: false);
            return RedirectToAction("Index", "Home");
        }

        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("LoginRegister");
        }
        [HttpGet]
        public IActionResult VerifyCode()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> VerifyCode(string code)
        {
            if (TempData["VerificationCode"] == null || TempData["Email"] == null || TempData["Password"] == null)
            {
                return RedirectToAction("LoginRegister");
            }

            var expectedCode = TempData["VerificationCode"].ToString();
            var email = TempData["Email"].ToString();
            var password = TempData["Password"].ToString();

            if (code != expectedCode)
            {
                ViewBag.CodeError = "Doğrulama kodu yanlış.";
                return View();
            }

            var user = await _userManager.FindByEmailAsync(email);
            await _signInManager.SignInAsync(user, isPersistent: false);

            return RedirectToAction("Index", "Home");
        }
        [HttpPost]
        public async Task<IActionResult> ResendCode()
        {
            // Gecikme kontrolü
            if (DateTime.TryParse(TempData["SentTime"]?.ToString(), out var lastSent))
            {
                if ((DateTime.UtcNow - lastSent).TotalSeconds < 60)
                {
                    TempData.Keep(); // TempData içindekileri sakla (yoksa kaybolur)
                    ViewBag.Message = "Lütfen tekrar göndermek için biraz bekleyin.";
                    return RedirectToAction("VerifyCode");
                }
            }

            if (TempData["Email"] == null || TempData["Password"] == null)
                return RedirectToAction("LoginRegister");

            var email = TempData["Email"].ToString();
            var password = TempData["Password"].ToString();
            var user = await _userManager.FindByEmailAsync(email);

            var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
            var passwordValid = await _userManager.CheckPasswordAsync(user, password);

            if (!isAdmin || !passwordValid)
            {
                return RedirectToAction("LoginRegister");
            }

            // Yeni kod oluştur
            var code = new Random().Next(100000, 999999).ToString();

            // Güncel TempData
            TempData["VerificationCode"] = code;
            TempData["Email"] = email;
            TempData["Password"] = password;
            TempData["SentTime"] = DateTime.UtcNow.ToString("o");

            string htmlBody = $@"
        <h2>Yönetici Girişi Doğrulama (Yeniden)</h2>
        <p>Yeni doğrulama kodunuz:</p>
        <h3>{code}</h3>
        <br/>
        <img src='cid:logoImage' alt='Logo' width='150'/>
    ";

            await _emailSender.SendEmailAsync(email, "Yeniden: Admin Giriş Doğrulama Kodu", htmlBody);

            return RedirectToAction("VerifyCode");
        }
    }
}