namespace FoodDeliveySystem.Web.Models
{
    public class SimulatorResultViewModel
    {
        public int OrdersSent { get; set; }
        public int SuccessfulOrders { get; set; }
        public int FailedOrders { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public double DurationSeconds { get; set; }
        public List<string> Messages { get; set; } = new();
    }
}
