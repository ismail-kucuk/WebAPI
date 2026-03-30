using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyWebApp.Models;
using MyWebApp.Services;
using System.Linq;

namespace MyWebApp.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")] // Sadece Admin rolüne sahip kullanıcılar erişebilir
    public class OrdersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailSender _emailSender;

        public OrdersController(ApplicationDbContext context, IEmailSender emailSender)
        {
            _context = context;
            _emailSender = emailSender;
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
        public IActionResult Index()
        {
            var orders = _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .ToList();
            return View(orders);
        }

        public IActionResult Details(int id)
        {
            var order = _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .FirstOrDefault(o => o.Id == id);

            if (order == null)
                return NotFound();

            return View(order);
        }
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var order = _context.Orders.FirstOrDefault(o => o.Id == id);
            if (order == null)
                return NotFound();

            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Order updatedOrder)
        {
            var order = await _context.Orders
                .Include(o => o.User)
                .FirstOrDefaultAsync(o => o.Id == updatedOrder.Id);

            if (order == null)
                return NotFound();

            order.Status = updatedOrder.Status;
            await _context.SaveChangesAsync();

            // 📬 Kullanıcı bilgilerini hazırla
            string email = "";
            string fullName = "Değerli Müşterimiz";

            if (order.User != null)
            {
                email = order.User.Email;
                fullName = order.User.FullName;
            }
            else if (!string.IsNullOrEmpty(order.SessionId))
            {
                var address = await _context.DeliveryAddresses
                    .FirstOrDefaultAsync(a => a.SessionId == order.SessionId);

                if (address != null)
                {
                    email = address.Email;
                    fullName = address.FullName;
                }
            }

            // 💌 Eğer email bulunabildiyse gönder
            if (!string.IsNullOrEmpty(email))
            {
                string subject = "Sipariş Durumunuz Güncellendi";

                string body = $@"
<html>
<body style='font-family:Segoe UI, Tahoma, Geneva, Verdana, sans-serif; background:#f8f9fa; margin:0; padding:20px;'>
  <div style='max-width:600px; margin:auto; background:#fff; border-radius:8px; box-shadow:0 0 10px rgba(0,0,0,0.1); padding:20px;'>

    <div style='text-align:center; margin-bottom:20px;'>
      <img src='cid:logoImage' alt='Logo' style='width:120px; height:auto;' />
    </div>

    <div style='font-size:16px; color:#333; line-height:1.5;'>
      <p>Merhaba <strong>{fullName}</strong>,</p>
      <p><strong>#{order.Id}</strong> numaralı siparişiniz <span style='color:green; font-weight:bold;'>{order.Status}</span> olarak güncellendi.</p>
      <p><strong>Toplam Tutar:</strong> {order.TotalAmount.ToString("C2")}</p>
      <div style='text-align:center; font-size:14px; color:#777; margin-top:40px;'>
        © 2025 Fersque. Tüm hakları saklıdır.
      </div>
    </div>
  </div>
</body>
</html>
";

                await _emailSender.SendEmailAsync(email, subject, body);
            }

            TempData["Success"] = "Sipariş durumu güncellendi ve mail gönderildi.";
            return RedirectToAction("Index");
        }
    }
}
