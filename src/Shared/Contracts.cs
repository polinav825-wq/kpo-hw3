namespace VyshBuild.Shared;

public sealed record Submission(
    Guid SubmissionId,
    string Student,
    string AssignmentId,
    string FileName,
    long SizeBytes,
    DateTimeOffset SubmittedAt);

public sealed record BuildReport(
    Guid SubmissionId,
    string Student,
    string AssignmentId,
    string FileName,
    DateTimeOffset SubmittedAt,
    DateTimeOffset AnalyzedAt,
    bool Success,
    string Status,
    string Details);

public sealed record AssignmentSummary(
    string AssignmentId,
    int Total,
    int Passed,
    int Failed,
    IReadOnlyList<BuildReport> Reports);
