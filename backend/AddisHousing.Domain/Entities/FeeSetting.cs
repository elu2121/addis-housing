using System.ComponentModel.DataAnnotations;

namespace AddisHousing.Domain.Entities;

public class FeeSetting
{
    [Key]
    [MaxLength(100)]
    public string Key { get; set; } = string.Empty;

    public decimal Value { get; set; }

    [MaxLength(200)]
    public string Description { get; set; } = string.Empty;

    public bool IsPercent { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public Guid? UpdatedByAdminId { get; set; }
}

public class FeeSettingChangeLog
{
    public Guid Id { get; set; }

    [MaxLength(100)]
    public string Key { get; set; } = string.Empty;

    public decimal OldValue { get; set; }
    public decimal NewValue { get; set; }

    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;

    public Guid ChangedByAdminId { get; set; }
    public DateTime ChangedAtUtc { get; set; }
}
