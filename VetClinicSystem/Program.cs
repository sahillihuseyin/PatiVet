using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.AspNetCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Security;
using VetClinicSystem.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. Database (SQL Server + EF Core Code First)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// 2. ASP.NET Core Identity with Role Support
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // Assignment requires admin password "sau", so allow short passwords
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredLength = 3;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// 3. Authentication (Identity Cookie + Personal Bearer Token for MCP & REST API)
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpBearerAuthenticationHandler>(
        McpBearerAuthenticationHandler.SchemeName, _ => { });

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Events.OnRedirectToLogin = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api") || ctx.Request.Path.StartsWithSegments("/mcp"))
        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }
        ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api") || ctx.Request.Path.StartsWithSegments("/mcp"))
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
        ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ApiOrMcpAuth", policy =>
    {
        policy.AddAuthenticationSchemes(IdentityConstants.ApplicationScheme, McpBearerAuthenticationHandler.SchemeName);
        policy.RequireAuthenticatedUser();
    });
});

// 4. Shared Business Service Layer (used by MVC, REST API, and MCP tools!)
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IMcpTokenService, McpTokenService>();
builder.Services.AddScoped<IClinicManagementService, ClinicManagementService>();
builder.Services.AddScoped<IVeterinarianManagementService, VeterinarianManagementService>();
builder.Services.AddScoped<IPetAndVaccinationService, PetAndVaccinationService>();
builder.Services.AddScoped<IAppointmentManagementService, AppointmentManagementService>();
builder.Services.AddScoped<IReportService, ReportService>();

// 5. MCP (Model Context Protocol) Server via Official C# SDK
builder.Services.AddMcpServer(options =>
    {
        options.ServerInfo = new()
        {
            Name = "PatiVet MCP Server",
            Version = "1.0.0"
        };
    })
    .WithHttpTransport(options =>
    {
        options.SessionMode = HttpServerSessionMode.StatefulForInitializeClients;
    })
    .WithToolsFromAssembly();

// 6. MVC Controllers & Views
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Seed Roles, Admin Account & Sample Clinic Data on Startup
await SeedData.InitializeAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();

// HTML5 <input type="number"> always uses '.' as decimal separator; configure tr-TR with '.' decimal separator
var trCulture = new CultureInfo("tr-TR");
trCulture.NumberFormat.NumberDecimalSeparator = ".";
trCulture.NumberFormat.NumberGroupSeparator = ",";
trCulture.NumberFormat.CurrencyDecimalSeparator = ".";
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(trCulture),
    SupportedCultures = [trCulture],
    SupportedUICultures = [trCulture]
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// Map Protected MCP Endpoint (/mcp)
app.MapMcp("/mcp").RequireAuthorization("ApiOrMcpAuth");

// Map REST API & MVC Routes
app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
