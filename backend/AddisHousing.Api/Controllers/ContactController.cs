using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AddisHousing.Domain.Entities;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Api.Controllers;

[ApiController]
[Route("api")]
public class ContactController : ControllerBase
{
    private readonly AppDbContext _db;

    public ContactController(AppDbContext db)
    {
        _db = db;
    }

    [HttpPost("contact")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthRateLimit")]
    public async Task<IActionResult> Submit([FromBody] SubmitContactRequest request, CancellationToken cancellationToken)
    {
        // Honeypot check: silently accept bots without saving.
        if (!string.IsNullOrWhiteSpace(request.Website))
            return Ok(new { message = "Thank you for contacting us." });

        Guid? userId = null;
        if (Guid.TryParse(User.FindFirstValue("sub"), out var parsed))
            userId = parsed;

        var entity = new ContactMessage
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = request.Name.Trim(),
            ContactInfo = request.ContactInfo.Trim(),
            Subject = request.Subject.Trim(),
            Message = request.Message.Trim(),
            Status = ContactMessageStatus.Open,
            CreatedAtUtc = DateTime.UtcNow
        };

        _db.ContactMessages.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { id = entity.Id, message = "Your message has been received." });
    }

    [HttpGet("admin/contact-messages")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> ListMessages(CancellationToken cancellationToken)
    {
        var items = await _db.ContactMessages
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.ContactInfo,
                x.Subject,
                x.Message,
                status = x.Status.ToString(),
                x.ReplyNote,
                x.CreatedAtUtc,
                x.RepliedAtUtc
            })
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpPatch("admin/contact-messages/{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> UpdateMessage(
        Guid id,
        [FromBody] UpdateContactMessageRequest request,
        CancellationToken cancellationToken)
    {
        var entity = await _db.ContactMessages.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
            return Problem(title: "Not Found", detail: "Contact message not found.", statusCode: StatusCodes.Status404NotFound);

        entity.Status = request.Status;
        entity.ReplyNote = string.IsNullOrWhiteSpace(request.ReplyNote) ? null : request.ReplyNote.Trim();
        if (request.Status == ContactMessageStatus.Replied)
            entity.RepliedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}

public class SubmitContactRequest
{
    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string ContactInfo { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Subject { get; set; } = "General";

    [Required]
    [MaxLength(2000)]
    public string Message { get; set; } = string.Empty;

    // Honeypot field for bot filtering
    public string? Website { get; set; }
}

public class UpdateContactMessageRequest
{
    [Required]
    public ContactMessageStatus Status { get; set; }

    [MaxLength(1000)]
    public string? ReplyNote { get; set; }
}
