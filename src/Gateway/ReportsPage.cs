using System.Net;
using VyshBuild.Shared;

namespace VyshBuild.Gateway;

internal static class ReportsPage
{
    public static string Render(string? assignmentId, AssignmentSummary? summary = null, string? error = null)
    {
        var result = error is not null ? $"<p role=\"alert\">{Encode(error)}</p>"
            : summary is null ? string.Empty : RenderSummary(summary);

        return $$"""
            <!doctype html>
            <html lang="ru">
            <head>
                <meta charset="utf-8">
                <meta name="viewport" content="width=device-width, initial-scale=1">
                <title>ВышBuild — отчёты</title>
                <style>
                    * { box-sizing: border-box; }
                    body { margin: 0; background: #f4f7fb; color: #172a46; font: 16px/1.5 system-ui, sans-serif; }
                    main { max-width: 72rem; margin: 8vh auto; padding: 0 1.25rem; }
                    form { display: flex; flex-wrap: wrap; align-items: center; gap: .75rem; }
                    input, button { font: inherit; border-radius: .45rem; padding: .5rem .8rem; }
                    input { border: 1px solid #61738f; max-width: 100%; }
                    button { border: 0; background: #254d91; color: white; cursor: pointer; }
                    .table { overflow-x: auto; }
                    table { width: 100%; border-collapse: collapse; text-align: left; background: white; }
                    th, td { padding: .75rem; border-bottom: 1px solid #dce3ee; vertical-align: top; }
                    .passed { color: #13552c; font-weight: 700; }
                    .failed, [role=alert] { color: #962c35; font-weight: 700; }
                    time { white-space: nowrap; }
                    a { color: #254d91; }
                </style>
            </head>
            <body>
                <main>
                    <h1>ВышBuild</h1>
                    <form method="get">
                        <label for="assignmentId">Идентификатор задания</label>
                        <input id="assignmentId" name="assignmentId" maxlength="64"
                               value="{{Encode(assignmentId)}}" required>
                        <button type="submit">Показать отчёты</button>
                    </form>
                    {{result}}
                </main>
            </body>
            </html>
            """;
    }

    private static string RenderSummary(AssignmentSummary summary)
    {
        var heading = $"<h2>{Encode(summary.AssignmentId)}</h2>";
        if (summary.Total == 0)
        {
            return heading + "<p>У задания пока нет завершённых проверок.</p>";
        }

        var rows = string.Concat(summary.Reports.Select(RenderRow));
        return $$"""
            {{heading}}
            <p>Всего {{summary.Total}} · Прошли {{summary.Passed}} · Не прошли {{summary.Failed}}</p>
            <div class="table">
                <table>
                    <thead><tr>
                        <th>Студент</th><th>Файл</th><th>Сдано (UTC)</th><th>Результат</th>
                        <th>Детали</th><th>Отчёт</th>
                    </tr></thead>
                    <tbody>{{rows}}</tbody>
                </table>
            </div>
            """;
    }

    private static string RenderRow(BuildReport report)
    {
        var resultClass = report.Success ? "passed" : "failed";
        var resultLabel = report.Success ? "Пройдено" : "Не пройдено";

        return $$"""
            <tr>
                <td>{{Encode(report.Student)}}</td>
                <td>{{Encode(report.FileName)}}</td>
                <td><time datetime="{{report.SubmittedAt:O}}">{{report.SubmittedAt:yyyy-MM-dd HH:mm:ss}}</time></td>
                <td class="{{resultClass}}">{{resultLabel}}</td>
                <td>{{Encode(report.Details)}}</td>
                <td><a href="/reports/{{report.SubmissionId}}">JSON</a></td>
            </tr>
            """;
    }

    private static string Encode(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);
}
