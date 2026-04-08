using Dapper;
using Microsoft.Data.Sqlite;
using SV22T1020076.Models.Security;

namespace SV22T1020076.DataLayers.SQLite
{
    /// <summary>
    /// Các nghiệp vụ liên quan đến tài khoản của Nhân viên
    /// </summary>
    public class EmployeeAccountRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Khởi tạo kho dữ liệu tài khoản nhân viên
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối</param>
        public EmployeeAccountRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Xác thực tài khoản nhân viên
        /// </summary>
        /// <param name="userName">Tên đăng nhập (Email)</param>
        /// <param name="password">Mật khẩu</param>
        /// <returns>Thông tin tài khoản nếu thành công, null nếu thất bại</returns>
        public UserAccount? Authorize(string userName, string password)
        {
            UserAccount? data = null;
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"SELECT EmployeeID AS UserId, 
                                   Email AS UserName, 
                                   FullName AS DisplayName, 
                                   Email, 
                                   Photo, 
                                   RoleNames
                            FROM Employees 
                            WHERE Email = @Email AND Password = @Password AND IsWorking = 1";

                var parameters = new { Email = userName, Password = password };
                data = connection.QueryFirstOrDefault<UserAccount>(sql, parameters);
            }
            return data;
        }

        /// <summary>
        /// Đổi mật khẩu nhân viên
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
                var sql = @"UPDATE Employees 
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
    }
}