# Базовый CI для .NET

GitHub Actions workflow `.github/workflows/dotnet.yml` запускается для pull request в `master` и push в `master`. Он устанавливает .NET 10, восстанавливает решение, собирает Release и выполняет NUnit тесты.

В `sources/tests/Integration.Tests` добавлен интеграционный тест SQLite in-memory. Тест держит соединение открытым, создаёт таблицу, записывает строку и читает её через второй DbContext того же открытого соединения.

Локальная проверка:

```powershell
dotnet restore sources/AutoSalon.slnx
dotnet build sources/AutoSalon.slnx -c Release --no-restore
dotnet test sources/AutoSalon.slnx -c Release --no-build --logger "console;verbosity=normal"
```

Фактический результат: сборка успешна, обнаружен 1 тест, 1 тест пройден. Восстановление зависимостей вывело NU1900 для проверки уязвимостей nuget.org, потому что индекс пакетов был недоступен. Сам тест выполнен на уже восстановленных пакетах.
