using Microsoft.AspNetCore.Identity;

namespace BookSwap.Models
{
    public class Follow
    {
        public int Id { get; set; }

        // The user who follows
        public string FollowerId { get; set; } = string.Empty;
        public IdentityUser? Follower { get; set; }

        // The user who is followed
        public string FollowingId { get; set; } = string.Empty;
        public IdentityUser? Following { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class FollowListViewModel
    {
        public string OwnerId { get; set; } = string.Empty;
        public string OwnerName { get; set; } = string.Empty;

        // "followers" or "following"
        public string Type { get; set; } = "following";

        public List<FollowUserItem> Users { get; set; } = new();
    }

    public class FollowUserItem
    {
        public string UserId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string? City { get; set; }
        public string? AvatarUrl { get; set; }
    }
}