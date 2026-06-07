using FoodDeliveySystem.Web.Models;
using Microsoft.Data.SqlClient;

namespace FoodDeliveySystem.Web.Services
{
    // Handles all database read operations for the web application
    public class SqlService
    {
        private readonly string _connectionString;

        public SqlService(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("DefaultConnection string is not configured.");
        }

        public async Task<DashboardViewModel> GetDashboardDataAsync()
        {
            var vm = new DashboardViewModel();

            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();

            using (var cmd = new SqlCommand("SELECT COUNT(*) FROM Orders", conn))
                vm.TotalOrders = Convert.ToInt32(await cmd.ExecuteScalarAsync());

            using (var cmd = new SqlCommand("SELECT ISNULL(SUM(OrderAmount), 0) FROM Orders", conn))
                vm.TotalRevenue = Convert.ToDecimal(await cmd.ExecuteScalarAsync());

            using (var cmd = new SqlCommand("SELECT COUNT(*) FROM ErrorLogs", conn))
                vm.FailedOrders = Convert.ToInt32(await cmd.ExecuteScalarAsync());

            using (var cmd = new SqlCommand("SELECT ISNULL(AVG(OrderAmount), 0) FROM Orders", conn))
                vm.AverageOrderValue = Convert.ToDecimal(await cmd.ExecuteScalarAsync());

            using (var cmd = new SqlCommand(@"
                SELECT TOP 1 RestaurantName, COUNT(*) AS TotalOrders
                FROM Orders
                GROUP BY RestaurantName
                ORDER BY TotalOrders DESC", conn))
            using (var reader = await cmd.ExecuteReaderAsync())
            {
                if (await reader.ReadAsync())
                {
                    vm.MostPopularRestaurant = reader.GetString(0);
                    vm.MostPopularRestaurantOrders = reader.GetInt32(1);
                }
            }

            using (var cmd = new SqlCommand(@"
                SELECT TOP 10 OrderID, CustomerName, RestaurantName, FoodItems, OrderAmount,
                    DeliveryAddress, OrderTime, OrderStatus, DriverStatus, PaymentStatus
                FROM Orders
                ORDER BY OrderTime DESC", conn))
            using (var reader = await cmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                    vm.RecentOrders.Add(MapOrder(reader));
            }

            return vm;
        }

        public async Task<List<OrderModel>> GetAllOrdersAsync()
        {
            var orders = new List<OrderModel>();
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();

            using var cmd = new SqlCommand(@"
                SELECT OrderID, CustomerName, RestaurantName, FoodItems, OrderAmount,
                    DeliveryAddress, OrderTime, OrderStatus, DriverStatus, PaymentStatus
                FROM Orders
                ORDER BY OrderTime DESC", conn);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                orders.Add(MapOrder(reader));

            return orders;
        }

        public async Task<List<RestaurantAnalyticsViewModel>> GetRestaurantAnalyticsAsync()
        {
            var list = new List<RestaurantAnalyticsViewModel>();
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();

            using var cmd = new SqlCommand(@"
                SELECT RestaurantName, COUNT(*) AS TotalOrders, ISNULL(SUM(OrderAmount), 0) AS TotalRevenue
                FROM Orders
                GROUP BY RestaurantName
                ORDER BY TotalRevenue DESC", conn);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new RestaurantAnalyticsViewModel
                {
                    RestaurantName = reader.GetString(0),
                    TotalOrders = reader.GetInt32(1),
                    TotalRevenue = reader.GetDecimal(2)
                });
            }
            return list;
        }

        public async Task<List<ErrorLogModel>> GetErrorLogsAsync()
        {
            var list = new List<ErrorLogModel>();
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();

            using var cmd = new SqlCommand(@"
                SELECT ErrorID, ISNULL(OrderID, ''), ErrorMessage, ErrorTime
                FROM ErrorLogs
                ORDER BY ErrorTime DESC", conn);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new ErrorLogModel
                {
                    ErrorId = reader.GetInt32(0),
                    OrderId = reader.GetString(1),
                    ErrorMessage = reader.GetString(2),
                    ErrorTime = reader.GetDateTime(3)
                });
            }
            return list;
        }

        private static OrderModel MapOrder(SqlDataReader reader)
        {
            return new OrderModel
            {
                OrderId = reader.GetString(0),
                CustomerName = reader.GetString(1),
                RestaurantName = reader.GetString(2),
                FoodItems = reader.GetString(3),
                OrderAmount = reader.GetDecimal(4),
                DeliveryAddress = reader.GetString(5),
                OrderTime = reader.GetDateTime(6),
                OrderStatus = reader.GetString(7),
                DriverStatus = reader.GetString(8),
                PaymentStatus = reader.GetString(9)
            };
        }
    }
}
