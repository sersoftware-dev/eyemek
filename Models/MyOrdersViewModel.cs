using System;
using System.Collections.Generic;

namespace EyemekpazariCore.Models
{
    public class MyOrdersViewModel
    {
        public List<MyOrderDto> ActiveOrders { get; set; } = new List<MyOrderDto>();
        public List<MyOrderDto> PassiveOrders { get; set; } = new List<MyOrderDto>();
    }

    public class MyOrderDto
    {
        public int OrderId { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? FinalStatusDate { get; set; }
        public string? RestaurantName { get; set; }
        public string? RestaurantPhone { get; set; }
        public string? DeliveryAddress { get; set; }
        public string? CustomerNote { get; set; }
        public decimal TotalPrice { get; set; }
        public int OrderStatusId { get; set; }
        public string? OrderStatusName { get; set; }
        public string? DistrictName { get; set; }
        public string? ProvinceName { get; set; }
        public List<MyOrderItemDto> Items { get; set; } = new List<MyOrderItemDto>();
    }

    public class MyOrderItemDto
    {
        public int Quantity { get; set; }
        public string? MenuName { get; set; }
        public string? MenuDescription { get; set; }
        public string? ImagePath { get; set; }
    }
}
