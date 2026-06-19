using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace EyemekpazariCore.Models
{
    [Table("Neighborhood")]
    public class Neighborhood
    {
        public int id { get; set; }
        public string? name { get; set; }
        public int province_id { get; set; }
        public int district_id { get; set; }

        [ForeignKey("district_id")]
        public virtual District? District { get; set; }

        public virtual ICollection<RestaurantNeighborhoods>? RestaurantNeighborhoods { get; set; }
    }
}
