using System.Collections.Generic;

namespace EyemekpazariCore.Models
{
    public class OrderRequest
    {
        public int RestaurantId { get; set; }
        public string Name { get; set; }
        public string Surname { get; set; }
        public string BuildingNo { get; set; }
        public string FloorNo { get; set; }
        public string ApartmentNo { get; set; }
        public string Company { get; set; }
        public string? CustomerNote { get; set; }
        public string PaymentMethod { get; set; } // "online", "card_at_door", "cash"
        public List<CartItemRequest> Items { get; set; }
        public LocationDataRequest Location { get; set; }
    }

    public class CartItemRequest
    {
        public int MenuId { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
    }

    public class LocationDataRequest
    {
        public string Neighborhood { get; set; }
        public string District { get; set; }
        public string Province { get; set; }
        public string FullAddress { get; set; }
        public string Street { get; set; }
        public string? Avenue { get; set; }
        public string StreetNumber { get; set; }
        public double? Lat { get; set; }
        public double? Lon { get; set; }
    }
}
