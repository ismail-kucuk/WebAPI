using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

public class ProductViewModel
{
    [Required]
    public string Name { get; set; }

    [Required]
    public IFormFile ImageFile { get; set; }
}