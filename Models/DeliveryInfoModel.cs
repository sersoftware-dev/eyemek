using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace EyemekpazariCore.Models
{
    public class DeliveryInfoModel
    {
        public string FullName { get; set; }

        [Required(ErrorMessage = "Cep telefonu zorunludur")]
        [RegularExpression(
        @"^5(0[5-7]|[3-5]\d|6[0-5]|7[0-7]|8\d|9[0-9])\d{7}$",
        ErrorMessage = "Geçerli bir cep telefonu giriniz (5XXXXXXXXX)"
        )]
        public string MobilePhone { get; set; }

        public int ProvinceId { get; set; }
        public int DistrictId { get; set; }
        public int NeighborhoodId { get; set; }

        // Detaylı Adres Alanları
        public string StreetName { get; set; }    // Cadde / Sokak
        public string BuildingNo { get; set; }    // Bina No
        public string FloorNo { get; set; }       // Kat No
        public string ApartmentNo { get; set; }   // Daire No
        
        public string AddressText { get; set; }   // Kurye Notu vb. için kullanılabilir
        public string AddressDetail { get; set; } // Adres Tarifi (Opsiyonel)
        public string PaymentType { get; set; }
        
        public string AddressDisplayText { get; set; } // Navbar'da görünecek özet
    }
}