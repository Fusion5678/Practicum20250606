using FoodDeliveySystem.Web.Models;
using FoodDeliveySystem.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace FoodDeliveySystem.Web.Controllers
{
    public class SimulatorController : Controller
    {
        private readonly OrderApiService _orderApiService;
        private readonly ILogger<SimulatorController> _logger;

        private static readonly string[] Restaurants =
        {
            "QuickBite Pizza", "Burger Hub", "Chicken Palace", "Sushi Express", "Veggie Bowl"
        };

        private static readonly string[] FoodMenuItems =
        {
            "Pizza, Coke", "Burger, Fries", "Chicken Wrap, Coke", "Sushi Box",
            "Salad Bowl", "Fries, Coke", "Pasta, Coke", "Pizza, Fries",
            "Burger, Coke", "Sushi Box, Coke"
        };

        private static readonly string[] Addresses =
        {
            "Rosebank, Johannesburg", "Sandton, Johannesburg", "Midrand, Johannesburg",
            "Randburg, Johannesburg", "Fourways, Johannesburg"
        };

        private static readonly string[] CustomerNames =
        {
            "John Smith", "Sarah Johnson", "Michael Brown", "Emily Davis", "David Wilson",
            "Lisa Taylor", "James Anderson", "Emma Thomas", "Chris Martin", "Sophie White",
            "Daniel Harris", "Olivia Clark", "Matthew Lewis", "Ava Hall", "Andrew Young"
        };

        private static readonly string[] PaymentStatuses = { "Paid", "Paid", "Paid", "Pending" };

        public SimulatorController(OrderApiService orderApiService, ILogger<SimulatorController> logger)
        {
            _orderApiService = orderApiService;
            _logger = logger;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Run([FromBody] SimulatorRequest request)
        {
            var startTime = DateTime.Now;
            var random = new Random();
            var orders = GenerateOrders(request.Count, request.SendInvalid, random);

            // Use a semaphore to cap concurrent HTTP calls to the Azure Function
            var semaphore = new SemaphoreSlim(20);
            var tasks = orders.Select(async order =>
            {
                await semaphore.WaitAsync();
                try
                {
                    return await _orderApiService.SendOrderAsync(order);
                }
                finally
                {
                    semaphore.Release();
                }
            });

            var results = await Task.WhenAll(tasks);
            var endTime = DateTime.Now;

            int successCount = results.Count(r => r.success);
            int failCount = results.Count(r => !r.success);

            // Collect sample messages from the first 10 results for display
            var messages = new List<string>();
            for (int i = 0; i < Math.Min(10, results.Length); i++)
            {
                var (success, msg) = results[i];
                var tag = success ? "[OK]" : "[FAIL]";
                var orderId = orders[i].OrderId;
                var truncated = msg.Length > 80 ? msg[..80] + "..." : msg;
                messages.Add($"{tag} {orderId}: {truncated}");
            }
            if (results.Length > 10)
                messages.Add($"... and {results.Length - 10} more orders processed.");

            _logger.LogInformation("Simulator: {Sent} sent, {Success} ok, {Fail} failed in {Seconds:F1}s",
                orders.Count, successCount, failCount, (endTime - startTime).TotalSeconds);

            return Json(new SimulatorResultViewModel
            {
                OrdersSent = orders.Count,
                SuccessfulOrders = successCount,
                FailedOrders = failCount,
                StartTime = startTime,
                EndTime = endTime,
                DurationSeconds = (endTime - startTime).TotalSeconds,
                Messages = messages
            });
        }

        private List<OrderModel> GenerateOrders(int count, bool sendInvalid, Random random)
        {
            var orders = new List<OrderModel>();

            if (sendInvalid)
            {
                // Intentionally bad orders to populate ErrorLogs
                long tick = DateTime.Now.Ticks;
                orders.Add(new OrderModel
                {
                    OrderId = $"INV{tick}",
                    CustomerName = "",              // required field missing
                    RestaurantName = "QuickBite Pizza",
                    FoodItems = "Pizza",
                    OrderAmount = 50,
                    DeliveryAddress = "Sandton, Johannesburg",
                    PaymentStatus = "Paid"
                });
                orders.Add(new OrderModel
                {
                    OrderId = $"INV{tick + 1}",
                    CustomerName = "Test User",
                    RestaurantName = "",            // required field missing
                    FoodItems = "Burger",
                    OrderAmount = 75,
                    DeliveryAddress = "Rosebank, Johannesburg",
                    PaymentStatus = "Paid"
                });
                orders.Add(new OrderModel
                {
                    OrderId = $"INV{tick + 2}",
                    CustomerName = "Test User",
                    RestaurantName = "Burger Hub",
                    FoodItems = "Fries",
                    OrderAmount = -10,              // invalid amount
                    DeliveryAddress = "Midrand, Johannesburg",
                    PaymentStatus = "Paid"
                });
                orders.Add(new OrderModel
                {
                    OrderId = $"INV{tick + 3}",
                    CustomerName = "Test User",
                    RestaurantName = "Sushi Express",
                    FoodItems = "Sushi Box",
                    OrderAmount = 0,                // zero amount, invalid
                    DeliveryAddress = "",           // required field missing
                    PaymentStatus = "Paid"
                });
                orders.Add(new OrderModel
                {
                    OrderId = "",                   // required field missing
                    CustomerName = "Test User",
                    RestaurantName = "Veggie Bowl",
                    FoodItems = "Salad Bowl",
                    OrderAmount = 60,
                    DeliveryAddress = "Fourways, Johannesburg",
                    PaymentStatus = ""              // required field missing
                });
                return orders;
            }

            for (int i = 0; i < count; i++)
            {
                orders.Add(new OrderModel
                {
                    OrderId = $"ORD{DateTime.Now.Ticks + i}",
                    CustomerName = CustomerNames[random.Next(CustomerNames.Length)],
                    RestaurantName = Restaurants[random.Next(Restaurants.Length)],
                    FoodItems = FoodMenuItems[random.Next(FoodMenuItems.Length)],
                    OrderAmount = Math.Round((decimal)(random.NextDouble() * 450 + 50), 2),
                    DeliveryAddress = Addresses[random.Next(Addresses.Length)],
                    OrderTime = DateTime.Now.AddMinutes(-random.Next(0, 480)),
                    PaymentStatus = PaymentStatuses[random.Next(PaymentStatuses.Length)]
                });
            }

            return orders;
        }
    }

    public class SimulatorRequest
    {
        public int Count { get; set; }
        public bool SendInvalid { get; set; }
    }
}
