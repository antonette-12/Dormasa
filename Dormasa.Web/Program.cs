using System.Security.Claims;
using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IVerificationService, VerificationService>();
builder.Services.AddScoped<IAccommodationService, AccommodationService>();
builder.Services.AddScoped<IMessagingService, MessagingService>();
builder.Services.AddScoped<ILandlordService, LandlordService>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<ISettingsService, SettingsService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IViewingService, ViewingService>();
builder.Services.AddScoped<IEmailVerificationService, EmailVerificationService>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Home/Index";
        options.Events = new CookieAuthenticationEvents
        {
            OnValidatePrincipal = async context =>
            {
                string? idClaim = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!int.TryParse(idClaim, out int userId))
                {
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
                AppUser? liveUser = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);

                if (liveUser == null || liveUser.AccountStatus != "Active")
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    return;
                }

                string currentVerified = context.Principal?.FindFirstValue("IsIdVerified") ?? string.Empty;
                string currentPhoto = context.Principal?.FindFirstValue("ProfilePhotoUrl") ?? string.Empty;
                string currentName = context.Principal?.FindFirstValue(ClaimTypes.Name) ?? string.Empty;

                string expectedVerified = liveUser.IsIdVerified.ToString();
                string expectedPhoto = liveUser.ProfilePhotoUrl ?? string.Empty;

                if (currentVerified != expectedVerified ||
                    currentPhoto != expectedPhoto ||
                    currentName != liveUser.FullName)
                {
                    var updatedClaims = new List<Claim>
                    {
                        new Claim(ClaimTypes.NameIdentifier, liveUser.Id.ToString()),
                        new Claim(ClaimTypes.Name, liveUser.FullName),
                        new Claim(ClaimTypes.Email, liveUser.Email),
                        new Claim(ClaimTypes.Role, liveUser.Role),
                        new Claim("IsIdVerified", expectedVerified),
                        new Claim("ProfilePhotoUrl", expectedPhoto)
                    };

                    var identity = new ClaimsIdentity(updatedClaims, CookieAuthenticationDefaults.AuthenticationScheme);
                    context.ReplacePrincipal(new ClaimsPrincipal(identity));
                    context.ShouldRenew = true;
                }
            }
        };
    });

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
    await DbInitializer.SeedAsync(db, authService);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}")
    .WithStaticAssets();

app.Run();