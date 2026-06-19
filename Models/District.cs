using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace EyemekpazariCore.Models
{
    [Table("District")]
    public class District
    {
        public int? id { get; set; }
        public string? name { get; set; }
        public int province_id { get; set; }

        [ForeignKey("province_id")]
        public virtual Province? Province { get; set; }

        public virtual ICollection<Neighborhood>? Neighborhoods { get; set; }
    }
}
