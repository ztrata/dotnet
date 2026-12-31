using System.ComponentModel.DataAnnotations;
using HRM.Data;
using Microsoft.EntityFrameworkCore;
using Ztrata.Authentication;
using Ztrata.Inertia;

namespace HRM.Routes;

[RequireConfirmedEmail]
public static class Employees
{
    public static async Task<InertiaResult> Get([CurrentUser] User user, AppDb db, CancellationToken cancellationToken)
    {
        var employees = await db.Employees
            .Where(employee => employee.OwnerId == user.Id)
            .OrderBy(employee => employee.Name)
            .ThenBy(employee => employee.Id)
            .Select(employee => new { employee.Id, employee.Name, employee.Department, employee.WorkEmail })
            .ToListAsync(cancellationToken);

        return Inertia.Render("employees", new { Employees = employees });
    }

    public static async Task<IResult> Post(EmployeeDetails body, [CurrentUser] User user, AppDb db, CancellationToken cancellationToken)
    {
        var employee = new Employee
        {
            OwnerId = user.Id,
            Name = body.Name.Trim(),
            Department = body.Department.Trim(),
            WorkEmail = body.WorkEmail,
        };

        await employee.SaveAsync(db, cancellationToken);
        return TypedResults.Redirect("/employees");
    }

    public sealed record EmployeeDetails(
        [Required, MaxLength(120)] string Name,
        [Required, MaxLength(120)] string Department,
        [Required, EmailAddress, MaxLength(256)] string WorkEmail);
}
