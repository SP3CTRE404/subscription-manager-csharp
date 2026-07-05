using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace SubscriptionManager.Api.models;

[Table("users")]

public class User
{
    [Required]
    [Key]
    [Column("id")]
    public long Id { get; private set; }

    [Required]
    [EmailAddress]
    [StringLength(100)]
    [Column("email")]
    public required string Email { get; set; }

    [Required]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters long.")]
    [JsonIgnore] 
    [Column("password")]
    public required string Password { get; set; }

    [Required]
    [Column("full_name")]
    public required string FullName { get; set; }

    [Required]
    [Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    [Required]
    [Column("time_zone")]
    public required string TimeZone { get; set; } = "UTC";

    [Required]
    [Column("currency_symbol")]
    public string CurrencySymbol { get; set; } = "₹";

    [StringLength(15)] //leaves room for country code and formatting
    [Column("phone_number")]
    public string? PhoneNumber { get; set; }

    /* Field to store the path or URL of the profile picture The picture itself would be stored in a 
    file system or cloud storage, and this field would reference its location. */
    [Column("profile_picture")]
    public string? ProfilePicture { get; set; }

    [Column("country")]
    public string? Country { get; set; }

    [Required]
    [Column("date_of_birth")]
    public DateOnly DateOfBirth { get; set; }

    public long? HouseholdId { get; set; }

    [ForeignKey("HouseholdId")]
    public Household? Household { get; set; }

    [JsonPropertyName("householdAdmin")]
    public bool IsHouseholdAdmin => Household?.AdminId == Id;
}
