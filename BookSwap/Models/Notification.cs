using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace BookSwap.Models
{
    public class Notification
    {
        public int Id { get; set; }

        // Recipient
        [Required]
        public string UserId { get; set; } = string.Empty;
        public IdentityUser? User { get; set; }

        [Required, StringLength(50)]
        public string Type { get; set; } = string.Empty;

        [Required, StringLength(500)]
        public string Message { get; set; } = string.Empty;

        // Local URL opened when the notification is clicked
        [StringLength(300)]
        public string? LinkUrl { get; set; }

        public bool IsRead { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}