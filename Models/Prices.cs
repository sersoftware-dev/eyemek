using EyemekpazariCore.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Web;

namespace EyemekpazariCore.Models
{
    [Table("Prices")]
    public class Prices
    {
        [Key]
        public int Id { get; set; }

        public int MenuId { get; set; }

        public int CreateUser { get; set; }
        public DateTime CreateDate { get; set; }

           public decimal Price { get; set; }   // 🔥 decimal

           public virtual Menus? Menu { get; set; }
    }
}