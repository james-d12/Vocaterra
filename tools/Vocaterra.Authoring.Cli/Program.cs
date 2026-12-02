// The authoring CLI (CL05): read-only commands on the game's content, on the library Vocaterra.Authoring. scripts/content.sh author runs it.
// Exit codes: 0 success, 1 a problem was found or an id is unknown, 2 the command line is wrong.
using System.Text;
using Vocaterra.Authoring.Cli;

Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = Encoding.UTF8;
using var cancel = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true; // Ctrl+C leaves a watch or a talk by cancelling, so the process exits with its own code
    cancel.Cancel();
};
return await AuthoringCli.RunAsync(args, Console.In, Console.Out, Console.Error, cancel.Token);
