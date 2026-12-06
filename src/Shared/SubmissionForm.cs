using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;

namespace VyshBuild.Shared;

public sealed record SubmissionForm(string Student, string AssignmentId, string FileName, IFormFile File)
{
    public const int MaxFileBytes = 10 * 1024 * 1024;
    public const int MaxRequestBytes = MaxFileBytes + 256 * 1024;

    private static readonly Regex AssignmentPattern = new(
        @"\A[\p{L}\p{Nd}_-]{1,64}\z",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    public static string ValidateAssignmentId(string value)
    {
        if (!AssignmentPattern.IsMatch(value))
        {
            throw new ApiException(400, "Некорректный идентификатор задания",
                "Используйте от 1 до 64 букв, цифр, дефисов или подчёркиваний.");
        }
        return value;
    }

    public static async Task<SubmissionForm> ReadAsync(HttpRequest request, CancellationToken cancellation)
    {
        if (!request.HasFormContentType ||
            !request.ContentType!.Split(';', 2)[0].Trim()
                .Equals("multipart/form-data", StringComparison.OrdinalIgnoreCase))
        {
            throw new ApiException(415, "Ожидается multipart/form-data", "Поля формы: student, assignmentId и file.");
        }

        if (request.ContentLength > MaxRequestBytes)
        {
            throw new ApiException(413, "Запрос слишком большой", "Максимальный размер файла — 10 МиБ.");
        }

        IFormCollection form;
        try
        {
            form = await request.ReadFormAsync(cancellation);
        }
        catch (BadHttpRequestException error) when (error.StatusCode == 413)
        {
            throw new ApiException(413, "Запрос слишком большой", "Максимальный размер файла — 10 МиБ.");
        }
        catch (InvalidDataException)
        {
            throw new ApiException(400, "Некорректная форма", "Проверьте поля и формат multipart/form-data.");
        }

        var student = form["student"].ToString().Trim();
        if (form["student"].Count != 1 || student.Length is < 1 or > 120 || student.Any(char.IsControl))
        {
            throw new ApiException(400, "Некорректное имя студента", "Укажите одно имя длиной от 1 до 120 символов.");
        }

        var assignmentId = ValidateAssignmentId(form["assignmentId"].ToString().Trim());
        if (form.Files.Count != 1 || form.Files.GetFile("file") is not { } file)
        {
            throw new ApiException(400, "Не найден файл", "Передайте один файл в поле file.");
        }

        var fileName = Path.GetFileName(file.FileName.Replace('\\', '/'));
        if (fileName.Length is < 1 or > 180 || fileName.Any(char.IsControl) ||
            fileName.IndexOfAny(['"', '\\']) >= 0 ||
            !new[] { ".cs", ".zip" }.Contains(Path.GetExtension(fileName), StringComparer.OrdinalIgnoreCase))
        {
            throw new ApiException(400, "Некорректное имя файла", "Укажите файл с расширением .cs или .zip и именем до 180 символов.");
        }
        if (file.Length > MaxFileBytes)
        {
            throw new ApiException(413, "Файл слишком большой", "Максимальный размер файла — 10 МиБ.");
        }

        return new SubmissionForm(student, assignmentId, fileName, file);
    }
}
