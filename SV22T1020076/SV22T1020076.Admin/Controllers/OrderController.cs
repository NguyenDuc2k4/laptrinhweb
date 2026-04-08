using Microsoft.AspNetCore.Mvc;
using SV22T1020076.BusinessLayers;
using SV22T1020076.Models.Catalog;
using SV22T1020076.Models.Common;
using SV22T1020076.Models.Sales;
using System.Security.Claims;
using System.Text.Json;

namespace SV22T1020076.Admin.Controllers
{
    /// <summary>
    /// Controller quản lý quy trình xử lý và trạng thái đơn hàng (Order).
    /// </summary>
    public class OrderController : Controller
    {
        private const string ORDER_SEARCH_CONDITION = "OrderSearchCondition";

        /// <summary>
        /// (Order/Index) - Hiển thị giao diện danh sách đơn hàng với bộ lọc từ Session.
        /// </summary>
        public IActionResult Index()
        {
            OrderSearchInput? condition = null;
            string? sessionData = HttpContext.Session.GetString(ORDER_SEARCH_CONDITION);
            if (!string.IsNullOrEmpty(sessionData))
                condition = JsonSerializer.Deserialize<OrderSearchInput>(sessionData);
            if (condition == null)
            {
                condition = new OrderSearchInput()
                {
                    Page = 1,
                    PageSize = 20,
                    SearchValue = "",
                    Status = 0,
                    FromTime = null,
                    ToTime = null
                };
                condition.IsFirstTime = true;
            }
            return View(condition);
        }

        /// <summary>
        /// (Order/Search) - Tìm kiếm đơn hàng AJAX.
        /// </summary>
        public async Task<IActionResult> Search(int page = 1, string searchValue = "", int status = 0, string fromTime = "", string toTime = "")
        {
            int pageSize = 20;
            DateTime? dFrom = null;
            DateTime? dTo = null;

            if (DateTime.TryParseExact(fromTime, "dd/MM/yyyy", null, System.Globalization.DateTimeStyles.None, out DateTime parsedFrom))
            {
                dFrom = parsedFrom;
            }
            if (DateTime.TryParseExact(toTime, "dd/MM/yyyy", null, System.Globalization.DateTimeStyles.None, out DateTime parsedTo))
            {
                dTo = parsedTo;
            }

            var input = new OrderSearchInput()
            {
                Page = page,
                PageSize = pageSize,
                SearchValue = searchValue ?? "",
                Status = status,
                FromTime = dFrom,
                ToTime = dTo
            };

            HttpContext.Session.SetString(ORDER_SEARCH_CONDITION, JsonSerializer.Serialize(input));

            var data = await SalesDataService.ListOrdersAsync(input);
            return PartialView(data);
        }

        /// <summary>
        /// (Order/Create) - Giao diện lập đơn hàng mới.
        /// </summary>
        public async Task<IActionResult> Create()
        {
            ViewBag.Customers = await SelectListHelper.Customers();
            ViewBag.Provinces = await SelectListHelper.Provinces();
            return View();
        }

        /// <summary>
        /// (Order/Init) - Khởi tạo đơn hàng mới
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Init(int customerID, string deliveryProvince, string deliveryAddress)
        {
            try
            {
                var employeeId = GetCurrentEmployeeId();
                var order = new Order()
                {
                    CustomerID = customerID > 0 ? customerID : null,
                    DeliveryProvince = deliveryProvince,
                    DeliveryAddress = deliveryAddress,
                    EmployeeID = employeeId > 0 ? employeeId : null
                };
                int orderId = await SalesDataService.AddOrderAsync(order);
                return RedirectToAction("Detail", new { id = orderId });
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction("Create");
            }
        }

        /// <summary>
        /// (Order/Detail/{id}) - Xem chi tiết thông tin của một đơn hàng.
        /// </summary>
        public async Task<IActionResult> Detail(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return RedirectToAction("Index");

            var details = await SalesDataService.ListDetailsAsync(id);
            ViewBag.Details = details;
            return View(order);
        }

        #region XỬ LÝ GIỎ HÀNG BẰNG DATABASE (Dùng cho trang Detail)

