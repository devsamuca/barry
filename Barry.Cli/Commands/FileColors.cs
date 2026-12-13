namespace Barry.Cli.Commands;

public static class FileColors
{
    private static readonly Dictionary<string, string> ByExtension = Build(
        ("cyan", [".cs", ".fs", ".vb", ".js", ".mjs", ".cjs", ".ts", ".tsx", ".jsx", ".py", ".go", ".rs", ".java", ".kt", ".c", ".cpp", ".h", ".hpp", ".rb", ".php", ".swift", ".dart", ".lua", ".ps1", ".psm1", ".sh", ".bat", ".cmd", ".sql", ".html", ".htm", ".css", ".scss", ".vue", ".svelte"]),
        ("yellow", [".json", ".yml", ".yaml", ".xml", ".toml", ".ini", ".config", ".env", ".csproj", ".fsproj", ".sln", ".slnx", ".props", ".targets", ".lock", ".editorconfig", ".gitignore", ".gitattributes"]),
        ("magenta", [".png", ".jpg", ".jpeg", ".gif", ".svg", ".ico", ".bmp", ".webp", ".mp3", ".wav", ".flac", ".mp4", ".mkv", ".avi", ".mov", ".webm"]),
        ("red", [".zip", ".7z", ".rar", ".tar", ".gz", ".tgz", ".bz2", ".xz", ".nupkg", ".iso"]),
        ("green", [".exe", ".dll", ".msi", ".so", ".dylib", ".appx", ".msix"]),
        ("grey", [".log", ".tmp", ".bak", ".pdb", ".cache"]));

    public static string For(string fileName) =>
        ByExtension.TryGetValue(Path.GetExtension(fileName), out var color) ? color
        : ByExtension.TryGetValue(fileName, out color) ? color
        : "default";

    private static Dictionary<string, string> Build(params (string Color, string[] Extensions)[] groups) =>
        groups
            .SelectMany(group => group.Extensions.Select(extension => (extension, group.Color)))
            .ToDictionary(pair => pair.extension, pair => pair.Color, StringComparer.OrdinalIgnoreCase);
}
