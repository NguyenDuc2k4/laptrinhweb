using Microsoft.AspNetCore.Mvc;
using SV22T1020076.BusinessLayers;

namespace SV22T1020076.Shop.Controllers
{
    public class ProductController : Controller
    {
        public async Task<IActionResult> Detail(int id)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null || !product.IsSelling)
            {
                return RedirectToAction("Index", "Home");
            }

            ViewBag.Photos = await CatalogDataService.ListPhotosAsync(id);
            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);

            return View(product);
        }
    }
}