using Microsoft.AspNetCore.Mvc;
using SV22T1020076.BusinessLayers;
using SV22T1020076.Models.Common;
using SV22T1020076.Models.Partner;
using System.Text.Json;

namespace SV22T1020076.Admin.Controllers
{
    /// <summary>
    /// Controller quản lý thông tin Người giao hàng (Shipper).
    /// </summary>
    public class ShipperController : Controller
    {
        private const int PAGE_SIZE = 10;
        private const string SHIPPER_SEARCH_CONDITION = "ShipperSearchCondition";

        public IActionResult Index()
        {
            PaginationSearchInput? condition = null;
            string? sessionData = HttpContext.Session.GetString(SHIPPER_SEARCH_CONDITION);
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
            HttpContext.Session.SetString(SHIPPER_SEARCH_CONDITION, sessionString);
            var result = await PartnerDataService.ListShippersAsync(condition);
            return View(result);
        }

        /// <summary>
        /// Hiển thị form thêm người giao hàng mới
        /// </summary>
        public IActionResult Create()
        {
            ViewBag.Title = "Thêm người giao hàng";
            var model = new Shipper() { ShipperID = 0 };
            return View("Edit", model);
        }

        /// <summary>
        /// Hiển thị form cập nhật người giao hàng
        /// </summary>
        public async Task<IActionResult> Edit(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            var model = await PartnerDataService.GetShipperAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Cập nhật người giao hàng";
            return View(model);
        }

        /// <summary>
        /// Lưu người giao hàng (thêm mới hoặc cập nhật)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Save(Shipper data)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(data.ShipperName))
                    ModelState.AddModelError(nameof(data.ShipperName), "Tên người giao hàng không được để trống");

                if (!ModelState.IsValid)
                {
                    ViewBag.Title = data.ShipperID == 0 ? "Thêm người giao hàng" : "Cập nhật người giao hàng";
                    return View("Edit", data);
                }

                if (data.ShipperID == 0)
                    await PartnerDataService.AddShipperAsync(data);
                else
                    await PartnerDataService.UpdateShipperAsync(data);

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("Error", ex.Message);
                ViewBag.Title = data.ShipperID == 0 ? "Thêm người giao hàng" : "Cập nhật người giao hàng";
                return View("Edit", data);
            }
        }

        /// <summary>
        /// Xóa người giao hàng (GET xác nhận, POST thực hiện)
        /// </summary>
        public async Task<IActionResult> Delete(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            if (Request.Method == "POST")
            {
                bool result = await PartnerDataService.DeleteShipperAsync(id);
                if (!result)
                    TempData["ErrorMessage"] = "Không thể xóa người giao hàng này vì đang được sử dụng trong đơn hàng";
                return RedirectToAction("Index");
            }

            var model = await PartnerDataService.GetShipperAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Xóa người giao hàng";
            return View(model);
        }
    }
}