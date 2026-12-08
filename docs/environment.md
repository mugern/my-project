# Проверка первого API

8 декабря 2026 года. SDK 10.0.404 установлен в соседней папке .tools/dotnet.

Сборка Release завершилась с 0 ошибками и 0 предупреждениями.
GET /api/status возвращает 200 и состояние ready.
GET /swagger/index.html возвращает 200.
GET /openapi/v1.json содержит путь /api/status.

Для запуска с установленным SDK 10 из корня репозитория выполнить

```powershell
dotnet run --project sources/AutoSalon.Web --launch-profile http --urls http://localhost:5128
```

Открыть http://localhost:5128/swagger/index.html.

Следующий этап — доменная модель автосалона и тесты её правил, затем база данных и пользовательский интерфейс.
