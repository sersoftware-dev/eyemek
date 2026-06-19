using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EyemekpazariCore.Models
{
    public class CartItemModel
    {

        public int MenuId { get; set; }
        public string? MenuName { get; set; }

        public string? Description { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }

        public int RestaurantId { get; set; }
        public string? RestaurantName { get; set; }
    }
}