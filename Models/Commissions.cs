using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace EyemekpazariCore.Models
{
    public class Commissions
    {
        [Key]
        public int Id { get; set; }

        // Veritabanında decimal(18,2) -> C# decimal
        public decimal CommissionAmount { get; set; }
        public decimal AlpaslanGetirBasketAmount { get; set; }

        // Veritabanında float -> C# double (Hata buradaydı!)
        public double AlpaslanGetirDeliveryFeePerc { get; set; }

        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool Deleted { get; set; }

        // Diğer alanlar (Opsiyonel)
        public DateTime? CreateDate { get; set; }
        public int? CreateUser { get; set; }
    }
}