using System.CommandLine;
using System.Text.RegularExpressions;
using Ztrata.Cli.Scaffolding;

namespace Ztrata.Cli.Commands;

/// <summary>Adds an email, and the Razor component that it shows.</summary>
internal sealed class MakeMailCommand(string directory)
    : MakeCommand("make:mail", "Add an email and its Razor component", "name", "The name of the email, such as Welcome or WelcomeMail", directory)
{
    private const string Suffix = "Mail";

    protected override IReadOnlyList<SourceFile> CreateFiles(string name, ParseResult result)
    {
        var parts = ClassFile.Split("Mail", name);
        var email = parts[^1].EndsWith(Suffix, StringComparison.Ordinal) ? parts[^1][..^Suffix.Length] : parts[^1];
        if (email.Length == 0)
        {
            throw new CliException("Give the name of an email, such as Welcome.");
        }

        var (mailClass, componentClass) = ($"{email}Mail", $"{email}Email");
        string[] mailFolders = ["Mail", .. parts[..^1]];
        string[] componentFolders = ["Emails", .. parts[..^1]];

        // Turns OrderShipped into Order Shipped.
        var title = Regex.Replace(email, @"(?<=[\p{Ll}\d])(?=\p{Lu})", " ");

        return
        [
            new($"{string.Join('/', mailFolders)}/{mailClass}.cs", rootNamespace =>
                $$"""
                using {{GetNamespace(rootNamespace, componentFolders)}};
                using Ztrata.Mail;

                namespace {{GetNamespace(rootNamespace, mailFolders)}};

                public class {{mailClass}}(string email) : Mailable
                {
                    protected override void Build(MailBuilder mail) => mail
                        .To(email)
                        .Subject("{{title}}")
                        .View<{{componentClass}}>();
                }
                """),
            new($"{string.Join('/', componentFolders)}/{componentClass}.razor", rootNamespace =>
                $$"""
                @namespace {{GetNamespace(rootNamespace, componentFolders)}}
                @using {{GetNamespace(rootNamespace, mailFolders)}}
                @using Ztrata.Mail
                @layout MailLayout

                <h1>{{title}}</h1>

                @code {
                    [Parameter, EditorRequired]
                    public required {{mailClass}} Mail { get; set; }
                }
                """),
        ];
    }

    private static string GetNamespace(string rootNamespace, string[] folders) => string.Join('.', [rootNamespace, .. folders]);
}
