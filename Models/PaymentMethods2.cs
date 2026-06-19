using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Linq;
using System.Web;

namespace EyemekpazariCore.Models
{
    public class PaymentMethods2
    {
        public int ID {  get; set; }    
        public string? Name { get; set; }

        public bool Deleted { get; set; } 
    }
}