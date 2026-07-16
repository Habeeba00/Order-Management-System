namespace Order_Management_System.Models
{
    public class Product
    {
        public int ProductId { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; } = 0;
        public int Stock{ get; set; } = 0;
    }

}
