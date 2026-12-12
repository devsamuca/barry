using System.CommandLine;

namespace Barry.Cli.Tests.Helpers;

public static class CliRunner
{
    public static CliResult Run(params string[] args) =>
        Capture(configuration => Program.Run(args, configuration));

    public static CliResult Run(Command command, params string[] args) =>
        Capture(configuration => new RootCommand { command }.Parse(args).Invoke(configuration));

    private static CliResult Capture(Func<InvocationConfiguration, int> invoke)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var exitCode = invoke(new InvocationConfiguration { Output = output, Error = error });
        return new(exitCode, output.ToString(), error.ToString());
    }
}
