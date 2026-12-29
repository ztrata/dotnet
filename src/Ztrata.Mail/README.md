# Ztrata.Mail

Send emails from [Ztrata](https://www.nuget.org/packages/Ztrata) apps. Each email is a class, and in development they are saved as files that you can open in a browser.

```sh
dotnet add package Ztrata.Mail --prerelease
```

Turn it on in `Program.cs`:

```csharp
builder.AddZtrata(options => options.UseMail());
```

Write an email, and send it with `IMailer`:

```csharp
using Ztrata.Mail;

public class WelcomeMail(User user) : Mailable
{
    protected override void Build(MailBuilder mail) => mail
        .To(user.Email, user.Name)
        .Subject($"Welcome, {user.Name}")
        .Text($"Hello {user.Name}!");
}
```

```csharp
await mailer.SendAsync(new WelcomeMail(user));
```

Set the sender and the mail server in the app's configuration, such as `appsettings.json`:

```json
{
  "Mail": {
    "From": { "Email": "hello@example.com", "Name": "My App" },
    "Smtp": { "Host": "smtp.example.com", "Username": "my-app" }
  }
}
```

Keep the password out of it, such as in the `Mail__Smtp__Password` environment variable.

See the [full documentation](https://github.com/ztrata/dotnet#mail).
