using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using SUPERMARKETS.Core.Interfaces;
using SUPERMARKETS.Core.Services;
using SUPERMARKETS.Infrastructure.Data;
using SUPERMARKETS.Api.Services;
using SUPERMARKETS.Api.Middleware;
using Serilog;
using Serilog.Events;

namespace SUPERMARKETS.Api
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            // ── Serilog konfiguracija ─────────────────────────────────────────
            // Logovi idu u dnevne fajlove, čuvaju se 10 dana pa se brišu automatski.
            // Loguje se samo ono što je bitno: greške i spori upiti.
            // Microsoft internals su prigušeni na Warning nivo.
            var logPath = Path.Combine(AppContext.BaseDirectory, "logs", "api-.log");
            Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
                .Enrich.FromLogContext()
                .WriteTo.File(
                    path: logPath,
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 10,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
                .CreateLogger();

            var builder = WebApplication.CreateBuilder(args);
            builder.Host.UseSerilog();

            // DbContext
            builder.Services.AddDbContext<SupermarketsContext>(options =>
                options.UseSqlServer(
                    builder.Configuration.GetConnectionString("DefaultConnection")));

            builder.Services.AddScoped<CuisineSeedService>();
            builder.Services.AddScoped<IngredientTaxonomyService>();

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("WebApp", policy => policy
                    .WithOrigins(
                        "https://napopustu.me",
                        "https://www.napopustu.me")
                    .AllowAnyMethod()
                    .AllowAnyHeader());
            });

            builder.Services.AddMemoryCache();
            builder.Services.AddHttpClient();

            // JWT servis
            builder.Services.AddScoped<IJwtService, JwtService>();

            // Email servis
            builder.Services.AddScoped<IEmailService, EmailService>();

            // JWT autentifikacija
            var jwtKey = builder.Configuration["Jwt:Key"]
                ?? throw new InvalidOperationException("Jwt:Key nije konfigurisan. Postavi environment varijablu.");
            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = builder.Configuration["Jwt:Issuer"],
                    ValidAudience = builder.Configuration["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtKey))
                };
            });


            builder.Services.AddAuthorization();

            // Dodaj nakon builder.Services.AddAuthorization();
            builder.Services.AddOutputCache(options =>
            {
                options.AddPolicy("products", b => b
                    .Expire(TimeSpan.FromMinutes(15))
                    .SetVaryByQuery("page", "pageSize", "categoryId", "sort", "minDiscount", "maxDiscount"));
                options.AddPolicy("search", b => b
                    .Expire(TimeSpan.FromMinutes(10))
                    .SetVaryByQuery("q", "sort", "page", "pageSize"));
                options.AddPolicy("discounts", b => b
                    .Expire(TimeSpan.FromMinutes(30))
                    .SetVaryByQuery("page", "pageSize"));
            });

            builder.Services.AddControllers();

            // Swagger sa JWT podr�kom
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(c =>
            {
                c.ResolveConflictingActions(apiDescriptions => apiDescriptions.First());
                c.DocInclusionPredicate((docName, apiDesc) =>
                {
                    try { var _ = apiDesc.ActionDescriptor; return true; }
                    catch { return false; }
                });
            });


            builder.Services.AddHostedService<DiscountUpdateService>();

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();
            app.UseCors("WebApp");
            app.UseAuthentication();
            app.UseAuthorization();
            app.UseOutputCache();
            app.UseMiddleware<RequestLoggingMiddleware>();

            app.MapControllers();

            // Auto-seed cuisine data on startup if DB is empty
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<SupermarketsContext>();
                if (!await db.Cuisines.AnyAsync())
                {
                    var seeder = scope.ServiceProvider.GetRequiredService<CuisineSeedService>();
                    var jsonFolder = System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.Windows)
                        ? @"C:\Projects\Supermarkets"
                        : "/var/www/cuisine-json";
                    if (Directory.Exists(jsonFolder) &&
                        Directory.GetFiles(jsonFolder, "montenegrin_cuisine_json*").Any())
                    {
                        Console.WriteLine("[STARTUP] Pokretanje seed-a kuhinja...");
                        await seeder.SeedAsync(jsonFolder);
                    }
                }
            }

            app.Run();
        }
    }
}