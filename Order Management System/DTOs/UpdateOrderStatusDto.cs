using System.ComponentModel.DataAnnotations;
using Order_Management_System.Models.Enums;

namespace Order_Management_System.DTOs
{
    public class UpdateOrderStatusDto
    {
        [Required(ErrorMessage = "Status is required.")]

        public OrderStatus Status { get; set; }

    }


}
