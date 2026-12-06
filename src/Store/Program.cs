using VyshBuild.Shared;
using VyshBuild.Store;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(new SubmissionStore(
    builder.Configuration["DataRoot"] ?? Path.Combine(AppContext.BaseDirectory, "store-data")));
var app = builder.BuildApp();

app.MapPost("/internal/submissions", async (
    HttpRequest request, SubmissionStore store, CancellationToken cancellation) =>
{
    var form = await SubmissionForm.ReadAsync(request, cancellation);
    var submission = await store.SaveAsync(form, cancellation);
    return Results.Created($"/internal/submissions/{submission.SubmissionId}", submission);
});

app.MapGet("/internal/submissions/{id:guid}", async (
    Guid id, SubmissionStore store, CancellationToken cancellation) =>
{
    var submission = await store.GetAsync(id, cancellation);
    return submission is null ? Results.NotFound() : Results.Ok(submission);
});

app.MapGet("/internal/submissions/{id:guid}/artifact", (Guid id, SubmissionStore store) =>
{
    var path = store.GetArtifactPath(id);
    return File.Exists(path) ? Results.File(path, "application/octet-stream") : Results.NotFound();
});

app.Run();
