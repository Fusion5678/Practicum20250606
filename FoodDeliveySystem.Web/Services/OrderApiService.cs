using FoodDeliveySystem.Web.Models;
using System.Text;
using System.Text.Json;

namespace FoodDeliveySystem.Web.Services
{
    // Sends orders to the Azure Function IngestOrder HTTP Trigger
    public class OrderApiService
    {
        private readonly HttpClient _httpClient;
        private readonly string _functionUrl;

        public OrderApiService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _functionUrl = configuration["FunctionSettings:IngestOrderUrl"]
                ?? throw new InvalidOperationException("FunctionSettings:IngestOrderUrl is not configured.");
        }

        public async Task<(bool success, string message)> SendOrderAsync(OrderModel order)
        {
            // Build the JSON payload exactly matching what the Azure Function expects
            var payload = new
            {
                orderId = order.OrderId,
                customerName = order.CustomerName,
                restaurantName = order.RestaurantName,
                foodItems = order.FoodItems,
                orderAmount = order.OrderAmount,
                deliveryAddress = order.DeliveryAddress,
                orderTime = order.OrderTime == default ? DateTime.UtcNow : order.OrderTime,
                paymentStatus = order.PaymentStatus
            };

            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            try
            {
                var response = await _httpClient.PostAsync(_functionUrl, content);
                var responseBody = await response.Content.ReadAsStringAsync();
                return (response.IsSuccessStatusCode, responseBody);
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }
    }
}
