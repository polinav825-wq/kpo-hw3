namespace VyshBuild.Shared;

public sealed class StoreClient(HttpClient client)
{
    private const string ServiceName = "Store";

    public async Task<Submission> SaveAsync(SubmissionForm form, CancellationToken cancellation)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "internal/submissions");
        var body = new MultipartFormDataContent();
        request.Content = body;
        body.Add(new StringContent(form.Student), "student");
        body.Add(new StringContent(form.AssignmentId), "assignmentId");
        body.Add(new StreamContent(form.File.OpenReadStream()), "file", form.FileName);
        return await ServiceHttp.ReadJsonAsync<Submission>(client, ServiceName, request, cancellation);
    }

    public async Task<Submission> GetAsync(Guid id, CancellationToken cancellation)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"internal/submissions/{id}");
        return await ServiceHttp.ReadJsonAsync<Submission>(client, ServiceName, request, cancellation);
    }

    public async Task<byte[]> GetArtifactAsync(Guid id, CancellationToken cancellation)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"internal/submissions/{id}/artifact");
        return await ServiceHttp.ReadBytesAsync(client, ServiceName, request, cancellation);
    }
}
