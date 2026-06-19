﻿using EyemekpazariCore.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EyemekpazariCore.Models
{
    public class Categories
    {
        public int Id { get; set; }

        public string? Name { get; set; }

        public virtual ICollection<Restaurants2> Restaurants { get; set; }
        public Categories() {
            this.Restaurants = new HashSet<Restaurants2>();
        }
    }
}