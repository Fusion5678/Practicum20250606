using System.Text.Json.Serialization;

namespace FoodDeliverySystens.Function.Models
{
    public class OrderModel
    {
        [JsonPropertyName("orderId")]
        public string OrderId { get; set; } = string.Empty;

        [JsonPropertyName("customerName")]
        public string CustomerName { get; set; } = string.Empty;

        [JsonPropertyName("restaurantName")]
        public string RestaurantName { get; set; } = string.Empty;

        [JsonPropertyName("foodItems")]
        public string FoodItems { get; set; } = string.Empty;

        [JsonPropertyName("orderAmount")]
        public decimal OrderAmount { get; set; }

        [JsonPropertyName("deliveryAddress")]
        public string DeliveryAddress { get; set; } = string.Empty;

        [JsonPropertyName("orderTime")]
        public DateTime OrderTime { get; set; }

        [JsonPropertyName("orderStatus")]
        public string OrderStatus { get; set; } = string.Empty;

        [JsonPropertyName("driverStatus")]
        public string DriverStatus { get; set; } = string.Empty;

        [JsonPropertyName("paymentStatus")]
        public string PaymentStatus { get; set; } = string.Empty;
    }
}
