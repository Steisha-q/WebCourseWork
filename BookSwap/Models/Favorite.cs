using Microsoft.AspNetCore.Identity;

namespace BookSwap.Models
{
    public class Favorite
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;
        public IdentityUser? User { get; set; }

        public int BookId { get; set; }
        public Book? Book { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class FavoriteButtonViewModel
    {
        public int BookId { get; set; }
        public bool IsFavorite { get; set; }
    }
}