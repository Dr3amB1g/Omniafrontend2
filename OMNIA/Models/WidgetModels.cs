using System;

namespace OMNIA.Models
{
    /// <summary>
    /// Represents a gaming goal for the Goals widget
    /// </summary>
    public class GamingGoal
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Title { get; set; } = "";
        public string? GameName { get; set; }
        public bool IsCompleted { get; set; }
        public DateTime? CompletedDate { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        // Display helpers
        public string StatusIcon => IsCompleted ? "\u2714" : "\u25CB"; // Check mark or circle
        public string StatusColor => IsCompleted ? "#22C55E" : "#8B949E";
    }

    /// <summary>
    /// Represents a countdown event for the Countdown widget
    /// </summary>
    public class CountdownEvent
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Title { get; set; } = "";
        public DateTime TargetDate { get; set; }
        public string? IconGlyph { get; set; } = "\uE787"; // Calendar icon
        public string? AccentColor { get; set; } = "#8B5CF6"; // Purple default

        // Computed properties
        public TimeSpan TimeRemaining => TargetDate - DateTime.Now;
        public int DaysRemaining => Math.Max(0, (int)Math.Ceiling(TimeRemaining.TotalDays));
        public int HoursRemaining => Math.Max(0, TimeRemaining.Hours);
        public bool IsPast => DateTime.Now > TargetDate;
        public bool IsToday => TargetDate.Date == DateTime.Today;
        public bool IsTomorrow => TargetDate.Date == DateTime.Today.AddDays(1);
        public bool IsThisWeek => DaysRemaining <= 7 && !IsPast;

        // Display helpers
        public string DisplayText
        {
            get
            {
                if (IsPast) return "Released!";
                if (IsToday) return "Today!";
                if (IsTomorrow) return "Tomorrow!";
                if (DaysRemaining <= 7) return $"{DaysRemaining}d {HoursRemaining}h";
                return $"{DaysRemaining} days";
            }
        }

        public string DateDisplay => TargetDate.ToString("MMM d, yyyy");
    }
}
