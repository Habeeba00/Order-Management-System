namespace Order_Management_System.Services
{
    public class DiscountService:IDiscountService
    {
        public decimal CalculateDiscountPercentage(decimal orderTotal)
        {
            if (orderTotal > 200)
                return 0.10m;

            if (orderTotal > 100)
                return 0.05m;

            return 0m;
        }
    }
}
