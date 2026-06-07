namespace FoodDeliveySystem.Web.Models
{
    public class DashboardViewModel
    {
        public int TotalOrders { get; set; }
        public decimal TotalRevenue { get; set; }
        public int FailedOrders { get; set; }
        public decimal AverageOrderValue { get; set; }
        public string MostPopularRestaurant { get; set; } = string.Empty;
        public int MostPopularRestaurantOrders { get; set; }
        public List<OrderModel> RecentOrders { get; set; } = new();
    }
}
