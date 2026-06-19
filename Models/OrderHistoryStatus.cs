using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Web;

namespace EyemekpazariCore.Models
{
    public class OrderHistoryStatus
    {
            [Key]
            public int Id { get; set; }
   
            public int OrderId { get; set; }
            public int Status { get; set; } // OrderStatus tablosundaki Id'yi tutacak
            public DateTime Date { get; set; }
   
            // Navigation Properties (İlişkili tablolar için, isteğe bağlı)
            [ForeignKey("OrderId")]
            public virtual Orders? Order { get; set; }
   
            // Status için, OrderStatus modeliniz varsa onu da bağlayabilirsiniz
            // [ForeignKey("Status")]
            // public virtual OrderStatus OrderStatus { get; set; }
    }
}