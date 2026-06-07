using FoodDeliverySystens.Function.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Text.Json;

namespace FoodDeliverySystens.Function
{
    public class IngestOrder
    {
        private readonly ILogger<IngestOrder> _logger;
        private readonly string _connectionString;

        public IngestOrder(ILogger<IngestOrder> logger, IConfiguration configuration)
        {
            _logger = logger;
            _connectionString = configuration["SqlConnectionString"]
                ?? throw new InvalidOperationException("SqlConnectionString is not configured.");
        }

        [Function("IngestOrder")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequestData req)
        {
            _logger.LogInformation("IngestOrder triggered at {Time}", DateTime.UtcNow);

            string body = await new StreamReader(req.Body).ReadToEndAsync();

            OrderModel? order;
            try
            {
                order = JsonSerializer.Deserialize<OrderModel>(body, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
            }
            catch (Exception ex)
            {
                _logger.LogError("JSON parse error: {Message}", ex.Message);
                await LogError(null, "Invalid JSON: " + ex.Message, body);
                return await BuildResponse(req, HttpStatusCode.BadRequest,
                    new { success = false, message = "Invalid JSON format" });
            }

            if (order == null)
            {
                await LogError(null, "Order body was null", body);
                return await BuildResponse(req, HttpStatusCode.BadRequest,
                    new { success = false, message = "Order body is null" });
            }

            var (isValid, validationError) = ValidateOrder(order);
            if (!isValid)
            {
                _logger.LogWarning("Validation failed for OrderID {ID}: {Error}", order.OrderId, validationError);
                await LogError(order.OrderId, validationError, body);
                return await BuildResponse(req, HttpStatusCode.BadRequest,
                    new { success = false, message = validationError, orderId = order.OrderId });
            }

            // Set default values as per requirements
            order.OrderStatus = "Received";
            order.DriverStatus = "Pending Assignment";
            if (order.OrderTime == default)
                order.OrderTime = DateTime.UtcNow;

            try
            {
                await StoreOrder(order);
                await StoreProcessedOrder(order.OrderId, "Processed", "Order received and stored successfully");
                await UpdateAnalytics(order.RestaurantName, order.OrderAmount);

                _logger.LogInformation("Order {ID} processed successfully", order.OrderId);
                return await BuildResponse(req, HttpStatusCode.OK, new
                {
                    success = true,
                    message = "Order processed successfully",
                    orderId = order.OrderId,
                    orderStatus = order.OrderStatus
                });
            }
            catch (Exception ex)
            {
                _logger.LogError("Error storing order {ID}: {Message}", order.OrderId, ex.Message);
                await LogError(order.OrderId, ex.Message, body);
                return await BuildResponse(req, HttpStatusCode.InternalServerError,
                    new { success = false, message = "Failed to store order", error = ex.Message });
            }
        }

        private (bool isValid, string errorMessage) ValidateOrder(OrderModel order)
        {
            if (string.IsNullOrWhiteSpace(order.OrderId))
                return (false, "OrderID is required");
            if (string.IsNullOrWhiteSpace(order.CustomerName))
                return (false, "CustomerName is required");
            if (string.IsNullOrWhiteSpace(order.RestaurantName))
                return (false, "RestaurantName is required");
            if (string.IsNullOrWhiteSpace(order.FoodItems))
                return (false, "FoodItems is required");
            if (order.OrderAmount <= 0)
                return (false, "OrderAmount must be greater than 0");
            if (string.IsNullOrWhiteSpace(order.DeliveryAddress))
                return (false, "DeliveryAddress is required");
            if (string.IsNullOrWhiteSpace(order.PaymentStatus))
                return (false, "PaymentStatus is required");
            return (true, string.Empty);
        }

        private async Task StoreOrder(OrderModel order)
        {
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            using var cmd = new SqlCommand(@"
                INSERT INTO Orders (OrderID, CustomerName, RestaurantName, FoodItems, OrderAmount,
                    DeliveryAddress, OrderTime, OrderStatus, DriverStatus, PaymentStatus)
                VALUES (@OrderID, @CustomerName, @RestaurantName, @FoodItems, @OrderAmount,
                    @DeliveryAddress, @OrderTime, @OrderStatus, @DriverStatus, @PaymentStatus)", conn);

            cmd.Parameters.AddWithValue("@OrderID", order.OrderId);
            cmd.Parameters.AddWithValue("@CustomerName", order.CustomerName);
            cmd.Parameters.AddWithValue("@RestaurantName", order.RestaurantName);
            cmd.Parameters.AddWithValue("@FoodItems", order.FoodItems);
            cmd.Parameters.AddWithValue("@OrderAmount", order.OrderAmount);
            cmd.Parameters.AddWithValue("@DeliveryAddress", order.DeliveryAddress);
            cmd.Parameters.AddWithValue("@OrderTime", order.OrderTime);
            cmd.Parameters.AddWithValue("@OrderStatus", order.OrderStatus);
            cmd.Parameters.AddWithValue("@DriverStatus", order.DriverStatus);
            cmd.Parameters.AddWithValue("@PaymentStatus", order.PaymentStatus);

            await cmd.ExecuteNonQueryAsync();
        }

        private async Task StoreProcessedOrder(string orderId, string status, string notes)
        {
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            using var cmd = new SqlCommand(@"
                INSERT INTO ProcessedOrders (OrderID, ProcessedStatus, ProcessingNotes)
                VALUES (@OrderID, @ProcessedStatus, @ProcessingNotes)", conn);

            cmd.Parameters.AddWithValue("@OrderID", orderId);
            cmd.Parameters.AddWithValue("@ProcessedStatus", status);
            cmd.Parameters.AddWithValue("@ProcessingNotes",
                notes.Length > 255 ? notes[..255] : notes);

            await cmd.ExecuteNonQueryAsync();
        }

        private async Task UpdateAnalytics(string restaurantName, decimal orderAmount)
        {
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            using var cmd = new SqlCommand(@"
                MERGE OrderAnalytics AS target
                USING (SELECT @RestaurantName AS RestaurantName) AS source
                    ON target.RestaurantName = source.RestaurantName
                WHEN MATCHED THEN
                    UPDATE SET
                        TotalOrders = TotalOrders + 1,
                        TotalRevenue = TotalRevenue + @OrderAmount,
                        LastUpdated = GETDATE()
                WHEN NOT MATCHED THEN
                    INSERT (RestaurantName, TotalOrders, TotalRevenue)
                    VALUES (@RestaurantName, 1, @OrderAmount);", conn);

            cmd.Parameters.AddWithValue("@RestaurantName", restaurantName);
            cmd.Parameters.AddWithValue("@OrderAmount", orderAmount);

            await cmd.ExecuteNonQueryAsync();
        }

        private async Task LogError(string? orderId, string errorMessage, string errorData)
        {
            try
            {
                using var conn = new SqlConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new SqlCommand(@"
                    INSERT INTO ErrorLogs (OrderID, ErrorMessage, ErrorData)
                    VALUES (@OrderID, @ErrorMessage, @ErrorData)", conn);

                cmd.Parameters.AddWithValue("@OrderID", (object?)orderId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@ErrorMessage",
                    errorMessage.Length > 255 ? errorMessage[..255] : errorMessage);
                cmd.Parameters.AddWithValue("@ErrorData", errorData);

                await cmd.ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError("Failed to write to ErrorLogs: {Message}", ex.Message);
            }
        }

        private static async Task<HttpResponseData> BuildResponse(
            HttpRequestData req, HttpStatusCode statusCode, object body)
        {
            var response = req.CreateResponse(statusCode);
            response.Headers.Add("Content-Type", "application/json");
            await response.WriteStringAsync(JsonSerializer.Serialize(body));
            return response;
        }
    }
}
