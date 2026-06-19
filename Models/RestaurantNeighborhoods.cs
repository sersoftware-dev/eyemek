using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Web;

namespace EyemekpazariCore.Models
{
    public class RestaurantNeighborhoods
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("Restaurant")]
        public int RestaurantId { get; set; }
        public virtual Restaurants2? Restaurant { get; set; }
        [ForeignKey("Neighborhood")]
        public int NeighborhoodId { get; set; }
        public virtual Neighborhood? Neighborhood { get; set; }
        // Diğer alanlar...
        public bool IsActive { get; set; }

        public decimal MinBasketAmount { get; set; }

        public System.DateTime CreateDate { get; set; }


    }
}