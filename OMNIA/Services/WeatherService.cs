using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Globalization;
using Newtonsoft.Json.Linq;

namespace OMNIA.Services
{
    /// <summary>
    /// Service for fetching weather data based on user's location
    /// Uses free APIs and Windows timezone to determine location
    /// </summary>
    public class WeatherService
    {
        private static readonly HttpClient _httpClient = new HttpClient();
        private WeatherData? _cachedWeather;
        private DateTime _lastFetch = DateTime.MinValue;
        private readonly TimeSpan _cacheExpiry = TimeSpan.FromMinutes(30);

        /// <summary>
        /// Gets weather data for the user's location
        /// </summary>
        public async Task<WeatherData> GetWeatherAsync()
        {
            // Return cached data if still valid
            if (_cachedWeather != null && DateTime.Now - _lastFetch < _cacheExpiry)
            {
                return _cachedWeather;
            }

            try
            {
                // Get location from IP (free, no API key needed)
                var location = await GetLocationFromIPAsync();
                if (location == null)
                {
                    return GetFallbackWeather();
                }

                // Get weather using Open-Meteo (free, no API key)
                var weather = await GetWeatherFromOpenMeteoAsync(location.Latitude, location.Longitude);
                weather.City = location.City;
                weather.Country = location.Country;

                _cachedWeather = weather;
                _lastFetch = DateTime.Now;
                return weather;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Weather fetch error: {ex.Message}");
                return GetFallbackWeather();
            }
        }

        private async Task<LocationData> GetLocationFromIPAsync()
        {
            try
            {
                // Use ip-api.com (free, no key needed, 45 requests/minute)
                var response = await _httpClient.GetStringAsync("http://ip-api.com/json/");
                var json = JObject.Parse(response);

                if (json["status"]?.ToString() == "success")
                {
                    return new LocationData
                    {
                        City = json["city"]?.ToString() ?? "Unknown",
                        Country = json["countryCode"]?.ToString() ?? "",
                        Latitude = json["lat"]?.Value<double>() ?? 0,
                        Longitude = json["lon"]?.Value<double>() ?? 0
                    };
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"IP location error: {ex.Message}");
            }

            // Fallback: try to guess location from timezone
            return GetLocationFromTimezone();
        }

        private LocationData GetLocationFromTimezone()
        {
            var timezone = TimeZoneInfo.Local;
            var timezoneId = timezone.Id.ToLower();

            // Map common timezones to approximate locations
            if (timezoneId.Contains("pacific"))
                return new LocationData { City = "Los Angeles", Country = "US", Latitude = 34.05, Longitude = -118.24 };
            if (timezoneId.Contains("mountain"))
                return new LocationData { City = "Denver", Country = "US", Latitude = 39.74, Longitude = -104.99 };
            if (timezoneId.Contains("central") && timezoneId.Contains("america"))
                return new LocationData { City = "Chicago", Country = "US", Latitude = 41.88, Longitude = -87.63 };
            if (timezoneId.Contains("eastern"))
                return new LocationData { City = "New York", Country = "US", Latitude = 40.71, Longitude = -74.01 };
            if (timezoneId.Contains("london") || timezoneId.Contains("gmt"))
                return new LocationData { City = "London", Country = "UK", Latitude = 51.51, Longitude = -0.13 };

            // Default to New York
            return new LocationData { City = "New York", Country = "US", Latitude = 40.71, Longitude = -74.01 };
        }

