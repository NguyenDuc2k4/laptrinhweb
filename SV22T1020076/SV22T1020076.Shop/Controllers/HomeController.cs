using Microsoft.AspNetCore.Mvc;
using SV22T1020076.BusinessLayers;
using SV22T1020076.Models.Catalog;

namespace SV22T1020076.Shop.Controllers
{
    public class HomeController : Controller
    {
        public async Task<IActionResult> Index(ProductSearchInput input)
        {
            // Thiết lập giá trị mặc định cho phân trang nếu chưa có
            if (input.PageSize == 0) input.PageSize = 12;
            if (input.Page == 0) input.Page = 1;
            if (string.IsNullOrEmpty(input.SortBy)) input.SortBy = "newest";

            
            var result = await CatalogDataService.ListProductsAsync(input);

            var categories = await CatalogDataService.ListCategoriesAsync();

            ViewBag.Categories = categories;
            ViewBag.SearchInput = input; // Truyền input lại view để giữ trạng thái tìm kiếm

            return View(result);
        }
    }
}