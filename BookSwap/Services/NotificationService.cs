using BookSwap.Data;
using BookSwap.Models;
using Microsoft.EntityFrameworkCore;

namespace BookSwap.Services
{
    public interface INotificationService
    {
        Task SendAsync(string userId, string type, string message, string? linkUrl = null);

        Task<int> GetUnreadCountAsync(string userId);

        Task<string> GetDisplayNameAsync(string userId);
    }

    public class NotificationService : INotificationService
    {
        private readonly ApplicationDbContext _context;

        public NotificationService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task SendAsync(
            string userId, string type, string message, string? linkUrl = null)
        {
            if (string.IsNullOrEmpty(userId))
                return;

            if (message.Length > 500)
                message = message[..500];

            _context.Notifications.Add(new Notification
            {
                UserId = userId,
                Type = type,
                Message = message,
                LinkUrl = linkUrl,
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
        }

        public Task<int> GetUnreadCountAsync(string userId)
        {
            return _context.Notifications
                .CountAsync(n => n.UserId == userId && !n.IsRead);
        }

        // Display name from the profile, or the part of the email before "@"
        public async Task<string> GetDisplayNameAsync(string userId)
        {
            var profile = await _context.UserProfiles
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (profile != null)
                return profile.DisplayName;

            var user = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId);

            var name = user?.UserName ?? "User";
            var at = name.IndexOf('@');

            return at > 0 ? name[..at] : name;
        }
    }
}