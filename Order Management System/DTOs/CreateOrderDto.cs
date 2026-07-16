using System.ComponentModel.DataAnnotations;
using Order_Management_System.Models.Enums;

namespace Order_Management_System.DTOs
{
    public class CreateOrderDto
    {
        [Required(ErrorMessage = "Payment method is required.")]
        public PaymentMethod PaymentMethod { get; set; }

        [Required(ErrorMessage = "Order must contain at least one item.")]
        [MinLength(1, ErrorMessage = "Order must contain at least one item.")]
        public List<OrderItemDto> Items { get; set; } = new();

        public class OrderItemDto
        {
            [Required]
            public int ProductId { get; set; }

            [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1.")]
            public int Quantity { get; set; }
        }
    }
}