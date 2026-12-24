using Application.Management;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class TeamService(AutoSalonDbContext db, UserManager<IdentityUser> users) : ITeamService
{
    private const string Missing = "Сотрудник не найден или его учётная запись защищена.";
    private const string Conflict = "Данные изменились. Обновите страницу и повторите попытку.";

    public async Task<TeamReport> ReportAsync(CancellationToken token)
    {
        var sales = await db.Sales.AsNoTracking().GroupBy(sale => sale.ManagerId)
            .Select(group => new { Id = group.Key, Count = group.Count(), Sum = group.Sum(sale => sale.AmountKopecks) })
            .ToDictionaryAsync(row => row.Id, row => new SalesFigures(row.Count, row.Sum), token);
        var managers = await users.GetUsersInRoleAsync("Manager");
        var chiefs = (await users.GetUsersInRoleAsync("ChiefManager")).Select(user => user.Id).ToHashSet();
        var rows = managers.Select(user => new StaffRow(user.Id, user.UserName!, chiefs.Contains(user.Id),
            false, sales.GetValueOrDefault(user.Id) ?? new SalesFigures(0, 0))).ToList();
        var former = sales.Keys.Except(managers.Select(user => user.Id)).ToArray();
        if (former.Length > 0)
        {
            var names = await db.Users.AsNoTracking().Where(user => former.Contains(user.Id))
                .Select(user => new { user.Id, user.UserName }).ToDictionaryAsync(user => user.Id, token);
            foreach (var id in former)
                rows.Add(new StaffRow(id, names.GetValueOrDefault(id)?.UserName ?? "Бывший сотрудник", false, true, sales[id]));
        }
        return new TeamReport(rows.OrderBy(row => row.Archived).ThenByDescending(row => row.IsChief)
            .ThenByDescending(row => row.Sales.Kopecks).ThenBy(row => row.Login).ToArray(),
            new SalesFigures(sales.Values.Sum(item => item.Count), sales.Values.Sum(item => item.Kopecks)));
    }

    private async Task<IdentityUser?> EditableAsync(string id)
    {
        var user = await users.FindByIdAsync(id);
        if (user is null || !await users.IsInRoleAsync(user, "Manager") ||
            await users.IsInRoleAsync(user, "ChiefManager")) return null;
        return user;
    }

    public async Task<string?> SaveAsync(string? id, string login, string? password, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        try
        {
            if (id is null)
            {
                if (string.IsNullOrWhiteSpace(password)) return "Введите пароль.";
                var user = new IdentityUser { UserName = login };
                var created = await users.CreateAsync(user, password);
                if (!created.Succeeded) return Explain(created);
                var role = await users.AddToRoleAsync(user, "Manager");
                if (!role.Succeeded) return Explain(role);
            }
            else
            {
                var user = await EditableAsync(id);
                if (user is null) return Missing;
                var renamed = await users.SetUserNameAsync(user, login);
                if (!renamed.Succeeded) return Explain(renamed);
                if (!string.IsNullOrEmpty(password))
                {
                    var reset = await users.GeneratePasswordResetTokenAsync(user);
                    var changed = await users.ResetPasswordAsync(user, reset, password);
                    if (!changed.Succeeded) return Explain(changed);
                    if (!(await users.ResetAccessFailedCountAsync(user)).Succeeded ||
                        !(await users.SetLockoutEndDateAsync(user, null)).Succeeded) return Conflict;
                }
                if (!(await users.UpdateSecurityStampAsync(user)).Succeeded) return Conflict;
            }
            await transaction.CommitAsync(token);
            return null;
        }
        catch (DbUpdateException) { return Conflict; }
    }

    public async Task<string?> RemoveAsync(string id, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var user = await EditableAsync(id);
        if (user is null) return Missing;
        try
        {
            if (await db.Sales.AnyAsync(sale => sale.ManagerId == id, token))
            {
                // Сохраняем внешний ключ и подпись в журнале. Вход и роль отзываются.
                if (!(await users.RemoveFromRoleAsync(user, "Manager")).Succeeded ||
                    !(await users.RemovePasswordAsync(user)).Succeeded ||
                    !(await users.SetLockoutEnabledAsync(user, true)).Succeeded ||
                    !(await users.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue)).Succeeded) return Conflict;
            }
            else if (!(await users.DeleteAsync(user)).Succeeded) return Conflict;
            await transaction.CommitAsync(token);
            return null;
        }
        catch (DbUpdateException) { return Conflict; }
    }

    private static string Explain(IdentityResult result) => result.Errors.First().Code switch
    {
        "DuplicateUserName" => "Этот логин уже занят. Выберите другой.",
        "InvalidUserName" => "Проверьте логин.",
        var code when code.StartsWith("Password", StringComparison.Ordinal) =>
            "Пароль должен содержать минимум 12 символов, заглавную и строчную латинские буквы, цифру и специальный символ.",
        _ => Conflict
    };
}
