using BookSwap.Data;
using BookSwap.Models;
using BookSwap.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BookSwap.Controllers
{
    [Authorize]
    public class ChatController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly INotificationService _notifications;

        public ChatController(
            ApplicationDbContext context,
            INotificationService notifications)
        {
            _context = context;
            _notifications = notifications;
        }

        // List of conversations
        public async Task<IActionResult> Index()
        {
            var me = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var groups = await _context.ChatMessages
                .AsNoTracking()
                .Where(m => m.SenderId == me || m.ReceiverId == me)
                .GroupBy(m => m.SenderId == me ? m.ReceiverId : m.SenderId)
                .Select(g => new
                {
                    PartnerId = g.Key,
                    LastId = g.Max(m => m.Id),
                    Unread = g.Count(m => m.ReceiverId == me && !m.IsRead)
                })
                .ToListAsync();

            var lastIds = groups.Select(g => g.LastId).ToList();
            var partnerIds = groups.Select(g => g.PartnerId).ToList();

            var lastMessages = await _context.ChatMessages
                .AsNoTracking()
                .Where(m => lastIds.Contains(m.Id))
                .ToDictionaryAsync(m => m.Id);

            var users = await _context.Users
                .AsNoTracking()
                .Where(u => partnerIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id);

            var profiles = await _context.UserProfiles
                .AsNoTracking()
                .Where(p => partnerIds.Contains(p.UserId))
                .ToDictionaryAsync(p => p.UserId);

            var items = new List<ConversationListItem>();

            foreach (var g in groups)
            {
                if (!users.TryGetValue(g.PartnerId, out var user) ||
                    !lastMessages.TryGetValue(g.LastId, out var last))
                    continue;

                profiles.TryGetValue(g.PartnerId, out var profile);

                var preview = last.Text.Length > 80
                    ? last.Text[..80] + "…"
                    : last.Text;

                items.Add(new ConversationListItem
                {
                    UserId = g.PartnerId,
                    DisplayName = profile?.DisplayName ?? DefaultDisplayName(user.UserName),
                    AvatarUrl = profile?.AvatarUrl,
                    LastMessage = preview,
                    LastFromMe = last.SenderId == me,
                    LastMessageAt = last.CreatedAt,
                    UnreadCount = g.Unread
                });
            }

            return View(items.OrderByDescending(i => i.LastMessageAt).ToList());
        }

        // Conversation with one user
        public async Task<IActionResult> Conversation(string id)
        {
            var me = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            if (id == me)
                return RedirectToAction(nameof(Index));

            var other = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == id);

            if (other == null)
                return NotFound();

            var messages = await _context.ChatMessages
                .AsNoTracking()
                .Where(m =>
                    (m.SenderId == me && m.ReceiverId == id) ||
                    (m.SenderId == id && m.ReceiverId == me))
                .OrderByDescending(m => m.Id)
                .Take(200)
                .ToListAsync();

            messages.Reverse();

            await _context.ChatMessages
                .Where(m => m.SenderId == id && m.ReceiverId == me && !m.IsRead)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsRead, true));

            await MarkChatNotificationsReadAsync(me, id);

            return View(new ConversationViewModel
            {
                CurrentUserId = me,
                OtherUserId = id,
                OtherName = await _notifications.GetDisplayNameAsync(id),
                LastMessageId = messages.Count > 0 ? messages.Max(m => m.Id) : 0,
                Messages = messages
            });
        }

        // Send a message
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(string id, string? text)
        {
            var me = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            if (id == me)
                return BadRequest("You cannot message yourself.");

            if (!await _context.Users.AnyAsync(u => u.Id == id))
                return NotFound();

            text = text?.Trim();

            if (string.IsNullOrEmpty(text))
            {
                TempData["Error"] = "Message cannot be empty.";
                return RedirectToAction(nameof(Conversation), new { id });
            }

            if (text.Length > 2000)
                text = text[..2000];

            // Notify only about the first unread message, not about every one
            bool hasUnreadFromMe = await _context.ChatMessages
                .AnyAsync(m => m.SenderId == me && m.ReceiverId == id && !m.IsRead);

            _context.ChatMessages.Add(new ChatMessage
            {
                SenderId = me,
                ReceiverId = id,
                Text = text,
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            if (!hasUnreadFromMe)
            {
                var myName = await _notifications.GetDisplayNameAsync(me);

                await _notifications.SendAsync(
                    id, "NewMessage",
                    $"{myName} sent you a message.",
                    $"/Chat/Conversation/{me}");
            }

            return RedirectToAction(nameof(Conversation), new { id });
        }

        // Called by the page every few seconds to get new incoming messages
        [HttpGet]
        public async Task<IActionResult> Poll(string id, int afterId)
        {
            var me = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var fresh = await _context.ChatMessages
                .Where(m => m.SenderId == id && m.ReceiverId == me && m.Id > afterId)
                .OrderBy(m => m.Id)
                .ToListAsync();

            if (fresh.Count > 0)
            {
                foreach (var m in fresh)
                    m.IsRead = true;

                await _context.SaveChangesAsync();
                await MarkChatNotificationsReadAsync(me, id);
            }

            return Json(new
            {
                messages = fresh.Select(m => new
                {
                    id = m.Id,
                    text = m.Text,
                    time = m.CreatedAt.ToString("HH:mm")
                })
            });
        }

        // The bell must not stay red while the user is already reading the chat
        private Task MarkChatNotificationsReadAsync(string me, string otherId)
        {
            var link = $"/Chat/Conversation/{otherId}";

            return _context.Notifications
                .Where(n => n.UserId == me &&
                            n.Type == "NewMessage" &&
                            n.LinkUrl == link &&
                            !n.IsRead)
                .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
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