using Dapper;
using Microsoft.Data.Sqlite;
using SV22T1020076.Models.Security;

namespace SV22T1020076.DataLayers.SQLite
{
    /// <summary>
    /// Các nghiệp vụ liên quan đến tài khoản của Khách hàng
    /// </summary>
    public class CustomerAccountRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Khởi tạo kho dữ liệu tài khoản khách hàng
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối</param>
        public CustomerAccountRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Xác thực tài khoản khách hàng
        /// </summary>
        /// <param name="userName">Tên đăng nhập (Email)</param>
        /// <param name="password">Mật khẩu</param>
        /// <returns>Thông tin tài khoản nếu thành công, null nếu thất bại</returns>
        public UserAccount? Authorize(string userName, string password)
        {
            UserAccount? data = null;
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"SELECT CustomerID AS UserId, 
                                   Email AS UserName, 
                                   CustomerName AS DisplayName, 
                                   Email, 
                                   '' AS Photo, 
                                   '' AS RoleNames
                            FROM Customers 
                            WHERE Email = @Email AND Password = @Password AND IsLocked = 0";

                var parameters = new { Email = userName, Password = password };
                data = connection.QueryFirstOrDefault<UserAccount>(sql, parameters);
            }
            return data;
        }

        /// <summary>
        /// Đổi mật khẩu khách hàng
        /// </summary>
        /// <param name="userName">Tên đăng nhập (Email)</param>
        /// <param name="oldPassword">Mật khẩu cũ</param>
        /// <param name="newPassword">Mật khẩu mới</param>
        /// <returns>True nếu thành công, False nếu sai mật khẩu cũ</returns>
        public bool ChangePassword(string userName, string oldPassword, string newPassword)
        {
            bool result = false;
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"UPDATE Customers 
                            SET Password = @NewPassword 
                            WHERE Email = @Email AND Password = @OldPassword";

                var parameters = new
                {
                    Email = userName,
                    OldPassword = oldPassword,
                    NewPassword = newPassword
                };

                result = connection.Execute(sql, parameters) > 0;
            }
            return result;
        }

        /// <summary>
        /// Đặt lại mật khẩu khách hàng (Admin dùng)
        /// </summary>
        /// <param name="customerId">Mã khách hàng</param>
        /// <param name="newPassword">Mật khẩu mới</param>
        /// <returns>True nếu thành công</returns>
        public bool ResetPassword(int customerId, string newPassword)
        {
            bool result = false;
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"UPDATE Customers 
                            SET Password = @NewPassword 
                            WHERE CustomerID = @CustomerID";

                var parameters = new
                {
                    CustomerID = customerId,
                    NewPassword = newPassword
                };

                result = connection.Execute(sql, parameters) > 0;
            }
            return result;
        }
    }
}