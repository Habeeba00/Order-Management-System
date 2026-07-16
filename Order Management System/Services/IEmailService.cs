using Order_Management_System.Models.Enums;

namespace Order_Management_System.Services
{
    public interface IEmailService
    {
        Task SendOrderStatusChangedEmailAsync(string customerEmail, int orderId, string newStatus);
    }
}
