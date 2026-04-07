using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SUPERMARKETS.Admin.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminOnly : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
