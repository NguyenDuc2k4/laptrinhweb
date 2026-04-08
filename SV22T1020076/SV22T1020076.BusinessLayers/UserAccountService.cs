using System.Security.Cryptography;
using System.Text;
using SV22T1020076.DataLayers.Interfaces;
using SV22T1020076.DataLayers.SQLite;
using SV22T1020076.Models.HR;
using SV22T1020076.Models.Security;

namespace SV22T1020076.BusinessLayers
{
    public static class UserAccountService
    {
        private static readonly IEmployeeRepository employeeDB;

        static UserAccountService()
        {
            employeeDB = new EmployeeRepository(Configuration.ConnectionString);
        }

        public static async Task<UserAccount?> AuthorizeAsync(string userName, string password)
        {
            // 1. Hash password
            string inputHash = HashMD5(password);

            // 2. Tìm user theo email (chuẩn)
            var user = await employeeDB.GetByEmailAsync(userName);
            if (user == null)
                return null;

            // 3. So sánh password
            if (!string.Equals(user.Password, inputHash, StringComparison.OrdinalIgnoreCase))
                return null;

            // 4. Map sang UserAccount
            return new UserAccount()
            {
                UserId = user.EmployeeID.ToString(),
                UserName = user.Email,
                DisplayName = user.FullName,
                RoleNames = user.RoleNames
            };
        }

        public static async Task<bool> ChangePasswordAsync(int userId, string newPassword)
        {
            string newHash = HashMD5(newPassword);
            return await employeeDB.UpdatePasswordAsync(userId, newHash);
        }

        private static string HashMD5(string password)
        {
            using var md5 = MD5.Create();
            var bytes = Encoding.UTF8.GetBytes(password);
            var hash = md5.ComputeHash(bytes);
            return Convert.ToHexString(hash).ToLower();
        }

        public static async Task<Employee?> GetUserByIdAsync(int id)
        {
            return await employeeDB.GetAsync(id);
        }
    }
}
