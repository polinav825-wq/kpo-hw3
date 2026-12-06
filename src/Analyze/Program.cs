using VyshBuild.Analyze;
using VyshBuild.Shared;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceClient<StoreClient>("StoreUrl", "http://localhost:8081/", timeoutSeconds: 8);
builder.Services.AddSingleton(new ReportStore(
    builder.Configuration["DataRoot"] ?? Path.Combine(AppContext.BaseDirectory, "report-data")));
builder.Services.AddSingleton<BuildHeuristic>();
builder.Services.AddScoped<BuildAnalysis>();

var app = builder.BuildApp();

app.MapPost("/internal/reports/{id:guid}", async (
    Guid id, BuildAnalysis analysis, CancellationToken cancellation) =>
{
    try
    {
        return Results.Ok(await analysis.RunAsync(id, cancellation));
    }
    catch (ServiceCallException error)
    {
        return error.ToApiError().ToResult();
    }
});

app.MapGet("/internal/reports/{id:guid}", async (
    Guid id, ReportStore reports, CancellationToken cancellation) =>
{
    var report = await reports.GetAsync(id, cancellation);
    return report is null ? Results.NotFound() : Results.Ok(report);
});

app.MapGet("/internal/assignments/{assignmentId}/reports", async (
    string assignmentId, ReportStore reports, CancellationToken cancellation) =>
{
    var items = await reports.ListAsync(SubmissionForm.ValidateAssignmentId(assignmentId), cancellation);
    var passed = items.Count(report => report.Success);
    return Results.Ok(new AssignmentSummary(assignmentId, items.Count, passed, items.Count - passed, items));
});

app.Run();
