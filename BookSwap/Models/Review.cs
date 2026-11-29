using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace BookSwap.Models
{
    public class Review
    {
        public int Id { get; set; }

        public int SwapRequestId { get; set; }
        public SwapRequest? SwapRequest { get; set; }

        // Who wrote the review
        public string ReviewerId { get; set; } = string.Empty;
        public IdentityUser? Reviewer { get; set; }

        // Who the review is about
        public string TargetUserId { get; set; } = string.Empty;
        public IdentityUser? TargetUser { get; set; }

        [Range(1, 5)]
        public int Rating { get; set; }

        [StringLength(1000)]
        public string? Comment { get; set; }

        // Set by a moderator: hidden reviews are not shown on profiles
        public bool IsHidden { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class CreateReviewViewModel
    {
        public int SwapRequestId { get; set; }

        public string TargetUserId { get; set; } = string.Empty;

        public string TargetName { get; set; } = string.Empty;

        [Range(1, 5, ErrorMessage = "Choose a rating from 1 to 5")]
        public int Rating { get; set; } = 5;

        [StringLength(1000)]
        public string? Comment { get; set; }
    }

    public class ReviewItemViewModel
    {
        public int Id { get; set; }
        public string ReviewerId { get; set; } = string.Empty;
        public string ReviewerName { get; set; } = string.Empty;
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}