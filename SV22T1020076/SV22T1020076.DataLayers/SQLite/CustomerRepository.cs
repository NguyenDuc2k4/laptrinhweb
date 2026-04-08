using Dapper;
using Microsoft.Data.Sqlite;
using SV22T1020076.Models.Common;
using SV22T1020076.Models.Partner;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SV22T1020076.DataLayers.Interfaces;

namespace SV22T1020076.DataLayers.SQLite
{
    public class CustomerRepository : ICustomerRepository
    {
        private readonly string _connectionString;

        public CustomerRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<PagedResult<Customer>> ListAsync(PaginationSearchInput input)
        {
            var searchValue = (input.SearchValue ?? "").Trim();
            string likeValue = string.IsNullOrEmpty(searchValue) ? "" : "%" + searchValue + "%";

            using (var connection = new SqliteConnection(_connectionString))
            {
                var countSql = @"SELECT COUNT(*) FROM Customers
                                 WHERE (@searchValue = '') 
                                    OR (CustomerName LIKE @likeValue) 
                                    OR (Email LIKE @likeValue)";

                int rowCount = await connection.ExecuteScalarAsync<int>(countSql, new
                {
                    searchValue = searchValue,
                    likeValue = likeValue
                });

                var dataSql = @"SELECT * FROM Customers
                                WHERE (@searchValue = '') 
                                   OR (CustomerName LIKE @likeValue) 
                                   OR (Email LIKE @likeValue)";

                if (input.PageSize > 0)
                {
                    dataSql += " LIMIT @PageSize OFFSET (@Page - 1) * @PageSize";
                }

                var data = await connection.QueryAsync<Customer>(dataSql, new
                {
                    searchValue = searchValue,
                    likeValue = likeValue,
                    Page = input.Page,
                    PageSize = input.PageSize
                });

                return new PagedResult<Customer>
                {
                    Page = input.Page,
                    PageSize = input.PageSize,
                    SearchValue = input.SearchValue,
                    RowCount = rowCount,
                    DataItems = data.ToList()
                };
            }
        }

        public async Task<Customer?> GetAsync(int id)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"SELECT * FROM Customers WHERE CustomerID = @id";
                return await connection.QueryFirstOrDefaultAsync<Customer>(sql, new { id = id });
            }
        }

        public async Task<Customer?> GetByEmailAsync(string email)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"SELECT * FROM Customers 
                            WHERE LOWER(TRIM(Email)) = LOWER(TRIM(@email))";

                return await connection.QueryFirstOrDefaultAsync<Customer>(sql, new { email });
            }
        }

        public async Task<int> AddAsync(Customer data)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"INSERT INTO Customers 
                            (CustomerName, ContactName, Province, Address, Phone, Email, Password, IsLocked)
                            VALUES 
                            (@CustomerName, @ContactName, @Province, @Address, @Phone, @Email, @Password, @IsLocked);
                            SELECT last_insert_rowid();";

                var parameters = new
                {
                    CustomerName = data.CustomerName ?? "",
                    ContactName = data.ContactName ?? "",
                    Province = data.Province ?? "",
                    Address = data.Address ?? "",
                    Phone = data.Phone ?? "",
                    Email = data.Email ?? "",
                    Password = data.Password ?? "",
                    IsLocked = data.IsLocked ?? false
                };

                return await connection.ExecuteScalarAsync<int>(sql, parameters);
            }
        }

        public async Task<bool> UpdateAsync(Customer data)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"UPDATE Customers
                            SET CustomerName = @CustomerName,
                                ContactName = @ContactName,
                                Province = @Province,
                                Address = @Address,
                                Phone = @Phone,
                                Email = @Email,
                                Password = @Password,
                                IsLocked = @IsLocked
                            WHERE CustomerID = @CustomerID";

                var parameters = new
                {
                    CustomerID = data.CustomerID,
                    CustomerName = data.CustomerName ?? "",
                    ContactName = data.ContactName ?? "",
                    Province = data.Province ?? "",
                    Address = data.Address ?? "",
                    Phone = data.Phone ?? "",
                    Email = data.Email ?? "",
                    Password = data.Password ?? "",
                    IsLocked = data.IsLocked ?? false
                };

                return await connection.ExecuteAsync(sql, parameters) > 0;
            }
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"DELETE FROM Customers WHERE CustomerID = @id";
                return await connection.ExecuteAsync(sql, new { id = id }) > 0;
            }
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"SELECT CASE WHEN EXISTS(SELECT 1 FROM Orders WHERE CustomerID = @id) THEN 1 ELSE 0 END;";
                return await connection.ExecuteScalarAsync<bool>(sql, new { id = id });
            }
        }

        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"SELECT CASE WHEN EXISTS(SELECT 1 FROM Customers 
                                                    WHERE Email = @email AND CustomerID <> @id) 
                           THEN 1 ELSE 0 END;";
                return await connection.ExecuteScalarAsync<bool>(sql, new { email = email, id = id });
            }
        }
    }
}
