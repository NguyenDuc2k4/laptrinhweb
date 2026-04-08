using Microsoft.AspNetCore.Mvc;
using SV22T1020076.BusinessLayers;
 // Bổ sung thư viện này để gọi Model Customer
using SV22T1020076.Models.Common;
using SV22T1020076.Models.Partner;
using System;
using System.Text.Json;
using System.Threading.Tasks;

namespace SV22T1020076.Admin.Controllers
{
    public class CustomerController : Controller
    {
        private const int PAGE_SIZE = 10;
        private const string CUSTOMER_SEARCH_CONDITION = "CustomerSearchCondition";

        /// <summary>
        /// Mở màn hình Khách hàng (Sẽ đọc lại Session xem trước đó tìm gì)
        /// </summary>
        public IActionResult Index()
        {
            PaginationSearchInput? condition = null;

            // Lấy chuỗi JSON từ Session
            string? sessionData = HttpContext.Session.GetString(CUSTOMER_SEARCH_CONDITION);
            if (!string.IsNullOrEmpty(sessionData))
            {
                condition = JsonSerializer.Deserialize<PaginationSearchInput>(sessionData);
            }

            // Nếu chưa có Session (mở lần đầu) thì tạo điều kiện mới
            if (condition == null)
            {
                condition = new PaginationSearchInput()
                {
                    Page = 1,
                    PageSize = PAGE_SIZE,
                    SearchValue = ""
                };
                condition.IsFirstTime = true;
            }

            return View(condition);
        }

        /// <summary>
        /// Nhận điều kiện tìm kiếm -> Lưu Session -> Lấy data -> Trả về giao diện bảng (Search)
        /// </summary>
        public async Task<IActionResult> Search(PaginationSearchInput condition)
        {
            string sessionString = JsonSerializer.Serialize(condition);
            HttpContext.Session.SetString(CUSTOMER_SEARCH_CONDITION, sessionString);

            var result = await PartnerDataService.ListCustomersAsync(condition);
            return View(result);
        }

        /// <summary>
        /// Giao diện bổ sung khách hàng mới
        /// </summary>
        public IActionResult Create()
        {
            ViewBag.Title = "Thêm khách hàng mới";

            // SỬA LỖI Ở ĐÂY: Khởi tạo đối tượng Customer chứ không phải CustomerController
            var model = new Customer()
            {
                CustomerID = 0
            };

            // Dùng chung giao diện với Edit
            return View("Edit", model);
        }

        /// <summary>
        /// Giao diện cập nhật thông tin khách hàng
        /// </summary>
        public async Task<IActionResult> Edit(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Cập nhật thông tin khách hàng";
            return View(model);
        }

        /// <summary>
        /// Lưu dữ liệu (Dùng chung cho cả Thêm mới và Cập nhật)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Save(Customer data)
        {
            try
            {
                // Ràng buộc dữ liệu cơ bản (Bạn có thể bổ sung thêm tùy yêu cầu)
                if (string.IsNullOrWhiteSpace(data.CustomerName))
                    ModelState.AddModelError(nameof(data.CustomerName), "Tên khách hàng không được để trống");

                if (string.IsNullOrWhiteSpace(data.Email))
                    ModelState.AddModelError(nameof(data.Email), " Hãy nhập Email");

                if (string.IsNullOrWhiteSpace(data.Province))
                    ModelState.AddModelError(nameof(data.Province), "Vui lòng chọn tỉnh/thành");

                // Nếu dữ liệu không hợp lệ thì trả lại giao diện Edit để báo lỗi
                if (!ModelState.IsValid)
                {
                    ViewBag.Title = data.CustomerID == 0 ? "Thêm khách hàng mới" : "Cập nhật thông tin khách hàng";
                    return View("Edit", data);
                }

                // Lưu dữ liệu
                if (data.CustomerID == 0)
                {
                    await PartnerDataService.AddCustomerAsync(data);
                }
                else
                {
                    await PartnerDataService.UpdateCustomerAsync(data);
                }

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("Error", ex.Message);
                ViewBag.Title = data.CustomerID == 0 ? "Thêm khách hàng mới" : "Cập nhật thông tin khách hàng";
                return View("Edit", data);
            }
        }

        /// <summary>
        /// Xóa khách hàng
        public async Task<IActionResult> Delete(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            // Nếu người dùng bấm xác nhận xóa (Gửi POST request)
            if (Request.Method == "POST")
            {
                bool result = await PartnerDataService.DeleteCustomerAsync(id);
                if (!result)
                {
                    TempData["ErrorMessage"] = "Không thể xóa khách hàng này vì đã có dữ liệu liên quan (đơn hàng).";
                    return RedirectToAction("Delete", new { id = id });
                }
                return RedirectToAction("Index");
            }

            // Kiểm tra xem khách hàng có đang được dùng không để báo cho View biết
            ViewBag.IsUsed = await PartnerDataService.IsUsedCustomerAsync(id);
            return View(model);
        }

        /// <summary>
        /// Giao diện đổi mật khẩu khách hàng
        /// </summary>
        public async Task<IActionResult> ChangePassword(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(int id, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(newPassword))
            {
                ModelState.AddModelError("newPassword", "Mật khẩu mới không được để trống");
            }
            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError("confirmPassword", "Xác nhận mật khẩu không khớp");
            }

            if (!ModelState.IsValid)
            {
                var customer = await PartnerDataService.GetCustomerAsync(id);
                return View(customer);
            }

            bool result = PartnerDataService.ResetCustomerPassword(id, newPassword);
            if (result)
            {
                TempData["SuccessMessage"] = "Đã đổi mật khẩu thành công.";
                return RedirectToAction("Index");
            }
            else
            {
                ModelState.AddModelError("Error", "Cập nhật mật khẩu thất bại. Vui lòng thử lại.");
                var customer = await PartnerDataService.GetCustomerAsync(id);
                return View(customer);
            }
        }
    }
}