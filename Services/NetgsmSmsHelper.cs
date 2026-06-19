using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using System.Text.Json;

namespace EyemekpazariCore.Services
{
    public class NetgsmSmsHelper : ISmsService
    {
        private readonly string _userCode;
        private readonly string _password;
        private readonly string _header;
        private readonly HttpClient _httpClient;

        public NetgsmSmsHelper(IConfiguration configuration, HttpClient httpClient)
        {
            _userCode = configuration["NetgsmUserCode"];
            _password = configuration["NetgsmPassword"];
            _header = "ALPASLANKRY";
            _httpClient = httpClient;
        }

        public async Task<(bool success, string message)> SendOtpAsync(string phoneNumber, string code)
        {
            try
            {
                var url = "https://api.netgsm.com.tr/sms/rest/v2/otp";
                var authToken = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{_userCode}:{_password}"));

                var payload = new
                {
                    msgheader = _header,
                    appname = "ALPASLANKRY",
                    msg = $"Dogrulama Kodunuz: {code}",
                    no = phoneNumber
                };

                var request = new HttpRequestMessage(HttpMethod.Post, url);
                request.Headers.Authorization = new AuthenticationHeaderValue("Basic", authToken);
                request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

                var response = await _httpClient.SendAsync(request);
                var content = await response.Content.ReadAsStringAsync();
                
                if (response.IsSuccessStatusCode)
                {
                    return (true, "Başarılı");
                }
                
                // Return API error detail if possible
                return (false, $"SMS başarısız (Kod: {response.StatusCode}). Detay: {content}");
            }
            catch (Exception ex)
            {
                return (false, $"Sistem hatası: {ex.Message}");
            }
        }

        public string GenerateOtpCode()
        {
            return new Random().Next(100000, 999999).ToString();
        }
    }
}