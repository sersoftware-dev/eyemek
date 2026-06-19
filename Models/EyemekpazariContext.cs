using EyemekpazariCore.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Diagnostics;

namespace EyemekpazariCore.Models
{
    public class EyemekpazariContext : DbContext
    {
        // Core'da constructor yapısı bu şekilde olmalıdır:
        public EyemekpazariContext(DbContextOptions<EyemekpazariContext> options)
            : base(options)
        {
        }

        public DbSet<Province> provinces { get; set; }
        public DbSet<District> district { get; set; }
        public DbSet<Neighborhood> neighborhoods { get; set; }
        public DbSet<Menus> Menus { get; set; }
        public DbSet<Restaurants2> Restaurants { get; set; }
        public DbSet<Prices> Prices { get; set; }
        public DbSet<Categories> Categories { get; set; }
        public DbSet<RestaurantNeighborhoods> RestaurantNeighborhoods { get; set; } // YENİ DbSet

        public DbSet<PaymentMethods2> paymentMethods { get; set; }

        public DbSet<Customers> Customers { get; set; }

        public DbSet<CustomerAddresses> CustomerAddresses { get; set; }
        public DbSet<Commissions> Commissions { get; set; } // YENİ
        public DbSet<Orders> Orders { get; set; } // YENİ  

        public DbSet<OrderItems> OrderItems { get; set; }
        public DbSet<OrderHistoryStatus> OrderHistoryStatus { get; set; } // YENİ
        public DbSet<OrderStatus> OrderStatuses { get; set; } // YENİ

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Bu döngü tüm tabloların 's' takısı almasını engeller,
            // sınıf adı neyse (District, Menus vb.) veritabanında o adı arar.
            foreach (var entity in modelBuilder.Model.GetEntityTypes())
            {
                entity.SetTableName(entity.DisplayName());
            }
        }
    }

}