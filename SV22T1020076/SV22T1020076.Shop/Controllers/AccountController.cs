using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020076.BusinessLayers;
using SV22T1020076.Models.Partner;
using System.Security.Claims;

namespace SV22T1020076.Shop.Controllers
{
    public class AccountController : Controller
    {
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password, string? returnUrl = null)
        {
            var customer = await CustomerAccountService.LoginAsync(email, password);

            if (customer == null)
            {
                ViewBag.Error = "Email hoặc mật khẩu không đúng!";
                return View();
            }

            // Tạo Claims
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, customer.CustomerID.ToString()),
                new Claim(ClaimTypes.Name, customer.ContactName ?? customer.CustomerName),
                new Claim(ClaimTypes.Email, customer.Email)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

            return Redirect(returnUrl ?? "/");
        }

        [AllowAnonymous]
        public IActionResult Register()
        {
            return View();
        }

        // ====== ĐÃ SỬA ĐÚNG THEO YÊU CẦU MỚI ======
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(Customer customer)
        {
            if (!ModelState.IsValid)
                return View(customer);

            bool success = await CustomerAccountService.RegisterAsync(customer);

            if (!success)
            {
                ViewBag.Error = "Email này đã được sử dụng bởi tài khoản khác!";
                return View(customer);
            }

            TempData["Success"] = "Đăng ký tài khoản thành công! Vui lòng đăng nhập bằng email và mật khẩu vừa tạo.";
            return RedirectToAction("Login");
        }
        // ===========================================

        [Authorize]
        public async Task<IActionResult> Profile()
        {
            int customerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var customer = await CustomerAccountService.GetCustomerAsync(customerId);

            if (customer == null)
                return RedirectToAction("Login");

            return View(customer);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(Customer customer)
        {
            int customerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            if (customer.CustomerID != customerId)
                return BadRequest();

            bool success = await CustomerAccountService.UpdateProfileAsync(customer);

            if (success)
                TempData["Success"] = "Cập nhật thông tin thành công!";
            else
                TempData["Error"] = "Cập nhật thất bại!";

            return RedirectToAction("Profile");
        }

        [Authorize]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            if (newPassword != confirmPassword)
            {
                ViewBag.Error = "Mật khẩu mới không khớp!";
                return View();
            }

            int customerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            bool success = await CustomerAccountService.ChangePasswordAsync(customerId, oldPassword, newPassword);

            if (success)
            {
                TempData["Success"] = "Đổi mật khẩu thành công!";
                return RedirectToAction("Profile");
            }
            else
            {
                ViewBag.Error = "Mật khẩu cũ không đúng!";
                return View();
            }
        }

        [Authorize]
        public async Task<IActionResult> Logout()
        {
            // Xóa giỏ hàng khi logout (theo yêu cầu)
            HttpContext.Session.Remove("ShoppingCart");

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }
    }
}