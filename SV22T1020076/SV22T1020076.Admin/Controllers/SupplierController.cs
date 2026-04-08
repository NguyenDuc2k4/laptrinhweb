using Microsoft.AspNetCore.Mvc;
using SV22T1020076.BusinessLayers;
using SV22T1020076.Models.Common;
using SV22T1020076.Models.Partner;
using System.Text.Json;

namespace SV22T1020076.Admin.Controllers
{
    public class SupplierController : Controller
    {
        private const int PAGE_SIZE = 10;
        private const string SUPPLIER_SEARCH_CONDITION = "SupplierSearchCondition";

        public IActionResult Index()
        {
            PaginationSearchInput? condition = null;
            string? sessionData = HttpContext.Session.GetString(SUPPLIER_SEARCH_CONDITION);
            if (!string.IsNullOrEmpty(sessionData))
                condition = JsonSerializer.Deserialize<PaginationSearchInput>(sessionData);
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

        public async Task<IActionResult> Search(PaginationSearchInput condition)
        {
            string sessionString = JsonSerializer.Serialize(condition);
            HttpContext.Session.SetString(SUPPLIER_SEARCH_CONDITION, sessionString);
            var result = await PartnerDataService.ListSuppliersAsync(condition);
            return View(result);
        }

        /// <summary>
        /// Hiển thị form thêm nhà cung cấp mới
        /// </summary>
        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Thêm nhà cung cấp";
            ViewBag.Provinces = await SelectListHelper.Provinces();
            var model = new Supplier() { SupplierID = 0 };
            return View("Edit", model);
        }

        /// <summary>
        /// Hiển thị form cập nhật nhà cung cấp
        /// </summary>
        public async Task<IActionResult> Edit(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            var model = await PartnerDataService.GetSupplierAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Cập nhật nhà cung cấp";
            ViewBag.Provinces = await SelectListHelper.Provinces();
            return View(model);
        }

        /// <summary>
        /// Lưu nhà cung cấp (thêm mới hoặc cập nhật)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Save(Supplier data)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(data.SupplierName))
                    ModelState.AddModelError(nameof(data.SupplierName), "Tên nhà cung cấp không được để trống");
                if (string.IsNullOrWhiteSpace(data.ContactName))
                    ModelState.AddModelError(nameof(data.ContactName), "Tên giao dịch không được để trống");

                if (!ModelState.IsValid)
                {
                    ViewBag.Title = data.SupplierID == 0 ? "Thêm nhà cung cấp" : "Cập nhật nhà cung cấp";
                    ViewBag.Provinces = await SelectListHelper.Provinces();
                    return View("Edit", data);
                }

                if (data.SupplierID == 0)
                    await PartnerDataService.AddSupplierAsync(data);
                else
                    await PartnerDataService.UpdateSupplierAsync(data);

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("Error", ex.Message);
                ViewBag.Title = data.SupplierID == 0 ? "Thêm nhà cung cấp" : "Cập nhật nhà cung cấp";
                ViewBag.Provinces = await SelectListHelper.Provinces();
                return View("Edit", data);
            }
        }

        /// <summary>
        /// Xóa nhà cung cấp (GET xác nhận, POST thực hiện)
        /// </summary>
        public async Task<IActionResult> Delete(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            if (Request.Method == "POST")
            {
                bool result = await PartnerDataService.DeleteSupplierAsync(id);
                if (!result)
                    TempData["ErrorMessage"] = "Không thể xóa nhà cung cấp này vì đang được sử dụng";
                return RedirectToAction("Index");
            }

            var model = await PartnerDataService.GetSupplierAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Xóa nhà cung cấp";
            return View(model);
        }
    }
}