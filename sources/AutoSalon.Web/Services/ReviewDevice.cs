using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;

namespace AutoSalon.Web.Services;

/// <summary>Хранит анонимный идентификатор браузера в защищённой cookie.</summary>
public sealed class ReviewDevice(IDataProtectionProvider protection, IWebHostEnvironment environment)
{
    private readonly IDataProtector protector = protection.CreateProtector("AutoSalon.Reviews.Device.v1");
    private string CookieName => environment.IsDevelopment() ? "Avenue.ReviewDevice" : "__Host-Avenue.ReviewDevice";

    public string GetOrCreate(HttpContext context)
    {
        var existing = this.GetHash(context);
        if (existing is not null) return existing;
        var bytes = RandomNumberGenerator.GetBytes(32);
        var token = WebEncoders.Base64UrlEncode(bytes);
        context.Response.Cookies.Append(this.CookieName, this.protector.Protect(token), new CookieOptions
        {
            HttpOnly = true, Secure = !environment.IsDevelopment() || context.Request.IsHttps,
            SameSite = SameSiteMode.Lax, Path = "/", IsEssential = true,
            Expires = DateTimeOffset.UtcNow.AddDays(365),
        });
        return Convert.ToHexString(SHA256.HashData(bytes));
    }

    public string? GetHash(HttpContext context)
    {
        if (!context.Request.Cookies.TryGetValue(this.CookieName, out var value) || value.Length > 1024) return null;
        try
        {
            var bytes = WebEncoders.Base64UrlDecode(this.protector.Unprotect(value));
            return bytes.Length == 32 ? Convert.ToHexString(SHA256.HashData(bytes)) : null;
        }
        catch (Exception exception) when (exception is CryptographicException or FormatException or ArgumentException)
        {
            return null;
        }
    }
}
