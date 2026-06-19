using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace EyemekpazariCore.Models
{
    [Table("Province")]
    public class Province
    {
        public int id { get; set; }
        public string? name { get; set; }
        public virtual ICollection<District>? Districts { get; set; }
    }
}
