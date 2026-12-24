using Application.Catalog;
using Domain;

namespace Application.Persistence;

/// <summary>Доступ к автомобилям и поиску в каталоге.</summary>
public interface IVehicleRepository : IRepository<Vehicle>
{
    Task<Vehicle?> GetReadOnlyAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Vehicle>> SearchAsync(VehicleCatalogFilter filter, CancellationToken cancellationToken);
    Task<IReadOnlyList<Vehicle>> ListForManagerAsync(CancellationToken cancellationToken);
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken);
}

/// <summary>Доступ к заявкам с данными автомобиля.</summary>
public interface IPurchaseRequestRepository : IRepository<PurchaseRequest>
{
    Task<PurchaseRequest?> GetDetailsAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<PurchaseRequest>> ListDetailsAsync(CancellationToken cancellationToken);
}

/// <summary>Доступ к журналу продаж.</summary>
public interface ISaleRepository : IRepository<Sale>
{
    Task<Sale?> GetReadOnlyAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Sale>> ListDetailsAsync(CancellationToken cancellationToken);
}

/// <summary>Строка опубликованного отзыва без содержимого фотографий.</summary>
public sealed record ReviewSummary(int Id, string Name, int Rating, string Text, long CreatedAt,
    long? UpdatedAt, int Version, bool IsOwn, IReadOnlyList<int> PhotoIds);

/// <summary>Страница отзывов и признак использования устройства.</summary>
public sealed record ReviewPage(IReadOnlyList<ReviewSummary> Items, int Page, int PageCount, bool HasSubmitted, IReadOnlyDictionary<int, int> Ratings);

/// <summary>Доступ к отзывам и их фотографиям.</summary>
public interface IReviewRepository : IRepository<CustomerReview>
{
    Task<bool> HasDeviceAsync(string deviceHash, CancellationToken cancellationToken);
    Task<CustomerReview?> GetOwnedAsync(int id, string deviceHash, CancellationToken cancellationToken);
    Task<CustomerReview?> GetByRecoveryHashAsync(string hash, CancellationToken cancellationToken);
    Task<ReviewPage> ReadPageAsync(string deviceHash, int page, CancellationToken cancellationToken);
}

/// <summary>Доступ к опубликованным фотографиям отзывов.</summary>
public interface IReviewPhotoRepository : IRepository<ReviewPhoto>
{
    Task<ReviewPhoto?> GetPublishedAsync(int id, CancellationToken cancellationToken);
}
