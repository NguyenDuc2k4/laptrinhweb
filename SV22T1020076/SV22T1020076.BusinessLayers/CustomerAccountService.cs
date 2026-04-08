using SV22T1020076.DataLayers.Interfaces;
using SV22T1020076.DataLayers.SQLite;
using SV22T1020076.Models.Common;
using SV22T1020076.Models.Partner;
using System.Security.Cryptography;
using System.Text;

namespace SV22T1020076.BusinessLayers
{
    public static class CustomerAccountService
    {
        private static readonly ICustomerRepository customerDB;   // ← SỬA Ở ĐÂY

        static CustomerAccountService()
        {
            customerDB = new CustomerRepository(Configuration.ConnectionString);
        }

        public static async Task<Customer?> LoginAsync(string email, string password)
        {
            email = email.Trim();
            password = password.Trim();

            // BƯỚC 2: Lấy customer theo email
            var customer = await customerDB.GetByEmailAsync(email);
            if (customer == null)
                return null;

            // BƯỚC 3: So sánh password (chuẩn)
            string inputHash = HashMD5(password);
            if (!string.Equals(customer.Password, inputHash, StringComparison.OrdinalIgnoreCase))
                return null;

            // BƯỚC 4: Check lock
            if (customer.IsLocked == true)
                return null;

            return customer;
        }



        public static async Task<bool> RegisterAsync(Customer customer)
        {
            if (string.IsNullOrWhiteSpace(customer.Email) || string.IsNullOrWhiteSpace(customer.Password))
                return false;

            bool exists = await customerDB.ValidateEmailAsync(customer.Email.Trim());
            if (exists)
                return false;

            customer.Email = customer.Email.Trim();
            customer.Password = HashMD5(customer.Password.Trim());

            customer.IsLocked = false;   // ✔️ CHỈ CẦN CÁI NÀY

            int newId = await customerDB.AddAsync(customer);
            return newId > 0;
        }

        public static async Task<Customer?> GetCustomerAsync(int customerID)
        {
            return await customerDB.GetAsync(customerID);
        }

        public static async Task<bool> UpdateProfileAsync(Customer customer)
        {
            return await customerDB.UpdateAsync(customer);
        }

        public static async Task<bool> ChangePasswordAsync(int customerID, string oldPassword, string newPassword)
        {
            var customer = await customerDB.GetAsync(customerID);
            if (customer == null) return false;

            if (customer.Password != HashMD5(oldPassword.Trim()))
                return false;

            customer.Password = HashMD5(newPassword.Trim());
            return await customerDB.UpdateAsync(customer);
        }

        private static string HashMD5(string password)
        {
            using var md5 = MD5.Create();
            var bytes = Encoding.UTF8.GetBytes(password);
            var hash = md5.ComputeHash(bytes);
            return Convert.ToHexString(hash).ToLower();
        }
    }
}