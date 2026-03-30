using Microsoft.AspNetCore.Identity;
using System;

namespace MyWebApp.Models
{
    public class User : IdentityUser<int>
    {
        public string FullName { get; set; }


    }
}