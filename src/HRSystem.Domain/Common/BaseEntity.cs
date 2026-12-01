namespace HRSystem.Domain.Common;
public abstract class BaseEntity {
 public int Id { get; set; }
 public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
 public string? CreatedBy { get; set; }
 public DateTime? UpdatedAtUtc { get; set; }
 public string? UpdatedBy { get; set; }
 public bool IsDeleted { get; set; }
 public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
