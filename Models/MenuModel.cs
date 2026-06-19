using EyemekpazariCore.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EyemekpazariCore.Models
{
    public class MenuModel
    {
        public Menus? menu { get; set; }
        public Prices? fiyatlar { get; set; }

        public Restaurants2? restaurants { get; set; }

        public District? district { get; set; }
        public Province? province { get; set; }
        public string? categoryName { get; set; }
        public int? categoryId { get; set; }
        public int? menuAdet { get; set; }
    }
}