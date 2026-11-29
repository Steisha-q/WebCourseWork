using BookSwap.Data;
using BookSwap.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using BookSwap.Services;

namespace BookSwap.Controllers
{
    [Authorize]
    public class FollowsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly INotificationService _notifications;

        public FollowsController(
            ApplicationDbContext context,
            INotificationService notifications)
        {
            _context = context;
            _notifications = notifications;
        }
        // Follow / unfollow
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(string userId, string? returnUrl)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            if (userId == currentUserId)
                return BadRequest("You cannot follow yourself.");

            if (!await _context.Users.AnyAsync(u => u.Id == userId))
                return NotFound();

            var existing = await _context.Follows
                .FirstOrDefaultAsync(f =>
                    f.FollowerId == currentUserId && f.FollowingId == userId);

            if (existing != null)
            {
                _context.Follows.Remove(existing);
            }
            else
            {
                _context.Follows.Add(new Follow
                {
                    FollowerId = currentUserId,
                    FollowingId = userId,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _context.SaveChangesAsync();

            if (existing == null)
            {
                var followerName = await _notifications.GetDisplayNameAsync(currentUserId);

                await _notifications.SendAsync(
                    userId, "NewFollower",
                    $"{followerName} started following you.",
                    $"/Profile/Details/{currentUserId}");
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);

            return RedirectToAction("Details", "Profile", new { id = userId });
        }

        // Followers or following list of a user
        public async Task<IActionResult> List(string? id, string type = "following")
        {
            id ??= User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (id == null)
                return Challenge();

            var owner = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == id);

            if (owner == null)
                return NotFound();

            bool showFollowers = type == "followers";

            var ids = await _context.Follows
                .AsNoTracking()
                .Where(f => showFollowers ? f.FollowingId == id : f.FollowerId == id)
                .OrderByDescending(f => f.CreatedAt)
                .Select(f => showFollowers ? f.FollowerId : f.FollowingId)
                .ToListAsync();

            var users = await _context.Users
                .AsNoTracking()
                .Where(u => ids.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id);

            var profiles = await _context.UserProfiles
                .AsNoTracking()
                .Where(p => ids.Contains(p.UserId))
                .ToDictionaryAsync(p => p.UserId);

            var items = new List<FollowUserItem>();

            foreach (var userId in ids)
            {
                if (!users.TryGetValue(userId, out var user))
                    continue;

                profiles.TryGetValue(userId, out var profile);

                items.Add(new FollowUserItem
                {
                    UserId = userId,
                    DisplayName = profile?.DisplayName ?? DefaultDisplayName(user.UserName),
                    City = profile?.City,
                    AvatarUrl = profile?.AvatarUrl
                });
            }

            var ownerProfile = await _context.UserProfiles
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == id);

            return View(new FollowListViewModel
            {
                OwnerId = id,
                OwnerName = ownerProfile?.DisplayName ?? DefaultDisplayName(owner.UserName),
                Type = showFollowers ? "followers" : "following",
                Users = items
            });
        }

        private static string DefaultDisplayName(string? userName)
        {
            if (string.IsNullOrWhiteSpace(userName))
                return "User";

            var at = userName.IndexOf('@');
            var name = at > 0 ? userName[..at] : userName;

            return name.Length > 50 ? name[..50] : name;
        }
    }
}