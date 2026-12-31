using System.ComponentModel.DataAnnotations;
using CRM.Data;
using CRM.Models;
using Microsoft.EntityFrameworkCore;

namespace CRM.Routes.Companies;

public sealed record CompanyDetails([Required, MaxLength(120)] string Name);

public static class CompaniesIndex
{
    public static Task<List<Company>> Get(ApplicationDbContext db, CancellationToken cancellationToken) =>
        Company.Query(db).OrderBy(company => company.Id).ToListAsync(cancellationToken);

    public static async Task<IResult> Post(CompanyDetails body, ApplicationDbContext db, CancellationToken cancellationToken)
    {
        var company = new Company { Name = body.Name.Trim() };
        await company.SaveAsync(db, cancellationToken);
        return TypedResults.Created($"/companies/{company.Id}", company);
    }
}
