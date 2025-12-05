using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using Newtonsoft.Json;
using OMNIA.Models;

namespace OMNIA.Services
{
    /// <summary>
    /// Service for loading and caching brand assets (logos, icons) from Supabase
    /// Implements hybrid approach: core platform logos bundled, hardware brands from backend
    /// </summary>
    public class BrandAssetService : IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly string _cacheDirectory;
        private readonly string _logoCacheDirectory;
        private readonly string _brandCacheFile;
        private BrandAssetCache _cache;
        private bool _isDisposed;

        // Cache settings
        private const int CacheDurationDays = 7;
        private const int HttpTimeoutSeconds = 15;

        // Bundled platform brand keys (these are included in app resources)
        private static readonly HashSet<string> BundledBrands = new(StringComparer.OrdinalIgnoreCase)
        {
            "steam", "epic", "gog", "origin", "ubisoft", "battlenet",
            "xbox", "discord", "nvidia", "amd", "intel", "rockstar",
            "riot", "paradox", "amazon", "itch", "humble", "teamspeak",
            "guilded", "obs", "twitch", "youtube", "kick", "msi", "razer"
        };

        public BrandAssetService()
        {
            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromSeconds(HttpTimeoutSeconds);
            _httpClient.DefaultRequestHeaders.Add("apikey", SupabaseConfig.AnonKey);

            // Set up cache directories
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            _cacheDirectory = Path.Combine(appData, "OMNIA", "BrandAssets");
            _logoCacheDirectory = Path.Combine(_cacheDirectory, "Logos");
            _brandCacheFile = Path.Combine(_cacheDirectory, "brands.json");

            // Ensure directories exist
            Directory.CreateDirectory(_cacheDirectory);
            Directory.CreateDirectory(_logoCacheDirectory);

            // Initialize storage URLs
            StorageUrls.Initialize(SupabaseConfig.ProjectUrl);

            // Load existing cache
            _cache = LoadCacheFromDisk();
        }

        #region Brand Data Loading

