using VyshBuild.Shared;

namespace VyshBuild.Store;

internal sealed class SubmissionStore(string dataRoot)
{
    private readonly string _root = Directory.CreateDirectory(Path.GetFullPath(dataRoot)).FullName;

    public async Task<Submission> SaveAsync(SubmissionForm form, CancellationToken cancellation)
    {
        var id = Guid.NewGuid();
        var submission = new Submission(id, form.Student, form.AssignmentId, form.FileName,
            form.File.Length, DateTimeOffset.UtcNow);
        var stagingPath = Path.Combine(_root, $".tmp-{id:N}");
        Directory.CreateDirectory(stagingPath);

        try
        {
            await using (var artifact = new FileStream(Path.Combine(stagingPath, "artifact"),
                FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize: 81920, useAsync: true))
            {
                await form.File.CopyToAsync(artifact, cancellation);
            }
            await JsonFiles.WriteNewAsync(Path.Combine(stagingPath, "submission.json"), submission, cancellation);

            // Одна операция делает одновременно видимыми файл и метаданные сдачи.
            Directory.Move(stagingPath, GetSubmissionPath(id));
            return submission;
        }
        finally
        {
            if (Directory.Exists(stagingPath))
            {
                Directory.Delete(stagingPath, recursive: true);
            }
        }
    }

    public Task<Submission?> GetAsync(Guid id, CancellationToken cancellation) =>
        JsonFiles.ReadAsync<Submission>(Path.Combine(GetSubmissionPath(id), "submission.json"), cancellation);

    public string GetArtifactPath(Guid id) => Path.Combine(GetSubmissionPath(id), "artifact");

    private string GetSubmissionPath(Guid id) => Path.Combine(_root, id.ToString("N"));
}
