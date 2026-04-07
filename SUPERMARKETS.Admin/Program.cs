using System;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using SUPERMARKETS.Admin.Data;
using SUPERMARKETS.Admin.Models;
using SUPERMARKETS.Admin.Services;

namespace SUPERMARKETS.Admin
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllersWithViews();



            builder.Services.AddHttpContextAccessor();

            builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

            builder.Services.AddAuthorization();

            builder.Services.AddDbContext<SupermarketsContext>(options =>
       options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

            builder.Services.AddScoped<ProductService>(); ////servis pretraga po imenu, sa LevenshteinDistance,...


            builder.Services.AddHttpClient();
            builder.Services.AddScoped<AiEnrichmentService>();


            var app = builder.Build();



            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<SupermarketsContext>();

                var roles = new[] { "Admin", "Manager", "User" };
                foreach (var roleName in roles)
                {
                    if (!db.Roles.Any(r => r.Name == roleName))
                    {
                        db.Roles.Add(new Role { Name = roleName, Status = true });
                    }
                }
                db.SaveChanges();
            }

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=DashBoard}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.Run();
        }
    }
}