        public async Task<IActionResult> EditCartItem(int id = 0, int productId = 0)
        {
            if (id <= 0 || productId <= 0)
                return PartialView(new OrderDetail());

            var detail = await SalesDataService.GetDetailAsync(id, productId);
            if (detail == null)
                return PartialView(new OrderDetail());

            var product = await CatalogDataService.GetProductAsync(productId);
            ViewBag.ProductName = product?.ProductName ?? "";
            ViewBag.Photo = product?.Photo ?? "";

            return PartialView(detail);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateCartItem(int id, int productId, decimal price, int quantity)
        {
            try
            {
                if (quantity <= 0)
                {
                    await SalesDataService.DeleteDetailAsync(id, productId);
                }
                else
                {
                    var data = new OrderDetail()
                    {
                        OrderID = id,
                        ProductID = productId,
                        Quantity = quantity,
                        SalePrice = price
                    };
                    await SalesDataService.UpdateDetailAsync(data);
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Detail", new { id });
        }

        public async Task<IActionResult> DeleteCartItem(int id = 0, int productId = 0)
        {
            if (id <= 0 || productId <= 0)
                return PartialView(new OrderDetail());

            var detail = await SalesDataService.GetDetailAsync(id, productId);
            if (detail == null)
                return PartialView(new OrderDetail());

            var product = await CatalogDataService.GetProductAsync(productId);
            ViewBag.ProductName = product?.ProductName ?? "";
            ViewBag.ProductID = productId;

            return PartialView(detail);
        }

        [HttpPost]
        [ActionName("DeleteCartItem")]
        public async Task<IActionResult> DeleteCartItemConfirmed(int id, int productId)
        {
            try
            {
                await SalesDataService.DeleteDetailAsync(id, productId);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Detail", new { id });
        }

        public async Task<IActionResult> ClearCart(int id = 0)
        {
            if (Request.Method == "POST" && id > 0)
            {
                await SalesDataService.DeleteOrderAsync(id);
                return RedirectToAction("Create");
            }
            ViewBag.OrderID = id;
            return PartialView();
        }

        #endregion

        #region XỬ LÝ TRẠNG THÁI ĐƠN HÀNG

        public async Task<IActionResult> Accept(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            if (Request.Method == "POST")
            {
                int employeeId = GetCurrentEmployeeId();
                bool result = await SalesDataService.AcceptOrderAsync(id, employeeId);
                if (!result)
                    TempData["ErrorMessage"] = "Không thể duyệt đơn hàng này. Đơn hàng phải ở trạng thái Mới.";
                return RedirectToAction("Detail", new { id });
            }

            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null) return RedirectToAction("Index");
            return PartialView(order);
        }

        public async Task<IActionResult> Reject(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            if (Request.Method == "POST")
            {
                int employeeId = GetCurrentEmployeeId();
                bool result = await SalesDataService.RejectOrderAsync(id, employeeId);
                if (!result)
                    TempData["ErrorMessage"] = "Không thể từ chối đơn hàng này";
                return RedirectToAction("Index");
            }

            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null) return RedirectToAction("Index");
            return PartialView(order);
        }

        public async Task<IActionResult> Cancel(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            if (Request.Method == "POST")
            {
                bool result = await SalesDataService.CancelOrderAsync(id);
                if (!result)
                    TempData["ErrorMessage"] = "Không thể hủy đơn hàng này";
                return RedirectToAction("Index");
            }

            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null) return RedirectToAction("Index");
            return PartialView(order);
        }

        public async Task<IActionResult> Shipping(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            if (Request.Method == "POST")
            {
                int shipperId = int.TryParse(Request.Form["shipperID"], out int sid) ? sid : 0;
                if (shipperId <= 0)
                {
                    TempData["ErrorMessage"] = "Vui lòng chọn người giao hàng";
                    return RedirectToAction("Detail", new { id });
                }
                bool result = await SalesDataService.ShipOrderAsync(id, shipperId);
                if (!result)
                    TempData["ErrorMessage"] = "Không thể chuyển giao hàng. Đơn hàng phải ở trạng thái Đã duyệt.";
                return RedirectToAction("Detail", new { id });
            }

            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null) return RedirectToAction("Index");
            ViewBag.Shippers = await SelectListHelper.Shippers();
            return PartialView(order);
        }

        public async Task<IActionResult> Finish(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            if (Request.Method == "POST")
            {
                bool result = await SalesDataService.CompleteOrderAsync(id);
                if (!result)
                    TempData["ErrorMessage"] = "Không thể hoàn tất đơn hàng này. Đơn hàng phải đang ở trạng thái Đang giao.";
                return RedirectToAction("Detail", new { id });
            }

            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null) return RedirectToAction("Index");
            return PartialView(order);
        }

        public async Task<IActionResult> Delete(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            if (Request.Method == "POST")
            {
                await SalesDataService.DeleteOrderAsync(id);
                return RedirectToAction("Index");
            }

            ViewBag.OrderID = id;
            return PartialView();
        }

        #endregion

        #region LẬP ĐƠN HÀNG (AJAX - SESSION)

