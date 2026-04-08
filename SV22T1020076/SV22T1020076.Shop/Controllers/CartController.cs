using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using SV22T1020076.Shop.Models;
using SV22T1020076.BusinessLayers;
using System.Text.Json;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks; // Bắt buộc phải có để dùng Async/Task

namespace SV22T1020076.Shop.Controllers
{
    public class CartController : Controller
    {
        private const string SHOPPING_CART = "ShoppingCart";

        // Hàm đọc giỏ hàng từ Session
        private List<CartItem> GetCart()
        {
            var sessionData = HttpContext.Session.GetString(SHOPPING_CART);
            if (!string.IsNullOrEmpty(sessionData))
            {
                return JsonSerializer.Deserialize<List<CartItem>>(sessionData);
            }
            return new List<CartItem>();
        }

        // Hàm lưu giỏ hàng vào Session
        private void SaveCart(List<CartItem> cart)
        {
            HttpContext.Session.SetString(SHOPPING_CART, JsonSerializer.Serialize(cart));
        }

        // Giao diện trang Giỏ hàng
        public IActionResult Index()
        {
            return View(GetCart());
        }

        // API Thêm vào giỏ hàng (ĐÃ CHUYỂN SANG ASYNC)
        [HttpPost]
        public async Task<IActionResult> AddToCart(int productId, int quantity = 1)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductID == productId);

            if (item != null)
            {
                item.Quantity += quantity;
            }
            else
            {
                var product = await CatalogDataService.GetProductAsync(productId);

                if (product == null)
                    return Json(new { success = false, message = "Lỗi: Không tìm thấy sản phẩm!" });

                cart.Add(new CartItem
                {
                    ProductID = product.ProductID,
                    ProductName = product.ProductName,
                    Photo = product.Photo,
                    SalePrice = product.Price,
                    Quantity = quantity
                });
            }

            SaveCart(cart);
            return Json(new { success = true, totalItems = cart.Sum(c => c.Quantity) });
        }

        // API Cập nhật số lượng
        [HttpPost]
        public IActionResult UpdateCart(int productId, int quantity)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductID == productId);
            if (item != null)
            {
                if (quantity > 0)
                    item.Quantity = quantity;
                else
                    cart.Remove(item);

                SaveCart(cart);
            }
            return Json(new { success = true });
        }

        // API Xóa sản phẩm
        [HttpPost]
        public IActionResult RemoveFromCart(int productId)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductID == productId);
            if (item != null)
            {
                cart.Remove(item);
                SaveCart(cart);
            }
            return Json(new { success = true });
        }

        // API lấy số lượng giỏ hàng hiện tại (dùng để cập nhật badge)
        [HttpGet]
        public IActionResult GetCartCount()
        {
            var cart = GetCart();
            int totalItems = cart.Sum(c => c.Quantity);
            return Json(new { count = totalItems });
        }
    }
}