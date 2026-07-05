using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SubscriptionManager.Api.models;

[Table("notifications")]
public class Notification
{
    [Required]
    [Key]
    [Column("id")]
    public long Id { get; private set; }

    public long? UserId { get; set; }

    [ForeignKey("UserId")]
    public User? User { get; set; }

    [Required]
    [Column("title")]
    public required string Title { get; set; }

    [Required]
    [Column("message")]
    public required string Message { get; set; }

    [Required]
    [Column("is_read")]
    public bool IsRead { get; set; }

    [Required]
    [Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
