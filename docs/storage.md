# Инфраструктура хранения

Конфигурации доменных сущностей находятся в `sources/Infrastructure/Configurations` и подключаются через `ApplyConfigurationsFromAssembly`. Версии автомобиля, заявки и отзыва используются как токены оптимистичной блокировки. Изменение токена заявки меняет метаданные EF Core и снимок модели, но не требует изменения столбцов базы.

Добавлены проекты Application и Infrastructure. Application задаёт `IClock`, инфраструктура реализует его через `TimeProvider` и хранит EF Core-контекст. Модель включает уникальный VIN, внешние ключи, частичный уникальный индекс для одной Confirmed заявки, уникальные индексы Sale по автомобилю и заявке и ограничения положительной цены в копейках. Статусы сохраняются строками, версии доменных сущностей настроены как concurrency tokens.

Сгенерированы миграции `InitialCreate` и `AddPositiveAmountConstraints`, а также снимок модели EF Core. EF CLI хранится в локальном манифесте `dotnet-tools.json`. Строка подключения читается из `ConnectionStrings__AutoSalon` и не включена в репозиторий.

Команды после настройки локального PostgreSQL 18:

```powershell
dotnet tool restore
$env:ConnectionStrings__AutoSalon = 'Host=localhost;Port=5432;Database=autosalon;Username=postgres;Password=<локальный пароль>'
dotnet ef database update --project sources/Infrastructure --startup-project sources/AutoSalon.Web
```

В CI запускается PostgreSQL 18, миграции применяются дважды, затем интеграционный тест проверяет уникальность VIN, внешний ключ, частичный индекс подтверждённых заявок и ограничение положительной цены. Локальная SQLite-проверка включает внешние ключи и проверяет уникальность VIN и отказ для отсутствующего автомобиля. Локальный сервер PostgreSQL в этой среде недоступен.
