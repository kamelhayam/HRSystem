using HRSystem.Application.Interfaces;
using HRSystem.Infrastructure.Data;
using HRSystem.Infrastructure.Identity;
using HRSystem.Infrastructure.Services;
using HRSystem.Web.Authorization;
using HRSystem.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
var builder = WebApplication.CreateBuilder(args);

// =====================================================
// CONNECTION STRINGS
// =====================================================

var identityConnection =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "DefaultConnection is missing.");

var hrConnection =
    builder.Configuration.GetConnectionString("HRConnection")
    ?? throw new InvalidOperationException(
        "HRConnection is missing.");

// =====================================================
// APPLICATION / IDENTITY DATABASE
// =====================================================

builder.Services.AddDbContext<ApplicationDbContext>(
    options =>
    {
        options.UseSqlServer(identityConnection);
    });

// =====================================================
// EXISTING ARADOSITE HR DATABASE
// =====================================================

builder.Services.AddDbContext<AradositeDbContext>(
    options =>
    {
        options.UseSqlServer(hrConnection);
    });

// =====================================================
// IDENTITY
// =====================================================

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(
        options =>
        {
            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireUppercase = true;
            options.User.RequireUniqueEmail = true;
        })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// =====================================================
// COOKIE
// =====================================================

builder.Services.ConfigureApplicationCookie(
    options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
    });

// =====================================================
// MVC
// =====================================================

builder.Services.AddControllersWithViews();

// =====================================================
// SERVICES
// =====================================================

builder.Services.AddScoped<IEmployeeService, EmployeeService>();




builder.Services.AddSingleton<
    IAuthorizationPolicyProvider,
    PermissionPolicyProvider>();
builder.Services.AddScoped<
    IAppEmailSender,
    SmtpEmailSender>();
builder.Services.Configure<
    DataProtectionTokenProviderOptions>(
    options =>
    {
        options.TokenLifespan =
            TimeSpan.FromHours(2);
    });
builder.Services.AddScoped<
    IAuthorizationHandler,
    PermissionAuthorizationHandler>();
// =====================================================
// BUILD
// =====================================================

var app = builder.Build();

// =====================================================
// ERROR HANDLING
// =====================================================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// =====================================================
// MIDDLEWARE
// =====================================================

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// =====================================================
// ROUTING
// =====================================================
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");




//app.MapControllerRoute(
//    name: "default",
//    pattern: "{controller=Home}/{action=Index}/{id?}");
// =====================================================
// SEED IDENTITY
// TEMPORARILY DISABLED WHILE TESTING DATABASE
// =====================================================
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<ApplicationDbContext>();

    var userManager = scope.ServiceProvider
        .GetRequiredService<UserManager<ApplicationUser>>();

    var roleManager = scope.ServiceProvider
        .GetRequiredService<RoleManager<IdentityRole>>();

    await DbSeeder.SeedAsync(
        db,
        userManager,
        roleManager);
}

// using (var scope = app.Services.CreateScope())
// {
//     var db =
//         scope.ServiceProvider
//             .GetRequiredService<ApplicationDbContext>();
//
//     var userManager =
//         scope.ServiceProvider
//             .GetRequiredService<UserManager<ApplicationUser>>();
//
//     var roleManager =
//         scope.ServiceProvider
//             .GetRequiredService<RoleManager<IdentityRole>>();
//
//     await DbSeeder.SeedAsync(
//         db,
//         userManager,
//         roleManager);
// }

app.Run();