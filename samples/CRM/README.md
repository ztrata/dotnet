# CRM

Use this sample to track companies and the people you work with at each company. It runs locally as a JSON API with SQLite.

From the repository root, run:

```sh
dotnet run --project samples/CRM --framework net10.0
```

The app listens at `http://localhost:5000` and applies its initial migration to `samples/CRM/crm.db` on development startup.

Create a company and copy the URL from the response's `Location` header:

```sh
curl -i http://localhost:5000/companies \
  -H 'Content-Type: application/json' \
  -d '{"name":"Northwind Traders"}'
```

Use the company ID in that URL to add a contact. This example uses company ID `1`.

```sh
curl -i http://localhost:5000/companies/1/contacts \
  -H 'Content-Type: application/json' \
  -d '{"name":"Ada Lovelace","email":"ada@northwind.example"}'

curl http://localhost:5000/companies/1/contacts
```

| Endpoint | Methods |
|---|---|
| `/companies` | `GET`, `POST` |
| `/companies/{company}` | `GET`, `PUT`, `DELETE` |
| `/companies/{company}/contacts` | `GET`, `POST` |
| `/companies/{company}/contacts/{contact}` | `GET`, `PUT`, `DELETE` |

`PUT` accepts the same fields as `POST`. A contact belongs to one company. Looking up a contact under a different company returns `404`. Deletion hides records through Ztrata's soft-delete support.
