using EyemekpazariCore.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Web;

namespace EyemekpazariCore.Models
{
    public class OrderItems
    {
        [Key]
        public int Id { get; set; }

        public int OrderId { get; set; }
        public int MenuId { get; set; } 
        public int Quantity { get; set; }   
        public decimal Price { get; set; }

        [ForeignKey("OrderId")]
        public virtual Orders? Orders { get; set; }

        [ForeignKey("MenuId")]
        public virtual Menus? Menus { get; set; }
    }
}