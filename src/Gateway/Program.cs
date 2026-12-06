using VyshBuild.Gateway;
using VyshBuild.Shared;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceClient<StoreClient>("StoreUrl", "http://localhost:8081/", timeoutSeconds: 10);
builder.AddServiceClient<AnalyzeClient>("AnalyzeUrl", "http://localhost:8082/", timeoutSeconds: 25);

var app = builder.BuildApp();

app.MapPost("/submissions", async (
    HttpRequest request, StoreClient store, AnalyzeClient analyze, CancellationToken cancellation) =>
{
    var form = await SubmissionForm.ReadAsync(request, cancellation);
    Guid? savedId = null;
    try
    {
        var submission = await store.SaveAsync(form, cancellation);
        savedId = submission.SubmissionId;
        var report = await analyze.RunAsync(submission.SubmissionId, cancellation);
        return Results.Created($"/reports/{submission.SubmissionId}", report);
    }
    catch (ServiceCallException error)
    {
        return error.ToApiError(savedId).ToResult();
    }
});

app.MapPost("/submissions/{id:guid}/analyze", (
    Guid id, AnalyzeClient analyze, CancellationToken cancellation) =>
    FromAnalyzeAsync(() => analyze.RunAsync(id, cancellation)));

app.MapGet("/reports/{id:guid}", (Guid id, AnalyzeClient analyze, CancellationToken cancellation) =>
    FromAnalyzeAsync(() => analyze.GetReportAsync(id, cancellation)));

app.MapGet("/assignments/{assignmentId}/reports", (
    string assignmentId, AnalyzeClient analyze, CancellationToken cancellation) =>
    FromAnalyzeAsync(() => analyze.GetSummaryAsync(SubmissionForm.ValidateAssignmentId(assignmentId), cancellation)));

app.MapGet("/", async (string? assignmentId, AnalyzeClient analyze, CancellationToken cancellation) =>
{
    try
    {
        var summary = assignmentId is null
            ? null
            : await analyze.GetSummaryAsync(SubmissionForm.ValidateAssignmentId(assignmentId.Trim()), cancellation);
        return Results.Content(ReportsPage.Render(assignmentId, summary), "text/html; charset=utf-8");
    }
    catch (ApiException error)
    {
        return Results.Content(ReportsPage.Render(assignmentId, error: error.Message),
            "text/html; charset=utf-8", statusCode: 400);
    }
    catch (ServiceCallException error)
    {
        return Results.Content(ReportsPage.Render(assignmentId, error: error.ToApiError().Message),
            "text/html; charset=utf-8", statusCode: error.Status);
    }
});

app.Run();

static async Task<IResult> FromAnalyzeAsync<T>(Func<Task<T>> action)
{
    try
    {
        return Results.Ok(await action());
    }
    catch (ServiceCallException error)
    {
        return error.ToApiError().ToResult();
    }
}
