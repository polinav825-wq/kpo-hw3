using VyshBuild.Shared;

namespace VyshBuild.Analyze;

internal sealed class ReportStore(string dataRoot)
{
    private readonly string _root = Directory.CreateDirectory(Path.GetFullPath(dataRoot)).FullName;

    public Task<BuildReport?> GetAsync(Guid id, CancellationToken cancellation) =>
        JsonFiles.ReadAsync<BuildReport>(GetPath(id), cancellation);

    public async Task<BuildReport> PublishAsync(BuildReport report, CancellationToken cancellation)
    {
        var target = GetPath(report.SubmissionId);
        var temporary = Path.Combine(_root, $".tmp-{Guid.NewGuid():N}");
        try
        {
            await JsonFiles.WriteNewAsync(temporary, report, cancellation);
            try
            {
                File.Move(temporary, target, overwrite: false);
                return report;
            }
            catch (IOException) when (File.Exists(target))
            {
                // При одновременных проверках возвращаем уже опубликованный отчёт.
                return await GetAsync(report.SubmissionId, cancellation)
                    ?? throw new IOException("Опубликованный отчёт недоступен.");
            }
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    public async Task<IReadOnlyList<BuildReport>> ListAsync(string assignmentId, CancellationToken cancellation)
    {
        var reports = new List<BuildReport>();
        foreach (var path in Directory.EnumerateFiles(_root, "*.json"))
        {
            cancellation.ThrowIfCancellationRequested();
            var report = await JsonFiles.ReadAsync<BuildReport>(path, cancellation);
            if (report is not null && string.Equals(report.AssignmentId, assignmentId, StringComparison.Ordinal))
            {
                reports.Add(report);
            }
        }

        return reports.OrderByDescending(report => report.SubmittedAt)
            .ThenBy(report => report.SubmissionId).ToArray();
    }

    private string GetPath(Guid id) => Path.Combine(_root, $"{id:N}.json");
}
