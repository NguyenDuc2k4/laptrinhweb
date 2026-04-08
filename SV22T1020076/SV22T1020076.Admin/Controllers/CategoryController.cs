using Microsoft.AspNetCore.Mvc;
using SV22T1020076.BusinessLayers;
using SV22T1020076.Models.Catalog;
using SV22T1020076.Models.Common;
using System.Text.Json;

namespace SV22T1020076.Admin.Controllers
{
    public class CategoryController : Controller
    {
        private const int PAGE_SIZE = 10;
        private const string CATEGORY_SEARCH_CONDITION = "CategorySearchCondition";

        public IActionResult Index()
        {
            PaginationSearchInput? condition = null;
            string? sessionData = HttpContext.Session.GetString(CATEGORY_SEARCH_CONDITION);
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
            HttpContext.Session.SetString(CATEGORY_SEARCH_CONDITION, sessionString);
            var result = await CatalogDataService.ListCategoriesAsync(condition);
            return View(result);
        }

        /// <summary>
        /// Hiển thị form thêm loại hàng mới
        /// </summary>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung loại hàng";
            var model = new Category() { CategoryID = 0 };
            return View("Edit", model);
        }

        /// <summary>
        /// Hiển thị form cập nhật loại hàng
        /// </summary>
        public async Task<IActionResult> Edit(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            var model = await CatalogDataService.GetCategoryAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Cập nhật loại hàng";
            return View(model);
        }

        /// <summary>
        /// Lưu loại hàng (thêm mới hoặc cập nhật)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Save(Category data)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(data.CategoryName))
                    ModelState.AddModelError(nameof(data.CategoryName), "Tên loại hàng không được để trống");

                if (!ModelState.IsValid)
                {
                    ViewBag.Title = data.CategoryID == 0 ? "Bổ sung loại hàng" : "Cập nhật loại hàng";
                    return View("Edit", data);
                }

                if (data.CategoryID == 0)
                    await CatalogDataService.AddCategoryAsync(data);
                else
                    await CatalogDataService.UpdateCategoryAsync(data);

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("Error", ex.Message);
                ViewBag.Title = data.CategoryID == 0 ? "Bổ sung loại hàng" : "Cập nhật loại hàng";
                return View("Edit", data);
            }
        }

        /// <summary>
        /// Xóa loại hàng (GET xác nhận, POST thực hiện)
        /// </summary>
        public async Task<IActionResult> Delete(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            if (Request.Method == "POST")
            {
                bool result = await CatalogDataService.DeleteCategoryAsync(id);
                if (!result)
                    TempData["ErrorMessage"] = "Không thể xóa loại hàng này vì đang được sử dụng bởi các mặt hàng";
                return RedirectToAction("Index");
            }

            var model = await CatalogDataService.GetCategoryAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Xóa loại hàng";
            return View(model);
        }
    }
}