using FoodDeliveySystem.Web.Models;
using FoodDeliveySystem.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace FoodDeliveySystem.Web.Controllers
{
    public class AnalyticsController : Controller
    {
        private readonly SqlService _sqlService;
        private readonly ILogger<AnalyticsController> _logger;

        public AnalyticsController(SqlService sqlService, ILogger<AnalyticsController> logger)
        {
            _sqlService = sqlService;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var data = await _sqlService.GetRestaurantAnalyticsAsync();
                return View(data);
            }
            catch (Exception ex)
            {
                _logger.LogError("Analytics load error: {Message}", ex.Message);
                ViewBag.Error = "Could not load analytics. Error: " + ex.Message;
                return View(new List<RestaurantAnalyticsViewModel>());
            }
        }
    }
}
