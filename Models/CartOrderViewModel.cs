public class CartOrderViewModel
{
    public List<CartItemInput> CartItems { get; set; }
}

public class CartItemInput
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
}