using System.Diagnostics;
using Microsoft.AspNetCore.Http.Extensions;
using StudentPortal.Diagnostics.Middleware;
using StudentPortal.Diagnostics.Services;

var builder = WebApplication.CreateBuilder(args);

// Регистрация собственных сервисов
builder.Services.AddStudentPortalServices();

// Сохраняем снимок зарегистрированных сервисов до builder.Build()
var registeredServices = builder.Services
    .Select((descriptor, index) =>
    {
        var implementation =
            descriptor.ImplementationType?.FullName
            ?? descriptor.ImplementationInstance?.GetType().FullName
            ?? descriptor.ImplementationFactory?.Method.ReturnType.FullName
            ?? "Factory/Unknown";

        return $"{index + 1}. Service: {descriptor.ServiceType.FullName ?? descriptor.ServiceType.Name} | " +
               $"Lifetime: {descriptor.Lifetime} | " +
               $"Implementation: {implementation}";
    })
    .ToList();

var app = builder.Build();

// 1. ErrorHandlingMiddleware должен стоять раньше остальных
app.UseMiddleware<ErrorHandlingMiddleware>();

// 2. Inline middleware через Use(...)
app.Use(async (context, next) =>
{
    var startedAt = DateTime.UtcNow;
    var stopwatch = Stopwatch.StartNew();

    Console.WriteLine(
        $"[INLINE BEFORE] {context.Request.Method} {context.Request.Path}{context.Request.QueryString}");

    // Заголовки регистрируем заранее, чтобы не словить
    // "Headers are read-only, response has already started"
    context.Response.OnStarting(() =>
    {
        context.Response.Headers["X-Request-Started-At-Utc"] = startedAt.ToString("O");
        context.Response.Headers["X-Processing-Time-Ms"] = stopwatch.ElapsedMilliseconds.ToString();
        return Task.CompletedTask;
    });

    await next();

    stopwatch.Stop();

    Console.WriteLine(
        $"[INLINE AFTER] {context.Request.Method} {context.Request.Path} " +
        $"Status={context.Response.StatusCode} Time={stopwatch.ElapsedMilliseconds}ms");
});

// 3. UseWhen(...) — дополнительная ветка, потом возврат в основной pipeline
app.UseWhen(
    context => string.Equals(context.Request.Query["trace"], "true", StringComparison.OrdinalIgnoreCase),
    branch =>
    {
        branch.Use(async (context, next) =>
        {
            Console.WriteLine($"[TRACE] Request: {context.Request.GetDisplayUrl()}");
            context.Response.Headers["X-Debug-Trace"] = "enabled";

            await next();

            Console.WriteLine($"[TRACE] Completed: {context.Request.Path}");
        });
    });

// 4. MapWhen(...) — самостоятельная ветка
app.MapWhen(
    context => string.Equals(context.Request.Query["format"], "plain", StringComparison.OrdinalIgnoreCase),
    branch =>
    {
        branch.Run(async context =>
        {
            context.Response.StatusCode = StatusCodes.Status200OK;
            context.Response.ContentType = "text/plain; charset=utf-8";

            await context.Response.WriteAsync(
                "StudentPortal.Diagnostics plain-text branch\n" +
                $"Path: {context.Request.Path}\n" +
                $"Method: {context.Request.Method}\n" +
                $"Query: {context.Request.QueryString}\n" +
                "Handled by: MapWhen(format=plain)\n");
        });
    });

// 5. Стартовая страница
app.MapGet("/", () =>
{
    var html = """
               <h1>StudentPortal.Diagnostics</h1>
               <p>Учебный диагностический веб-сервис для демонстрации middleware, ветвления pipeline, окружения и DI.</p>
               <ul>
                   <li><a href="/tools/time">/tools/time</a></li>
                   <li><a href="/tools/date">/tools/date</a></li>
                   <li><a href="/tools/info">/tools/info</a></li>
                   <li><a href="/tools/time?trace=true">/tools/time?trace=true</a></li>
                   <li><a href="/anything?format=plain">/anything?format=plain</a></li>
                   <li><a href="/secure/report">/secure/report</a></li>
                   <li><a href="/secure/report?token=study2026">/secure/report?token=study2026</a></li>
                   <li><a href="/env">/env</a></li>
                   <li><a href="/di/services">/di/services</a></li>
               </ul>
               """;

    return Results.Content(html, "text/html; charset=utf-8");
});

// 6. Ветка /tools
app.Map("/tools", tools =>
{
    tools.Map("/time", timeApp =>
    {
        timeApp.Run(async context =>
        {
            var dateTimeService = context.RequestServices.GetRequiredService<IDateTimeService>();

            context.Response.ContentType = "text/plain; charset=utf-8";
            await context.Response.WriteAsync($"Current time: {dateTimeService.GetTime()}");
        });
    });

    tools.Map("/date", dateApp =>
    {
        dateApp.Run(async context =>
        {
            var dateTimeService = context.RequestServices.GetRequiredService<IDateTimeService>();

            context.Response.ContentType = "text/plain; charset=utf-8";
            await context.Response.WriteAsync($"Current date: {dateTimeService.GetDate()}");
        });
    });

    tools.Map("/info", infoApp =>
    {
        infoApp.Run(async context =>
        {
            var reportService = context.RequestServices.GetRequiredService<IEnvironmentReportService>();

            context.Response.ContentType = "text/plain; charset=utf-8";
            await context.Response.WriteAsync(
                "StudentPortal.Diagnostics info\n" +
                reportService.BuildShortReport());
        });
    });
});

// 7. Ветка /secure
app.Map("/secure", secure =>
{
    secure.UseToken("study2026");

    secure.Map("/report", reportApp =>
    {
        reportApp.Run(async context =>
        {
            context.Response.ContentType = "text/plain; charset=utf-8";
            await context.Response.WriteAsync("Secure report: access granted. Token is valid.");
        });
    });
});

// 8. /env
app.MapGet("/env", (IEnvironmentReportService reportService) =>
{
    return Results.Text(reportService.BuildFullReport(), "text/plain; charset=utf-8");
});

// 9. /di/services
app.MapGet("/di/services", () =>
{
    var firstTen = string.Join("\n", registeredServices.Take(10));

    var result =
        $"Total registered services: {registeredServices.Count}\n\n" +
        "First 10 service registrations:\n" +
        firstTen;

    return Results.Text(result, "text/plain; charset=utf-8");
});

app.Run();