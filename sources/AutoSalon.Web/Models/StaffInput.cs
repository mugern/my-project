using System.ComponentModel.DataAnnotations;

namespace AutoSalon.Web.Models;

public sealed class StaffInput
{
    [Required(ErrorMessage = "Введите логин.")]
    [RegularExpression(@"[a-zA-Z0-9._-]{3,64}", ErrorMessage = "От 3 до 64 символов. Используйте латинские буквы, цифры, точку, дефис или подчёркивание.")]
    public string Login { get; set; } = "";

    [StringLength(128, MinimumLength = 12, ErrorMessage = "От 12 до 128 символов.")]
    public string? Password { get; set; }

    [Compare(nameof(Password), ErrorMessage = "Пароли не совпадают.")]
    public string? Confirmation { get; set; }
}
