namespace Order_Management_System.Services
{
    public interface IDiscountService
    {
        decimal CalculateDiscountPercentage(decimal orderTotal);

    }
}
