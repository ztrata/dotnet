# HRM

HRM is an employee directory built from `ztrata new HRM --inertia --auth`. The sample uses the packages from this repository and keeps the generated React account pages for registration, sign-in, profile settings, email confirmation, and password reset.

From the repository root, run these commands with Node.js 22.12 or later:

```sh
cd samples/HRM
npm install
dotnet watch
```

1. Open `http://localhost:5081` and register an account.
2. Find the confirmation email in `.ztrata/mail/` and open its link. Select **Confirm email**.
3. Open **Employee directory** and add an employee with a name, department, and work email.

Each confirmed account has its own directory. HRM saves employees and accounts in `app.db` and applies the SQLite migrations at startup in development. Use fictional employee details when trying the sample.
