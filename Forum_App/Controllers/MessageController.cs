using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Forum_App.Data;
using Forum_App.Models;

namespace Forum_App.Controllers
{
    [Authorize]
    public class MessageController : Controller
    {
        private readonly ForumDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<MessageController> _logger;

        public MessageController(
            ForumDbContext context,
            UserManager<ApplicationUser> userManager,
            ILogger<MessageController> logger)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
        }

        public async Task<IActionResult> Index(string folder = "inbox", int page = 1, int pageSize = 20)
        {
            try
            {
                var currentUserId = _userManager.GetUserId(User);
                
                var userMessages = await _context.PrivateMessages
                    .Include(m => m.FromUser)
                    .Include(m => m.ToUser)
                    .Where(m => !string.IsNullOrEmpty(m.ConversationId) && 
                               ((m.FromUserId == currentUserId && !m.IsDeletedByFrom) ||
                                (m.ToUserId == currentUserId && !m.IsDeletedByTo)))
                    .ToListAsync();

                var conversationGroups = userMessages
                    .GroupBy(m => m.ConversationId)
                    .ToList();

                var conversationSummaries = new List<ConversationSummary>();

                foreach (var group in conversationGroups)
                {
                    var messages = group.OrderByDescending(m => m.CreatedAt).ToList();
                    var lastMessage = messages.First();
                    
                    bool includeInFolder = false;
                    switch (folder.ToLower())
                    {
                        case "sent":
                            includeInFolder = group.Any(m => m.FromUserId == currentUserId && !m.IsDeletedByFrom);
                            break;
                        default:
                            includeInFolder = group.Any(m => m.ToUserId == currentUserId && !m.IsDeletedByTo);
                            break;
                    }
                    
                    if (includeInFolder)
                    {
                        var otherParticipant = lastMessage.FromUserId == currentUserId ? lastMessage.ToUser : lastMessage.FromUser;
                        var conversationUnreadCount = group.Count(m => m.ToUserId == currentUserId && !m.IsRead && !m.IsDeletedByTo);
                        
                        conversationSummaries.Add(new ConversationSummary
                        {
                            ConversationId = group.Key,
                            Subject = lastMessage.Subject,
                            OtherParticipantName = otherParticipant.DisplayName,
                            OtherParticipantEmail = otherParticipant.Email!,
                            OtherParticipantProfilePicture = otherParticipant.ProfilePicturePath,
                            LastMessageDate = lastMessage.CreatedAt,
                            LastMessagePreview = lastMessage.Content.Length > 100 ? lastMessage.Content.Substring(0, 100) + "..." : lastMessage.Content,
                            MessageCount = group.Count(),
                            UnreadCount = conversationUnreadCount,
                            HasUnreadMessages = conversationUnreadCount > 0,
                            IsFromCurrentUser = lastMessage.FromUserId == currentUserId
                        });
                    }
                }

                
                var totalConversations = conversationSummaries.Count;
                var totalPages = (int)Math.Ceiling((double)totalConversations / pageSize);
                
                var conversations = conversationSummaries
                    .OrderByDescending(c => c.LastMessageDate)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                
                var unreadCount = userMessages
                    .Count(m => m.ToUserId == currentUserId && !m.IsRead && !m.IsDeletedByTo);

                var viewModel = new PrivateMessagesViewModel
                {
                    Conversations = conversations,
                    UnreadCount = unreadCount
                };

                ViewBag.CurrentFolder = folder;
                ViewBag.CurrentPage = page;
                ViewBag.TotalPages = totalPages;
                ViewBag.TotalConversations = totalConversations;

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading conversations for user: {Error}", ex.Message);
                var viewModel = new PrivateMessagesViewModel
                {
                    ErrorMessage = "Error loading conversations. Please try again."
                };
                return View(viewModel);
            }
        }

        
        public async Task<IActionResult> Conversation(string id)
        {
            var currentUserId = _userManager.GetUserId(User);
            
            var messages = await _context.PrivateMessages
                .Include(m => m.FromUser)
                .Include(m => m.ToUser)
                .Where(m => m.ConversationId == id && 
                           ((m.FromUserId == currentUserId && !m.IsDeletedByFrom) ||
                            (m.ToUserId == currentUserId && !m.IsDeletedByTo)))
                .OrderBy(m => m.CreatedAt)
                .Select(m => new PrivateMessageWithDetails
                {
                    Message = m,
                    FromUserDisplayName = m.FromUser.DisplayName,
                    ToUserDisplayName = m.ToUser.DisplayName,
                    FromUserProfilePicture = m.FromUser.ProfilePicturePath,
                    IsFromCurrentUser = m.FromUserId == currentUserId
                })
                .ToListAsync();

            if (!messages.Any())
            {
                return NotFound("Conversation not found");
            }

            
            var unreadMessages = await _context.PrivateMessages
                .Where(m => m.ConversationId == id && m.ToUserId == currentUserId && !m.IsRead)
                .ToListAsync();
                
            foreach (var message in unreadMessages)
            {
                message.IsRead = true;
            }
            if (unreadMessages.Any())
            {
                await _context.SaveChangesAsync();
            }

            var firstMessage = messages.First();
            var otherParticipant = firstMessage.IsFromCurrentUser ? firstMessage.ToUserDisplayName : firstMessage.FromUserDisplayName;
            var otherParticipantEmail = firstMessage.IsFromCurrentUser ? firstMessage.Message.ToUser.Email : firstMessage.Message.FromUser.Email;

            var viewModel = new ConversationDetailViewModel
            {
                ConversationId = id,
                Subject = firstMessage.Message.Subject,
                OtherParticipantName = otherParticipant,
                OtherParticipantEmail = otherParticipantEmail!,
                Messages = messages
            };

            return View(viewModel);
        }

        
        public async Task<IActionResult> Details(int id)
        {
            var currentUserId = _userManager.GetUserId(User);
            
            var message = await _context.PrivateMessages
                .Include(m => m.FromUser)
                .Include(m => m.ToUser)
                .FirstOrDefaultAsync(m => m.Id == id && 
                    (m.FromUserId == currentUserId || m.ToUserId == currentUserId) &&
                    ((m.FromUserId == currentUserId && !m.IsDeletedByFrom) ||
                     (m.ToUserId == currentUserId && !m.IsDeletedByTo)));

            if (message == null)
            {
                return NotFound("Message not found");
            }

            
            if (message.ToUserId == currentUserId && !message.IsRead)
            {
                message.IsRead = true;
                await _context.SaveChangesAsync();
            }

            var messageDetail = new PrivateMessageWithDetails
            {
                Message = message,
                FromUserDisplayName = message.FromUser.DisplayName,
                ToUserDisplayName = message.ToUser.DisplayName,
                FromUserProfilePicture = message.FromUser.ProfilePicturePath,
                IsFromCurrentUser = message.FromUserId == currentUserId
            };

            return View(messageDetail);
        }

        
        public IActionResult Compose(string? toUser = null)
        {
            var model = new CreatePrivateMessageViewModel();

            if (!string.IsNullOrEmpty(toUser))
            {
                model.ToUserEmail = toUser;
            }

            return View(model);
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Compose(CreatePrivateMessageViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var currentUser = await _userManager.GetUserAsync(User);
                    if (currentUser == null)
                    {
                        return Challenge();
                    }

                    
                    var toUser = await _userManager.FindByEmailAsync(model.ToUserEmail);
                    if (toUser == null)
                    {
                        ModelState.AddModelError("ToUserEmail", "User not found with that email address.");
                        return View(model);
                    }

                    
                    if (toUser.Id == currentUser.Id)
                    {
                        ModelState.AddModelError("ToUserEmail", "You cannot send a message to yourself.");
                        return View(model);
                    }

                    
                    var conversationId = string.Empty;
                    
                    
                    if (model.Subject.StartsWith("Re: "))
                    {
                        
                        var baseSubject = model.Subject.Replace("Re: ", "").Trim();
                        var existingMessage = await _context.PrivateMessages
                            .Where(m => ((m.FromUserId == currentUser.Id && m.ToUserId == toUser.Id) ||
                                        (m.FromUserId == toUser.Id && m.ToUserId == currentUser.Id)) &&
                                       (m.Subject == baseSubject || m.Subject == model.Subject))
                            .OrderByDescending(m => m.CreatedAt)
                            .FirstOrDefaultAsync();
                            
                        if (existingMessage != null)
                        {
                            conversationId = existingMessage.ConversationId;
                        }
                    }
                    
                    
                    if (string.IsNullOrEmpty(conversationId))
                    {
                        conversationId = Guid.NewGuid().ToString();
                    }

                    var message = new PrivateMessage
                    {
                        Subject = model.Subject,
                        Content = model.Content,
                        FromUserId = currentUser.Id,
                        ToUserId = toUser.Id,
                        CreatedAt = DateTime.UtcNow,
                        IsRead = false,
                        ConversationId = conversationId
                    };

                    _context.PrivateMessages.Add(message);
                    await _context.SaveChangesAsync();

                    _logger.LogInformation("Private message sent from user {FromUserId} to user {ToUserId}", 
                        currentUser.Id, toUser.Id);

                    TempData["SuccessMessage"] = $"Message sent successfully to {toUser.DisplayName}.";

                    return RedirectToAction("Index", new { folder = "sent" });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error sending private message");
                    ModelState.AddModelError("", "Error sending message. Please try again.");
                }
            }