        private async Task<WeatherData> GetWeatherFromOpenMeteoAsync(double lat, double lon)
        {
            try
            {
                // Open-Meteo is completely free, no API key needed
                // Request Fahrenheit and mph for US-friendly units
                var url = $"https://api.open-meteo.com/v1/forecast?latitude={lat.ToString(CultureInfo.InvariantCulture)}&longitude={lon.ToString(CultureInfo.InvariantCulture)}&current=temperature_2m,relative_humidity_2m,weather_code,wind_speed_10m&daily=temperature_2m_max,temperature_2m_min,weather_code&timezone=auto&forecast_days=3&temperature_unit=fahrenheit&wind_speed_unit=mph";

                var response = await _httpClient.GetStringAsync(url);
                var json = JObject.Parse(response);

                var current = json["current"];
                var daily = json["daily"];

                var weatherCode = current?["weather_code"]?.Value<int>() ?? 0;
                var (condition, icon) = GetWeatherCondition(weatherCode);

                return new WeatherData
                {
                    Temperature = Math.Round(current?["temperature_2m"]?.Value<double>() ?? 0),
                    TemperatureUnit = "°F", // Convert if needed
                    Condition = condition,
                    Icon = icon,
                    Humidity = current?["relative_humidity_2m"]?.Value<int>() ?? 0,
                    WindSpeed = Math.Round(current?["wind_speed_10m"]?.Value<double>() ?? 0),
                    HighTemp = Math.Round(daily?["temperature_2m_max"]?[0]?.Value<double>() ?? 0),
                    LowTemp = Math.Round(daily?["temperature_2m_min"]?[0]?.Value<double>() ?? 0),
                    // Forecast for next 2 days
                    TomorrowHigh = Math.Round(daily?["temperature_2m_max"]?[1]?.Value<double>() ?? 0),
                    TomorrowLow = Math.Round(daily?["temperature_2m_min"]?[1]?.Value<double>() ?? 0),
                    TomorrowCode = daily?["weather_code"]?[1]?.Value<int>() ?? 0
                };
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Open-Meteo error: {ex.Message}");
                return GetFallbackWeather();
            }
        }

        private (string condition, string icon) GetWeatherCondition(int code)
        {
            // WMO Weather interpretation codes
            return code switch
            {
                0 => ("Clear", "☀️"),
                1 => ("Mostly Clear", "🌤️"),
                2 => ("Partly Cloudy", "⛅"),
                3 => ("Overcast", "☁️"),
                45 or 48 => ("Foggy", "🌫️"),
                51 or 53 or 55 => ("Drizzle", "🌧️"),
                56 or 57 => ("Freezing Drizzle", "🌨️"),
                61 or 63 or 65 => ("Rain", "🌧️"),
                66 or 67 => ("Freezing Rain", "🌨️"),
                71 or 73 or 75 => ("Snow", "❄️"),
                77 => ("Snow Grains", "🌨️"),
                80 or 81 or 82 => ("Rain Showers", "🌦️"),
                85 or 86 => ("Snow Showers", "🌨️"),
                95 => ("Thunderstorm", "⛈️"),
                96 or 99 => ("Thunderstorm with Hail", "⛈️"),
                _ => ("Unknown", "🌡️")
            };
        }

        private WeatherData GetFallbackWeather()
        {
            // Return placeholder data when we can't fetch weather
            return new WeatherData
            {
                City = "Unknown",
                Country = "",
                Temperature = 72,
                TemperatureUnit = "°F",
                Condition = "Unknown",
                Icon = "🌡️",
                Humidity = 50,
                WindSpeed = 5,
                HighTemp = 78,
                LowTemp = 62,
                IsOffline = true
            };
        }
    }

    public class LocationData
    {
        public string City { get; set; } = "";
        public string Country { get; set; } = "";
        public double Latitude { get; set; }
        public double Longitude { get; set; }
    }

    public class WeatherData
    {
        public string City { get; set; } = "";
        public string Country { get; set; } = "";
        public double Temperature { get; set; }
        public string TemperatureUnit { get; set; } = "°F";
        public string Condition { get; set; } = "";
        public string Icon { get; set; } = "🌡️";
        public int Humidity { get; set; }
        public double WindSpeed { get; set; }
        public double HighTemp { get; set; }
        public double LowTemp { get; set; }
        public double TomorrowHigh { get; set; }
        public double TomorrowLow { get; set; }
        public int TomorrowCode { get; set; }
        public bool IsOffline { get; set; }

        public string TemperatureDisplay => $"{Temperature:F0}{TemperatureUnit}";
        public string HighLowDisplay => $"H:{HighTemp:F0}° L:{LowTemp:F0}°";
        public string LocationDisplay => string.IsNullOrEmpty(Country) ? City : $"{City}, {Country}";
    }
}
