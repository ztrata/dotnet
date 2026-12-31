using CRM.Data;
using CRM.Models;

namespace CRM.Routes.Companies;

public static class CompanyById
{
    public static Company Get(Company company) => company;

    public static async Task<Company> Put(Company company, CompanyDetails body, ApplicationDbContext db, CancellationToken cancellationToken)
    {
        company.Name = body.Name.Trim();
        await company.SaveAsync(db, cancellationToken);
        return company;
    }

    public static async Task<IResult> Delete(Company company, ApplicationDbContext db, CancellationToken cancellationToken)
    {
        await company.DeleteAsync(db, cancellationToken);
        return TypedResults.NoContent();
    }
}
