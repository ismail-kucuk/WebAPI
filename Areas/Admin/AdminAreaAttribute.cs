using Microsoft.AspNetCore.Mvc;

namespace MyWebApp.Areas.Admin
{
    public class AdminAreaAttribute : AreaAttribute
    {
        public AdminAreaAttribute() : base("Admin")
        {
        }
    }
}