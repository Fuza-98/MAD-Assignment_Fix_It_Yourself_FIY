namespace FIY.Models
{
    public class GuideStep
    {
        public int StepNumber { get; set; }
        public string Description { get; set; }

        // Firebase Storage download URL — persisted in Realtime DB
        public string ImageUrl { get; set; }
    }
}