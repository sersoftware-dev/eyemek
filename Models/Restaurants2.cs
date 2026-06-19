using EyemekpazariCore.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Web;

namespace EyemekpazariCore.Models
{
    [Table("Restaurants2")]
    public class Restaurants2
    {
        [Key]
        public int Id { get; set; }

        public string? RestaurantName { get; set; }

        public string? Phone { get; set; }

        [Column("RestaurantAddress")]
        public string? RestaurantAddress { get; set; } // 🔥 düzeltilmiş

        public int CuisineType { get; set; }

        public int? InvoiceProvinceId { get; set; }
        public int? InvoiceDistrictId { get; set; }
        public int? InvoiceNeighborhoodId { get; set; }

        public bool Deleted {  get; set; }
        public virtual ICollection<Menus>? Menus { get; set; }

        [ForeignKey("CuisineType")]
        public virtual Categories? Categories { get; set; }


        [ForeignKey("InvoiceProvinceId")]
        public virtual Province? Province { get; set; }

        [ForeignKey("InvoiceDistrictId")]
        public virtual District? District { get; set; }

        public virtual ICollection<RestaurantNeighborhoods>? RestaurantNeighborhoods { get; set; }

    }
}