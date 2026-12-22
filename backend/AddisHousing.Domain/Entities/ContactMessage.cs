namespace AddisHousing.Domain.Entities;

public enum ContactMessageStatus
{
    Open = 0,
    Replied = 1,
    Closed = 2
}

public class ContactMessage
{
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ContactInfo { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public ContactMessageStatus Status { get; set; } = ContactMessageStatus.Open;
    public string? ReplyNote { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? RepliedAtUtc { get; set; }
}
