# HRSystem starter solution

Professional ASP.NET Core MVC starter with Clean Architecture, SQL Server, EF Core, Identity, roles, dashboard, employee CRUD, leave entities, soft delete, audit fields, and optimistic concurrency.

## Requirements
- Visual Studio 2022 17.8+ with ASP.NET and web development workload
- .NET 8 SDK
- SQL Server or SQL Server Express

## Run
1. Open `HRSystem.sln`.
2. Edit `src/HRSystem.Web/appsettings.json` if your SQL Server is not the default local instance.
3. Set `HRSystem.Web` as startup project.
4. Open Package Manager Console, select `HRSystem.Infrastructure` as Default project, then run:
   `Add-Migration InitialCreate -StartupProject HRSystem.Web`
   `Update-Database -StartupProject HRSystem.Web`
5. Run the application.
6. Login with `admin@hrsystem.local` and `Admin@123456`, then change this development password before production deployment.

## CLI alternative
`dotnet ef migrations add InitialCreate --project src/HRSystem.Infrastructure --startup-project src/HRSystem.Web`
`dotnet ef database update --project src/HRSystem.Infrastructure --startup-project src/HRSystem.Web`
`dotnet run --project src/HRSystem.Web`

## Next production modules
Add permissions/claims, organization CRUD, employee documents, attendance, approval workflow, leave balances, payroll, reporting, localization, tests, and secure file storage. Payroll calculations and Egyptian tax/social-insurance rules must be versioned and verified before production.
