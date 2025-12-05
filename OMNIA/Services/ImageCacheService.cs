using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace OMNIA.Services
{
    /// <summary>
    /// Thread-safe image cache with LRU eviction and async loading.
    /// Optimized for game library artwork with configurable memory limits.
    /// </summary>
    public class ImageCacheService : IDisposable
    {
        private static ImageCacheService? _instance;
        private static readonly object _lock = new object();

        public static ImageCacheService Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        _instance ??= new ImageCacheService();
                    }
                }
                return _instance;
            }
        }

        // LRU cache with access tracking
        private readonly ConcurrentDictionary<string, CacheEntry> _cache = new();
        private readonly LinkedList<string> _accessOrder = new();
        private readonly object _lruLock = new();

        // Configuration
        private const int MaxCacheItems = 200;
        private const int EvictionBatchSize = 50;
        private const int ThumbnailDecodeWidth = 300;
        private const int FullDecodeWidth = 600;

        private bool _disposed;

        private ImageCacheService() { }

        /// <summary>
        /// Gets cached image or loads it asynchronously
        /// </summary>
        public async Task<BitmapImage?> GetImageAsync(string path, bool thumbnail = true)
        {
            if (string.IsNullOrEmpty(path))
                return null;

            var key = $"{path}_{(thumbnail ? "thumb" : "full")}";

            // Check cache first
            if (_cache.TryGetValue(key, out var entry))
            {
                UpdateAccessOrder(key);
                return entry.Image;
            }

            // Load asynchronously
            var image = await Task.Run(() => LoadImage(path, thumbnail));

            if (image != null)
            {
                AddToCache(key, image);
            }

            return image;
        }

        /// <summary>
        /// Synchronous cache check (for bindings that need immediate response)
        /// </summary>
        public BitmapImage? GetCachedImage(string path, bool thumbnail = true)
        {
            if (string.IsNullOrEmpty(path))
                return null;

            var key = $"{path}_{(thumbnail ? "thumb" : "full")}";

            if (_cache.TryGetValue(key, out var entry))
            {
                UpdateAccessOrder(key);
                return entry.Image;
            }

            return null;
        }

        /// <summary>
        /// Preload images in background (for visible items)
        /// </summary>
        public void PreloadImages(IEnumerable<string> paths, bool thumbnail = true)
        {
            Task.Run(async () =>
            {
                foreach (var path in paths)
                {
                    if (_disposed) break;
                    await GetImageAsync(path, thumbnail);
                }
            });
        }

        private BitmapImage? LoadImage(string path, bool thumbnail)
        {
            try
            {
                if (!File.Exists(path))
                    return null;

                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                bitmap.UriSource = new Uri(path, UriKind.Absolute);
                bitmap.DecodePixelWidth = thumbnail ? ThumbnailDecodeWidth : FullDecodeWidth;
                bitmap.EndInit();
                bitmap.Freeze(); // Essential for cross-thread access

                return bitmap;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Image load error: {path} - {ex.Message}");
                return null;
            }
        }

        private void AddToCache(string key, BitmapImage image)
        {
            lock (_lruLock)
            {
                // Evict if at capacity
                if (_cache.Count >= MaxCacheItems)
                {
                    EvictOldest(EvictionBatchSize);
                }

                var entry = new CacheEntry(image, DateTime.UtcNow);
                _cache[key] = entry;
                _accessOrder.AddFirst(key);
            }
        }

        private void UpdateAccessOrder(string key)
        {
            lock (_lruLock)
            {
                _accessOrder.Remove(key);
                _accessOrder.AddFirst(key);
            }
        }

        private void EvictOldest(int count)
        {
            // Already in lock from AddToCache
            for (int i = 0; i < count && _accessOrder.Count > 0; i++)
            {
                var oldest = _accessOrder.Last;
                if (oldest != null)
                {
                    _cache.TryRemove(oldest.Value, out _);
                    _accessOrder.RemoveLast();
                }
            }

            System.Diagnostics.Debug.WriteLine($"ImageCache: Evicted {count} items, {_cache.Count} remaining");
        }

        /// <summary>
        /// Clears all cached images
        /// </summary>
        public void Clear()
        {
            lock (_lruLock)
            {
                _cache.Clear();
                _accessOrder.Clear();
            }

            System.Diagnostics.Debug.WriteLine("ImageCache: Cleared");
        }

        /// <summary>
        /// Gets current cache statistics
        /// </summary>
        public (int Count, int MaxItems) GetStats()
        {
            return (_cache.Count, MaxCacheItems);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Clear();
        }

        private class CacheEntry
        {
            public BitmapImage Image { get; }
            public DateTime CachedAt { get; }

            public CacheEntry(BitmapImage image, DateTime cachedAt)
            {
                Image = image;
                CachedAt = cachedAt;
            }
        }
    }
}
