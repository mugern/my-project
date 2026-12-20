# Автосалон AVENUE

Веб-система для публикации автомобилей, приёма заявок покупателей, бронирования и учёта продаж. Интерфейс разработан на Razor Pages и ASP.NET Core MVC, серверная часть — на C#. Данные хранятся в SQLite при локальном запуске; PostgreSQL подключается строкой окружения.

## Запуск локально

Требуется .NET SDK 10. Из корня репозитория выполните:

```powershell
dotnet run --project sources/AutoSalon.Web
```

Сайт открывается по адресу `http://localhost:5128`. При первом старте приложение создаёт локальную базу `autosalon.db` и добавляет демонстрационные автомобили.

Кабинет менеджера доступен по адресу `/manager/login`. Учётная запись создаётся только в Development из локальных User Secrets или переменных окружения. Чтобы настроить её без добавления пароля в репозиторий, выполните:

```powershell
dotnet user-secrets init --project sources/AutoSalon.Web
dotnet user-secrets set "Manager:Username" "manager" --project sources/AutoSalon.Web
dotnet user-secrets set "Manager:Password" "<локальный сложный пароль>" --project sources/AutoSalon.Web
```

Пароль должен содержать не менее 12 символов, цифру, строчную и заглавную буквы и специальный символ. Вместо User Secrets можно задать переменные окружения `Manager__Username` и `Manager__Password`.

## Возможности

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

Проверка локально:

```powershell
dotnet build sources/AutoSalon.slnx -c Release
dotnet test sources/AutoSalon.slnx -c Release
```
