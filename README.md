# StudentPortal.Diagnostics

Учебный проект на ASP.NET Core Minimal API для демонстрации middleware pipeline, ветвления запросов, окружения приложения и dependency injection.

## Что реализовано

- Собственный `ErrorHandlingMiddleware`.
- Inline middleware через `app.Use(...)`.
- Ветвление pipeline через `UseWhen(...)`.
- Отдельная ветка обработки через `MapWhen(...)`.
- Ветка `/tools` через `app.Map(...)`.
- Защищенная ветка `/secure` с проверкой token query parameter.
- Сервисы диагностики окружения и времени.
- Список зарегистрированных DI-сервисов.
- Заголовки ответа с временем начала и длительностью обработки запроса.

## Запуск

```powershell
dotnet run
```

По умолчанию проект запускается на:

```text
http://localhost:5074
```

## Основные маршруты

| Маршрут | Назначение |
|---|---|
| `/` | Главная HTML-страница со ссылками |
| `/tools/time` | Текущее время через сервис `IDateTimeService` |
| `/tools/date` | Текущая дата через сервис `IDateTimeService` |
| `/tools/info` | Краткий отчет об окружении |
| `/tools/time?trace=true` | Проверка ветки `UseWhen` и заголовка `X-Debug-Trace` |
| `/anything?format=plain` | Проверка ветки `MapWhen(format=plain)` |
| `/secure/report` | Закрытый маршрут без токена |
| `/secure/report?token=study2026` | Закрытый маршрут с корректным токеном |
| `/env` | Полный отчет об окружении приложения |
| `/di/services` | Первые зарегистрированные DI-сервисы |

## Структура проекта

```text
StudentPortal.Diagnostics/
├─ Program.cs
├─ Middleware/
│  ├─ ErrorHandlingMiddleware.cs
│  ├─ TokenExtensions.cs
│  └─ TokenMiddleware.cs
├─ Services/
│  ├─ DateTimeService.cs
│  ├─ EnvironmentReportService.cs
│  ├─ IDateTimeService.cs
│  ├─ IEnvironmentReportService.cs
│  └─ ServiceCollectionExtensions.cs
└─ Properties/
   └─ launchSettings.json
```

## Примеры проверки

```powershell
curl http://localhost:5074/tools/time
curl http://localhost:5074/tools/time?trace=true
curl http://localhost:5074/anything?format=plain
curl http://localhost:5074/secure/report?token=study2026
```
