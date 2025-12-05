using System;
using OMNIA.Models;

namespace OMNIA.Services
{
    /// <summary>
    /// Event args for device connection events
    /// </summary>
    public class DeviceConnectedEventArgs : EventArgs
    {
        public AccessoryInfo Device { get; }
        public bool IsNewConnection { get; }
        public DateTime Timestamp { get; }

        public DeviceConnectedEventArgs(AccessoryInfo device, bool isNewConnection = true)
        {
            Device = device;
            IsNewConnection = isNewConnection;
            Timestamp = DateTime.Now;
        }
    }

    /// <summary>
    /// Event args for device disconnection events
    /// </summary>
    public class DeviceDisconnectedEventArgs : EventArgs
    {
        public AccessoryInfo Device { get; }
        public DateTime Timestamp { get; }

        public DeviceDisconnectedEventArgs(AccessoryInfo device)
        {
            Device = device;
            Timestamp = DateTime.Now;
        }
    }

    /// <summary>
    /// Global service for device connection/disconnection notifications
    /// Allows the UI to respond to device events from anywhere in the app
    /// </summary>
    public class DeviceNotificationService
    {
        private static DeviceNotificationService? _instance;
        private static readonly object _lock = new();

        /// <summary>
        /// Singleton instance
        /// </summary>
        public static DeviceNotificationService Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        _instance ??= new DeviceNotificationService();
                    }
                }
                return _instance;
            }
        }

        /// <summary>
        /// Fired when a new device is connected
        /// </summary>
        public event EventHandler<DeviceConnectedEventArgs>? DeviceConnected;

        /// <summary>
        /// Fired when a device is disconnected
        /// </summary>
        public event EventHandler<DeviceDisconnectedEventArgs>? DeviceDisconnected;

        /// <summary>
        /// Whether notifications are enabled
        /// </summary>
        public bool NotificationsEnabled { get; set; } = true;

        /// <summary>
        /// Whether to show notifications for storage devices (USB sticks, external drives)
        /// </summary>
        public bool ShowStorageDeviceNotifications { get; set; } = true;

        private DeviceNotificationService() { }

        /// <summary>
        /// Notify that a device was connected
        /// </summary>
        public void NotifyDeviceConnected(AccessoryInfo device)
        {
            if (!NotificationsEnabled) return;

            // Skip storage devices if disabled
            if (!ShowStorageDeviceNotifications && IsStorageDevice(device)) return;

            DeviceConnected?.Invoke(this, new DeviceConnectedEventArgs(device));
        }

        /// <summary>
        /// Notify that a device was disconnected
        /// </summary>
        public void NotifyDeviceDisconnected(AccessoryInfo device)
        {
            if (!NotificationsEnabled) return;

            DeviceDisconnected?.Invoke(this, new DeviceDisconnectedEventArgs(device));
        }

        /// <summary>
        /// Check if a device is a storage device
        /// </summary>
        private static bool IsStorageDevice(AccessoryInfo device)
        {
            var name = device.Name.ToLowerInvariant();
            var manufacturer = device.Manufacturer.ToLowerInvariant();

            // Known storage brands/keywords
            return name.Contains("flash drive") ||
                   name.Contains("usb drive") ||
                   name.Contains("mass storage") ||
                   name.Contains("disk drive") ||
                   name.Contains("external drive") ||
                   manufacturer.Contains("sandisk") ||
                   manufacturer.Contains("kingston") ||
                   manufacturer.Contains("seagate") ||
                   manufacturer.Contains("western digital") ||
                   manufacturer.Contains("transcend") ||
                   manufacturer.Contains("samsung") && name.Contains("drive");
        }
    }
}
