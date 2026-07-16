namespace Order_Management_System.DTOs
{
    public class InvoiceResponseDto
    {
        public int InvoiceId { get; set; }
        public int OrderId { get; set; }
        public DateTime InvoiceDate { get; set; }
        public decimal SubTotal { get; set; }   
        public decimal DiscountAmount { get; set; } 
        public decimal TotalAmount { get; set; }
    }
}
