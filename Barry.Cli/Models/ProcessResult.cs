namespace Barry.Cli.Models;

public sealed record ProcessResult(int ExitCode, string Output, string Error);
