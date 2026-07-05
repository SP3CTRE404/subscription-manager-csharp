using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace SubscriptionManager.Api.models;

[Table("households")]
[Index(nameof(InviteCode), IsUnique = true)]
public class Household
{
    [Required]
    [Key]
    [Column("id")]
    public long Id { get; private set; }

    [Required]
    [Column("name")]
    public required string Name { get; set; }

    [Required]
    [Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    [Required]
    [Column("invite_code")]
    public required string InviteCode { get; set; }

    /* Field to store the path or URL of the profile picture The picture itself would be stored in a 
    file system or cloud storage, and this field would reference its location. */
    [Column("household_picture")]
    public string? HouseholdPicture { get; set; }

    [Required]
    [Column("admin_id")]
    public long AdminId { get; set; }

    [ForeignKey("AdminId")]
    public User Admin { get; set; } = null!;

    // One-to-Many Inverse Relationship (Members)
    [JsonIgnore]
    [Column("members")]
    public ICollection<User> Members { get; set; } = new List<User>();
}
