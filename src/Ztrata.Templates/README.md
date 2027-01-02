# Ztrata.Templates

Project templates for [Ztrata](https://www.nuget.org/packages/Ztrata), a web framework built on ASP.NET Core.

The [`Ztrata.Cli`](https://www.nuget.org/packages/Ztrata.Cli) tool installs these for you when you run `ztrata new`. To use them with `dotnet new` instead, install them with the version you want:

```sh
dotnet new install Ztrata.Templates@<version>
```

## Templates

| Command | App |
|---|---|
| `dotnet new empty -n MyApp` | A single route, and nothing else |
| `dotnet new pages -n MyApp` | [Inertia](https://inertiajs.com) pages in React and TypeScript, built with Vite |
| `dotnet new pages -n MyApp --auth` | React account pages with settings, passkeys, two-factor authentication, SQLite, and development email saved to `.ztrata/mail/` |
| `dotnet new pages -n MyApp --inertia vue --auth` | Vue account pages with the same authentication features |
| `dotnet new pages -n MyApp --inertia svelte --auth` | Svelte account pages with the same authentication features |

For pages in another framework, add `--inertia vue` or `--inertia svelte`. Apps with pages need [Node.js](https://nodejs.org) 22.12 or later.

## Pages template source layout

Under `content/pages/`, `frontends/shared/` holds assets and configuration used by all page starters. `frontends/{react,vue,svelte}/` holds each framework's base starter.

With `--auth`, the template also includes `auth/backend/` for the shared account routes, data model, migrations, and development mail settings. The matching folder under `auth/frontends/` supplies that framework's auth pages, components, entry point, and dependencies. Shared startup and project files live at the root of `content/pages/`.

See the [full documentation](https://github.com/ztrata/dotnet#readme).
