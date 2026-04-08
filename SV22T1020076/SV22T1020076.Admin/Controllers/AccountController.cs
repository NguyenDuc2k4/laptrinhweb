using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using SV22T1020076.BusinessLayers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace SV22T1020076.Admin.Controllers
{
    public class AccountController : Controller
    {
        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string userName, string password)
        {
            ViewBag.UserName = userName;

            if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("", "Vui lòng nhập đầy đủ thông tin đăng nhập");
                return View();
            }

            var userAccount = await UserAccountService.AuthorizeAsync(userName, password);

            if (userAccount == null)
            {
                ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng");
                return View();
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, userAccount.UserId.ToString()),
                new Claim(nameof(WebUserData.UserId), userAccount.UserId.ToString()),
                new Claim(nameof(WebUserData.UserName), userAccount.UserName ?? ""),
                new Claim(nameof(WebUserData.DisplayName), userAccount.DisplayName ?? ""),
                new Claim(nameof(WebUserData.Email), userAccount.UserName ?? ""),
                new Claim(nameof(WebUserData.Photo), "") // nếu chưa có ảnh
            };

            if (!string.IsNullOrEmpty(userAccount.RoleNames))
            {
                var roles = userAccount.RoleNames.Split(';', StringSplitOptions.RemoveEmptyEntries);
                foreach (var role in roles)
                {
                    claims.Add(new Claim(ClaimTypes.Role, role.Trim()));
                }
            }

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        // ✅ Bổ sung ChangePassword

        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            // 1. Validate
            if (string.IsNullOrWhiteSpace(oldPassword))
                ModelState.AddModelError("oldPassword", "Chưa nhập mật khẩu cũ");

            if (string.IsNullOrWhiteSpace(newPassword))
                ModelState.AddModelError("newPassword", "Chưa nhập mật khẩu mới");

            if (newPassword != confirmPassword)
                ModelState.AddModelError("confirmPassword", "Mật khẩu xác nhận không đúng");

            if (!ModelState.IsValid)
                return View();

            // 2. Lấy user đang login
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return RedirectToAction("Login");

            // 3. Lấy user từ DB
            var user = await UserAccountService.GetUserByIdAsync(int.Parse(userId));
            if (user == null)
                return RedirectToAction("Login");

            // 4. Check mật khẩu cũ
            string oldHash = HashMD5(oldPassword);
            if (!string.Equals(user.Password, oldHash, StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError("oldPassword", "Mật khẩu cũ không đúng");
                return View();
            }

            // 5. Update mật khẩu mới (❌ KHÔNG hash ở Controller)
            await UserAccountService.ChangePasswordAsync(user.EmployeeID, newPassword);

            TempData["Success"] = "Đổi mật khẩu thành công";
            return RedirectToAction("Index", "Home");
        }

        // Hàm HashMD5 (chỉ dùng để check mật khẩu cũ)
        private static string HashMD5(string password)
        {
            using var md5 = MD5.Create();
            var bytes = Encoding.UTF8.GetBytes(password);
            var hash = md5.ComputeHash(bytes);
            return Convert.ToHexString(hash).ToLower();
        }
    }
}
