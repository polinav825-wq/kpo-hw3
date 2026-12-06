using VyshBuild.Shared;

namespace VyshBuild.Gateway;

internal sealed class AnalyzeClient(HttpClient client)
{
    private const string ServiceName = "Analyze";

    public async Task<BuildReport> RunAsync(Guid id, CancellationToken cancellation)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"internal/reports/{id}");
        return await ServiceHttp.ReadJsonAsync<BuildReport>(client, ServiceName, request, cancellation);
    }

    public async Task<BuildReport> GetReportAsync(Guid id, CancellationToken cancellation)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"internal/reports/{id}");
        return await ServiceHttp.ReadJsonAsync<BuildReport>(client, ServiceName, request, cancellation);
    }

    public async Task<AssignmentSummary> GetSummaryAsync(string assignmentId, CancellationToken cancellation)
    {
        var segment = Uri.EscapeDataString(assignmentId);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"internal/assignments/{segment}/reports");
        return await ServiceHttp.ReadJsonAsync<AssignmentSummary>(client, ServiceName, request, cancellation);
    }
}
