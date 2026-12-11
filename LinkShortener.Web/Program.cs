
using LinkShortener.Web.Data;
using LinkShortener.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpClient<ISafeBrowsingService, GoogleSafeBrowsingService>();

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        var logger = context.RequestServices
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("RateLimiting");
        var endpoint = context.GetEndpoint();
        var action = endpoint?.Metadata
            .GetMetadata<ControllerActionDescriptor>();
        var ipAddress =
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        logger.LogInformation(
            "Rate limit tanýlama: Method={Method}, Path={Path}, EndpointNull={EndpointNull}, " +
            "DescriptorFound={DescriptorFound}, Controller={Controller}, Action={Action}, " +
            "RemoteIp={RemoteIp}",
            context.Request.Method,
            context.Request.Path,
            endpoint is null,
            action is not null,
            action?.ControllerName ?? "-",
            action?.ActionName ?? "-",
            ipAddress);

        if (context.Request.Method == HttpMethods.Post &&
            action?.ControllerName == "Home" &&
            action.ActionName == "Shorten")
        {
            logger.LogInformation(
                "Rate limit tanýlama: sýnýrlama dalý seçildi. Controller={Controller}, Action={Action}, RemoteIp={RemoteIp}",
                action.ControllerName,
                action.ActionName,
                ipAddress);

            return RateLimitPartition.GetFixedWindowLimiter(
                ipAddress,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
        }

        logger.LogInformation(
            "Rate limit tanýlama: GetNoLimiter dalý seçildi. Controller={Controller}, Action={Action}, RemoteIp={RemoteIp}",
            action?.ControllerName ?? "-",
            action?.ActionName ?? "-",
            ipAddress);

        return RateLimitPartition.GetNoLimiter("excluded");
    });

    options.OnRejected = (context, _) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        return ValueTask.CompletedTask;
    };
});

builder.Services.AddDbContext<LinkShortenerDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

 builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 8;
})
.AddEntityFrameworkStores<LinkShortenerDbContext>()
.AddDefaultTokenProviders();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var userManager = scope.ServiceProvider
        .GetRequiredService<UserManager<IdentityUser>>();
    var roleManager = scope.ServiceProvider
    .GetRequiredService<RoleManager<IdentityRole>>();

    string username = builder.Configuration["AdminAccount:Username"]!;
    string password = builder.Configuration["AdminAccount:Password"]!;

    

    // Admin rolü yoksa oluþtur.
    if (!await roleManager.RoleExistsAsync("Admin"))
    {
        var roleResult = await roleManager.CreateAsync(
            new IdentityRole("Admin"));

        if (!roleResult.Succeeded)
        {
            throw new Exception(
                string.Join(", ", roleResult.Errors.Select(e => e.Description)));
        }
    }

    // Yönetici kullanýcýsýný bul.
    var admin = await userManager.FindByNameAsync(username);

    // Kullanýcý yoksa oluþtur.
    if (admin == null)
    {
        admin = new IdentityUser
        {
            UserName = username,
            Email = "admin@linkshortener.local",
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(admin, password);

        if (!result.Succeeded)
        {
            throw new Exception(
                string.Join(", ", result.Errors.Select(e => e.Description)));
        }
    }

    // Kullanýcý Admin rolünde deðilse rolü ata.
    if (!await userManager.IsInRoleAsync(admin, "Admin"))
    {
        var roleResult = await userManager.AddToRoleAsync(admin, "Admin");

        if (!roleResult.Succeeded)
        {
            throw new Exception(
                string.Join(", ", roleResult.Errors.Select(e => e.Description)));
        }
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();

app.UseAuthorization();



// Kýsa baðlantý rotasý
app.MapControllerRoute(
    name: "shortUrl",
    pattern: "{code:length(7)}",
    defaults: new { controller = "Home", action = "RedirectToOriginal" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
