using System.Security.Cryptography;
using Microsoft.AspNetCore.WebUtilities;

namespace AutoSalon.Web.Services;

/// <summary>Одноразово выдаёт код удаления на случай потери cookie.</summary>
public static class ReviewRecoveryCode
{
    public static (string Code, string Hash) Create()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return (WebEncoders.Base64UrlEncode(bytes), Convert.ToHexString(SHA256.HashData(bytes)));
    }

    public static string? Hash(string? code)
    {
        if (code is null || code.Length != 43) return null;
        try
        {
            var bytes = WebEncoders.Base64UrlDecode(code);
            return bytes.Length == 32 ? Convert.ToHexString(SHA256.HashData(bytes)) : null;
        }
        catch (FormatException) { return null; }
        catch (ArgumentException) { return null; }
    }
}
