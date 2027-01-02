# Ztrata.Authentication

Sign users in to [Ztrata](https://www.nuget.org/packages/Ztrata) apps with an email, a password and a cookie. Users are [`Ztrata.Data`](https://www.nuget.org/packages/Ztrata.Data) models, and ASP.NET Core Identity takes care of passwords, locked accounts and tokens.

```sh
dotnet add package Ztrata.Authentication --prerelease
```

Inherit from `Authenticatable<T>`, and add the user to your `DbContext`:

```csharp
using Ztrata.Authentication;

public class User : Authenticatable<User>
{
    public required string Name { get; set; }
}
```

Turn it on in `Program.cs`, then create the tables with a migration:

```csharp
builder.AddZtrata(options => options
    .UseData<AppDb>(db => db.UseSqlite("Data Source=app.db"))
    .UseAuthentication<User>());
```

Sign users in with `IAuthenticator<User>`:

```csharp
public static async Task<IResult> Post(Credentials body, IAuthenticator<User> auth)
{
    var result = await auth.SignInAsync(body.Email, body.Password, body.Remember);
    return result.Succeeded ? TypedResults.Redirect("/dashboard") : result;
}
```

And get who is signed in with `[CurrentUser]`:

```csharp
[Authorize]
public static string Get([CurrentUser] User user) => $"Hello {user.Name}!";
```

## Reset passwords and confirm emails

`IAccountLinks<User>` emails the links and handles them. It sends emails with [`Ztrata.Mail`](https://www.nuget.org/packages/Ztrata.Mail), so add `.UseMail()`, and set `Mail:BaseUrl` to the app's address:

```csharp
await links.SendPasswordResetAsync(body.Email);
var result = await links.ResetPasswordAsync(body.Token, body.Password);

await links.SendEmailConfirmationAsync(user);
var result = await links.ConfirmEmailAsync(body.Token);
```

Put `[RequireConfirmedEmail]` on routes that need a confirmed email. The app makes the pages that the links open, which are `/reset-password` and `/confirm-email` by default. See [how to set them up](https://github.com/ztrata/dotnet#resetting-passwords).

## Passkeys

`IPasskeys<User>` lets users sign in without a password, and add, name and remove their passkeys. Add a `DbSet<Passkey<User, int>>` to your `DbContext`, and a migration:

```csharp
var options = await passkeys.GetCreationOptionsAsync(user);
var result = await passkeys.AddAsync(user, body.Credential, body.Name);

var options = await passkeys.GetRequestOptionsAsync();
var result = await passkeys.SignInAsync(body.Credential);
```

Put `[RequireRecentLogin]` on the routes that add or remove them. See [how to set them up](https://github.com/ztrata/dotnet#passkeys).

See the [full documentation](https://github.com/ztrata/dotnet#authentication).
