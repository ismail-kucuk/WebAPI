using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyWebApp.Models;
using System.Security.Claims;


public class AddressController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<User> _userManager;

    public AddressController(ApplicationDbContext context, UserManager<User> userManager)
    {
        _context = context;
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
    [HttpPost]
    public async Task<IActionResult> Add(DeliveryAddress model)
    {
        ModelState.Remove("UserId");

        string? userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        int? userId = null;
        if (int.TryParse(userIdStr, out var parsed))
            userId = parsed;

        string cartKey = GetCartKey();

        model.UserId = userId;
        model.SessionId = userId == null ? cartKey : null;
        model.User = null;

        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
            TempData["Error"] = "Adres eklenemedi: " + string.Join(", ", errors);
            return RedirectToAction("Checkout", "Cart");
        }

        _context.DeliveryAddresses.Add(model);
        await _context.SaveChangesAsync();

        return RedirectToAction("Checkout", "Cart");
    }
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        string? userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        int userId;

        if (!int.TryParse(userIdStr, out userId))
        {
            TempData["Error"] = "Geçersiz kullanıcı.";
            return RedirectToAction("Checkout", "Cart");
        }

        var userAddresses = await _context.DeliveryAddresses
            .Where(a => a.UserId == userId)
            .ToListAsync();

        if (userAddresses.Count == 1)
        {
            TempData["Error"] = "En az bir adresiniz bulunmalıdır. Bu adresi silemezsiniz.";
            return RedirectToAction("Checkout", "Cart");
        }

        var address = userAddresses.FirstOrDefault(a => a.Id == id);

        if (address == null)
        {
            TempData["Error"] = "Adres bulunamadı veya silme yetkiniz yok.";
            return RedirectToAction("Checkout", "Cart");
        }

        _context.DeliveryAddresses.Remove(address);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Adres başarıyla silindi.";
        return RedirectToAction("Checkout", "Cart");
    }
}