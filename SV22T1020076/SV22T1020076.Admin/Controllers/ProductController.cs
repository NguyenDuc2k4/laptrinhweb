using Microsoft.AspNetCore.Mvc;
using SV22T1020076.BusinessLayers;
using SV22T1020076.Models.Catalog;
using SV22T1020076.Models.Common;
using System.Text.Json;

namespace SV22T1020076.Admin.Controllers
{
    /// <summary>
    /// Controller quản lý danh mục Mặt hàng.
    /// </summary>
    public class ProductController : Controller
    {
        private const int PAGE_SIZE = 20;
        private const string Product_SEARCH_CONDITION = "ProductSearchCondition";

        #region 1. QUẢN LÝ SẢN PHẨM CƠ BẢN (Product)

        public IActionResult Index()
        {
            ProductSearchInput? condition = null;
            string? sessionData = HttpContext.Session.GetString(Product_SEARCH_CONDITION);
            if (!string.IsNullOrEmpty(sessionData))
                condition = JsonSerializer.Deserialize<ProductSearchInput>(sessionData);
            if (condition == null)
            {
                condition = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = PAGE_SIZE,
                    SearchValue = "",
                    CategoryID = 0,
                    SupplierID = 0,
                    MinPrice = 0,
                    MaxPrice = 0
                };
                condition.IsFirstTime = true;
            }
            return View(condition);
        }

        /// <summary>
        /// Tìm kiếm mặt hàng (Xử lý AJAX hoặc Form thường)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Search(ProductSearchInput condition)
        {
            HttpContext.Session.SetString(Product_SEARCH_CONDITION, JsonSerializer.Serialize(condition));
            var data = await CatalogDataService.ListProductsAsync(condition);
            
            // Trả về View (kết quả render HTML) để chèn vào vùng hiển thị trên trang Index
            return View(data);
        }

