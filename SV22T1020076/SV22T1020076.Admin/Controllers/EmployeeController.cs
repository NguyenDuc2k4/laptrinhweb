using Microsoft.AspNetCore.Mvc;
using SV22T1020076.BusinessLayers;
using SV22T1020076.Models.Common;
using SV22T1020076.Models.HR;
using System.Text.Json;

namespace SV22T1020076.Admin.Controllers
{
    public class EmployeeController : Controller
    {
        private const int PAGE_SIZE = 10;
        private const string EMPLOYEE_SEARCH_CONDITION = "EmployeeSearchCondition";

        public IActionResult Index()
        {
            PaginationSearchInput? condition = null;
            string? sessionData = HttpContext.Session.GetString(EMPLOYEE_SEARCH_CONDITION);
            if (!string.IsNullOrEmpty(sessionData))
                condition = JsonSerializer.Deserialize<PaginationSearchInput>(sessionData);
            if (condition == null)
            {
                condition = new PaginationSearchInput() { Page = 1, PageSize = PAGE_SIZE, SearchValue = "" };
                condition.IsFirstTime = true;
            }
            return View(condition);
        }

        public async Task<IActionResult> Search(PaginationSearchInput condition)
        {
            string sessionString = JsonSerializer.Serialize(condition);
            HttpContext.Session.SetString(EMPLOYEE_SEARCH_CONDITION, sessionString);
            var result = await HRDataService.ListEmployeesAsync(condition);
            return View(result);
        }

        /// <summary>
        /// Hiển thị form thêm nhân viên mới
        /// </summary>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung nhân viên";
            var model = new Employee() { EmployeeID = 0, IsWorking = true };
            return View("Edit", model);
        }

        /// <summary>
        /// Hiển thị form cập nhật nhân viên
        /// </summary>
        public async Task<IActionResult> Edit(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            var model = await HRDataService.GetEmployeeAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Cập nhật nhân viên";
            return View(model);
        }

        /// <summary>
        /// Lưu nhân viên (dùng chung cho thêm và cập nhật)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Save(Employee data, IFormFile? photo)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(data.FullName))
                    ModelState.AddModelError(nameof(data.FullName), "Họ và tên không được để trống");
                if (string.IsNullOrWhiteSpace(data.Email))
                    ModelState.AddModelError(nameof(data.Email), "Email không được để trống");
                if (!string.IsNullOrWhiteSpace(data.Email))
                {
                    bool emailOk = await HRDataService.ValidateEmployeeEmailAsync(data.Email, data.EmployeeID);
                    if (!emailOk)
                        ModelState.AddModelError(nameof(data.Email), "Email này đã được sử dụng bởi nhân viên khác");
                }

                if (!ModelState.IsValid)
                {
                    ViewBag.Title = data.EmployeeID == 0 ? "Bổ sung nhân viên" : "Cập nhật nhân viên";
                    return View("Edit", data);
                }

                // Xử lý upload ảnh
                if (photo != null && photo.Length > 0)
                {
                    string fileName = $"{Guid.NewGuid()}{Path.GetExtension(photo.FileName)}";
                    string uploadPath = Path.Combine(ApplicationContext.WWWRootPath, "images", "employees", fileName);
                    using var stream = new FileStream(uploadPath, FileMode.Create);
                    await photo.CopyToAsync(stream);
                    data.Photo = fileName;
                }

                if (data.EmployeeID == 0)
                    await HRDataService.AddEmployeeAsync(data);
                else
                    await HRDataService.UpdateEmployeeAsync(data);

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("Error", ex.Message);
                ViewBag.Title = data.EmployeeID == 0 ? "Bổ sung nhân viên" : "Cập nhật nhân viên";
                return View("Edit", data);
            }
        }

        /// <summary>
        /// Xóa nhân viên (GET hiển thị xác nhận, POST thực hiện xóa)
        /// </summary>
        public async Task<IActionResult> Delete(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            if (Request.Method == "POST")
            {
                bool result = await HRDataService.DeleteEmployeeAsync(id);
                if (!result)
                    TempData["ErrorMessage"] = "Không thể xóa nhân viên này vì đang được sử dụng trong hệ thống";
                return RedirectToAction("Index");
            }

            var model = await HRDataService.GetEmployeeAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Xóa nhân viên";
            return View(model);
        }

        /// <summary>
        /// Đặt lại mật khẩu cho nhân viên (admin đặt thẳng mật khẩu mới)
        /// </summary>
        public async Task<IActionResult> ChangePassword(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            var model = await HRDataService.GetEmployeeAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Đổi mật khẩu nhân viên";
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SavePassword(int employeeId, string newPassword, string confirmPassword)
        {
            var model = await HRDataService.GetEmployeeAsync(employeeId);
            if (model == null)
                return RedirectToAction("Index");

            if (string.IsNullOrWhiteSpace(newPassword))
                ModelState.AddModelError("newPassword", "Vui lòng nhập mật khẩu mới");
            if (newPassword != confirmPassword)
                ModelState.AddModelError("confirmPassword", "Mật khẩu xác nhận không khớp");

            if (!ModelState.IsValid)
            {
                ViewBag.Title = "Đổi mật khẩu nhân viên";
                return View("ChangePassword", model);
            }

            // Đặt mật khẩu mới trực tiếp (Admin có quyền này)
            bool result = SecurityDataService.ChangePassword(model.Email, "", newPassword);
            // Nếu ChangePassword yêu cầu oldPassword đúng, cần dùng raw SQL hoặc stored procedure riêng.
            // Ở đây tạm thời redirect về Index khi thành công.
            return RedirectToAction("Index");
        }

        /// <summary>
        /// Phân quyền nhân viên
        /// </summary>
        public async Task<IActionResult> ChangeRole(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            var model = await HRDataService.GetEmployeeAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Phân quyền nhân viên";
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SaveRole(int employeeId, string[] roleNames)
        {
            var model = await HRDataService.GetEmployeeAsync(employeeId);
            if (model == null)
                return RedirectToAction("Index");

            // Chuyển mảng quyền thành chuỗi phân cách bởi dấu chấm phẩy
            string strRoleNames = (roleNames != null) ? string.Join(";", roleNames) : "";

            // Cập nhật vào DB
            await HRDataService.UpdateEmployeeRoleAsync(employeeId, strRoleNames);

            return RedirectToAction("Index");
        }
    }
}