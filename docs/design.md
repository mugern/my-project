# Проектирование веб-системы автосалона

## Границы и техническая архитектура

MVP автоматизирует каталог и продажи отдела автосалона. Покупатель работает с публичным Razor Pages интерфейсом и не создаёт учётную запись. Менеджер входит по ASP.NET Core Identity и работает с защищёнными страницами и API. Серверная часть построена на ASP.NET Core 10, контроллерах и сценариях приложения. EF Core хранит данные в PostgreSQL 18. SQLite применяется для быстрых изолированных интеграционных тестов. OpenAPI описывает API в Development.

```mermaid
flowchart LR
    Buyer[Покупатель] --> UI[Razor Pages]
    Manager[Менеджер] --> UI
    UI --> API[ASP.NET Core Controllers]
    API --> App[Application use cases]
    App --> Domain[Domain rules]
    App --> Infra[Infrastructure EF Core]
    Infra --> DB[(PostgreSQL 18)]
    API --> OpenAPI[OpenAPI / Swagger UI]
```

## Предметная область

Доменная область описывает продажу автомобилей. `Vehicle` хранит характеристики и состояние автомобиля, `PurchaseRequest` связывает покупателя с выбранным автомобилем, `Sale` фиксирует завершённую продажу и согласованную цену. Правила переходов находятся в этих классах. Например, подтверждение заявки резервирует автомобиль и сохраняет цену, а отмена подтверждённой заявки освобождает его.

Сценарии приложения загружают сущности и сохраняют изменения в одной транзакции. EF Core и PostgreSQL отвечают за хранение, контроль конкурентных изменений и ограничения связей. Веб-интерфейс и API вызывают сценарии приложения. Доменный проект не зависит от HTTP и EF Core. Учётные записи обслуживает ASP.NET Core Identity.

При завершении продажи сценарий загружает остальные новые заявки на этот автомобиль и закрывает их вместе с продажей в одной транзакции. Коллекции навигационных свойств EF Core могут быть загружены частично, поэтому сценарий явно выбирает все конкурирующие заявки.

## UML-модель классов

На диаграмме показаны ссылки между объектами и их кратности. Марка и модель представлены небольшими объектами-значениями. Их названия хранятся в полях автомобиля, отдельные таблицы для MVP не нужны.

```mermaid
classDiagram
    class Vehicle {
      +int Id
      +string Vin
      +string Brand
      +string Model
      +int Year
      +int Mileage
      +long PriceKopecks
      +VehicleStatus Status
      +int Version
    }
    class VehicleBrand {
      +string Name
    }
    class VehicleModel {
      +string Name
    }
    class PurchaseRequest {
      +int Id
      +int Version
      +int VehicleId
      +Vehicle Vehicle
      +string CustomerName
      +string CustomerPhone
      +RequestStatus Status
      +long? AgreedPriceKopecks
      +DateTimeOffset CreatedAtUtc
      +Confirm(Vehicle vehicle)
      +Cancel(Vehicle vehicle)
      +CompleteSale(Vehicle vehicle)
    }
    class Sale {
      +int Id
      +int VehicleId
      +int PurchaseRequestId
      +Vehicle Vehicle
      +PurchaseRequest PurchaseRequest
      +long AmountKopecks
      +DateTimeOffset SoldAtUtc
      +string ManagerId
    }
    class IdentityUser {
      +string Id
      +string UserName
    }
    Vehicle "1" --> "1" VehicleBrand : brand value
    Vehicle "1" --> "1" VehicleModel : model value
    Vehicle "1" <-- "0..*" PurchaseRequest : vehicle
    Vehicle "1" <-- "0..1" Sale : vehicle
    PurchaseRequest "1" <-- "0..1" Sale : request
    IdentityUser "1" <-- "0..*" Sale : manager reference
```

## ER-модель

```mermaid
erDiagram
    VEHICLE ||--o{ PURCHASE_REQUEST : receives
    VEHICLE ||--o| SALE : sold_as
    PURCHASE_REQUEST ||--o| SALE : completes
    ASPNETUSERS ||--o{ SALE : records

    VEHICLE {
        int Id PK
        string Vin UK
        string Brand
        string Model
        int Year
        int Mileage
        bigint PriceKopecks
        string Status
        int Version
    }
    PURCHASE_REQUEST {
        int Id PK
        int VehicleId FK
        string CustomerName
        string CustomerPhone
        string Status
        bigint AgreedPriceKopecks
        datetime CreatedAtUtc
        int Version
    }
    SALE {
        int Id PK
        int VehicleId FK, UK
        int PurchaseRequestId FK, UK
        bigint AmountKopecks
        datetime SoldAtUtc
        string ManagerId FK
    }
    ASPNETUSERS {
        string Id PK
        string UserName
    }
```

