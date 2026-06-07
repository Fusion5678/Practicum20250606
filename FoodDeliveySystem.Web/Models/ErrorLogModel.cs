namespace FoodDeliveySystem.Web.Models
{
    public class ErrorLogModel
    {
        public int ErrorId { get; set; }
        public string OrderId { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public DateTime ErrorTime { get; set; }
    }
}
