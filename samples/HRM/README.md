# HRM

HRM is an account management sample built with Ztrata and Inertia.ea

From the repository root, run these commands with Node.js 22.12 or later:

```sh
cd samples/HRM
npm install
dotnet watch
```

1. Open `http://localhost:5081` and register an account.
2. Find the confirmation email in `.ztrata/mail/` and open its link. Select **Confirm email**.
3. Open your profile to update your name or email address.

To try passkeys, open **Password and passkeys** on the profile page and select **Add passkey**. Then log out and choose **Sign in with a passkey**. Browsers allow passkeys on `localhost` without HTTPS. If you signed in more than 15 minutes ago, HRM asks for your password or a passkey before it shows these settings.

HRM saves accounts, passkeys, and two-factor enrollments in `app.db` and applies the SQLite migrations at startup in development. The `RemoveEmployeeDirectory` migration drops the former `Employees` table and its records.

Open **Settings → Security** to enroll an authenticator app and save recovery codes. After enrollment, password sign-in prompts for an authenticator code or a single-use recovery code. Passkeys remain an alternative sign-in method. Persist the app's ASP.NET Core Data Protection key ring across deployments so it can read existing authenticator keys and recovery codes.
