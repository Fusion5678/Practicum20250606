using FoodDeliveySystem.Web.Models;
using FoodDeliveySystem.Web.Services;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace FoodDeliveySystem.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly SqlService _sqlService;
        private readonly ILogger<HomeController> _logger;

        public HomeController(SqlService sqlService, ILogger<HomeController> logger)
        {
            _sqlService = sqlService;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var vm = await _sqlService.GetDashboardDataAsync();
                return View(vm);
            }
            catch (Exception ex)
            {
                _logger.LogError("Dashboard load error: {Message}", ex.Message);
                ViewBag.Error = "Could not load dashboard data. Verify the database connection string in appsettings.json. Error: " + ex.Message;
                return View(new DashboardViewModel());
            }
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
