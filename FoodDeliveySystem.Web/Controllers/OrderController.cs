using FoodDeliveySystem.Web.Models;
using FoodDeliveySystem.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace FoodDeliveySystem.Web.Controllers
{
    public class OrderController : Controller
    {
        private readonly SqlService _sqlService;
        private readonly OrderApiService _orderApiService;
        private readonly ILogger<OrderController> _logger;

        public OrderController(SqlService sqlService, OrderApiService orderApiService, ILogger<OrderController> logger)
        {
            _sqlService = sqlService;
            _orderApiService = orderApiService;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Submit()
        {
            // Pre-populate with a generated OrderID and defaults
            return View(new OrderModel
            {
                OrderId = "ORD" + DateTime.Now.ToString("yyyyMMddHHmmss"),
                OrderTime = DateTime.Now,
                PaymentStatus = "Paid"
            });
        }

        [HttpPost]
        public async Task<IActionResult> Submit(OrderModel order)
        {
            if (string.IsNullOrWhiteSpace(order.OrderId))
                order.OrderId = "ORD" + DateTime.Now.ToString("yyyyMMddHHmmss");

            order.OrderTime = DateTime.Now;

            var (success, message) = await _orderApiService.SendOrderAsync(order);

            ViewBag.Success = success;
            ViewBag.Message = success
                ? "Order submitted successfully. The Azure Function processed and stored it."
                : "Failed to submit order: " + message;

            if (success)
            {
                // Return a fresh form after success
                return View(new OrderModel
                {
                    OrderId = "ORD" + DateTime.Now.ToString("yyyyMMddHHmmss"),
                    OrderTime = DateTime.Now,
                    PaymentStatus = "Paid"
                });
            }

            return View(order);
        }

        public async Task<IActionResult> Processed()
        {
            try
            {
                var orders = await _sqlService.GetAllOrdersAsync();
                return View(orders);
            }
            catch (Exception ex)
            {
                _logger.LogError("Processed orders load error: {Message}", ex.Message);
                ViewBag.Error = "Could not load orders. Error: " + ex.Message;
                return View(new List<OrderModel>());
            }
        }
    }
}
