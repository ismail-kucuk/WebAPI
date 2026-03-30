using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyWebApp.Models;
using System.Security.Claims;

public class CartSummaryViewComponent : ViewComponent
{
    private readonly ApplicationDbContext _context;

    public CartSummaryViewComponent(ApplicationDbContext context)
    {
        _context = context;
    }

    /*************  ✨ Windsurf Command ⭐  *************/
    /// <summary>
    /// Returns the total quantity of items in the cart for the current user.
    /// </summary>
    /// <returns>A <see cref="ViewComponentResult"/> containing the total quantity of items in the cart.</returns>
    /*******  f3dfeeea-a0e0-49cb-bd6a-c60106984372  *******/
    public async Task<IViewComponentResult> InvokeAsync()
    {
        int cartItemCount = 0;

        string? userIdStr = HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        int? userId = null;

        if (int.TryParse(userIdStr, out int parsedId))
        {
            userId = parsedId;
        }

        string sessionId = GetCartKey();

       /* cartItemCount = await _context.CartItems
            .Where(ci =>
                (userId.HasValue && ci.UserId == userId) ||
                (!userId.HasValue && ci.SessionId == sessionId))
            .SumAsync(ci => ci.Quantity);
        */
        var cartItems = new List<CartItem>(); // Veritabanı kapalı olduğu için boş liste
        return View(cartItems.Count); // DOĞRU: Sadece eleman sayısını (int) gönderiyoruz
    }

    private string GetCartKey()
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        string? cartKey = HttpContext.Request.Cookies["CartKey"];

        if (string.IsNullOrEmpty(cartKey))
        {
            var rng = new Random();
            cartKey = new string(Enumerable.Repeat(chars, 10)
                .Select(s => s[rng.Next(s.Length)]).ToArray());

            HttpContext.Response.Cookies.Append("CartKey", cartKey, new CookieOptions
            {
                Expires = DateTimeOffset.Now.AddDays(30),
                IsEssential = true
            });
        }

        return cartKey;
    }
}