        /// <summary>
        /// Hiển thị form thêm mặt hàng mới
        /// </summary>
        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Bổ sung mặt hàng";
            ViewBag.Categories = await SelectListHelper.Categories();
            ViewBag.Suppliers = await SelectListHelper.Suppliers();
            var model = new Product() { ProductID = 0, IsSelling = true };
            return View("Edit", model);
        }

        /// <summary>
        /// Hiển thị form cập nhật mặt hàng
        /// </summary>
        public async Task<IActionResult> Edit(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Cập nhật mặt hàng";
            ViewBag.Categories = await SelectListHelper.Categories();
            ViewBag.Suppliers = await SelectListHelper.Suppliers();
            ViewBag.Photos = await CatalogDataService.ListPhotosAsync(id);
            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);
            return View(model);
        }

        /// <summary>
        /// Lưu mặt hàng (thêm mới hoặc cập nhật)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Save(Product data, IFormFile? photo)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(data.ProductName))
                    ModelState.AddModelError(nameof(data.ProductName), "Tên mặt hàng không được để trống");
                if (string.IsNullOrWhiteSpace(data.Unit))
                    ModelState.AddModelError(nameof(data.Unit), "Đơn vị tính không được để trống");
                if (data.Price < 0)
                    ModelState.AddModelError(nameof(data.Price), "Giá không hợp lệ");

                if (!ModelState.IsValid)
                {
                    ViewBag.Title = data.ProductID == 0 ? "Bổ sung mặt hàng" : "Cập nhật mặt hàng";
                    ViewBag.Categories = await SelectListHelper.Categories();
                    ViewBag.Suppliers = await SelectListHelper.Suppliers();
                    return View("Edit", data);
                }

                // Xử lý upload ảnh
                if (photo != null && photo.Length > 0)
                {
                    string fileName = $"{Guid.NewGuid()}{Path.GetExtension(photo.FileName)}";
                    string uploadPath = Path.Combine(ApplicationContext.WWWRootPath, "images", "Products", fileName);
                    using var stream = new FileStream(uploadPath, FileMode.Create);
                    await photo.CopyToAsync(stream);
                    data.Photo = fileName;
                }

                if (data.ProductID == 0)
                    await CatalogDataService.AddProductAsync(data);
                else
                    await CatalogDataService.UpdateProductAsync(data);

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("Error", ex.Message);
                ViewBag.Title = data.ProductID == 0 ? "Bổ sung mặt hàng" : "Cập nhật mặt hàng";
                ViewBag.Categories = await SelectListHelper.Categories();
                ViewBag.Suppliers = await SelectListHelper.Suppliers();
                return View("Edit", data);
            }
        }

        /// <summary>
        /// Xóa mặt hàng (GET xác nhận, POST thực hiện)
        /// </summary>
        public async Task<IActionResult> Delete(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            if (Request.Method == "POST")
            {
                bool result = await CatalogDataService.DeleteProductAsync(id);
                if (!result)
                    TempData["ErrorMessage"] = "Không thể xóa mặt hàng này vì đang được sử dụng trong đơn hàng";
                return RedirectToAction("Index");
            }

            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Xóa mặt hàng";
            return View(model);
        }

        #endregion

        #region 2. QUẢN LÝ THUỘC TÍNH (ATTRIBUTES)

        public async Task<IActionResult> ListAttributes(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");
            var Product = await CatalogDataService.GetProductAsync(id);
            if (Product == null)
                return RedirectToAction("Index");
            ViewBag.Product = Product;
            var attributes = await CatalogDataService.ListAttributesAsync(id);
            return View(attributes);
        }

        public async Task<IActionResult> CreateAttribute(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");
            var Product = await CatalogDataService.GetProductAsync(id);
            if (Product == null)
                return RedirectToAction("Index");
            ViewBag.Title = "Thêm thuộc tính";
            var model = new ProductAttribute() { ProductID = id, DisplayOrder = 1 };
            return View("EditAttribute", model);
        }

        public async Task<IActionResult> EditAttribute(int id = 0, int attributeId = 0)
        {
            if (id <= 0 || attributeId <= 0)
                return RedirectToAction("Index");
            var model = await CatalogDataService.GetAttributeAsync(attributeId);
            if (model == null)
                return RedirectToAction("ListAttributes", new { id });
            ViewBag.Title = "Cập nhật thuộc tính";
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SaveAttribute(ProductAttribute data)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(data.AttributeName))
                    ModelState.AddModelError(nameof(data.AttributeName), "Tên thuộc tính không được để trống");
                if (string.IsNullOrWhiteSpace(data.AttributeValue))
                    ModelState.AddModelError(nameof(data.AttributeValue), "Giá trị thuộc tính không được để trống");

                if (!ModelState.IsValid)
                {
                    ViewBag.Title = data.AttributeID == 0 ? "Thêm thuộc tính" : "Cập nhật thuộc tính";
                    return View("EditAttribute", data);
                }

                if (data.AttributeID == 0)
                    await CatalogDataService.AddAttributeAsync(data);
                else
                    await CatalogDataService.UpdateAttributeAsync(data);

                return RedirectToAction("Edit", new { id = data.ProductID });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("Error", ex.Message);
                ViewBag.Title = data.AttributeID == 0 ? "Thêm thuộc tính" : "Cập nhật thuộc tính";
                return View("EditAttribute", data);
            }
        }

        public async Task<IActionResult> DeleteAttribute(int id = 0, int attributeId = 0)
        {
            if (id <= 0 || attributeId <= 0)
                return RedirectToAction("Index");

            if (Request.Method == "POST")
            {
                await CatalogDataService.DeleteAttributeAsync(attributeId);
                return RedirectToAction("Edit", new { id });
            }

            var model = await CatalogDataService.GetAttributeAsync(attributeId);
            if (model == null)
                return RedirectToAction("Edit", new { id });

            ViewBag.Title = "Xóa thuộc tính";
            ViewBag.ProductID = id;
            return View(model);
        }

        #endregion

        #region 3. QUẢN LÝ HÌNH ẢNH (PHOTOS)

        public async Task<IActionResult> ListPhotos(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");
            var Product = await CatalogDataService.GetProductAsync(id);
            if (Product == null)
                return RedirectToAction("Index");
            ViewBag.Product = Product;
            var photos = await CatalogDataService.ListPhotosAsync(id);
            return View(photos);
        }

        public async Task<IActionResult> CreatePhoto(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");
            var Product = await CatalogDataService.GetProductAsync(id);
            if (Product == null)
                return RedirectToAction("Index");
            ViewBag.Title = "Thêm ảnh";
            var model = new ProductPhoto() { ProductID = id, DisplayOrder = 1 };
            return View("EditPhoto", model);
        }

        public async Task<IActionResult> EditPhoto(int id = 0, int photoId = 0)
        {
            if (id <= 0 || photoId <= 0)
                return RedirectToAction("Index");
            var model = await CatalogDataService.GetPhotoAsync(photoId);
            if (model == null)
                return RedirectToAction("ListPhotos", new { id });
            ViewBag.Title = "Cập nhật ảnh";
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SavePhoto(ProductPhoto data, IFormFile? photo)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(data.Description))
                    data.Description = "";

                // Xử lý upload ảnh
                if (photo != null && photo.Length > 0)
                {
                    string fileName = $"{Guid.NewGuid()}{Path.GetExtension(photo.FileName)}";
                    string uploadPath = Path.Combine(ApplicationContext.WWWRootPath, "images", "Products", fileName);
                    using var stream = new FileStream(uploadPath, FileMode.Create);
                    await photo.CopyToAsync(stream);
                    data.Photo = fileName;
                }

                if (!ModelState.IsValid)
                {
                    ViewBag.Title = data.PhotoID == 0 ? "Thêm ảnh" : "Cập nhật ảnh";
                    return View("EditPhoto", data);
                }

                if (data.PhotoID == 0)
                    await CatalogDataService.AddPhotoAsync(data);
                else
                    await CatalogDataService.UpdatePhotoAsync(data);

                return RedirectToAction("Edit", new { id = data.ProductID });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("Error", ex.Message);
                ViewBag.Title = data.PhotoID == 0 ? "Thêm ảnh" : "Cập nhật ảnh";
                return View("EditPhoto", data);
            }
        }

        public async Task<IActionResult> DeletePhoto(int id = 0, int photoId = 0)
        {
            if (id <= 0 || photoId <= 0)
                return RedirectToAction("Index");

            if (Request.Method == "POST")
            {
                await CatalogDataService.DeletePhotoAsync(photoId);
                return RedirectToAction("Edit", new { id });
            }

            var model = await CatalogDataService.GetPhotoAsync(photoId);
            if (model == null)
                return RedirectToAction("Edit", new { id });

            ViewBag.Title = "Xóa ảnh";
            ViewBag.ProductID = id;
            return View(model);
        }

        #endregion
    }
}