using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using SUPERMARKETS.Admin.Data;
using SUPERMARKETS.Admin.Models;
using System;
using System.Linq;

namespace SUPERMARKETS.Admin.LOGGING
{
    public static class ActionLogger
    {
        public static void LogAction(IServiceProvider serviceProvider, string username, string actionType, string controller, string action, string description, int ProductId, int PriceId, int PhotoId, int CategoryId, int InvoiceId)
        {
            // Create a scoped service to access the DbContext and HttpContext
            using (var scope = serviceProvider.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<SupermarketsContext>();
                var httpContextAccessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();

                var httpContext = httpContextAccessor.HttpContext;
                var ipAddress = httpContext?.Connection?.RemoteIpAddress?.ToString() ?? "Unknown";
                var userAgent = httpContext?.Request?.Headers["User-Agent"].ToString() ?? "Unknown";

                var log = new ActionLog
                {
                    LoginUsername = username,
                    ActionTime = DateTime.UtcNow,
                    ActionType = actionType,
                    ActionDescription = description,
                    IpAddress = ipAddress,
                    UserAgent = userAgent,
                    IsAdmin = httpContext?.User?.IsInRole("Admin") ?? false,
                    RequestUrl = httpContext?.Request?.Path.ToString(),
                    ReferrerUrl = httpContext?.Request?.Headers["Referer"].ToString(),
                    ExecutionDurationMs = null, // This can be set later if needed
                    // You can add more details to the log if needed in AdditionaData
                    AdditionalData = "Controller: " + controller  + "Action: " + action,
                    ProductId = ProductId, // Set this if you have a product ID
                    PriceId = PriceId, // Set this if you have a price ID
                    PhotoId = PhotoId, // Set this if you have a photo ID
                    CategoryId = CategoryId, // Set this if you have a category ID
                    InvoiceId = InvoiceId // Set this if you have an invoice ID
                };

                context.ActionLogs.Add(log);
                context.SaveChanges();
            }
        }
    }
}
