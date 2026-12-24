# Автосалон AVENUE

Автор проекта — [@mugern](https://github.com/mugern).

## Архитектура и качество кода

Сайт и API используют общие правила поиска каталога. Контроллеры обращаются к интерфейсам репозиториев из `Application`, а реализация EF Core находится в `Infrastructure`. Базовый `Repository<TEntity>` содержит CRUD для сущностей с целочисленным ключом. Специализированные репозитории предоставляют запросы каталога, заявок, продаж и отзывов. Изменения сохраняются через `IUnitOfWork`. Подтверждение, отмена и продажа выполняются в транзакциях через сервисы сценариев.

StyleCop подключён ко всем проектам через `Directory.Build.props`. В `.editorconfig` включены проверки пробелов в конце строк, встроенных типов и имён интерфейсов. В слоях Application и Infrastructure анализатор VSTHRD200 также проверяет суффикс `Async` у асинхронных методов. Методы MVC сохраняют имена действий для совместимости с маршрутами и представлениями. Правила можно расширять по мере приведения существующего кода к единому стилю.

Базовый CRUD не возвращает `IQueryable` наружу. Запросы, загрузка связанных сущностей и особенности SQLite/PostgreSQL остаются в Infrastructure. Доменные переходы и транзакции не сводятся к независимым операциям CRUD.

Фильтры, технические характеристики и обновление базы описаны в [документации](docs/vehicle-specifications.md).

Веб-система для публикации автомобилей, приёма заявок покупателей, бронирования и учёта продаж. Интерфейс разработан на Razor Pages и ASP.NET Core MVC, серверная часть — на C#. Данные хранятся в SQLite при локальном запуске; PostgreSQL подключается строкой окружения.

## Первый запуск на чистой машине

Нужны Git и .NET 10 SDK. SQLite включена в приложение, поэтому отдельную СУБД устанавливать для локального запуска не требуется.

```powershell
git clone https://github.com/mugern/my-project.git
cd my-project
dotnet --list-sdks
dotnet restore sources/AutoSalon.slnx
dotnet build sources/AutoSalon.slnx -c Release --no-restore
dotnet run --project sources/AutoSalon.Web
```

Приложение создаёт файл `autosalon.db` в текущем рабочем каталоге, таблицы Identity и две демонстрационные машины при первом запуске в среде Development. Откройте `http://localhost:5128`; интерактивная документация API доступна по `http://localhost:5128/swagger`, JSON OpenAPI — по `/openapi/v1.json`.

## Команда и продажи

Для входа в закрытый раздел откройте `/admin/`. Главный менеджер видит за всё время количество оформленных продаж, выручку и средний чек по салону и каждому сотруднику. Средний чек равен выручке, делённой на количество продаж. При отсутствии продаж выводится прочерк. В расчёт входят суммы сделок из журнала, включая продажи бывших сотрудников.

В этом разделе можно создать менеджера, изменить логин, задать новый пароль и закрыть доступ. Пустой пароль при редактировании сохраняет старый. После изменений сотруднику нужно войти заново. Если есть продажи, удалённая запись остаётся в архиве без роли и пароля, её логин зарезервирован. Удаление и редактирование главного менеджера через панель закрыты.

При первоначальной настройке в Production примените миграции и задайте `Manager__Bootstrap=true`, `Manager__Username` и `Manager__Password` через переменные окружения. Если главного менеджера ещё нет, указанная запись получает роли Manager и ChiefManager. Существующий пароль не меняется. После настройки можно отключить первичное создание и убрать пароль из окружения.

## Локальная учётная запись менеджера

Кабинет менеджера доступен по адресу `/manager/login`. В Development начальная запись создаётся из локальных User Secrets или переменных окружения. Чтобы настроить её без добавления пароля в репозиторий, выполните:

```powershell
dotnet user-secrets init --project sources/AutoSalon.Web
dotnet user-secrets set "Manager:Username" "manager" --project sources/AutoSalon.Web
dotnet user-secrets set "Manager:Password" "<локальный сложный пароль>" --project sources/AutoSalon.Web
```

Пароль должен содержать не менее 12 символов, цифру, строчную и заглавную буквы и специальный символ. Вместо User Secrets можно задать переменные окружения `Manager__Username` и `Manager__Password`.

## Возможности

- описание автомобиля при создании и редактировании, отзывы с оценкой и фотографиями;
- каталог доступных автомобилей с поиском по марке и модели, фильтрами по цене и году, сортировкой;
- карточка автомобиля и адаптивная форма заявки;
- кабинет менеджера на ASP.NET Core Identity с ролью Manager, блокировкой после неудачных попыток и защитой форм от CSRF;
- отдельный журнал продаж по адресу `/manager/sales`;
- подтверждение заявки с фиксацией цены, отмена брони и оформление продажи;
- журнал продаж, добавление автомобилей и изменение цены;
- SQLite для запуска без отдельной СУБД и PostgreSQL через `ConnectionStrings__AutoSalon`;
- API каталога `/api/vehicles` и защищённое управление `/api/manager`.

## PostgreSQL

После настройки PostgreSQL восстановите инструмент EF Core и примените миграции:

```powershell
dotnet tool restore
$env:ConnectionStrings__AutoSalon = 'Host=localhost;Port=5432;Database=autosalon;Username=postgres;Password=<локальный пароль>'
dotnet ef database update --project sources/Infrastructure --startup-project sources/AutoSalon.Web
dotnet run --project sources/AutoSalon.Web
```

Перед запуском примените миграции, включая таблицы ASP.NET Identity. Доступ менеджера задаётся в локальных secrets или переменными окружения `Manager__Username` и `Manager__Password`; секреты не хранятся в исходном коде.

## Структура

- `sources/Domain` — бизнес-сущности и правила перехода состояний;
- `sources/Infrastructure` — EF Core, SQLite/PostgreSQL и миграции;
- `sources/AutoSalon.Web` — Razor Pages, MVC-контроллеры, API и оформление сайта;
- `docs/site.md` — сценарии работы и структура веб-интерфейса;
- `sources/tests` — доменные и интеграционные тесты;
- `docs` и `coursework` — проектные материалы и отчёты курсовой работы.

## Проверка

```powershell
dotnet restore sources/AutoSalon.slnx
dotnet build sources/AutoSalon.slnx -c Release --no-restore
dotnet test sources/AutoSalon.slnx -c Release --no-build --logger "console;verbosity=normal"
```

Тест с категорией `SQLite HTTP` поднимает тестовый экземпляр сайта на временной SQLite-базе и проходит сценарий покупателя и менеджера. Проверки категории `PostgreSQL` используют PostgreSQL 18 в GitHub Actions. Локально они пропускаются, если переменная `ConnectionStrings__PostgresTest` не задана.
