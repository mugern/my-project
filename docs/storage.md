# Инфраструктура хранения

Добавлен AutoSalonDbContext и провайдер EF Core для PostgreSQL. Модель включает уникальный нормализованный VIN, ограниченные справочные поля, заявки с FK на автомобиль, частичный уникальный индекс для одной Confirmed заявки, продажи с уникальными FK по автомобилю и заявке. Для статусов используется строковое хранение. Номера версии доменных сущностей настроены как concurrency tokens.

Сгенерирована миграция InitialCreate и снимок модели EF Core. EF CLI хранится в локальном манифесте dotnet-tools.json. Строка подключения читается из ConnectionStrings__AutoSalon и не включена в репозиторий.

Команды после настройки локального PostgreSQL 18:

```powershell
dotnet tool restore
$env:ConnectionStrings__AutoSalon = 'Host=localhost;Port=5432;Database=autosalon;Username=postgres;Password=<локальный пароль>'
dotnet ef database update --project sources/Infrastructure --startup-project sources/AutoSalon.Web
```

Release-сборка приложения проходит, 11 доменных и 1 интеграционный тест проходят. Для генерации миграции используется design-time factory, поэтому сервер PostgreSQL не требуется. Проверка применения к живому серверу требует локально запущенной службы PostgreSQL; в текущей среде она недоступна.
