namespace SV22T1020076.Shop.Models
{
    public class CartItem
    {
        public int ProductID { get; set; }
        public string ProductName { get; set; } = "";
        public string Photo { get; set; } = "";
        public decimal SalePrice { get; set; }
        public int Quantity { get; set; }

        // Thuộc tính tự động tính thành tiền (Giá x Số lượng)
        public decimal TotalPrice => SalePrice * Quantity;
    }
}