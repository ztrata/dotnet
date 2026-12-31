using System.ComponentModel.DataAnnotations;
using CRM.Data;
using CRM.Models;
using Microsoft.EntityFrameworkCore;

namespace CRM.Routes.Companies.Contacts;

public sealed record ContactDetails(
    [Required, MaxLength(120)] string Name,
    [Required, EmailAddress, MaxLength(256)] string Email);

public static class ContactsIndex
{
    public static Task<List<Contact>> Get(Company company, ApplicationDbContext db, CancellationToken cancellationToken) =>
        Contact.Query(db).Where(contact => contact.CompanyId == company.Id).OrderBy(contact => contact.Id).ToListAsync(cancellationToken);

    public static async Task<IResult> Post(Company company, ContactDetails body, ApplicationDbContext db, CancellationToken cancellationToken)
    {
        var contact = new Contact { CompanyId = company.Id, Name = body.Name.Trim(), Email = body.Email };
        await contact.SaveAsync(db, cancellationToken);
        return TypedResults.Created($"/companies/{company.Id}/contacts/{contact.Id}", contact);
    }
}
