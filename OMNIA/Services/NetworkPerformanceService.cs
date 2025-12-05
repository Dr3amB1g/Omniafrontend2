using System;
using System.Diagnostics;
using System.Linq;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using OMNIA.Models;

namespace OMNIA.Services
{
    public class NetworkPerformanceService
    {
        private NetworkInterface? _activeAdapter;
        private long _lastBytesSent;
        private long _lastBytesReceived;
        private DateTime _lastCheck;
        public async Task<NetworkPerformanceInfo> RunNetworkTest()
        {
            var info = new NetworkPerformanceInfo
            {
                IsTestRunning = true,
                Status = "Testing..."
            };

            try
            {
                // Test 1: Ping Google DNS
                info.Status = "Testing latency...";
                var pingResults = await TestPingAsync("8.8.8.8", 10);
                info.PingLatency = (int)pingResults.Average;
                info.PacketLoss = pingResults.PacketLoss;
                info.Server = "Google DNS (8.8.8.8)";

                // Determine connection quality
                info.ConnectionQuality = DetermineConnectionQuality(info.PingLatency, info.PacketLoss);

                info.Status = "Test completed!";
                info.IsTestRunning = false;

                // Note: Real download/upload speed testing would require external services
                // For now, we're showing network adapter speed from WMI
                info.DownloadSpeed = 0; // Would need external speed test service
                info.UploadSpeed = 0; // Would need external speed test service
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Network test error: {ex.Message}");
                info.Status = "Test failed";
                info.IsTestRunning = false;
                info.ConnectionQuality = "Error";
            }

            return info;
        }

        private async Task<PingResults> TestPingAsync(string host, int count)
        {
            var ping = new Ping();
            var results = new System.Collections.Generic.List<long>();
            int failed = 0;

            for (int i = 0; i < count; i++)
            {
                try
                {
                    var reply = await ping.SendPingAsync(host, 2000);
                    if (reply.Status == IPStatus.Success)
                    {
                        results.Add(reply.RoundtripTime);
                    }
                    else
                    {
                        failed++;
                    }
                }
                catch
                {
                    failed++;
                }

                await Task.Delay(100); // Small delay between pings
            }

            return new PingResults
            {
                Average = results.Count > 0 ? results.Average() : 9999,
                Min = results.Count > 0 ? results.Min() : 0,
                Max = results.Count > 0 ? results.Max() : 0,
                PacketLoss = (failed / (double)count) * 100
            };
        }

        private string DetermineConnectionQuality(int ping, double packetLoss)
        {
            if (packetLoss > 5) return "Poor";
            if (ping < 20) return "Excellent";
            if (ping < 50) return "Good";
            if (ping < 100) return "Fair";
            return "Poor";
        }

        public NetworkBandwidth GetCurrentBandwidth()
        {
            try
            {
                // Get the active network adapter (first operational one)
                if (_activeAdapter == null || _activeAdapter.OperationalStatus != OperationalStatus.Up)
                {
                    _activeAdapter = NetworkInterface.GetAllNetworkInterfaces()
                        .FirstOrDefault(n => n.OperationalStatus == OperationalStatus.Up &&
                                           n.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                                           n.NetworkInterfaceType != NetworkInterfaceType.Tunnel);
                }

                if (_activeAdapter == null)
                {
                    return new NetworkBandwidth { DownloadSpeed = 0, UploadSpeed = 0 };
                }

                var stats = _activeAdapter.GetIPv4Statistics();
                var currentBytesSent = stats.BytesSent;
                var currentBytesReceived = stats.BytesReceived;
                var now = DateTime.Now;

                double downloadSpeed = 0;
                double uploadSpeed = 0;

                if (_lastCheck != default(DateTime))
                {
                    var timeDiff = (now - _lastCheck).TotalSeconds;
                    if (timeDiff > 0)
                    {
                        // Calculate speeds in MB/s
                        downloadSpeed = ((currentBytesReceived - _lastBytesReceived) / timeDiff) / (1024.0 * 1024.0);
                        uploadSpeed = ((currentBytesSent - _lastBytesSent) / timeDiff) / (1024.0 * 1024.0);
                    }
                }

                _lastBytesSent = currentBytesSent;
                _lastBytesReceived = currentBytesReceived;
                _lastCheck = now;

                return new NetworkBandwidth
                {
                    DownloadSpeed = Math.Max(0, downloadSpeed),
                    UploadSpeed = Math.Max(0, uploadSpeed),
                    AdapterSpeed = _activeAdapter.Speed / 1_000_000.0 // Convert to Mbps
                };
            }
            catch
            {
                return new NetworkBandwidth { DownloadSpeed = 0, UploadSpeed = 0 };
            }
        }

        private class PingResults
        {
            public double Average { get; set; }
            public long Min { get; set; }
            public long Max { get; set; }
            public double PacketLoss { get; set; }
        }

        public class NetworkBandwidth
        {
            public double DownloadSpeed { get; set; } // MB/s
            public double UploadSpeed { get; set; }   // MB/s
            public double AdapterSpeed { get; set; }   // Mbps
        }
    }
}
