namespace Application.Management;

public sealed record SalesFigures(int Count, long Kopecks)
{
    public decimal Revenue => Kopecks / 100m;
    public decimal Average => Count == 0 ? 0 : Revenue / Count;
}

public sealed record StaffRow(string Id, string Login, bool IsChief, bool Archived, SalesFigures Sales);
public sealed record TeamReport(IReadOnlyList<StaffRow> Staff, SalesFigures Total);

/// <summary>Управление сотрудниками и итоги по всем завершённым продажам.</summary>
public interface ITeamService
{
    Task<TeamReport> ReportAsync(CancellationToken token);
    Task<string?> SaveAsync(string? id, string login, string? password, CancellationToken token);
    Task<string?> RemoveAsync(string id, CancellationToken token);
}
