using Microsoft.AspNetCore.Hosting;

namespace StudentPortal.Diagnostics.Services;

public class EnvironmentReportService : IEnvironmentReportService
{
    private readonly IWebHostEnvironment _environment;

    public EnvironmentReportService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public string BuildShortReport()
    {
        return
            $"Environment: {_environment.EnvironmentName}\n" +
            $"Application: {_environment.ApplicationName}\n";
    }

    public string BuildFullReport()
    {
        return
            $"EnvironmentName: {_environment.EnvironmentName}\n" +
            $"ApplicationName: {_environment.ApplicationName}\n" +
            $"ContentRootPath: {_environment.ContentRootPath}\n" +
            $"WebRootPath: {_environment.WebRootPath ?? "<null>"}\n";
    }
}