            return View(model);
        }

        
        public async Task<IActionResult> Reply(int id)
        {
            var currentUserId = _userManager.GetUserId(User);
            
            var originalMessage = await _context.PrivateMessages
                .Include(m => m.FromUser)
                .Include(m => m.ToUser)
                .FirstOrDefaultAsync(m => m.Id == id && 
                    (m.FromUserId == currentUserId || m.ToUserId == currentUserId));

            if (originalMessage == null)
            {
                return NotFound("Message not found");
            }

            
            var replyToUser = originalMessage.FromUserId == currentUserId 
                ? originalMessage.ToUser 
                : originalMessage.FromUser;

            var model = new CreatePrivateMessageViewModel
            {
                ToUserEmail = replyToUser.Email!,
                Subject = originalMessage.Subject.StartsWith("Re: ") 
                    ? originalMessage.Subject 
                    : "Re: " + originalMessage.Subject,
                Content = $"\n\n--- Original Message ---\nFrom: {originalMessage.FromUser.DisplayName}\nDate: {originalMessage.CreatedAt:MMM dd, yyyy 'at' h:mm tt}\n\n{originalMessage.Content}"
            };

            ViewBag.OriginalMessage = originalMessage;
            ViewBag.ReplyToUser = replyToUser.DisplayName;

            return View("Compose", model);
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, string returnFolder = "inbox")
        {
            try
            {
                var currentUserId = _userManager.GetUserId(User);
                
                var message = await _context.PrivateMessages
                    .FirstOrDefaultAsync(m => m.Id == id && 
                        (m.FromUserId == currentUserId || m.ToUserId == currentUserId));

                if (message == null)
                {
                    return NotFound("Message not found");
                }

                
                if (message.FromUserId == currentUserId)
                {
                    message.IsDeletedByFrom = true;
                }

                if (message.ToUserId == currentUserId)
                {
                    message.IsDeletedByTo = true;
                }

                await _context.SaveChangesAsync();

                _logger.LogInformation("Message {MessageId} deleted by user {UserId}", id, currentUserId);
                TempData["SuccessMessage"] = "Message deleted successfully.";

                return RedirectToAction("Index", new { folder = returnFolder });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting message {MessageId}", id);
                TempData["ErrorMessage"] = "Error deleting message. Please try again.";
                return RedirectToAction("Index", new { folder = returnFolder });
            }
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            try
            {
                var currentUserId = _userManager.GetUserId(User);
                
                var message = await _context.PrivateMessages
                    .FirstOrDefaultAsync(m => m.Id == id && m.ToUserId == currentUserId);

                if (message == null)
                {
                    return NotFound("Message not found");
                }

                message.IsRead = true;
                await _context.SaveChangesAsync();

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking message as read {MessageId}", id);
                return Json(new { success = false, error = "Error updating message status" });
            }
        }


        
        [HttpGet]
        public async Task<IActionResult> GetUnreadCount()
        {
            try
            {
                var currentUserId = _userManager.GetUserId(User);
                var unreadCount = await _context.PrivateMessages
                    .CountAsync(m => m.ToUserId == currentUserId && !m.IsRead && !m.IsDeletedByTo);
                
                return Json(new { count = unreadCount });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting unread message count");
                return Json(new { count = 0 });
            }
        }

        
        [HttpGet]
        public async Task<IActionResult> SearchUsers(string query)
        {
            if (string.IsNullOrWhiteSpace(query) || query.Length < 2)
            {
                return Json(new { users = new object[0] });
            }

            try
            {
                var currentUserId = _userManager.GetUserId(User);
                
                var users = await _context.Users
                    .Where(u => u.Id != currentUserId && 
                              (u.Email!.Contains(query) || u.DisplayName.Contains(query)))
                    .OrderBy(u => u.Email)
                    .Take(10)
                    .Select(u => new 
                    {
                        email = u.Email,
                        displayName = u.DisplayName,
                        profilePicture = u.ProfilePicturePath
                    })
                    .ToListAsync();

                return Json(new { users = users });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching users for query: {Query}", query);
                return Json(new { users = new object[0] });
            }
        }
    }
}
