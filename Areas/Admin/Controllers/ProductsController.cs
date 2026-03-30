using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyWebApp.Models;
using Microsoft.EntityFrameworkCore;
using System.IO;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace MyWebApp.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ProductsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProductsController(ApplicationDbContext context)
        {
            _context = context;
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

        [HttpPost]
        public async Task<IActionResult> Add(Product model, string CroppedImageBase64, IFormFile VideoFile)
        {
            if (string.IsNullOrEmpty(CroppedImageBase64))
            {
                TempData["Error"] = "Lütfen geçerli bir resim seçin ve kırpın.";
                return View(model);
            }

            // Base64 verisini çöz
            var base64Data = CroppedImageBase64.Split(',')[1];
            var imageBytes = Convert.FromBase64String(base64Data);

            var fileName = Guid.NewGuid() + ".jpg";
            var uploadFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads/products");

            if (!Directory.Exists(uploadFolder))
                Directory.CreateDirectory(uploadFolder);

            var filePath = Path.Combine(uploadFolder, fileName);
            await System.IO.File.WriteAllBytesAsync(filePath, imageBytes);
            if (VideoFile == null || VideoFile.Length == 0)
            {
                TempData["Error"] = "Lütfen geçerli bir video seçin.";
                return View(model);
            }

            // Video için dosya adı ve klasör yolu
            var videoFileName = Guid.NewGuid() + Path.GetExtension(VideoFile.FileName);
            var videoUploadPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads/videos");

            if (!Directory.Exists(videoUploadPath))
                Directory.CreateDirectory(videoUploadPath);

            var fullVideoPath = Path.Combine(videoUploadPath, videoFileName);

            using (var stream = new FileStream(fullVideoPath, FileMode.Create))
            {
                await VideoFile.CopyToAsync(stream);
            }

            // Model'e video URL'si ver
            model.VideoUrl = "/uploads/videos/" + videoFileName;
            model.ImageUrl = "/uploads/products/" + fileName;
            model.CreatedAt = DateTime.Now;

            if (ModelState.IsValid)
            {
                _context.Products.Add(model);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Ürün başarıyla eklendi!";
                return RedirectToAction("Index");
            }

            TempData["Error"] = "Formda eksik alanlar var.";
            return View(model);
        }

        [HttpGet]
        public IActionResult Delete(int id)
        {
            var product = _context.Products.FirstOrDefault(p => p.Id == id);
            if (product == null)
                return NotFound();

            return View(product);
        }

        [HttpPost, ActionName("DeleteConfirmed")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var product = _context.Products.FirstOrDefault(p => p.Id == id);
            if (product == null)
                return NotFound();

            if (!string.IsNullOrEmpty(product.ImageUrl))
            {
                var imagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", product.ImageUrl.TrimStart('/').Replace("/", Path.DirectorySeparatorChar.ToString()));
                if (System.IO.File.Exists(imagePath))
                    System.IO.File.Delete(imagePath);
            }

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Ürün başarıyla silindi!";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            var product = _context.Products.FirstOrDefault(p => p.Id == id);
            if (product == null)
                return NotFound();

            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(Product model)
        {
            if (ModelState.IsValid)
            {
                var existingProduct = _context.Products.FirstOrDefault(p => p.Id == model.Id);
                if (existingProduct == null)
                    return NotFound();

                // Temel alanlar
                existingProduct.Name = model.Name;
                existingProduct.Price = model.Price;
                existingProduct.Stock = model.Stock;
                existingProduct.Category = model.Category;
                existingProduct.Description = model.Description;

                // Yeni eklenen alanlar
                existingProduct.Product_Content = model.Product_Content;
                existingProduct.Usage = model.Usage;
                existingProduct.Weight = model.Weight;

                _context.SaveChanges();
                TempData["Success"] = "Ürün başarıyla güncellendi!";
                return RedirectToAction("Index");
            }

            return View(model);
        }
    }
}