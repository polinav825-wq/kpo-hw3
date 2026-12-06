using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;

namespace VyshBuild.Shared;

public sealed class ApiException(int statusCode, string title, string detail, Guid? submissionId = null)
    : Exception(detail)
{
    public IResult ToResult() => Results.Problem(
        statusCode: statusCode,
        title: title,
        detail: Message,
        extensions: submissionId is { } id
            ? new Dictionary<string, object?> { ["submissionId"] = id }
            : null);
}

public sealed class ApiExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not ApiException apiError)
        {
            return false;
        }

        await apiError.ToResult().ExecuteAsync(context);
        return true;
    }
}

public static class ServiceDefaults
{
    public static WebApplication BuildApp(this WebApplicationBuilder builder)
    {
        builder.Services.AddExceptionHandler<ApiExceptionHandler>();
        builder.Services.AddProblemDetails();
        builder.Services.Configure<FormOptions>(options =>
        {
            options.MultipartBodyLengthLimit = SubmissionForm.MaxRequestBytes;
            options.ValueCountLimit = 8;
            options.ValueLengthLimit = 4096;
        });
        builder.WebHost.ConfigureKestrel(options =>
            options.Limits.MaxRequestBodySize = SubmissionForm.MaxRequestBytes);

        var app = builder.Build();
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
        return app;
    }

    public static void AddServiceClient<TClient>(
        this WebApplicationBuilder builder, string configurationKey, string defaultAddress, int timeoutSeconds)
        where TClient : class
    {
        var address = new Uri(builder.Configuration[configurationKey] ?? defaultAddress, UriKind.Absolute);
        builder.Services.AddHttpClient<TClient>(client =>
        {
            client.BaseAddress = address;
            client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
            client.MaxResponseContentBufferSize = SubmissionForm.MaxRequestBytes;
        });
    }
}
