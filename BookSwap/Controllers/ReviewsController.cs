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
    public class ReviewsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly INotificationService _notifications;

        public ReviewsController(
            ApplicationDbContext context,
            INotificationService notifications)
        {
            _context = context;
            _notifications = notifications;
        }

        // ── Leave a review ─────────────────────────────────────────────

        [HttpGet]
        public async Task<IActionResult> Create(int swapId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var swap = await GetReviewableSwapAsync(swapId, userId);
            if (swap == null)
                return NotFound();

            var targetId = swap.SenderId == userId ? swap.ReceiverId : swap.SenderId;

            if (await AlreadyReviewedAsync(swapId, userId))
            {
                TempData["Error"] = "You already reviewed this swap.";
                return RedirectToAction("Details", "Profile", new { id = targetId });
            }

            return View(new CreateReviewViewModel
            {
                SwapRequestId = swapId,
                TargetUserId = targetId,
                TargetName = await GetDisplayNameAsync(targetId)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateReviewViewModel input)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var swap = await GetReviewableSwapAsync(input.SwapRequestId, userId);
            if (swap == null)
                return NotFound();

            // The target is always computed on the server, never trusted from the form
            var targetId = swap.SenderId == userId ? swap.ReceiverId : swap.SenderId;
            input.TargetUserId = targetId;
            input.TargetName = await GetDisplayNameAsync(targetId);

            if (await AlreadyReviewedAsync(input.SwapRequestId, userId))
            {
                TempData["Error"] = "You already reviewed this swap.";
                return RedirectToAction("Details", "Profile", new { id = targetId });
            }

            if (!ModelState.IsValid)
                return View(input);

            _context.Reviews.Add(new Review
            {
                SwapRequestId = input.SwapRequestId,
                ReviewerId = userId,
                TargetUserId = targetId,
                Rating = input.Rating,
                Comment = string.IsNullOrWhiteSpace(input.Comment) ? null : input.Comment.Trim(),
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            var reviewerName = await _notifications.GetDisplayNameAsync(userId);

            await _notifications.SendAsync(
                targetId, "NewReview",
                $"{reviewerName} left you a review ({input.Rating}/5).",
                $"/Profile/Details/{targetId}");

            TempData["Success"] = "Thank you! Your review was published.";
            return RedirectToAction("Details", "Profile", new { id = targetId });
        }

        // ── Helpers ────────────────────────────────────────────────────

        // A swap can be reviewed only if it is completed and the user took part in it
        private async Task<SwapRequest?> GetReviewableSwapAsync(int swapId, string userId)
        {
            var swap = await _context.SwapRequests
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == swapId);

            if (swap == null || swap.Status != "Completed")
                return null;

            if (swap.SenderId != userId && swap.ReceiverId != userId)
                return null;

            return swap;
        }

        private Task<bool> AlreadyReviewedAsync(int swapId, string userId)
        {
            return _context.Reviews.AnyAsync(r =>
                r.SwapRequestId == swapId && r.ReviewerId == userId);
        }

        private async Task<string> GetDisplayNameAsync(string userId)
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