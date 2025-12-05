using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace OMNIA.Services
{
    public enum ToastType
    {
        Success,
        Error,
        Warning,
        Info
    }

    public class ToastMessage
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public ToastType Type { get; set; } = ToastType.Info;
        public int DurationMs { get; set; } = 4000;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public bool IsClosing { get; set; }

        public string Icon => Type switch
        {
            ToastType.Success => "✓",
            ToastType.Error => "✕",
            ToastType.Warning => "⚠",
            ToastType.Info => "ℹ",
            _ => "ℹ"
        };

        public string IconColor => Type switch
        {
            ToastType.Success => "#22C55E",
            ToastType.Error => "#EF4444",
            ToastType.Warning => "#FF6B35",
            ToastType.Info => "#8B5CF6",
            _ => "#8B5CF6"
        };

        public string StyleKey => Type switch
        {
            ToastType.Success => "ToastSuccess",
            ToastType.Error => "ToastError",
            ToastType.Warning => "ToastWarning",
            ToastType.Info => "ToastInfo",
            _ => "ToastInfo"
        };
    }

    public class ToastService
    {
        private static ToastService? _instance;
        private static readonly object _lock = new();

        public static ToastService Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        _instance ??= new ToastService();
                    }
                }
                return _instance;
            }
        }

        public ObservableCollection<ToastMessage> Toasts { get; } = new();

        public event EventHandler<ToastMessage>? ToastAdded;
        public event EventHandler<ToastMessage>? ToastRemoved;

        private ToastService() { }

        public void Show(string message, ToastType type = ToastType.Info, string title = "", int durationMs = 4000)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                var toast = new ToastMessage
                {
                    Title = string.IsNullOrEmpty(title) ? GetDefaultTitle(type) : title,
                    Message = message,
                    Type = type,
                    DurationMs = durationMs
                };

                Toasts.Add(toast);
                ToastAdded?.Invoke(this, toast);

                // Auto-remove after duration
                if (durationMs > 0)
                {
                    var timer = new DispatcherTimer
                    {
                        Interval = TimeSpan.FromMilliseconds(durationMs)
                    };
                    timer.Tick += (s, e) =>
                    {
                        timer.Stop();
                        Remove(toast.Id);
                    };
                    timer.Start();
                }
            });
        }

        public void Success(string message, string title = "") => Show(message, ToastType.Success, title);
        public void Error(string message, string title = "") => Show(message, ToastType.Error, title);
        public void Warning(string message, string title = "") => Show(message, ToastType.Warning, title);
        public void Info(string message, string title = "") => Show(message, ToastType.Info, title);

        public void Remove(string id)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                var toast = Toasts.FirstOrDefault(t => t.Id == id);
                if (toast != null)
                {
                    toast.IsClosing = true;
                    ToastRemoved?.Invoke(this, toast);

                    // Delay actual removal for animation
                    var timer = new DispatcherTimer
                    {
                        Interval = TimeSpan.FromMilliseconds(250)
                    };
                    timer.Tick += (s, e) =>
                    {
                        timer.Stop();
                        Toasts.Remove(toast);
                    };
                    timer.Start();
                }
            });
        }

        public void Clear()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                Toasts.Clear();
            });
        }

        private static string GetDefaultTitle(ToastType type) => type switch
        {
            ToastType.Success => "Success",
            ToastType.Error => "Error",
            ToastType.Warning => "Warning",
            ToastType.Info => "Info",
            _ => "Notification"
        };
    }
}
