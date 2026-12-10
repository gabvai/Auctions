using System.ComponentModel.DataAnnotations;

namespace AuctionApi.Auth;

/// <summary>
/// JWT nustatymai iš appsettings.json skilties "Jwt".
/// Raktas (Key) laikomas appsettings.Development.json arba user-secrets – ne kode.
/// </summary>
public class JwtOptions
{
    public const string Section = "Jwt";

    // Kas išdavė žetoną (iss) ir kam jis skirtas (aud)
    [Required]
    public string Issuer { get; set; } = string.Empty;

    [Required]
    public string Audience { get; set; } = string.Empty;

    // Slaptas raktas parašui (HMAC-SHA256) – bent 32 simboliai (256 bitai)
    [Required]
    [MinLength(32, ErrorMessage = "Jwt:Key turi būti bent 32 simbolių.")]
    public string Key { get; set; } = string.Empty;

    // Kiek minučių galioja žetonas
    [Range(1, 1440)]
    public int ExpiresMinutes { get; set; } = 60;
}
