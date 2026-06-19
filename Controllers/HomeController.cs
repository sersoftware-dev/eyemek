#nullable enable
using System.Diagnostics;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using EyemekpazariCore.Models;
using Microsoft.EntityFrameworkCore;
using EyemekpazariCore.Services;

namespace EyemekpazariCore.Controllers;

public class HomeController : Controller
{
    private readonly EyemekpazariContext _db;
    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ISmsService _smsService;

    public HomeController(EyemekpazariContext db, IConfiguration configuration, IHttpClientFactory httpClientFactory,
        ISmsService smsService)
    {
        _db = db;
        _configuration = configuration;
        _httpClientFactory = httpClientFactory;
        _smsService = smsService;
    }

    [HttpGet]
    public async Task<JsonResult> GetProvinces()
    {
        var provinces = await _db.provinces.OrderBy(p => p.name).ToListAsync();
        return Json(provinces);
    }

    [HttpGet]
    public async Task<JsonResult> GetDistricts(int provinceId)
    {
        var districts = await _db.district
            .Where(d => d.province_id == provinceId)
            .OrderBy(d => d.name)
            .ToListAsync();
        return Json(districts);
    }

    [HttpGet]
    public async Task<JsonResult> GetNeighborhoods(int districtId)
    {
        var neighborhoods = await _db.neighborhoods
            .Where(n => n.district_id == districtId)
            .OrderBy(n => n.name)
            .ToListAsync();
        return Json(neighborhoods);
    }

    [HttpGet]
    public async Task<JsonResult> ReverseGeocodeGoogle(double lat, double lon)
    {
        var apiKey = _configuration["GoogleMaps:ApiKey"];
        if (string.IsNullOrEmpty(apiKey))
        {
            return Json(new { success = false, message = "Google API anahtarı yapılandırılmamış." });
        }

        try
        {
            var client = _httpClientFactory.CreateClient();
            // Kısıtlamaları aşmak için Referer ekle
            client.DefaultRequestHeaders.Add("Referer", "https://test.e-yemekpazari.com/");

            var requestUrl =
                $"https://maps.googleapis.com/maps/api/geocode/json?latlng={lat.ToString(CultureInfo.InvariantCulture)},{lon.ToString(CultureInfo.InvariantCulture)}&language=tr&key={apiKey}";
            var responseMessage = await client.GetAsync(requestUrl);
            var responseContent = await responseMessage.Content.ReadAsStringAsync();

            // ... (rest of the code remains same)

            if (!responseMessage.IsSuccessStatusCode)
            {
                return Json(new
                {
                    success = false, message = "Google Geocoding API isteği başarısız.",
                    status = responseMessage.StatusCode.ToString(), detail = responseContent
                });
            }

            var response = System.Text.Json.JsonSerializer.Deserialize<GoogleGeocodeResponse>(responseContent);
            if (response == null)
            {
                return Json(new { success = false, message = "Google Geocoding API yanıtı boş." });
            }

            if (response.Status != "OK")
            {
                return Json(new
                {
                    success = false,
                    message = response.ErrorMessage ?? response.Status ?? "Google Geocoding başarısız.",
                    status = response.Status, detail = responseContent
                });
            }

            var result = response.Results?.FirstOrDefault();
            if (result == null)
            {
                return Json(new
                {
                    success = false, message = "Adres bulunamadı.", status = response.Status, detail = responseContent
                });
            }

            return Json(new
            {
                success = true,
                formattedAddress = result.FormattedAddress,
                detailedAddress = BuildDetailedAddress(result),
                neighborhood = GetAddressComponent(result, "administrative_area_level_4") ??
                               GetAddressComponent(result, "neighborhood") ??
                               GetAddressComponent(result, "sublocality_level_1") ?? "",
                district = GetAddressComponent(result, "administrative_area_level_2") ?? GetAddressComponent(result, "locality") ?? "",
                province = GetAddressComponent(result, "administrative_area_level_1") ?? "",
                street = GetAddressComponent(result, "route"),
                avenue = GetAddressComponent(result, "intersection"),
                streetNumber = GetAddressComponent(result, "street_number"),
                lat = result.Geometry?.Location?.Lat ?? 0,
                lon = result.Geometry?.Location?.Lng ?? 0
            });
        }
        catch (Exception ex)
        {
            return Json(new
                { success = false, message = "Google Geocoding isteği sırasında hata oluştu.", detail = ex.Message });
        }
    }

    [HttpGet]
    public async Task<JsonResult> CheckServiceArea(int restaurantId, string neighborhoodName, string districtName,
        string provinceName)
    {
        if (string.IsNullOrEmpty(neighborhoodName))
        {
            return Json(new { success = false, message = "Mahalle bilgisi bulunamadı." });
        }

        try
        {
            // Temizlik işlemleri
            var cleanNeighborhood = neighborhoodName.Replace(" Mahallesi", "", StringComparison.OrdinalIgnoreCase)
                .Replace(" Mh.", "", StringComparison.OrdinalIgnoreCase).Trim();
            var cleanDistrict = districtName?.Replace(" İlçesi", "", StringComparison.OrdinalIgnoreCase)
                ?.Replace(" İlçe", "", StringComparison.OrdinalIgnoreCase)?.Trim() ?? "";
            var cleanProvince = provinceName?.Trim() ?? "";

            // 1. İli Bul
            var province = await _db.provinces.FirstOrDefaultAsync(p =>
                p.name != null && (p.name.Contains(cleanProvince) || cleanProvince.Contains(p.name)));
            if (province == null)
            {
                return Json(new { success = false, message = "İl bilgisi sistemde bulunamadı." });
            }

            // 2. İlçeyi Bul (O ile ait olanlar içinden)
            var districts = await _db.district.Where(d => d.province_id == province.id).ToListAsync();
            var district = districts.FirstOrDefault(d =>
                d.name != null && (d.name.Contains(cleanDistrict, StringComparison.OrdinalIgnoreCase) ||
                                   cleanDistrict.Contains(d.name, StringComparison.OrdinalIgnoreCase)));

            if (district == null)
            {
                return Json(new { success = false, message = "İlçe bilgisi sistemde bulunamadı." });
            }

            // 3. Mahalleyi Bul (O ilçeye ait olanlar içinden)
            var neighborhoods = await _db.neighborhoods.Where(n => n.district_id == district.id).ToListAsync();
            var neighborhood = neighborhoods.FirstOrDefault(n => n.name != null && (
                n.name.Equals(cleanNeighborhood, StringComparison.OrdinalIgnoreCase) ||
                n.name.Contains(cleanNeighborhood, StringComparison.OrdinalIgnoreCase) ||
                cleanNeighborhood.Contains(n.name, StringComparison.OrdinalIgnoreCase)
            ));

            if (neighborhood == null)
            {
                return Json(new { success = false, message = "Mahalle bilgisi sistemde bulunamadı." });
            }

            // 4. Restoran bu mahalleye hizmet veriyor mu?
            var serviceArea = await _db.RestaurantNeighborhoods
                .FirstOrDefaultAsync(rn =>
                    rn.RestaurantId == restaurantId && rn.NeighborhoodId == neighborhood.id && rn.IsActive);

            if (serviceArea != null)
            {
                return Json(new
                {
                    success = true,
                    minBasketAmount = serviceArea.MinBasketAmount
                });
            }

            return Json(new
            {
                success = false,
                message =
                    $"Bulunduğunuz konuma ({cleanProvince}/{cleanDistrict}/{cleanNeighborhood}) restoran hizmet vermemektedir."
            });
        }
        catch (Exception ex)
        {
            return Json(new
                { success = false, message = "Hizmet alanı kontrolü sırasında hata oluştu.", detail = ex.Message });
        }
    }

