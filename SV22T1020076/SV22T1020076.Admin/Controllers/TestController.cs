using Microsoft.AspNetCore.Mvc;
using SV22T1020076.BusinessLayers;
using SV22T1020076.Models.Common;
using System.Threading.Tasks;

namespace SV22T1020076.Admin.Controllers
{
    public class TestController : Controller
    {
        public async Task<IActionResult> Index(int page = 1, int pageSize = 10, string searchValue = "")
        {
            var input = new PaginationSearchInput()
            {
                Page = page,
                PageSize = pageSize,
                SearchValue = searchValue
            };

            // Đã xóa bỏ chuỗi kết nối SQL Server gán cứng (Hardcode)
            // Chuyển sang gọi qua tầng BusinessLayers để nó tự động dùng Database chung của toàn hệ thống (SQLite)
            var result = await PartnerDataService.ListCustomersAsync(input);

            return Json(result);
        }
    }
}