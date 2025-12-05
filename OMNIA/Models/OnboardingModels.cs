using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace OMNIA.Models
{
    /// <summary>
    /// Status of the onboarding process
    /// </summary>
    public enum OnboardingStatus
    {
        /// <summary>User has not started onboarding</summary>
        NotStarted,
        /// <summary>User is currently going through onboarding</summary>
        InProgress,
        /// <summary>User has completed all onboarding steps</summary>
        Completed,
        /// <summary>User has skipped the onboarding process</summary>
        Skipped
    }

    /// <summary>
    /// Represents a single step in the onboarding process
    /// </summary>
    public class OnboardingStep
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("title")]
        public string Title { get; set; } = string.Empty;

        [JsonProperty("description")]
        public string? Description { get; set; }

        [JsonProperty("step_number")]
        public int StepNumber { get; set; }

        [JsonProperty("icon_glyph")]
        public string? IconGlyph { get; set; }

        [JsonProperty("is_completed")]
        public bool IsCompleted { get; set; }

        [JsonProperty("is_skipped")]
        public bool IsSkipped { get; set; }

        [JsonProperty("completed_at")]
        public DateTime? CompletedAt { get; set; }

        [JsonProperty("skipped_at")]
        public DateTime? SkippedAt { get; set; }

        /// <summary>
        /// Whether this step has been addressed (either completed or skipped)
        /// </summary>
        public bool IsAddressed => IsCompleted || IsSkipped;

        /// <summary>
        /// Gets the status text for display
        /// </summary>
        public string StatusText =>
            IsCompleted ? "Completed" :
            IsSkipped ? "Skipped" : "Pending";
    }

    /// <summary>
    /// Represents the overall onboarding state for a user
    /// </summary>
    public class OnboardingState
    {
        [JsonProperty("user_id")]
        public string UserId { get; set; } = string.Empty;

        [JsonProperty("current_step")]
        public int CurrentStep { get; set; }

        [JsonProperty("is_completed")]
        public bool IsCompleted { get; set; }

        [JsonProperty("completed_at")]
        public DateTime? CompletedAt { get; set; }

        [JsonProperty("steps")]
        public List<OnboardingStep> Steps { get; set; } = new();

        /// <summary>
        /// Gets the current onboarding status
        /// </summary>
        public OnboardingStatus Status
        {
            get
            {
                if (IsCompleted) return OnboardingStatus.Completed;
                if (Steps.All(s => s.IsSkipped)) return OnboardingStatus.Skipped;
                if (CurrentStep > 0 || Steps.Any(s => s.IsCompleted)) return OnboardingStatus.InProgress;
                return OnboardingStatus.NotStarted;
            }
        }

        /// <summary>
        /// Gets the total number of steps
        /// </summary>
        public int TotalSteps => Steps.Count;

        /// <summary>
        /// Gets the number of completed steps
        /// </summary>
        public int CompletedSteps => Steps.Count(s => s.IsCompleted);

        /// <summary>
        /// Gets the progress percentage (0-100)
        /// </summary>
        public int ProgressPercentage => TotalSteps > 0
            ? (int)Math.Round((double)CompletedSteps / TotalSteps * 100)
            : 0;

        /// <summary>
        /// Gets the next incomplete step, if any
        /// </summary>
        public OnboardingStep? NextStep =>
            Steps.OrderBy(s => s.StepNumber)
                 .FirstOrDefault(s => !s.IsAddressed);
    }
}
