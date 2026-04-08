using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020076.BusinessLayers;
using SV22T1020076.Models.Sales;
using SV22T1020076.Shop.Models;
using System.Linq;   // ← thêm dòng này
using System.Security.Claims;
using System.Text.Json;
using SV22T1020076.Models.Common;

namespace SV22T1020076.Shop.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        private const string SHOPPING_CART = "ShoppingCart";

        private List<CartItem> GetCart()
        {
            var sessionData = HttpContext.Session.GetString(SHOPPING_CART);
            return !string.IsNullOrEmpty(sessionData)
                ? JsonSerializer.Deserialize<List<CartItem>>(sessionData)
                : new List<CartItem>();
        }

        // ====================== CHECKOUT ======================
        public async Task<IActionResult> Checkout()
        {
            var cart = GetCart();
            if (cart.Count == 0) return RedirectToAction("Index", "Cart");

            ViewBag.CartItems = cart;
            ViewBag.TotalValue = cart.Sum(x => x.TotalPrice);

            int customerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var customer = await CustomerAccountService.GetCustomerAsync(customerId);
            ViewBag.Customer = customer;

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Checkout(string deliveryProvince, string deliveryAddress, string note = "")
        {
            var cart = GetCart();
            if (cart.Count == 0) return RedirectToAction("Index", "Cart");

            int customerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var order = new Order
            {
                CustomerID = customerId,
                DeliveryProvince = deliveryProvince,
                DeliveryAddress = deliveryAddress,
                Status = OrderStatusEnum.New,
                OrderTime = DateTime.Now
            };

            int orderId = await SalesDataService.AddOrderAsync(order);

            foreach (var item in cart)
            {
                var detail = new OrderDetail
                {
                    OrderID = orderId,
                    ProductID = item.ProductID,
                    Quantity = item.Quantity,
                    SalePrice = item.SalePrice
                };
                await SalesDataService.AddDetailAsync(detail);
            }

            HttpContext.Session.Remove(SHOPPING_CART);

            TempData["Success"] = $"Đặt hàng thành công! Mã đơn: #{orderId}";
            return RedirectToAction("History");
        }

        // ====================== LỊCH SỬ ĐƠN HÀNG (CHỈ CỦA KHÁCH ĐANG LOGIN) ======================
        public async Task<IActionResult> History(int page = 1)
        {
            int customerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            // Lấy TẤT CẢ đơn hàng (để lọc sau)
            var input = new OrderSearchInput
            {
                Page = 1,
                PageSize = 9999
            };

            var result = await SalesDataService.ListOrdersAsync(input);

            // Lọc chỉ đơn của khách đang login
            var filtered = result.DataItems
                .Where(o => o.CustomerID == customerId)
                .OrderByDescending(o => o.OrderTime)
                .ToList();

            // Phân trang thủ công
            int pageSize = 10;
            int totalItems = filtered.Count;
            int pageCount = (int)Math.Ceiling(totalItems / (double)pageSize);
            var pagedData = filtered.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            var pagedResult = new PagedResult<OrderViewInfo>
            {
                Page = page,
                PageSize = pageSize,
                RowCount = totalItems,
                DataItems = pagedData
            };

            return View(pagedResult);
        }

        // ====================== CHI TIẾT ĐƠN ======================
        public async Task<IActionResult> Detail(int id)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null || order.CustomerID != int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!))
                return RedirectToAction("History");

            var details = await SalesDataService.ListDetailsAsync(id);
            ViewBag.OrderDetails = details;
            return View(order);
        }

        // ====================== HỦY ĐƠN ======================
        [HttpPost]
        public async Task<IActionResult> Cancel(int id)
        {
            int customerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var order = await SalesDataService.GetOrderAsync(id);

            if (order == null || order.CustomerID != customerId || order.Status != OrderStatusEnum.New)
            {
                TempData["Error"] = "Không thể hủy đơn này!";
                return RedirectToAction("History");
            }

            bool success = await SalesDataService.CancelOrderAsync(id);
            TempData[success ? "Success" : "Error"] = success
                ? "Đơn hàng đã được hủy thành công!"
                : "Hủy đơn thất bại!";

            return RedirectToAction("History");
        }
    }
}