        /// <summary>
        /// Get all brands from backend with caching
        /// </summary>
        public async Task<List<BrandAsset>> GetBrandsAsync(string? category = null, bool forceRefresh = false)
        {
            try
            {
                // Check cache first (unless forcing refresh)
                if (!forceRefresh && _cache.LastFullSync.HasValue)
                {
                    var cachedBrands = _cache.Brands.Values
                        .Where(c => !c.IsExpired)
                        .Select(c => c.Brand)
                        .Where(b => string.IsNullOrEmpty(category) ||
                                   b.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
                        .ToList();

                    if (cachedBrands.Count > 0)
                        return cachedBrands;
                }

                // Call RPC function: get_brands
                var url = $"{SupabaseConfig.RestUrl}/rpc/get_brands";

                var requestBody = string.IsNullOrEmpty(category)
                    ? "{}"
                    : JsonConvert.SerializeObject(new { p_category = category });

                var content = new StringContent(requestBody, Encoding.UTF8, "application/json");
                var response = await _httpClient.PostAsync(url, content);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var brands = JsonConvert.DeserializeObject<List<BrandAsset>>(json) ?? new List<BrandAsset>();

                    // Update cache
                    foreach (var brand in brands)
                    {
                        _cache.SetBrand(brand);
                    }
                    _cache.LastFullSync = DateTime.UtcNow;
                    SaveCacheToDisk();

                    return brands;
                }

                Debug.WriteLine($"GetBrands error: {response.StatusCode}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetBrands exception: {ex.Message}");
            }

            // Return cached data on error
            return _cache.Brands.Values
                .Where(c => !c.IsExpired)
                .Select(c => c.Brand)
                .Where(b => string.IsNullOrEmpty(category) ||
                           b.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        /// <summary>
        /// Get a single brand by key
        /// </summary>
        public async Task<BrandAsset?> GetBrandAsync(string brandKey, bool forceRefresh = false)
        {
            if (string.IsNullOrEmpty(brandKey))
                return null;

            // Check cache first
            if (!forceRefresh)
            {
                var cached = _cache.GetBrand(brandKey);
                if (cached != null)
                    return cached;
            }

            try
            {
                // Call RPC function: get_brand
                var url = $"{SupabaseConfig.RestUrl}/rpc/get_brand";
                var requestBody = JsonConvert.SerializeObject(new { p_brand_key = brandKey });
                var content = new StringContent(requestBody, Encoding.UTF8, "application/json");
                var response = await _httpClient.PostAsync(url, content);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var brand = JsonConvert.DeserializeObject<BrandAsset>(json);

                    if (brand != null)
                    {
                        _cache.SetBrand(brand);
                        SaveCacheToDisk();
                        return brand;
                    }
                }

                Debug.WriteLine($"GetBrand error: {response.StatusCode}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetBrand exception: {ex.Message}");
            }

            return _cache.GetBrand(brandKey);
        }

        /// <summary>
        /// Get brands for multiple device brand keys efficiently
        /// </summary>
        public async Task<Dictionary<string, BrandAsset>> GetBrandsForDevicesAsync(IEnumerable<string> brandKeys)
        {
            var result = new Dictionary<string, BrandAsset>(StringComparer.OrdinalIgnoreCase);
            var keysToFetch = new List<string>();

            // Check cache first
            foreach (var key in brandKeys.Distinct())
            {
                var cached = _cache.GetBrand(key);
                if (cached != null)
                {
                    result[key] = cached;
                }
                else
                {
                    keysToFetch.Add(key);
                }
            }

            // Fetch missing brands from backend
            if (keysToFetch.Count > 0)
            {
                try
                {
                    var url = $"{SupabaseConfig.RestUrl}/rpc/get_brands_for_devices";
                    var requestBody = JsonConvert.SerializeObject(new { p_brand_keys = keysToFetch.ToArray() });
                    var content = new StringContent(requestBody, Encoding.UTF8, "application/json");
                    var response = await _httpClient.PostAsync(url, content);

                    if (response.IsSuccessStatusCode)
                    {
                        var json = await response.Content.ReadAsStringAsync();
                        var brands = JsonConvert.DeserializeObject<List<BrandAsset>>(json) ?? new List<BrandAsset>();

                        foreach (var brand in brands)
                        {
                            result[brand.BrandKey] = brand;
                            _cache.SetBrand(brand);
                        }
                        SaveCacheToDisk();
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"GetBrandsForDevices exception: {ex.Message}");
                }
            }

            return result;
        }

        #endregion

        #region Logo Loading

        /// <summary>
        /// Get the URI for a brand logo (WPF resource URI for bundled, file path for cached)
        /// </summary>
        public async Task<string> GetLogoUriAsync(string brandKey, bool isDarkTheme = true)
        {
            if (string.IsNullOrEmpty(brandKey))
                return GetFallbackLogoUri();

            // Check for bundled platform logo first (use WPF pack URI)
            if (BundledBrands.Contains(brandKey))
            {
                return GetBundledLogoUri(brandKey);
            }

            // Check local cache
            var cachedPath = GetCachedLogoPath(brandKey);
            if (File.Exists(cachedPath) && !IsLogoCacheExpired(cachedPath))
            {
                return cachedPath;
            }

            // Get brand data to find logo URL
            var brand = await GetBrandAsync(brandKey);
            if (brand == null)
                return GetFallbackLogoUri();

            // Get appropriate logo URL for theme
            var logoUrl = brand.GetLogoForTheme(isDarkTheme);
            if (string.IsNullOrEmpty(logoUrl))
            {
                // Try storage URL pattern
                logoUrl = StorageUrls.GetAccessoryLogoUrl(brandKey);
            }

            // Download and cache the logo
            try
            {
                var response = await _httpClient.GetAsync(logoUrl);
                if (response.IsSuccessStatusCode)
                {
                    var bytes = await response.Content.ReadAsByteArrayAsync();
                    await File.WriteAllBytesAsync(cachedPath, bytes);
                    return cachedPath;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Logo download error for {brandKey}: {ex.Message}");
            }

            // Return fallback if download failed
            return GetFallbackLogoUri();
        }

        /// <summary>
        /// Get logo URI synchronously (returns cached, bundled, or fallback)
        /// </summary>
        public string GetLogoUriSync(string brandKey)
        {
            if (string.IsNullOrEmpty(brandKey))
                return GetFallbackLogoUri();

            // Check bundled first
            if (BundledBrands.Contains(brandKey))
            {
                return GetBundledLogoUri(brandKey);
            }

            // Check cache
            var cachedPath = GetCachedLogoPath(brandKey);
            if (File.Exists(cachedPath))
                return cachedPath;

            return GetFallbackLogoUri();
        }

        /// <summary>
        /// Get an ImageSource for a brand logo (async)
        /// </summary>
        public async Task<BitmapImage?> GetLogoImageAsync(string brandKey, bool isDarkTheme = true)
        {
            try
            {
                var uri = await GetLogoUriAsync(brandKey, isDarkTheme);
                return CreateBitmapImage(uri);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetLogoImage error for {brandKey}: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Get an ImageSource for a brand logo (sync - uses cached or bundled only)
        /// </summary>
        public BitmapImage? GetLogoImageSync(string brandKey)
        {
            try
            {
                var uri = GetLogoUriSync(brandKey);
                return CreateBitmapImage(uri);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetLogoImageSync error for {brandKey}: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Create a BitmapImage from a URI string (pack URI or file path)
        /// </summary>
        private BitmapImage? CreateBitmapImage(string uriString)
        {
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;

                if (uriString.StartsWith("pack://"))
                {
                    bitmap.UriSource = new Uri(uriString, UriKind.Absolute);
                }
                else if (File.Exists(uriString))
                {
                    bitmap.UriSource = new Uri(uriString, UriKind.Absolute);
                }
                else
                {
                    return null;
                }

                bitmap.EndInit();
                bitmap.Freeze(); // Make it thread-safe
                return bitmap;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Preload logos for a list of brand keys
        /// </summary>
        public async Task PreloadLogosAsync(IEnumerable<string> brandKeys)
        {
            var tasks = brandKeys.Distinct().Select(key => GetLogoUriAsync(key));
            await Task.WhenAll(tasks);
        }

        /// <summary>
        /// Check if a brand has a bundled logo
        /// </summary>
        public bool HasBundledLogo(string brandKey) => BundledBrands.Contains(brandKey);

        #endregion

        #region Path Helpers

        /// <summary>
        /// Get WPF pack URI for bundled logo resource
        /// </summary>
        private string GetBundledLogoUri(string brandKey)
        {
            return $"pack://application:,,,/Assets/Logos/{brandKey.ToLower()}.png";
        }

        /// <summary>
        /// Get file path for cached logo
        /// </summary>
        private string GetCachedLogoPath(string brandKey)
        {
            return Path.Combine(_logoCacheDirectory, $"{brandKey.ToLower()}.png");
        }

        /// <summary>
        /// Get fallback logo URI (uses OMNIA icon as default)
        /// </summary>
        private string GetFallbackLogoUri()
        {
            // Use OMNIA icon as fallback
            return "pack://application:,,,/Assets/omnia_icon.png";
        }

        private bool IsLogoCacheExpired(string filePath)
        {
            try
            {
                var fileInfo = new FileInfo(filePath);
                return DateTime.UtcNow - fileInfo.LastWriteTimeUtc > TimeSpan.FromDays(CacheDurationDays);
            }
            catch
            {
                return true;
            }
        }

        #endregion

        #region Cache Persistence

        private BrandAssetCache LoadCacheFromDisk()
        {
            try
            {
                if (File.Exists(_brandCacheFile))
                {
                    var json = File.ReadAllText(_brandCacheFile);
                    var cache = JsonConvert.DeserializeObject<BrandAssetCache>(json);
                    if (cache != null)
                    {
                        // Cleanup expired entries
                        cache.CleanupExpired();
                        return cache;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Cache load error: {ex.Message}");
            }

            return new BrandAssetCache();
        }

        private void SaveCacheToDisk()
        {
            try
            {
                var json = JsonConvert.SerializeObject(_cache, Formatting.Indented);
                File.WriteAllText(_brandCacheFile, json);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Cache save error: {ex.Message}");
            }
        }

        /// <summary>
        /// Clear all cached brand data and logos
        /// </summary>
        public void ClearCache()
        {
            try
            {
                _cache = new BrandAssetCache();

                if (File.Exists(_brandCacheFile))
                    File.Delete(_brandCacheFile);

                if (Directory.Exists(_logoCacheDirectory))
                {
                    foreach (var file in Directory.GetFiles(_logoCacheDirectory))
                    {
                        File.Delete(file);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Cache clear error: {ex.Message}");
            }
        }

        #endregion

        #region Disposal

        public void Dispose()
        {
            if (!_isDisposed)
            {
                _httpClient?.Dispose();
                _isDisposed = true;
            }
        }

        #endregion
    }
}
