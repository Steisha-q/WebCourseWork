using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace BookSwap.Models
{
    public class ChatMessage
    {
        public int Id { get; set; }

        [Required]
        public string SenderId { get; set; } = string.Empty;
        public IdentityUser? Sender { get; set; }

        [Required]
        public string ReceiverId { get; set; } = string.Empty;
        public IdentityUser? Receiver { get; set; }

        [Required, StringLength(2000)]
        public string Text { get; set; } = string.Empty;

        public bool IsRead { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class ConversationListItem
    {
        public string UserId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public string LastMessage { get; set; } = string.Empty;
        public bool LastFromMe { get; set; }
        public DateTime LastMessageAt { get; set; }
        public int UnreadCount { get; set; }
    }

    public class ConversationViewModel
    {
        public string CurrentUserId { get; set; } = string.Empty;
        public string OtherUserId { get; set; } = string.Empty;
        public string OtherName { get; set; } = string.Empty;
        public int LastMessageId { get; set; }
        public List<ChatMessage> Messages { get; set; } = new();
    }
}