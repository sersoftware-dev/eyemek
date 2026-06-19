using System.ComponentModel.DataAnnotations.Schema;
namespace EyemekpazariCore.Models;

public class CustomerAddresses
{
    public int Id { get; set; }

    [ForeignKey("CustomerId")]
    public int CustomerId { get; set; }
    public int ProvinceId { get; set; }
    public int DistrictId { get; set; }
    public int NeighborhoodId { get; set; }
    public string AddressDetail { get; set; }

    public string StreetName { get; set; }

    public string AddressTitle { get; set; } = string.Empty;

    public string? AvenueName { get; set; }

    public string? BuildingNo { get; set; }
    public string? FloorNo { get; set; }
    public string? ApartmentNo { get; set; }

    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    public bool IsDefault { get; set; } = false;

    public bool Status { get; set; } = true;
    public string? CustomerNote { get; set; }   
    public string? Company { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.Now;
    public DateTime UpdatedDate { get; set; } = DateTime.Now;

   
    public virtual Customers? Customer { get; set; }

    public virtual Province? Province { get; set; }
    public virtual District? District { get; set; }
    public virtual Neighborhood? Neighborhood { get; set; }
}