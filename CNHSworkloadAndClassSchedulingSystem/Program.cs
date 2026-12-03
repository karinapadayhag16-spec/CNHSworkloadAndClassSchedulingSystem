
using CNHSworkloadAndClassSchedulingSystem.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Authorization;

namespace CNHSworkloadAndClassSchedulingSystem
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add MVC with global authorization policy.
            builder.Services.AddControllersWithViews(options =>
            {
                options.Filters.Add(new AuthorizeFilter(
                    new AuthorizationPolicyBuilder()
                        .RequireRole("Admin", "MasterTeachers")
                        .Build()));
            });

            // Database Connection
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(
                    builder.Configuration.GetConnectionString("DefaultConnection")));

            // ASP.NET Core Identity
            builder.Services.AddIdentity<
                Models.Domain.ApplicationUser,
                IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddDefaultTokenProviders();

            // REMEMBER ME COOKIE CONFIGURATION
            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.Cookie.Name = "CNHS.Auth";

                options.LoginPath = "/Account/LogIn";
                options.LogoutPath = "/Account/Logout";

                // Persistent login duration when Remember Me is checked.
                options.ExpireTimeSpan = TimeSpan.FromDays(14);

                // Renew the cookie while the user is active.
                options.SlidingExpiration = true;
            });

            builder.Services.AddRazorPages();

            var app = builder.Build();

            // Apply pending EF Core migrations.
            using (var scope = app.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                await dbContext.Database.MigrateAsync();
            }

            // Initialize database and Identity.
            await DbInitializer.InitializeAsync(app.Services);

            // HTTP Request Pipeline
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
                pattern: "{controller=Account}/{action=LogIn}/{id?}")
                .WithStaticAssets();

            app.MapRazorPages();

            app.Run();
        }
    }
}
