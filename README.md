# Автосалон AVENUE

Веб-система для публикации автомобилей, приёма заявок покупателей, бронирования и учёта продаж. Интерфейс и серверная часть разработаны на C# и ASP.NET Core MVC. Данные хранятся в SQLite при локальном запуске; PostgreSQL подключается строкой окружения.

## Запуск локально

Требуется .NET SDK 10. Из корня репозитория выполните:

```powershell
dotnet run --project sources/AutoSalon.Web
```

Сайт открывается по адресу `http://localhost:5128`. При первом старте приложение создаёт локальную базу `autosalon.db` и добавляет демонстрационные автомобили.

В режиме разработки кабинет менеджера доступен по адресу `/manager/login`:

- логин: `manager`;
- пароль: `AutoSalon!2026`.

Значения берутся из `appsettings.Development.json` и переопределяются переменными окружения `Manager__Username` и `Manager__Password`. Для публикации задайте собственный пароль вне репозитория.

## Возможности

- каталог доступных автомобилей с поиском по марке и модели, фильтрами по цене и году, сортировкой;
- карточка автомобиля и адаптивная форма заявки;
- кабинет менеджера с входом по cookie и защитой форм от CSRF;
- подтверждение заявки с фиксацией цены, отмена брони и оформление продажи;
- журнал продаж, добавление автомобилей и изменение цены;
- SQLite для запуска без отдельной СУБД и PostgreSQL через `ConnectionStrings__AutoSalon`.

## PostgreSQL

После настройки PostgreSQL восстановите инструмент EF Core и примените миграции:

```powershell
dotnet tool restore
$env:ConnectionStrings__AutoSalon = 'Host=localhost;Port=5432;Database=autosalon;Username=postgres;Password=<локальный пароль>'
dotnet ef database update --project sources/Infrastructure --startup-project sources/AutoSalon.Web
dotnet run --project sources/AutoSalon.Web
```

Для запуска приложения достаточно строки подключения `ConnectionStrings__AutoSalon`; логин и пароль менеджера задаются через `Manager__Username` и `Manager__Password`.

## Структура

- `sources/Domain` — бизнес-сущности и правила перехода состояний;
- `sources/Infrastructure` — EF Core, SQLite/PostgreSQL и миграции;
- `sources/AutoSalon.Web` — MVC-контроллеры, Razor Views и оформление сайта;
- `docs/site.md` — сценарии работы и структура веб-интерфейса;
- `sources/tests` — доменные и интеграционные тесты;
- `docs` и `coursework` — проектные материалы и отчёты курсовой работы.

Проверка локально:

```powershell
dotnet build sources/AutoSalon.slnx -c Release
dotnet test sources/AutoSalon.slnx -c Release
```
