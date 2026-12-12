using System.CommandLine;
using Barry.Cli.Commands;

namespace Barry.Cli;

public static class Program
{
    private static RootCommand BuildRootCommand()
    {
        var root = new RootCommand("Barry CLI");
        root.Subcommands.Add(CreateCommand.Build());
        root.Subcommands.Add(DeleteCommand.Build());
        root.Subcommands.Add(ListCommand.Build());
        root.Subcommands.Add(SizeCommand.Build());
        root.Subcommands.Add(TreeCommand.Build());
        root.Subcommands.Add(CleanTempCommand.Build());
        root.Subcommands.Add(InfoCommand.Build());
        root.Subcommands.Add(IpCommand.Build());
        root.Subcommands.Add(WifiCommand.Build());
        root.Subcommands.Add(PortCommand.Build());
        root.Subcommands.Add(KillCommand.Build());
        root.Subcommands.Add(RestartCommand.Build());
        root.Subcommands.Add(ShutdownCommand.Build());
        root.Subcommands.Add(SuspendCommand.Build());
        root.Subcommands.Add(UuidCommand.Build());
        root.Subcommands.Add(TemplateCommand.Build());
        root.Subcommands.Add(HelpCommand.Build(root));
        return root;
    }
    
    public static int Run(string[] args, InvocationConfiguration? configuration = null)
    {
        System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.InvariantCulture;
        return BuildRootCommand().Parse(args).Invoke(configuration);
    }

    public static int Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        return Run(args);
    }
}
