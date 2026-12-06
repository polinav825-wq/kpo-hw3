using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

namespace VyshBuild.Analyze;

internal sealed record BuildCheck(bool Success, string Details);

internal sealed class BuildHeuristic
{
    private const int MaxArchiveEntries = 2000;
    private const int MaxProjectBytes = 128 * 1024;

    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    private static readonly Regex SourceMarker = new(
        @"\b(?:class|struct|interface|record|enum|namespace|using)\s+[\p{L}_]|[\p{L}_][\p{L}\p{Nd}_.]*\s*\([^\r\n]*\)\s*;",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    public BuildCheck Check(string fileName, byte[] content, CancellationToken cancellation)
    {
        if (content.Length == 0)
        {
            return new(false, "Файл пуст.");
        }

        return fileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)
            ? CheckArchive(content, cancellation)
            : CheckSource(content);
    }

    private static BuildCheck CheckSource(byte[] content)
    {
        try
        {
            var source = StrictUtf8.GetString(content).TrimStart('\uFEFF');
            return !source.Contains('\0') && SourceMarker.IsMatch(source)
                ? new(true, "Найден текст UTF-8 с признаками исходного кода C#.")
                : new(false, "В файле не найдены признаки исходного кода C#.");
        }
        catch (DecoderFallbackException)
        {
            return new(false, "Ожидается исходный файл C# в кодировке UTF-8.");
        }
    }

    private static BuildCheck CheckArchive(byte[] content, CancellationToken cancellation)
    {
        try
        {
            using var stream = new MemoryStream(content, writable: false);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
            if (archive.Entries.Count > MaxArchiveEntries)
            {
                return new(false, $"В архиве больше {MaxArchiveEntries} записей.");
            }

            var files = archive.Entries
                .Where(entry => entry.Name.Length > 0 && entry.Length > 0 && IsSourcePath(entry.FullName))
                .ToArray();

            var sourceDirectories = new HashSet<string>(StringComparer.Ordinal);
            foreach (var source in files.Where(entry => HasExtension(entry, ".cs")))
            {
                AddSourceDirectories(source.FullName, sourceDirectories);
            }

            foreach (var project in files.Where(entry => HasExtension(entry, ".csproj")))
            {
                cancellation.ThrowIfCancellationRequested();
                if (sourceDirectories.Contains(ParentPath(project.FullName)) && IsProject(project))
                {
                    return new(true, "Найден корректный .csproj и непустой .cs в его каталоге или подкаталоге.");
                }
            }

            return new(false, "Не найдена пара из корректного .csproj и непустого .cs в его дереве каталогов.");
        }
        catch (InvalidDataException)
        {
            return new(false, "ZIP-архив повреждён или использует неподдерживаемый формат.");
        }
    }

    private static bool IsProject(ZipArchiveEntry entry)
    {
        if (entry.Length > MaxProjectBytes)
        {
            return false;
        }

        try
        {
            using var stream = entry.Open();
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = MaxProjectBytes
            };
            using var reader = XmlReader.Create(stream, settings);
            if (reader.MoveToContent() != XmlNodeType.Element || reader.LocalName != "Project")
            {
                return false;
            }

            while (reader.Read())
            {
            }
            return true;
        }
        catch (XmlException)
        {
            return false;
        }
    }

    private static void AddSourceDirectories(string path, HashSet<string> directories)
    {
        var directory = ParentPath(path);
        while (directories.Add(directory) && directory.Length > 0)
        {
            directory = ParentPath(directory);
        }
    }

    private static string ParentPath(string path) => path[..(path.LastIndexOf('/') + 1)].TrimEnd('/');

    private static bool IsSourcePath(string path) =>
        !path.Contains('\\') && !path.Contains(':') && path.Length <= 512 &&
        path.Split('/').All(segment => segment.Length > 0 && segment != "." && segment != ".."
            && !segment.Equals("bin", StringComparison.OrdinalIgnoreCase)
            && !segment.Equals("obj", StringComparison.OrdinalIgnoreCase)
            && !segment.Equals(".git", StringComparison.OrdinalIgnoreCase));

    private static bool HasExtension(ZipArchiveEntry entry, string extension) =>
        entry.Name.EndsWith(extension, StringComparison.OrdinalIgnoreCase);
}
