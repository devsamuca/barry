using System.CommandLine;

namespace Barry.Cli.Commands;

public static class PathsArgument
{
    public static Argument<string[]> Create(string description)
    {
        var argument = new Argument<string[]>("paths")
        {
            Description = description,
            Arity = ArgumentArity.OneOrMore
        };
        RejectUnknownOptions(argument);
        return argument;
    }

    public static void RejectUnknownOptions(Argument argument)
    {
        argument.Validators.Add(result =>
        {
            foreach (var token in result.Tokens.Where(t => t.Value.StartsWith('-')))
                result.AddError($"Unknown option: '{token.Value}'. For a path that starts with '-', use './{token.Value}'.");
        });
    }
}
