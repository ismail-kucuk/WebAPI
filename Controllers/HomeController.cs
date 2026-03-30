using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MyWebApp.Models;

namespace MyWebApp.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context;

        public HomeController(ILogger<HomeController> logger, ApplicationDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        public IActionResult Index()
        {
            //var products = _context.Products.ToList();
            var products = new List<Product>(); // Boş bir liste gönder
            return View(products);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult Basket()
        {
            return View();
        }




        public IActionResult Product(string category)
        {
            List<Product> products;

            if (string.IsNullOrEmpty(category))
            {
                // Kategori seçilmemişse tüm ürünleri getir
                products = _context.Products.ToList();
            }
            else
            {
                // Kategori seçilmişse sadece o kategoriye ait ürünleri getir
                products = _context.Products
                           .Where(p => p.Category == category)
                           .ToList();
            }

            return View(products);
        }
        public IActionResult ProductDetail(int id)
        {
            var product = _context.Products.FirstOrDefault(p => p.Id == id);
            if (product == null)
                return NotFound();

            var otherProducts = _context.Products
                                    .Where(p => p.Id != id)
                                    .ToList();

            var model = new ProductDetailViewModel
            {
                Product = product,
                OtherProducts = otherProducts
            };

            return View(model);
        }


        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}