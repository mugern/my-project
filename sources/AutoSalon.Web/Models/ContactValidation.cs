using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace AutoSalon.Web.Models;

/// <summary>Проверяет имя и российский номер телефона для контактной формы.</summary>
public sealed class PersonNameAttribute : ValidationAttribute
{
    private static readonly Regex Pattern = new(@"^\p{L}[\p{L}\p{M}\s.'’\-]{1,159}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public PersonNameAttribute() : base("Введите имя буквами (можно использовать пробел и дефис).") { }

    public override bool IsValid(object? value) => value is string name && Pattern.IsMatch(name.Trim());
}

public sealed class RussianPhoneAttribute : ValidationAttribute
{
    public RussianPhoneAttribute() : base("Введите российский номер: 10 цифр или номер с кодом +7/8.") { }

    public override bool IsValid(object? value) => value is string phone && RussianPhone.Normalize(phone) is not null;
}

public static partial class RussianPhone
{
    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var digits = new string(value.Where(character => character is >= '0' and <= '9').ToArray());
        if (digits.Length == 10) return $"+7{digits}";
        if (digits.Length == 11 && digits[0] is '7' or '8') return $"+7{digits[1..]}";
        return null;
    }
}
