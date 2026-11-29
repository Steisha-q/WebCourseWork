using BookSwap.Data;
using BookSwap.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BookSwap.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private const string AvatarFolder = "/images/avatars/";

        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public ProfileController(
            ApplicationDbContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        public async Task<IActionResult> Details(string? id)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            id ??= currentUserId;

            if (id == null)
                return Challenge();

            var user = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null)
                return NotFound();

            var profile = await _context.UserProfiles
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == id);

            var books = await _context.Books
                .AsNoTracking()
                .Where(b => b.OwnerId == id && b.IsAvailable)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();

            var completedSwaps = await _context.SwapRequests
                .CountAsync(s =>
                    s.Status == "Completed" &&
                    (s.SenderId == id || s.ReceiverId == id));

            var reviews = await _context.Reviews
    .AsNoTracking()
    .Include(r => r.Reviewer)
    .Where(r => r.TargetUserId == id && !r.IsHidden)
    .OrderByDescending(r => r.CreatedAt)
    .ToListAsync();

            var reviewerIds = reviews.Select(r => r.ReviewerId).Distinct().ToList();

            var reviewerNames = await _context.UserProfiles
                .AsNoTracking()
                .Where(p => reviewerIds.Contains(p.UserId))
                .ToDictionaryAsync(p => p.UserId, p => p.DisplayName);

            var followersCount = await _context.Follows.CountAsync(f => f.FollowingId == id);
            var followingCount = await _context.Follows.CountAsync(f => f.FollowerId == id);

            var isFollowing = currentUserId != null && id != currentUserId &&
                await _context.Follows.AnyAsync(f =>
                    f.FollowerId == currentUserId && f.FollowingId == id);

            var model = new ProfileDetailsViewModel
            {
                UserId = user.Id,
                UserName = user.UserName,
                DisplayName = profile?.DisplayName ?? DefaultDisplayName(user.UserName),
                City = profile?.City,
                Bio = profile?.Bio,
                AvatarUrl = profile?.AvatarUrl,
                MemberSince = profile?.CreatedAt,
                IsOwnProfile = id == currentUserId,
                CompletedSwaps = completedSwaps,
                Books = books,
                AverageRating = reviews.Count > 0
    ? reviews.Average(r => (double)r.Rating)
    : (double?)null,
                ReviewsCount = reviews.Count,
                Reviews = reviews.Select(r => new ReviewItemViewModel
                {
                    Id = r.Id,
                    ReviewerId = r.ReviewerId,
                    ReviewerName = reviewerNames.TryGetValue(r.ReviewerId, out var name)
                        ? name
                        : DefaultDisplayName(r.Reviewer?.UserName),
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt
                }).ToList(),
                FollowersCount = followersCount,
                FollowingCount = followingCount,
                IsFollowing = isFollowing
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var profile = await _context.UserProfiles
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == userId);

            var model = new EditProfileViewModel
            {
                DisplayName = profile?.DisplayName ?? DefaultDisplayName(User.Identity?.Name),
                Bio = profile?.Bio,
                City = profile?.City,
                CurrentAvatarUrl = profile?.AvatarUrl
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditProfileViewModel input, IFormFile? avatar)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var profile = await _context.UserProfiles
                .FirstOrDefaultAsync(p => p.UserId == userId);

            input.CurrentAvatarUrl = profile?.AvatarUrl;

            if (!ModelState.IsValid)
                return View(input);

            string? newAvatarUrl = null;

            if (avatar != null && avatar.Length > 0)
            {
                var (extension, error) = await ValidateImageAsync(avatar);

                if (error != null)
                {
                    ModelState.AddModelError("avatar", error);
                    return View(input);
                }

                var folder = Path.Combine(
                    _environment.WebRootPath, "images", "avatars");
                Directory.CreateDirectory(folder);

                var fileName = Guid.NewGuid().ToString("N") + extension;

                using (var stream = new FileStream(
                    Path.Combine(folder, fileName), FileMode.CreateNew))
                {
                    await avatar.CopyToAsync(stream);
                }

                newAvatarUrl = AvatarFolder + fileName;
            }

            if (profile == null)
            {
                profile = new UserProfile
                {
                    UserId = userId,
                    CreatedAt = DateTime.UtcNow
                };
                _context.UserProfiles.Add(profile);
            }

            var oldAvatarUrl = profile.AvatarUrl;

            profile.DisplayName = input.DisplayName.Trim();
            profile.Bio = string.IsNullOrWhiteSpace(input.Bio) ? null : input.Bio.Trim();
            profile.City = string.IsNullOrWhiteSpace(input.City) ? null : input.City.Trim();

            if (newAvatarUrl != null)
                profile.AvatarUrl = newAvatarUrl;
            else if (input.RemoveAvatar)
                profile.AvatarUrl = null;

            await _context.SaveChangesAsync();

            if (profile.AvatarUrl != oldAvatarUrl)
                DeleteAvatarFile(oldAvatarUrl);

            TempData["Success"] = "Profile updated.";

            return RedirectToAction(nameof(Details));
        }

        private static string DefaultDisplayName(string? userName)
        {
            if (string.IsNullOrWhiteSpace(userName))
                return "User";

            var at = userName.IndexOf('@');
            var name = at > 0 ? userName[..at] : userName;

            return name.Length > 50 ? name[..50] : name;
        }

        private void DeleteAvatarFile(string? avatarUrl)
        {
            if (string.IsNullOrEmpty(avatarUrl) ||
                !avatarUrl.StartsWith(AvatarFolder))
                return;

            // GetFileName protects against path traversal
            var path = Path.Combine(
                _environment.WebRootPath, "images", "avatars",
                Path.GetFileName(avatarUrl));

            if (System.IO.File.Exists(path))
                System.IO.File.Delete(path);
        }

        // Returns the real extension (by file signature) or an error message
        private static async Task<(string? Extension, string? Error)> ValidateImageAsync(
            IFormFile file)
        {
            if (file.Length > 5 * 1024 * 1024)
                return (null, "Image size must not exceed 5 MB.");

            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!allowed.Contains(ext))
                return (null, "Only JPG, PNG and WEBP images are allowed.");

            if (file.Length < 12)
                return (null, "Invalid image file.");

            var header = new byte[12];

            using (var stream = file.OpenReadStream())
            {
                await stream.ReadExactlyAsync(header);
            }

            bool isJpeg = header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;

            bool isPng = header.AsSpan(0, 8).SequenceEqual(
                new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });

            bool isWebp =
                System.Text.Encoding.ASCII.GetString(header, 0, 4) == "RIFF" &&
                System.Text.Encoding.ASCII.GetString(header, 8, 4) == "WEBP";

            if (isJpeg) return (".jpg", null);
            if (isPng) return (".png", null);
            if (isWebp) return (".webp", null);

            return (null, "Unsupported or invalid image file.");
        }
    }
}