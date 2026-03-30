// filepath: /Users/ismailkucuk/MyWebApp/Controllers/ProductController.cs
using Microsoft.AspNetCore.Mvc;
using MyWebApp.Models;

namespace MyWebApp.Controllers
{
    public class ProductController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProductController(ApplicationDbContext dbContext)
        {
            _context = dbContext;
        }

        public IActionResult Index()
        {
            var products = _context.Products.ToList();
            return View(products);
        }
        [HttpGet]
        public IActionResult Add()
        {
            return View();
        }
        [HttpGet]
        public IActionResult Search(string query)
        {
            if (string.IsNullOrEmpty(query))
                return Json(new List<Product>());

            var results = _context.Products
                .Where(p => p.Name.Contains(query)) // istersen .ToLower().Contains(query.ToLower()) yapabilirsin
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.ImageUrl
                })
                .Take(10)
                .ToList();

            return Json(results);
        }

        [HttpPost]
        public async Task<IActionResult> Add(Product model, IFormFile ImageFile)
        {
            if (ImageFile == null || ImageFile.Length == 0)
            {
                TempData["Error"] = "Lütfen geçerli bir resim seçin.";
                return View(model); // Hata mesajı ile formu tekrar göster
            }

            var fileName = Guid.NewGuid() + Path.GetExtension(ImageFile.FileName);
            var uploadFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads/products");

            // Yükleme klasörü yoksa oluşturuluyor
            if (!Directory.Exists(uploadFolder))
                Directory.CreateDirectory(uploadFolder);

            var filePath = Path.Combine(uploadFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await ImageFile.CopyToAsync(stream);
            }

            // Dosya yüklendikten sonra ImageUrl'yi atıyoruz
            model.ImageUrl = "/uploads/products/" + fileName;
            model.CreatedAt = DateTime.Now;

            // Model geçerli ise veritabanına kaydediyoruz
            if (ModelState.IsValid)
            {
                _context.Products.Add(model);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Ürün başarıyla eklendi!";
                return RedirectToAction("Index");
            }

            TempData["Error"] = "Formda eksik alanlar var.";
            return View(model); // Hata mesajı ile formu tekrar göster
        }
    }
}