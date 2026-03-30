using Microsoft.AspNetCore.Authorization;
using MyWebApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyWebApp.Models;
using System.Linq;

namespace MyWebApp.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")] // Sadece Admin rolüne sahip kullanıcılar erişebilir
    public class DContactController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailSender _emailSender;

        public DContactController(ApplicationDbContext context, IEmailSender emailSender)
        {
            _context = context;
            _emailSender = emailSender;
        }
        // GET: Admin/DContact
        public async Task<IActionResult> Index()
        {
            var messages = await _context.ContactMessages
                                         .OrderByDescending(x => x.CreatedAt)
                                         .ToListAsync();

            return View(messages); // messages listesi view'e gönderilir
        }
        [HttpPost]
        [Area("Admin")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Reply(int messageId, string toEmail, string subject, string body)
        {
            var originalMessage = await _context.ContactMessages.FirstOrDefaultAsync(x => x.Id == messageId);
            if (originalMessage == null)
            {
                TempData["Error"] = "Mesaj bulunamadı.";
                return RedirectToAction("Index");
            }

            originalMessage.IsReplied = true;
            var name = originalMessage.Name ?? "Kullanıcı";

            string finalBody = $@"
        <p>Sayın <strong>{name}</strong>,</p>
        <p>Tarafımıza iletmiş olduğunuz destek talebinizle ilgili olarak aşağıdaki yanıtı sizinle paylaşıyoruz:</p>
        <hr />
        <p>{body}</p>
        <br />
        <p>İyi günler dileriz.<br/>Fersque Destek Ekibi</p>";

            await _emailSender.SendEmailAsync(toEmail, subject, finalBody);
            await _context.SaveChangesAsync();

            ViewBag.Success = $"{toEmail} adresine yanıt başarıyla gönderildi.";
            var messages = await _context.ContactMessages.ToListAsync();
            return View("Index", messages);
        }

    }
}