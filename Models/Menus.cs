using EyemekpazariCore.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics;
using System.Linq;
using System.Web;

namespace EyemekpazariCore.Models
{
    [Table("Menus")]
    public class Menus
    {
        [Key]
        public int Id { get; set; }

        public int RestaurantId { get; set; }

        public string? MenuName { get; set; }
        public string? Description { get; set; }
        public string? LogoPath { get; set; }

        public bool IsActive { get; set; }   // 🔥 birebir

        public bool Deleted { get; set; }

        [Column("CategoryId")]
        public int? CategoryId { get; set; }

     
        public virtual Restaurants2? Restaurant { get; set; }
        public virtual ICollection<Prices>? Prices { get; set; }

        public Menus()
        {
            this.Prices = new HashSet<Prices>();
        }
    }
}