    [HttpGet]
    public async Task<JsonResult> SearchAddressGoogle(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return Json(new { success = false });

        var apiKey = _configuration["GoogleMaps:ApiKey"];
        if (string.IsNullOrEmpty(apiKey))
        {
            return Json(new { success = false, message = "Google API anahtarı yapılandırılmamış." });
        }

        try
        {
            var client = _httpClientFactory.CreateClient();
            // Kısıtlamaları aşmak için Referer ekle
            client.DefaultRequestHeaders.Add("Referer", "https://test.e-yemekpazari.com/");

            // 1. Google Places Autocomplete API ile önerileri al
            var autocompleteUrl =
                $"https://maps.googleapis.com/maps/api/place/autocomplete/json?input={Uri.EscapeDataString(query)}&components=country:TR&language=tr&key={apiKey}";
            var autocompleteResponse = await client.GetAsync(autocompleteUrl);
            var autocompleteContent = await autocompleteResponse.Content.ReadAsStringAsync();
            var autocompleteResult =
                System.Text.Json.JsonSerializer.Deserialize<GooglePlacesAutocompleteResponse>(autocompleteContent);

            if (autocompleteResult?.Status == "OK" && autocompleteResult.Predictions != null &&
                autocompleteResult.Predictions.Any())
            {
                var searchResults = new List<AddressSearchResult>();

                foreach (var prediction in autocompleteResult.Predictions.Take(5))
                {
                    var detailsUrl =
                        $"https://maps.googleapis.com/maps/api/place/details/json?place_id={prediction.PlaceId}&language=tr&fields=formatted_address,address_components,geometry&key={apiKey}";
                    var detailsResponse = await client.GetAsync(detailsUrl);
                    var detailsContent = await detailsResponse.Content.ReadAsStringAsync();
                    var detailsResult =
                        System.Text.Json.JsonSerializer.Deserialize<GooglePlaceDetailsResponse>(detailsContent);

                    if (detailsResult?.Status == "OK" && detailsResult.Result != null)
                    {
                        var r = detailsResult.Result;
                        var geocodeResult = new GoogleGeocodeResult
                        {
                            FormattedAddress = r.FormattedAddress,
                            AddressComponents = r.AddressComponents,
                            Geometry = r.Geometry
                        };

                        searchResults.Add(new AddressSearchResult
                        {
                            formattedAddress = r.FormattedAddress,
                            detailedAddress = BuildDetailedAddress(geocodeResult),
                            neighborhood = GetAddressComponent(geocodeResult, "administrative_area_level_4") ??
                                           GetAddressComponent(geocodeResult, "neighborhood") ??
                                           GetAddressComponent(geocodeResult, "sublocality_level_1") ?? "",
                            district = GetAddressComponent(geocodeResult, "administrative_area_level_2") ?? GetAddressComponent(geocodeResult, "locality") ?? "",
                            province = GetAddressComponent(geocodeResult, "administrative_area_level_1") ?? "",
                            street = GetAddressComponent(geocodeResult, "route"),
                            avenue = GetAddressComponent(geocodeResult, "intersection"),
                            streetNumber = GetAddressComponent(geocodeResult, "street_number"),
                            lat = r.Geometry?.Location?.Lat ?? 0,
                            lon = r.Geometry?.Location?.Lng ?? 0
                        });
                    }
                }

                if (searchResults.Any())
                {
                    return Json(new { success = true, results = searchResults });
                }
            }
            else if (autocompleteResult != null && autocompleteResult.Status != "OK" &&
                     autocompleteResult.Status != "ZERO_RESULTS")
            {
                // Eğer hata ZERO_RESULTS değilse (yani teknik bir hata ise), hatayı dön
                return Json(new { success = false, message = $"Google Places Hatası: {autocompleteResult.Status}" });
            }

            // Places API sonuç vermezse eski Geocoding API yöntemini fallback olarak kullan
            var geocodeUrl =
                $"https://maps.googleapis.com/maps/api/geocode/json?address={Uri.EscapeDataString(query)}&components=country:TR&language=tr&key={apiKey}";
            var geocodeResponse = await client.GetAsync(geocodeUrl);
            var geocodeContent = await geocodeResponse.Content.ReadAsStringAsync();
            var response = System.Text.Json.JsonSerializer.Deserialize<GoogleGeocodeResponse>(geocodeContent);

            if (response?.Status == "OK" && response.Results != null)
            {
                var results = response.Results.Select(r => new AddressSearchResult
                {
                    formattedAddress = r.FormattedAddress,
                    detailedAddress = BuildDetailedAddress(r),
                    neighborhood = GetAddressComponent(r, "administrative_area_level_4") ??
                                   GetAddressComponent(r, "neighborhood") ??
                                   GetAddressComponent(r, "sublocality_level_1") ?? "",
                    district = GetAddressComponent(r, "administrative_area_level_2") ?? GetAddressComponent(r, "locality") ?? "",
                    province = GetAddressComponent(r, "administrative_area_level_1") ?? "",
                    street = GetAddressComponent(r, "route"),
                    avenue = GetAddressComponent(r, "intersection"),
                    streetNumber = GetAddressComponent(r, "street_number"),
                    lat = r.Geometry?.Location?.Lat ?? 0,
                    lon = r.Geometry?.Location?.Lng ?? 0
                }).ToList();

                return Json(new { success = true, results });
            }

            string finalMessage = response?.Status == "ZERO_RESULTS"
                ? "Sonuç bulunamadı."
                : $"Google Geocode Hatası: {response?.Status}";
            return Json(new { success = false, message = finalMessage });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = "Sistem hatası.", detail = ex.Message });
        }
    }

    private class GooglePlacesAutocompleteResponse
    {
        [JsonPropertyName("status")] public string? Status { get; set; }
        [JsonPropertyName("predictions")] public List<GooglePrediction>? Predictions { get; set; }
    }

    private class GooglePrediction
    {
        [JsonPropertyName("description")] public string? Description { get; set; }
        [JsonPropertyName("place_id")] public string? PlaceId { get; set; }
    }

    private class GooglePlaceDetailsResponse
    {
        [JsonPropertyName("status")] public string? Status { get; set; }
        [JsonPropertyName("result")] public GooglePlaceDetail? Result { get; set; }
    }

    private class GooglePlaceDetail
    {
        [JsonPropertyName("formatted_address")]
        public string? FormattedAddress { get; set; }

        [JsonPropertyName("address_components")]
        public List<GoogleAddressComponent>? AddressComponents { get; set; }

        [JsonPropertyName("geometry")] public GoogleGeometry? Geometry { get; set; }
    }

    public class GoogleAddressComponent
    {
        [JsonPropertyName("long_name")] public string? LongName { get; set; }
        [JsonPropertyName("short_name")] public string? ShortName { get; set; }
        [JsonPropertyName("types")] public List<string>? Types { get; set; }
    }

    public class GoogleGeometry
    {
        [JsonPropertyName("location")] public GoogleLocation? Location { get; set; }
    }

    public class GoogleLocation
    {
        [JsonPropertyName("lat")] public double Lat { get; set; }
        [JsonPropertyName("lng")] public double Lng { get; set; }
    }

    public class GoogleGeocodeResponse
    {
        [JsonPropertyName("status")] public string? Status { get; set; }
        [JsonPropertyName("error_message")] public string? ErrorMessage { get; set; }
        [JsonPropertyName("results")] public List<GoogleGeocodeResult>? Results { get; set; }
    }

    public class GoogleGeocodeResult
    {
        [JsonPropertyName("formatted_address")]
        public string? FormattedAddress { get; set; }

        [JsonPropertyName("address_components")]
        public List<GoogleAddressComponent>? AddressComponents { get; set; }

        [JsonPropertyName("geometry")] public GoogleGeometry? Geometry { get; set; }
    }

    public class AddressSearchResult
    {
        public string? formattedAddress { get; set; }
        public string? detailedAddress { get; set; }
        public string? neighborhood { get; set; }
        public string? district { get; set; }
        public string? province { get; set; }
        public string? street { get; set; }
        public string? avenue { get; set; }
        public string? streetNumber { get; set; }
        public double lat { get; set; }
        public double lon { get; set; }
    }

    private string? GetAddressComponent(GoogleGeocodeResult result, string type)
    {
        return result?.AddressComponents?.FirstOrDefault(c => c.Types != null && c.Types.Contains(type))?.LongName;
    }

    private string BuildDetailedAddress(GoogleGeocodeResult result)
    {
        if (result == null) return string.Empty;
        var parts = new List<string>();
        var neighborhood = GetAddressComponent(result, "neighborhood") ??
                           GetAddressComponent(result, "administrative_area_level_4");
        if (!string.IsNullOrEmpty(neighborhood)) parts.Add(neighborhood + (neighborhood.ToLower(new System.Globalization.CultureInfo("tr-TR")).Contains("mah") ? "" : " Mah."));
        var route = GetAddressComponent(result, "route");
        if (!string.IsNullOrEmpty(route)) parts.Add(route);
        var streetNumber = GetAddressComponent(result, "street_number");
        if (!string.IsNullOrEmpty(streetNumber)) parts.Add("No: " + streetNumber);
        
        var addr = string.Join(", ", parts);
        
        var district = GetAddressComponent(result, "administrative_area_level_2") ?? GetAddressComponent(result, "locality");
        var province = GetAddressComponent(result, "administrative_area_level_1");
        
        var regionParts = new List<string>();
        if (!string.IsNullOrEmpty(district)) regionParts.Add(district);
        if (!string.IsNullOrEmpty(province)) regionParts.Add(province);
        
        if (regionParts.Any()) addr += (string.IsNullOrEmpty(addr) ? "" : ", ") + string.Join(" / ", regionParts);
        
        return addr;
    }

    public async Task<IActionResult> Index(string? search, string? neighborhood, string? district, string? province)
    {
        var menusQuery = _db.Menus
            .Where(m => m.IsActive && !m.Deleted)
            .Include(m => m.Restaurant)
            .Include(m => m.Prices)
            .AsQueryable();

        // 2. NORMALİZASYON FONKSİYONU (Eşleşme için i/ı farkını ortadan kaldırır)
        string normalize(string? text) => (text ?? "").ToLower(new System.Globalization.CultureInfo("tr-TR"))
            .Replace("ı", "i") // Kritik: Kazımıye/Kazımiye farkını önler
            .Replace(" mahallesi", "").Replace(" mah.", "").Replace(" mh.", "")
            .Replace(" ilçesi", "").Replace(" ilçe", "").Trim();

        // 3. KONUM BAZLI FİLTRELEME
        int? targetNeighborhoodId = null;
        if (!string.IsNullOrEmpty(neighborhood))
        {
            var normNeighborhood = normalize(neighborhood);
            var normDistrict = normalize(district ?? "");

            var allNeighborhoods = await _db.neighborhoods
                .Include(n => n.District)
                .ThenInclude(d => d!.Province)
                .ToListAsync();

            // En doğru mahalleyi bul (Mahalle ismi içermeli VE İlçe ismi içermeli)
            var dbNeighborhood = allNeighborhoods.FirstOrDefault(n =>
                (normalize(n.name).Equals(normNeighborhood) || normalize(n.name).Contains(normNeighborhood) ||
                 normNeighborhood.Contains(normalize(n.name))) &&
                (string.IsNullOrEmpty(normDistrict) || (n.District != null &&
                                                        (normalize(n.District.name).Contains(normDistrict) ||
                                                         normDistrict.Contains(normalize(n.District.name)))))
            );

            if (dbNeighborhood != null)
            {
                targetNeighborhoodId = dbNeighborhood.id;
                ViewBag.SelectedNeighborhoodName = $"{dbNeighborhood.name} / {dbNeighborhood.District?.name}";
            }
        }

        // 4. HİZMET VEREN RESTORANLARI FİLTRELE
        if (targetNeighborhoodId.HasValue)
        {
            var servingRestaurantIds = await _db.RestaurantNeighborhoods
                .Where(rn => rn.NeighborhoodId == targetNeighborhoodId.Value && rn.IsActive)
                .Select(rn => rn.RestaurantId)
                .ToListAsync();

            var filteredMenus = await menusQuery
                .Where(m => m.Restaurant != null && !m.Restaurant.Deleted &&
                            servingRestaurantIds.Contains(m.Restaurant!.Id))
                .Select(m => new MenuModel
                {
                    menu = m,
                    restaurants = m.Restaurant,
                    fiyatlar = m.Prices!.FirstOrDefault(),
                    district = m.Restaurant != null ? m.Restaurant.District : null,
                    province = m.Restaurant != null ? m.Restaurant.Province : null
                }).ToListAsync();

            ViewBag.HasServingRestaurants = filteredMenus.Any();
            if (!filteredMenus.Any())
            {
                ViewBag.NoServingRestaurantsMessage =
                    $"Üzgünüz, seçtiğiniz konuma ({ViewBag.SelectedNeighborhoodName}) şu an hizmet veren aktif restoran bulunamadı.";
            }

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("~/Views/Restaurants/Restaurant.cshtml", filteredMenus);
            }

            return View(filteredMenus);
        }

        // 5. KONUM YOKSA TÜMÜNÜ GÖSTER
        if (!string.IsNullOrEmpty(search))
        {
            menusQuery = menusQuery.Where(m => m.MenuName != null && m.MenuName.ToLower().Contains(search.ToLower()));
        }

        var allMenus = await menusQuery
            .Where(m => m.Restaurant != null && !m.Restaurant.Deleted)
            .Select(m => new MenuModel
            {
                menu = m,
                restaurants = m.Restaurant,
                fiyatlar = m.Prices!.FirstOrDefault(),
                district = m.Restaurant != null ? m.Restaurant.District : null,
                province = m.Restaurant != null ? m.Restaurant.Province : null
            }).OrderBy(m => m.menu == null ? null : m.menu.MenuName).ToListAsync();

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        {
            return PartialView("~/Views/Restaurants/Restaurant.cshtml", allMenus);
        }

        return View(allMenus);
    }

    public async Task<IActionResult> Menu(int restaurantId)
    {
        var restaurant = await _db.Restaurants
            .Include(r => r.District)
            .Include(r => r.Province)
            .FirstOrDefaultAsync(r => r.Id == restaurantId);

        if (restaurant == null)
        {
            return NotFound();
        }

        var menus = await (from m in _db.Menus
            where m.RestaurantId == restaurantId && m.IsActive && !m.Deleted
            join c in _db.Categories on m.CategoryId equals c.Id into categoryGroup
            from cat in categoryGroup.DefaultIfEmpty()
            select new MenuModel
            {
                menu = m,
                categoryId = cat != null ? cat.Id : 0,
                categoryName = cat != null ? cat.Name : "Diğer",
                fiyatlar = m.Prices != null ? m.Prices.OrderByDescending(p => p.CreateDate).FirstOrDefault() : null,
                restaurants = restaurant
            }).ToListAsync();

        ViewBag.Restaurant = restaurant;
        return View("~/Views/Menus/Menu.cshtml", menus);
    }

    [HttpPost]
    public async Task<JsonResult> SendOtp([FromBody] OtpRequest request)
    {
        if (string.IsNullOrEmpty(request?.PhoneNumber))
        {
            return Json(new { success = false, message = "Telefon numarası geçersiz." });
        }

        var code = _smsService.GenerateOtpCode(); // Normalde rastgele kod üret
        bool smsSentSuccessfully = false;
        string? errorMessage = null;

        // Özel test numarası için SMS göndermeyi atla ve OTP'yi '1' olarak ayarla
        if (request.PhoneNumber == "05313064691") // Belirtilen özel numara
        {
            code = "111111"; // Test için OTP'yi '1' olarak ayarla
            smsSentSuccessfully = true; // SMS gönderilmiş gibi davran
            Console.WriteLine($"TEST MODE: OTP '1' for {request.PhoneNumber} (SMS skipped)"); // Konsola bilgi yaz
        }
        else
        {
            var result = await _smsService.SendOtpAsync(request.PhoneNumber, code);
            smsSentSuccessfully = result.success;
            errorMessage = result.message;
        }

        if (smsSentSuccessfully)
        {
            HttpContext.Session.SetString("RestoranOtp", code);
            HttpContext.Session.SetString("VerifiedPhone", request.PhoneNumber); // For checkout reference
            return Json(new { success = true, message = "Doğrulama kodu gönderildi." });
        }

        return Json(new { success = false, message = errorMessage ?? "Doğrulama kodu gönderilemedi." });
    }

    [HttpPost]
    public async Task<JsonResult> VerifyOtp([FromBody] OtpVerifyRequest request)
    {
        if (string.IsNullOrEmpty(request?.Code))
        {
            return Json(new { success = false, message = "Lütfen kodu girin." });
        }

        var savedCode = HttpContext.Session.GetString("RestoranOtp");
        if (string.IsNullOrEmpty(savedCode))
        {
            return Json(new { success = false, message = "Kodun süresi dolmuş veya geçersiz. Lütfen tekrar deneyin." });
        }

        if (savedCode == request.Code)
        {
            // Clear the OTP code from session so it cannot be reused
            HttpContext.Session.Remove("RestoranOtp");
            HttpContext.Session.SetString("IsPhoneVerified", "true");

            // Müşteri daha önce kayıtlıysa bilgilerini Session'a alarak otomatik oturum aç
            var phone = HttpContext.Session.GetString("VerifiedPhone");
            if (!string.IsNullOrEmpty(phone))
            {
                var customer = await _db.Customers.Include(c => c.customerAddresses)
                    .FirstOrDefaultAsync(c => c.MobilePhone == phone);
                
                if (customer != null)
                {
                    HttpContext.Session.SetInt32("CustomerId", customer.Id);
                    var firstName = customer.FullName?.Split(' ').FirstOrDefault() ?? "";
                    HttpContext.Session.SetString("CustomerName", firstName);
                }
            }

            return Json(new { success = true, message = "Doğrulama başarılı." });
        }

        return Json(new { success = false, message = "Girdiğiniz kod hatalı." });
    }

    public async Task<IActionResult> CheckoutLogin(int restaurantId)
    {
        var restaurant = await _db.Restaurants.FirstOrDefaultAsync(r => r.Id == restaurantId);
        ViewBag.RestaurantName = restaurant?.RestaurantName ?? "Restoran";

        ViewBag.RestaurantId = restaurantId;
        return View();
    }

    public async Task<IActionResult> MyOrders()
    {
        var customerId = HttpContext.Session.GetInt32("CustomerId");
        if (customerId == null)
        {
            return RedirectToAction("Index", "Home");
        }

        var dbOrders = await _db.Orders
            .Include(o => o.Restaurant)
            .Include(o => o.CustomerAddress) // Adres nesnesini dahil et
                .ThenInclude(ca => ca.District) // Adres üzerinden ilçeyi dahil et
            .Include(o => o.CustomerAddress) // Tekrar siparişten başlayarak
                .ThenInclude(ca => ca.Province) // Adres üzerinden ili dahil et
            .Where(o => o.CustomerId == customerId)
            .OrderByDescending(o => o.CreatedDate)
            .ToListAsync();

        var orderIds = dbOrders.Select(o => o.Id).ToList();

        // İSTEK: Siparişlerin en güncel durumlarını OrderHistoryStatus tablosundan çek
        var historyRecords = await _db.OrderHistoryStatus
            .Where(h => orderIds.Contains(h.OrderId))
            .ToListAsync();
            
        var orderStatuses = await _db.OrderStatuses.ToListAsync();

        var latestStatuses = historyRecords
            .GroupBy(h => h.OrderId)
            .Select(g => g.OrderByDescending(h => h.Date).First())
            .Join(
                orderStatuses,
                history => history.Status,
                status => status.Id,
                (history, status) => new {
                    history.OrderId,
                    OrderStatusId = status.Id,
                    StatusName = status.Name
                })
            .ToDictionary(s => s.OrderId);

        var orderItems = await _db.OrderItems
            .Include(oi => oi.Menus)
            .Where(oi => orderIds.Contains(oi.OrderId))
            .ToListAsync();

        var viewModel = new MyOrdersViewModel();

        foreach (var order in dbOrders)
        {
            var items = orderItems.Where(oi => oi.OrderId == order.Id).Select(oi => new MyOrderItemDto
            {
                Quantity = oi.Quantity,
                MenuName = oi.Menus?.MenuName,
                MenuDescription = oi.Menus?.Description,
                ImagePath = oi.Menus?.LogoPath
            }).ToList();

            var statusInfo = latestStatuses.ContainsKey(order.Id) ? latestStatuses[order.Id] : null;
            var currentStatusId = statusInfo?.OrderStatusId ?? order.OrderStatusId;

            DateTime? finalStatusDate = null;
            if (currentStatusId == 4 || currentStatusId == 5)
            {
                // Sipariş tamamlandı (4) veya iptal edildiyse (5), bu statülerin en son tarihli logunu al.
                finalStatusDate = historyRecords
                    .Where(h => h.OrderId == order.Id && h.Status == currentStatusId)
                    .OrderByDescending(h => h.Date)
                    .FirstOrDefault()?.Date;
            }

            var orderDto = new MyOrderDto
            {
                OrderId = order.Id,
                CreatedDate = order.CreatedDate,
                FinalStatusDate = finalStatusDate,
                RestaurantName = order.Restaurant?.RestaurantName,
                RestaurantPhone = order.Restaurant?.Phone,
                DeliveryAddress = order.CustomerAddress?.AddressDetail,
                DistrictName = order.CustomerAddress?.District?.name,
                ProvinceName = order.CustomerAddress?.Province?.name,
                CustomerNote = order.CustomerNote,
                TotalPrice = order.TotalPrice,
                OrderStatusId = currentStatusId,
                OrderStatusName = statusInfo?.StatusName, // Anlık durumu ata
                Items = items
            };

            // Aktif/Pasif ayrımını en güncel duruma göre yap (1:Oluşturuldu, 2:Onay Bekliyor, 3:Onaylandı/Yolda)
            if (currentStatusId >= 1 && currentStatusId <= 3)
            {
                viewModel.ActiveOrders.Add(orderDto);
            }
            else
            {
                viewModel.PassiveOrders.Add(orderDto);
            }
        }

        // FALLBACK: OrderHistoryStatus'ta kaydı olmayan eski siparişler için durum adını DB'den doldur
        var ordersWithMissingStatus = viewModel.ActiveOrders.Concat(viewModel.PassiveOrders).Where(o => string.IsNullOrEmpty(o.OrderStatusName)).ToList();
        if (ordersWithMissingStatus.Any())
        {
            var statusIds = ordersWithMissingStatus.Select(o => o.OrderStatusId).Distinct().ToList();
            var statusNames = await _db.OrderStatuses.Where(s => statusIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s.Name);
            ordersWithMissingStatus.ForEach(o => o.OrderStatusName = statusNames.ContainsKey(o.OrderStatusId) ? statusNames[o.OrderStatusId] : "Bilinmiyor");
        }

        return View("~/Views/Home/MyOrders.cshtml", viewModel);
    }

    [HttpPost]
    public async Task<JsonResult> GetOrderUpdates([FromBody] List<int> orderIds)
    {
        if (orderIds == null || !orderIds.Any())
        {
            return Json(new { success = false, message = "No order IDs provided." });
        }

        var customerId = HttpContext.Session.GetInt32("CustomerId");
        if (customerId == null)
        {
            return Json(new { success = false, message = "User not authenticated." });
        }

        var orders = await _db.Orders
            .Include(o => o.Restaurant)
            .Where(o => orderIds.Contains(o.Id) && o.CustomerId == customerId)
            .Select(o => new { o.Id, RestaurantPhone = o.Restaurant != null ? o.Restaurant.Phone : null })
            .ToListAsync();

        var validOrderIds = orders.Select(o => o.Id).ToList();
        if (!validOrderIds.Any())
        {
            return Json(new { success = true, updates = new List<object>() });
        }

        // İSTEK: Sipariş durumunu anlık olarak OrderHistoryStatus tablosundan al.
        // Bu sorgu, her sipariş için OrderHistoryStatus tablosundaki en son tarihli kaydı bulur.
        var historyRecords = await _db.OrderHistoryStatus
            .Where(h => validOrderIds.Contains(h.OrderId))
            .ToListAsync();

        var orderStatuses = await _db.OrderStatuses.ToListAsync();

        var latestStatuses = historyRecords
            .GroupBy(h => h.OrderId)
            .Select(g => g.OrderByDescending(h => h.Date).First())
            .Join(
                orderStatuses, // Durum isimlerini almak için OrderStatus tablosuyla birleştir.
                history => history.Status,
                status => status.Id,
                (history, status) => new
                {
                    OrderId = history.OrderId,
                    OrderStatusId = history.Status,
                    OrderStatusName = status.Name,
                    StatusDate = history.Date
                })
            .ToList();

        // Sonuçları birleştirerek JS tarafına gönderilecek modeli oluştur.
        var results = orders.Select(order =>
        {
            var statusInfo = latestStatuses.FirstOrDefault(s => s.OrderId == order.Id);
            var orderStatusId = statusInfo?.OrderStatusId ?? 0; // Eğer geçmişte durum yoksa 0 ata.
            var isActive = orderStatusId >= 1 && orderStatusId <= 3;
            
            string? finalStatusDateStr = null;
            if (!isActive && (orderStatusId == 4 || orderStatusId == 5))
            {
                finalStatusDateStr = statusInfo?.StatusDate.ToString("dd.MM.yyyy HH:mm");
            }

            return new
            {
                OrderId = order.Id,
                OrderStatusId = orderStatusId,
                OrderStatusName = statusInfo?.OrderStatusName ?? "Durum Bekleniyor",
                RestaurantPhone = order.RestaurantPhone,
                IsActive = isActive,
                FinalStatusDateStr = finalStatusDateStr
            };
        });

        return Json(new { success = true, updates = results });
    }

    public async Task<IActionResult> Checkout(int restaurantId)
    {
        if (HttpContext.Session.GetString("IsPhoneVerified") != "true")
        {
            return RedirectToAction("CheckoutLogin", new { restaurantId = restaurantId }); // Basic protection
        }

        var restaurant = await _db.Restaurants.FirstOrDefaultAsync(r => r.Id == restaurantId);
        ViewBag.RestaurantName = restaurant?.RestaurantName ?? "Restoran";

        ViewBag.RestaurantId = restaurantId;
        ViewBag.GoogleMapsApiKey = _configuration["GoogleMaps:ApiKey"];

        // Eğer mevcut müşteri varsa bilgilerini formda göstermek için ViewBag'e aktar
        var phone = HttpContext.Session.GetString("VerifiedPhone");
        if (!string.IsNullOrEmpty(phone))
        {
            ViewBag.CurrentCustomer = await _db.Customers
                .Include(c => c.customerAddresses)
                        .ThenInclude(a => a.Province)
                    .Include(c => c.customerAddresses)
                        .ThenInclude(a => a.District)
                    .Include(c => c.customerAddresses)
                        .ThenInclude(a => a.Neighborhood)
                .FirstOrDefaultAsync(c => c.MobilePhone == phone);
            
            

        }

        return View();
    }

    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<JsonResult> DeleteAddress(int addressId)
    {
        var phone = HttpContext.Session.GetString("VerifiedPhone");
        if (string.IsNullOrEmpty(phone))
        {
            return Json(new { success = false, message = "Oturum süresi dolmuş, lütfen tekrar giriş yapın." });
        }

        try
        {
            var customer = await _db.Customers.FirstOrDefaultAsync(c => c.MobilePhone == phone);
            if (customer == null) return Json(new { success = false, message = "Müşteri bulunamadı." });

            // EF Core'un veritabanından dönen "NULL" kolonları okurken çökmesini (Data is Null hatası)
            // engellemek için, entity'i okuyup kaydetmek yerine doğrudan Raw SQL Update yapıyoruz.
            await _db.Database.ExecuteSqlRawAsync(
                "UPDATE CustomerAddresses SET Status = {0}, IsDefault = {1}, UpdatedDate = {2} WHERE Id = {3} AND CustomerId = {4}",
                false, false, DateTime.Now, addressId, customer.Id);

            return Json(new { success = true, message = "Adres başarıyla silindi." });
        }
        catch (Exception ex)
        {
            var detailMsg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
            return Json(new { success = false, message = "Adres silinirken hata oluştu.", detail = detailMsg });
        }
    }

    [HttpPost]
    public async Task<JsonResult> SetDefaultAddress(int addressId)
    {
        var phone = HttpContext.Session.GetString("VerifiedPhone");
        if (string.IsNullOrEmpty(phone))
        {
            return Json(new { success = false, message = "Oturum süresi dolmuş." });
        }

        try
        {
            var customer = await _db.Customers.FirstOrDefaultAsync(c => c.MobilePhone == phone);

            if (customer == null)
                return Json(new { success = false, message = "Müşteri bulunamadı." });

            // Data is Null hatalarını baypas etmek için aynı Raw SQL yöntemini kullanıyoruz.
            await _db.Database.ExecuteSqlRawAsync(
                "UPDATE CustomerAddresses SET IsDefault = {0}, AddressTitle = {1} WHERE CustomerId = {2} AND Status = {3}",
                false, "Sipariş Adresi", customer.Id, true);
                
            await _db.Database.ExecuteSqlRawAsync(
                "UPDATE CustomerAddresses SET IsDefault = {0}, AddressTitle = {1} WHERE Id = {2} AND CustomerId = {3}",
                true, "Varsayılan Adres", addressId, customer.Id);

            return Json(new { success = true, message = "Varsayılan adres güncellendi." });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = "Adres güncellenirken hata oluştu.", detail = ex.Message });
        }
    }

    [HttpPost]
    public async Task<JsonResult> SaveAddress([FromBody] SaveAddressDto request)
    {
        var phone = HttpContext.Session.GetString("VerifiedPhone");
        if (string.IsNullOrEmpty(phone)) return Json(new { success = false, message = "Oturum süresi dolmuş." });

        try
        {
            var customer = await _db.Customers.Include(c => c.customerAddresses).FirstOrDefaultAsync(c => c.MobilePhone == phone);
            if (customer == null)
            {
                customer = new Customers
                {
                    FullName = $"{request.Name} {request.Surname}",
                    MobilePhone = phone,
                    CreatedDate = DateTime.Now,
                    Status = true
                };
                _db.Customers.Add(customer);
                await _db.SaveChangesAsync();
            }
            else
            {
                customer.FullName = $"{request.Name} {request.Surname}";
                _db.Entry(customer).State = EntityState.Modified;
            }

            int provinceId = 1, districtId = 1, neighborhoodId = 1;
            string finalStreetName = "Belirtilmedi", finalAvenueName = null;

            if (request.Location != null)
            {
                string rawStreet = request.Location.Street ?? "";
                string rawStreetLower = rawStreet.ToLower(new CultureInfo("tr-TR"));
                bool hasCadde = rawStreetLower.Contains("cad") || rawStreetLower.Contains("bulvar");
                bool hasSokak = rawStreetLower.Contains("sok") || rawStreetLower.Contains(" sk");

                if (hasCadde && !hasSokak) { finalAvenueName = rawStreet; finalStreetName = "Belirtilmedi"; }
                else if (hasSokak && !hasCadde) { finalStreetName = rawStreet; finalAvenueName = null; }
                else { finalStreetName = string.IsNullOrWhiteSpace(rawStreet) ? "Belirtilmedi" : rawStreet; }

                var cleanProvince = request.Location.Province?.Trim();
                if (!string.IsNullOrEmpty(cleanProvince))
                {
                    var province = await _db.provinces.FirstOrDefaultAsync(p => p.name != null && (p.name.Contains(cleanProvince) || cleanProvince.Contains(p.name)));
                    if (province != null)
                    {
                        provinceId = province.id;
                        var cleanDistrict = request.Location.District?.Trim();
                        if (!string.IsNullOrEmpty(cleanDistrict))
                        {
                            var district = await _db.district.FirstOrDefaultAsync(d => d.province_id == provinceId && d.name != null && (d.name.Contains(cleanDistrict) || cleanDistrict.Contains(d.name)));
                            if (district != null)
                            {
                                districtId = district.id ?? 1;
                                var cleanNeighborhood = request.Location.Neighborhood?.Replace(" Mahallesi", "").Replace(" Mah.", "").Replace(" Mh.", "").Trim();
                                if (!string.IsNullOrEmpty(cleanNeighborhood))
                                {
                                    var neighborhood = await _db.neighborhoods.FirstOrDefaultAsync(n => n.district_id == districtId && n.name != null && (n.name.Contains(cleanNeighborhood) || cleanNeighborhood.Contains(n.name)));
                                    if (neighborhood != null) neighborhoodId = neighborhood.id;
                                }
                            }
                        }
                    }
                }
            }

            // Eski adresleri Varsayılan olmaktan çıkartıyoruz
            if (customer.customerAddresses != null)
            {
                foreach (var a in customer.customerAddresses)
                {
                    a.IsDefault = false;
                    if (a.AddressTitle == "Varsayılan Adres") a.AddressTitle = "Sipariş Adresi";
                }
            }

            // Eğer güncelleme isteğiyse (AddressId varsa ve mevcut adres bulunursa)
            if (request.AddressId.HasValue && request.AddressId.Value > 0 && customer.customerAddresses != null)
            {
                var existingAddress = customer.customerAddresses.FirstOrDefault(a => a.Id == request.AddressId.Value);
                if (existingAddress != null)
                {
                    existingAddress.ProvinceId = provinceId;
                    existingAddress.DistrictId = districtId;
                    existingAddress.NeighborhoodId = neighborhoodId;
                    existingAddress.AddressDetail = request.Location?.FullAddress ?? existingAddress.AddressDetail;
                    existingAddress.StreetName = finalStreetName;
                    existingAddress.AvenueName = finalAvenueName ?? request.Location?.Avenue;
                    existingAddress.BuildingNo = request.BuildingNo;
                    existingAddress.FloorNo = request.FloorNo;
                    existingAddress.ApartmentNo = request.ApartmentNo;
                    existingAddress.Company = request.Company;
                    existingAddress.CustomerNote = request.CustomerNote;

                    if (request.Location?.Lat != null) existingAddress.Latitude = request.Location.Lat;
                    if (request.Location?.Lon != null) existingAddress.Longitude = request.Location.Lon;
                    existingAddress.AddressTitle = "Varsayılan Adres";
                    existingAddress.IsDefault = true;
                    existingAddress.UpdatedDate = DateTime.Now;

                    _db.Entry(existingAddress).State = EntityState.Modified;
                    await _db.SaveChangesAsync();

                    var updatedAddresses = await _db.CustomerAddresses
                        .Where(a => a.CustomerId == customer.Id && a.Status == true)
                        .Include(a => a.Province).Include(a => a.District).Include(a => a.Neighborhood)
                        .OrderByDescending(a => a.IsDefault).ThenByDescending(a => a.UpdatedDate)
                        .Select(a => new {
                            a.Id, a.AddressTitle, a.AddressDetail, a.BuildingNo, a.FloorNo, a.ApartmentNo,
                            a.Company, a.CustomerNote, a.IsDefault, a.Latitude, a.Longitude,
                            ProvinceName = a.Province != null ? a.Province.name : "",
                            DistrictName = a.District != null ? a.District.name : "",
                            NeighborhoodName = a.Neighborhood != null ? a.Neighborhood.name : "",
                            CustomerFullName = customer.FullName
                        }).ToListAsync();

                    var selectedAddress = updatedAddresses.FirstOrDefault(a => a.Id == existingAddress.Id);

                    return Json(new { 
                        success = true, 
                        message = "Adres başarıyla güncellendi.", 
                        addresses = updatedAddresses, 
                        selectedAddress = selectedAddress 
                    });
                }
            }

            var newAddress = new CustomerAddresses
            {
                CustomerId = customer.Id,
                ProvinceId = provinceId,
                DistrictId = districtId,
                NeighborhoodId = neighborhoodId,
                AddressDetail = request.Location?.FullAddress ?? "",
                StreetName = finalStreetName,
                AvenueName = finalAvenueName ?? request.Location?.Avenue,
                BuildingNo = request.BuildingNo,
                FloorNo = request.FloorNo,
                ApartmentNo = request.ApartmentNo,
                Latitude = request.Location?.Lat,
                Longitude = request.Location?.Lon,
                AddressTitle = "Varsayılan Adres",
                IsDefault = true,
                Status = true,
                CreatedDate = DateTime.Now,
                Company = request.Company,
                CustomerNote = request.CustomerNote
            };

            _db.CustomerAddresses.Add(newAddress);
            await _db.SaveChangesAsync();

            var createdAddresses = await _db.CustomerAddresses
                .Where(a => a.CustomerId == customer.Id && a.Status == true)
                .Include(a => a.Province).Include(a => a.District).Include(a => a.Neighborhood)
                .OrderByDescending(a => a.IsDefault).ThenByDescending(a => a.UpdatedDate)
                .Select(a => new {
                    a.Id, a.AddressTitle, a.AddressDetail, a.BuildingNo, a.FloorNo, a.ApartmentNo,
                    a.Company, a.CustomerNote, a.IsDefault, a.Latitude, a.Longitude,
                    ProvinceName = a.Province != null ? a.Province.name : "",
                    DistrictName = a.District != null ? a.District.name : "",
                    NeighborhoodName = a.Neighborhood != null ? a.Neighborhood.name : "",
                    CustomerFullName = customer.FullName
                }).ToListAsync();

            var selectedCreatedAddress = createdAddresses.FirstOrDefault(a => a.Id == newAddress.Id);

            return Json(new
            {
                success = true,
                message = "Adres başarıyla kaydedildi.",
                addresses = createdAddresses,
                selectedAddress = selectedCreatedAddress
            });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = "Adres kaydedilirken hata oluştu.", detail = ex.InnerException?.Message ?? ex.Message });
        }
    }

    public class SaveAddressDto
    {
        public int? AddressId { get; set; }
        public string? Name { get; set; }
        public string? Surname { get; set; }
        public string? BuildingNo { get; set; }
        public string? FloorNo { get; set; }
        public string? ApartmentNo { get; set; }
        public string? Company { get; set; }
        public string? CustomerNote { get; set; }
        public AddressLocationDto? Location { get; set; }
    }

    public class AddressLocationDto
    {
        public string? FullAddress { get; set; }
        public string? Province { get; set; }
        public string? District { get; set; }
        public string? Neighborhood { get; set; }
        public string? Street { get; set; }
        public string? Avenue { get; set; }
        public double? Lat { get; set; }
        public double? Lon { get; set; }
    }

    [HttpPost]
    public async Task<JsonResult> PlaceOrder([FromBody] OrderRequest request)
    {
        // 1. Temel Doğrulamalar
        if (request == null || request.Items == null || !request.Items.Any())
        {
            return Json(new { success = false, message = "Sipariş verileri geçersiz." });
        }

        var phone = HttpContext.Session.GetString("VerifiedPhone");
        if (string.IsNullOrEmpty(phone))
        {
            return Json(new { success = false, message = "Oturum süresi dolmuş, lütfen tekrar giriş yapın." });
        }

        try
        {
            // 2. Müşteriyi Bul veya Oluştur
            var customer = await _db.Customers.FirstOrDefaultAsync(c => c.MobilePhone == phone);

            // Konum/Adres için İl-İlçe-Mahalle ID belirleme mantığı
            int provinceId = 0;
            int districtId = 0;
            int neighborhoodId = 0;
            string finalStreetName = "Belirtilmedi";
            string? finalAvenueName = null;

            if (request.Location != null)
            {
                // Sokak/Cadde Ayrımı
                string rawStreet = request.Location.Street ?? "";
                string rawStreetLower = rawStreet.ToLower(new System.Globalization.CultureInfo("tr-TR"));
                bool hasCadde = rawStreetLower.Contains("cad") || rawStreetLower.Contains("bulvar");
                bool hasSokak = rawStreetLower.Contains("sok") || rawStreetLower.Contains(" sk");

                if (hasCadde && !hasSokak)
                {
                    finalAvenueName = rawStreet;
                    finalStreetName = "Belirtilmedi";
                }
                else if (hasSokak && !hasCadde)
                {
                    finalStreetName = rawStreet;
                    finalAvenueName = null;
                }
                else
                {
                    finalStreetName = string.IsNullOrWhiteSpace(rawStreet) ? "Belirtilmedi" : rawStreet;
                }

                // DB ID Eşleştirmeleri (İl/İlçe/Mahalle)
                var cleanProvince = request.Location.Province?.Trim() ?? "";
                var cleanDistrict = request.Location.District?.Replace(" İlçesi", "", StringComparison.OrdinalIgnoreCase)?.Replace(" İlçe", "", StringComparison.OrdinalIgnoreCase)?.Trim() ?? "";
                var cleanNeighborhood = request.Location.Neighborhood?.Replace(" Mahallesi", "", StringComparison.OrdinalIgnoreCase).Replace(" Mah.", "", StringComparison.OrdinalIgnoreCase).Replace(" Mh.", "", StringComparison.OrdinalIgnoreCase).Trim() ?? "";

                var province = await _db.provinces.FirstOrDefaultAsync(p => p.name != null && (p.name.Contains(cleanProvince) || cleanProvince.Contains(p.name)));
                if (province != null)
                {
                    provinceId = province.id;
                    var districts = await _db.district.Where(d => d.province_id == provinceId).ToListAsync();
                    var district = districts.FirstOrDefault(d => d.name != null && (d.name.Contains(cleanDistrict, StringComparison.OrdinalIgnoreCase) || cleanDistrict.Contains(d.name, StringComparison.OrdinalIgnoreCase)));
                    if (district != null)
                    {
                        districtId = district.id ?? 0;
                        var neighborhoods = await _db.neighborhoods.Where(n => n.district_id == districtId).ToListAsync();
                        var neighborhood = neighborhoods.FirstOrDefault(n => n.name != null && (n.name.Equals(cleanNeighborhood, StringComparison.OrdinalIgnoreCase) || n.name.Contains(cleanNeighborhood, StringComparison.OrdinalIgnoreCase) || cleanNeighborhood.Contains(n.name, StringComparison.OrdinalIgnoreCase)));
                        if (neighborhood != null) neighborhoodId = neighborhood.id;
                    }
                }
            }

            // Müşteri Kayıt/Güncelleme
            if (customer == null)
            {
                customer = new Customers
                {
                    FullName = $"{request.Name} {request.Surname}",
                    MobilePhone = phone,
                    CreatedDate = DateTime.Now,
                    Status = true
                };
                _db.Customers.Add(customer);
                await _db.SaveChangesAsync(); // Müşteri ID'si oluşmalı
            }
            else
            {
                customer.FullName = $"{request.Name} {request.Surname}";
                _db.Entry(customer).State = EntityState.Modified;
                await _db.SaveChangesAsync();
            }

            // 3. Adres İşlemleri ve Atanan Adres ID'sini Alma
            int assignedAddressId;
            var existingAddress = await _db.CustomerAddresses.FirstOrDefaultAsync(a =>
                a.CustomerId == customer.Id &&
                a.AddressDetail == request.Location.FullAddress);

            if (existingAddress == null)
            {
                // FK Hatalarını önlemek için varsayılan atamalar (Sadece yeni bir adres eklenecekse)
                if (provinceId == 0) provinceId = 1;
                if (districtId == 0) districtId = 1;
                if (neighborhoodId == 0) neighborhoodId = 1;

                var newAddress = new CustomerAddresses
                {
                    CustomerId = customer.Id,
                    ProvinceId = provinceId,
                    DistrictId = districtId,
                    NeighborhoodId = neighborhoodId,
                    AddressDetail = request.Location?.FullAddress ?? "",
                    StreetName = finalStreetName,
                    AvenueName = finalAvenueName ?? request.Location?.Avenue,
                    BuildingNo = request.BuildingNo,
                    FloorNo = request.FloorNo,
                    ApartmentNo = request.ApartmentNo,
                    Latitude = request.Location?.Lat,
                    Longitude = request.Location?.Lon,
                    Company = request.Company,
                    CustomerNote = request.CustomerNote,
                    AddressTitle = "Sipariş Adresi",
                    IsDefault = true,
                    Status = true,
                    CreatedDate = DateTime.Now
                };
                _db.CustomerAddresses.Add(newAddress);
                await _db.SaveChangesAsync(); // Adres ID'si oluşmalı
                assignedAddressId = newAddress.Id;
            }
            else
            {
                existingAddress.ProvinceId = provinceId;
                existingAddress.DistrictId = districtId;
                existingAddress.NeighborhoodId = neighborhoodId;
                existingAddress.BuildingNo = request.BuildingNo;
                existingAddress.FloorNo = request.FloorNo;
                existingAddress.ApartmentNo = request.ApartmentNo;
                existingAddress.Company = request.Company;
                existingAddress.CustomerNote = request.CustomerNote;
                existingAddress.UpdatedDate = DateTime.Now;
                _db.Entry(existingAddress).State = EntityState.Modified;
                await _db.SaveChangesAsync();
                assignedAddressId = existingAddress.Id;
            }

            // Güvenlik: Minimum Sepet Tutarı ve Hizmet Alanı Kontrolü
            var serviceArea = await _db.RestaurantNeighborhoods
                .FirstOrDefaultAsync(rn => rn.RestaurantId == request.RestaurantId && rn.NeighborhoodId == neighborhoodId && rn.IsActive);

            if (serviceArea == null)
            {
                return Json(new { success = false, message = "Restoran seçili teslimat adresine hizmet vermemektedir." });
            }

            // 4. Komisyon ve Toplam Tutar Hesaplama
            var now = DateTime.Now;
            decimal totalPrice = request.Items.Sum(i => (decimal)i.Price * i.Quantity);
            if (totalPrice < serviceArea.MinBasketAmount)
            {
                return Json(new { success = false, message = $"Bulunduğunuz konuma sipariş için en az {serviceArea.MinBasketAmount.ToString("N2")} TL'lik ürün ekleyin." });
            }

            decimal commissionAmount = 0;
            var activeCommission =
                await _db.Commissions.FirstOrDefaultAsync(c => c.StartDate <= now && c.EndDate >= now);
            if (activeCommission != null) commissionAmount = activeCommission.CommissionAmount;

            // 5. Siparişi (Orders) Oluşturma
            int paymentMethodId =
                request.PaymentMethod switch { "online" => 1, "card_at_door" => 2, "cash" => 3, _ => 3 };

            var order = new Orders
            {
                CustomerId = customer.Id,
                CustomerAddressId = assignedAddressId, // Hata veren sütun burada bağlanıyor
                RestaurantId = request.RestaurantId,
                PaymentMethodId = paymentMethodId,
                OrderStatusId = 1,
                TotalPrice = totalPrice,
                Status = "1",
                CustomerNote = request.CustomerNote,
                CommissionAmount = commissionAmount,
                CreatedDate = now
            };

            _db.Orders.Add(order);
            await _db.SaveChangesAsync(); // Sipariş ID'si oluşmalı[cite: 1]

            // 6. Sipariş Kalemlerini ve Durum Geçmişini Ekleme
            foreach (var item in request.Items)
            {
                _db.OrderItems.Add(new OrderItems
                {
                    OrderId = order.Id, MenuId = item.MenuId, Quantity = item.Quantity, Price = (decimal)item.Price
                });
            }

            _db.OrderHistoryStatus.Add(new OrderHistoryStatus { OrderId = order.Id, Status = 1, Date = now });

            await _db.SaveChangesAsync();

            // Session Güncelleme
            HttpContext.Session.SetInt32("CustomerId", customer.Id);
            HttpContext.Session.SetString("CustomerName", customer.FullName?.Split(' ').FirstOrDefault() ?? "");

            return Json(new { success = true, message = "Siparişiniz başarıyla alındı." });
        }
        catch (Exception ex)
        {
            var detailMsg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
            return Json(new { success = false, message = "Sipariş işlemi sırasında hata oluştu.", detail = detailMsg });
        }
    }
}