using VyshBuild.Shared;

namespace VyshBuild.Analyze;

internal sealed class BuildAnalysis(StoreClient store, ReportStore reports, BuildHeuristic heuristic)
{
    public async Task<BuildReport> RunAsync(Guid id, CancellationToken cancellation)
    {
        if (await reports.GetAsync(id, cancellation) is { } existing)
        {
            return existing;
        }

        var submission = await store.GetAsync(id, cancellation);
        var artifact = await store.GetArtifactAsync(id, cancellation);
        if (artifact.LongLength != submission.SizeBytes)
        {
            throw new ServiceCallException("Store", 502);
        }

        var check = heuristic.Check(submission.FileName, artifact, cancellation);
        var report = new BuildReport(id, submission.Student, submission.AssignmentId, submission.FileName,
            submission.SubmittedAt, DateTimeOffset.UtcNow, check.Success,
            check.Success ? "passed" : "failed", check.Details);

        return await reports.PublishAsync(report, cancellation);
    }
}
