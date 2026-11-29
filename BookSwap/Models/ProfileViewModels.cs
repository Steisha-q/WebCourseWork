using System.ComponentModel.DataAnnotations;

namespace BookSwap.Models
{
    public class EditProfileViewModel
    {
        [Required(ErrorMessage = "Enter a display name")]
        [StringLength(50)]
        [Display(Name = "Display name")]
        public string DisplayName { get; set; } = string.Empty;

        [StringLength(500)]
        [Display(Name = "About me")]
        public string? Bio { get; set; }

        [StringLength(100)]
        public string? City { get; set; }

        public string? CurrentAvatarUrl { get; set; }

        [Display(Name = "Remove current avatar")]
        public bool RemoveAvatar { get; set; }
    }

    public class ProfileDetailsViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string? UserName { get; set; }
        public string? City { get; set; }
        public string? Bio { get; set; }
        public string? AvatarUrl { get; set; }
        public DateTime? MemberSince { get; set; }
        public bool IsOwnProfile { get; set; }
        public int CompletedSwaps { get; set; }
        public List<Book> Books { get; set; } = new();
        public double? AverageRating { get; set; }
        public int ReviewsCount { get; set; }
        public List<ReviewItemViewModel> Reviews { get; set; } = new();
        public int FollowersCount { get; set; }
        public int FollowingCount { get; set; }
        public bool IsFollowing { get; set; }
    }
}