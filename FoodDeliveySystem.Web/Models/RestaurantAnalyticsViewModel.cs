namespace FoodDeliveySystem.Web.Models
{
    public class RestaurantAnalyticsViewModel
    {
        public string RestaurantName { get; set; } = string.Empty;
        public int TotalOrders { get; set; }
        public decimal TotalRevenue { get; set; }
    }
}