        /// <summary>
        /// AJAX: Tìm kiếm mặt hàng để bán
        /// </summary>
        public async Task<IActionResult> SearchProducts(string searchValue = "", int page = 1)
        {
            // Trả lại đúng class ProductSearchInput để ListProductsAsync hoạt động
            var input = new ProductSearchInput()
            {
                Page = page,
                PageSize = 5,
                SearchValue = searchValue ?? "",
                CategoryID = 0,
                SupplierID = 0,
                MinPrice = 0,
                MaxPrice = 0
            };
            var data = await CatalogDataService.ListProductsAsync(input);
            return PartialView("SearchProduct", data);
        }

        /// <summary>
        /// AJAX: Lấy giỏ hàng
        /// </summary>
        public IActionResult ShoppingCart()
        {
            return PartialView("ShoppingCart", ShoppingCartService.GetShoppingCart());
        }

        /// <summary>
        /// AJAX: Thêm mặt hàng vào giỏ
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> AddToCart(int productId, int quantity, decimal salePrice)
        {
            var product = await CatalogDataService.GetProductAsync(productId);
            if (product != null)
            {
                var item = new OrderDetailViewInfo()
                {
                    ProductID = product.ProductID,
                    ProductName = product.ProductName,
                    Photo = product.Photo,
                    Unit = product.Unit,
                    Quantity = quantity,
                    SalePrice = salePrice
                };
                ShoppingCartService.AddCartItem(item);
            }
            return PartialView("ShoppingCart", ShoppingCartService.GetShoppingCart());
        }

        /// <summary>
        /// AJAX: Xóa một mặt hàng khỏi giỏ
        /// </summary>
        public IActionResult RemoveFromCart(int id = 0)
        {
            ShoppingCartService.RemoveCartItem(id);
            return PartialView("ShoppingCart", ShoppingCartService.GetShoppingCart());
        }
        /// <summary>
        /// AJAX: Mở popup sửa mặt hàng trong giỏ
        /// </summary>
        public IActionResult EditCartItemSession(int productId)
        {
            var item = ShoppingCartService.GetCartItem(productId);
            if (item == null) return Content("Không tìm thấy mặt hàng");
            return PartialView("EditCartItemSession", item);
        }

        /// <summary>
        /// AJAX: Cập nhật lại số lượng trong giỏ
        /// </summary>
        [HttpPost]
        public IActionResult UpdateCartItemSession(int productId, int quantity, decimal salePrice)
        {
            if (quantity <= 0)
                ShoppingCartService.RemoveCartItem(productId);
            else
                ShoppingCartService.UpdateCartItem(productId, quantity, salePrice);

            return PartialView("ShoppingCart", ShoppingCartService.GetShoppingCart());
        }
        /// <summary>
        /// AJAX: Xóa sạch giỏ hàng tạm
        /// </summary>
        public IActionResult ClearCartSession()
        {
            ShoppingCartService.ClearCart();
            return PartialView("ShoppingCart", ShoppingCartService.GetShoppingCart());
        }

        /// <summary>
        /// Khởi tạo đơn hàng (Lưu từ Session vào DB)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> InitOrder(int customerID, string deliveryProvince, string deliveryAddress)
        {
            var cart = ShoppingCartService.GetShoppingCart();
            if (cart == null || cart.Count == 0)
            {
                TempData["ErrorMessage"] = "Giỏ hàng đang trống, không thể lập đơn!";
                return RedirectToAction("Create");
            }

            if (customerID == 0 || string.IsNullOrEmpty(deliveryProvince) || string.IsNullOrEmpty(deliveryAddress))
            {
                TempData["ErrorMessage"] = "Vui lòng nhập đầy đủ thông tin khách hàng và nơi giao hàng!";
                return RedirectToAction("Create");
            }

            // 1. Tạo đơn hàng mới
            var order = new Order()
            {
                CustomerID = customerID,
                DeliveryProvince = deliveryProvince,
                DeliveryAddress = deliveryAddress,
                EmployeeID = GetCurrentEmployeeId()
            };

            int orderID = await SalesDataService.AddOrderAsync(order);

            // 2. Lưu các mặt hàng trong giỏ vào chi tiết đơn hàng
            foreach (var item in cart)
            {
                await SalesDataService.AddDetailAsync(new OrderDetail()
                {
                    OrderID = orderID,
                    ProductID = item.ProductID,
                    Quantity = item.Quantity,
                    SalePrice = item.SalePrice
                });
            }

            // 3. Xóa giỏ hàng Session và chuyển hướng đến trang Chi tiết đơn hàng vừa tạo
            ShoppingCartService.ClearCart();
            return RedirectToAction("Detail", new { id = orderID });
        }

        #endregion

        #region HELPERS

        /// <summary>
        /// Lấy EmployeeID của người đang đăng nhập từ Claims
        /// </summary>
        private int GetCurrentEmployeeId()
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int employeeId))
                return employeeId;
            return 0;
        }

        #endregion
    }
}