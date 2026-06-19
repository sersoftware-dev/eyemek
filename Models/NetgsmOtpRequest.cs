namespace EyemekpazariCore.Models
{
    public class OtpRequest
    {
        public string? PhoneNumber { get; set; }
    }

    public class OtpVerifyRequest
    {
        public string? Code { get; set; }
    }
}