Идентификаторы сущностей предметной области называются `Id` и хранятся как `int`. PostgreSQL выдаёт их при вставке. Для существующих маршрутов и связей выбран этот тип, переход на `Guid` потребовал бы миграции данных и всех внешних ключей. ASP.NET Core Identity по умолчанию использует строковый `Id`, который генерируется как текстовое представление GUID. `Sale.ManagerId` ссылается на `AspNetUsers.Id` через внешний ключ. Миграция сопоставляет прежние имена пользователей с идентификаторами и останавливается при неизвестном менеджере. Перед её применением к рабочей базе следует сделать резервную копию и проверить такие записи.

`Vehicle.Vin` уникален после нормализации к верхнему регистру. `Sale.VehicleId` и `Sale.PurchaseRequestId` уникальны. Для заявок нужен частичный уникальный индекс на `VehicleId` для статуса Confirmed. Наличие другой заявки New не запрещает подтверждение первой. Внешние ключи на автомобиль и заявку ограничивают удаление при наличии истории.

## Состояния автомобиля и заявки

```mermaid
stateDiagram-v2
    [*] --> Available
    Available --> Reserved: Confirm request
    Reserved --> Available: Cancel confirmed request
    Reserved --> Sold: Complete sale
    Sold --> [*]
```

```mermaid
stateDiagram-v2
    [*] --> New: Submit request
    New --> Confirmed: Confirm if vehicle Available
    New --> Cancelled: Cancel request
    Confirmed --> Cancelled: Cancel reservation and release vehicle
    Confirmed --> Completed: Complete sale
    Completed --> [*]
    Cancelled --> [*]
```

При оформлении продажи все конкурирующие заявки New по тому же автомобилю переводятся в Cancelled. Отмена заявки New не меняет статус автомобиля. Отмена заявки Confirmed возвращает автомобиль в Available только если он всё ещё Reserved этой заявкой.

## Последовательность подтверждения брони

```mermaid
sequenceDiagram
    actor Manager as Менеджер
    participant UI as Кабинет
    participant App as ConfirmRequest
    participant DB as PostgreSQL
    Manager->>UI: Подтвердить заявку
    UI->>App: Confirm(requestId)
    App->>DB: BEGIN
    App->>DB: Прочитать заявку и автомобиль
    App->>DB: Проверить New и Available
    App->>DB: Записать Confirmed, цену и Reserved
    App->>DB: COMMIT
    DB-->>UI: Успех
    UI-->>Manager: Бронь подтверждена
    alt Конкурент уже зарезервировал авто
      DB-->>App: Unique/concurrency conflict
      App->>DB: ROLLBACK
      App-->>UI: 409 Conflict
      UI-->>Manager: Обновите страницу и проверьте остаток
    end
```

Цена заявки записывается внутри той же транзакции и не меняется при последующем изменении каталога. Любой конфликт целиком откатывает обе смены статуса.

## Бизнес-правила и валидация

| Область | Правило | Проверка |
|---|---|---|
| VIN | 17 латинских цифр и букв, без I/O/Q, хранить в верхнем регистре | Валидация конструктора и уникальный индекс нормализованного VIN |
| Год | От 1886 до следующего календарного года включительно | Доменный тест на нижнюю и верхнюю границы через фиксированный TimeProvider |
| Цена | Строго положительная, хранится в копейках в `long` | Доменный тест нуля, отрицательных значений и контроль переполнения |
| Контакты | Имя и телефон обязательны, нормализуются по краям пробелами | Серверная валидация и HTTP-тест 400 для некорректного запроса |
| Бронь | Подтвердить можно только New на Available | Транзакция, частичный индекс и тест двух независимых DbContext |
| Отмена | New закрывается без влияния на Reserved; отмена своей Confirmed освобождает авто | Доменный и интеграционный тест состояния после отмены |
| Продажа | Только Confirmed; сумма равна цене брони; машина Sold | Уникальность Sale, атомарная транзакция, повторный запрос возвращает 409 |
| Доступ | Контакты покупателей доступны только роли Manager | ASP.NET Core Identity, роль Manager на страницах и API кабинета, блокировка входа и antiforgery для изменяющих форм |

## Критерии приёмки

1. Каталог показывает доступные машины, фильтрует по марке и предельной цене, сортирует по цене.
2. Покупатель может отправить заявку на существующий доступный автомобиль и получить номер.
3. Гость не видит контакты покупателя и журнал продаж.
4. Менеджер может подтвердить или отменить заявку. Отмена чужой заявки New не освобождает активную бронь.
5. Только одна из двух конкурирующих заявок на машину может быть подтверждена.
6. Оформление продажи атомарно переводит машину в Sold и заявку в Completed, создаёт ровно одну Sale.
7. Повторная продажа и продажа неподтверждённой заявки отклоняются с HTTP 409 без частичных изменений.
8. Перезапуск приложения не теряет каталог, обращения и журнал.

## Решение для демонстрационного набора

Создать две демонстрационные машины ценой 1 800 000 и 2 300 000 рублей. Фильтр до 2 000 000 рублей возвращает только первую машину. На первую подать две заявки до подтверждения. Подтвердить одну, отменить вторую без снятия брони, завершить продажу и убедиться, что в открытом каталоге осталась вторая машина.
