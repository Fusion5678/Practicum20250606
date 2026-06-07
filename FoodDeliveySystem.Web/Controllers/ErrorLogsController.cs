using FoodDeliveySystem.Web.Models;
using FoodDeliveySystem.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace FoodDeliveySystem.Web.Controllers
{
    public class ErrorLogsController : Controller
    {
        private readonly SqlService _sqlService;
        private readonly ILogger<ErrorLogsController> _logger;

        public ErrorLogsController(SqlService sqlService, ILogger<ErrorLogsController> logger)
        {
            _sqlService = sqlService;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var logs = await _sqlService.GetErrorLogsAsync();
                return View(logs);
            }
            catch (Exception ex)
            {
                _logger.LogError("Error logs load error: {Message}", ex.Message);
                ViewBag.Error = "Could not load error logs. Error: " + ex.Message;
                return View(new List<ErrorLogModel>());
            }
        }
    }
}
