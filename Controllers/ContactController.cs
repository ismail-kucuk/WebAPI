using Microsoft.AspNetCore.Mvc;
using MyWebApp.Models;

namespace MyWebApp.Controllers
{
    public class ContactController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ContactController(ApplicationDbContext context)
        {
            _context = context;
        }
        [HttpGet]
        public IActionResult Index()
        {
            var messages = _context.ContactMessages
                                   .OrderByDescending(m => m.CreatedAt)
                                   .ToList();

            return View(messages); // Bu, Index.cshtml'e gönderiliyor
        }
        [HttpGet]
        public IActionResult Add()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Add(ContactMessage messages)
        {
            messages.CreatedAt = DateTime.Now;
            _context.ContactMessages.Add(messages);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Mesaj başarıyla gönderildi.";
            return RedirectToAction("Index");
        }
    }
}