using System.Threading.Tasks;

namespace EyemekpazariCore.Services
{
    public interface ISmsService
    {
        Task<(bool success, string message)> SendOtpAsync(string phoneNumber, string code);
        string GenerateOtpCode();
    }
}