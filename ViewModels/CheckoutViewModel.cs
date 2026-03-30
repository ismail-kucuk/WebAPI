using MyWebApp.Models;

namespace MyWebApp.ViewModels
{
    public class CheckoutViewModel
    {
        public List<CartItem> CartItems { get; set; } = new();
        public List<DeliveryAddress> Addresses { get; set; } = new();
        public int SelectedAddressId { get; set; }
    }
}