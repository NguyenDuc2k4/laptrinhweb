using SV22T1020076.DataLayers.Interfaces;
using SV22T1020076.DataLayers.SQLite;
using SV22T1020076.Models.Security;

namespace SV22T1020076.BusinessLayers
{
    /// <summary>
    /// Cung cấp các chức năng liên quan đến bảo mật cho hệ thống (đăng nhập, đổi mật khẩu tài khoản nhân viên)
    /// </summary>
    public static class SecurityDataService
    {
        private static readonly EmployeeAccountRepository employeeAccountDB;
        private static readonly CustomerAccountRepository customerAccountDB;

        static SecurityDataService()
        {
            employeeAccountDB = new EmployeeAccountRepository(Configuration.ConnectionString);
            customerAccountDB = new CustomerAccountRepository(Configuration.ConnectionString);
        }

        #region NHÂN VIÊN (ADMIN)
        /// <summary>
        /// Xác thực tài khoản nhân viên (dùng cho Admin)
        /// </summary>
        /// <param name="userName">Email đăng nhập</param>
        /// <param name="password">Mật khẩu</param>
        /// <returns>Thông tin UserAccount nếu hợp lệ, null nếu sai</returns>
        public static UserAccount? Authorize(string userName, string password)
        {
            return employeeAccountDB.Authorize(userName, password);
        }

        /// <summary>
        /// Đổi mật khẩu tài khoản nhân viên
        /// </summary>
        /// <param name="userName">Email đăng nhập</param>
        /// <param name="oldPassword">Mật khẩu cũ</param>
        /// <param name="newPassword">Mật khẩu mới</param>
        /// <returns>True nếu thành công, False nếu sai mật khẩu cũ</returns>
        public static bool ChangePassword(string userName, string oldPassword, string newPassword)
        {
            return employeeAccountDB.ChangePassword(userName, oldPassword, newPassword);
        }
        #endregion

        #region KHÁCH HÀNG (SHOP)
        /// <summary>
        /// Xác thực tài khoản khách hàng (dùng cho Shop)
        /// </summary>
        /// <param name="userName">Email đăng nhập</param>
        /// <param name="password">Mật khẩu</param>
        /// <returns>Thông tin UserAccount nếu hợp lệ, null nếu sai</returns>
        public static UserAccount? AuthorizeCustomer(string userName, string password)
        {
            return customerAccountDB.Authorize(userName, password);
        }

        /// <summary>
        /// Đổi mật khẩu tài khoản khách hàng
        /// </summary>
        /// <param name="userName">Email đăng nhập</param>
        /// <param name="oldPassword">Mật khẩu cũ</param>
        /// <param name="newPassword">Mật khẩu mới</param>
        /// <returns>True nếu thành công, False nếu sai mật khẩu cũ</returns>
        public static bool ChangeCustomerPassword(string userName, string oldPassword, string newPassword)
        {
            return customerAccountDB.ChangePassword(userName, oldPassword, newPassword);
        }
        #endregion
    }
}

