using CRM.Data;
using CRM.Models;

namespace CRM.Routes.Companies.Contacts;

public static class ContactById
{
    public static Contact Get(Company company, Contact contact) => contact;

    public static async Task<Contact> Put(
        Company company, Contact contact, ContactDetails body, ApplicationDbContext db, CancellationToken cancellationToken)
    {
        contact.Name = body.Name.Trim();
        contact.Email = body.Email;
        await contact.SaveAsync(db, cancellationToken);
        return contact;
    }

    public static async Task<IResult> Delete(Company company, Contact contact, ApplicationDbContext db, CancellationToken cancellationToken)
    {
        await contact.DeleteAsync(db, cancellationToken);
        return TypedResults.NoContent();
    }
}
