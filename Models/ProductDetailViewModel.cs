using System.Collections.Generic;

namespace MyWebApp.Models
{
    public class ProductDetailViewModel
    {
        public Product Product { get; set; }
        public List<Product> OtherProducts { get; set; }
    }
}