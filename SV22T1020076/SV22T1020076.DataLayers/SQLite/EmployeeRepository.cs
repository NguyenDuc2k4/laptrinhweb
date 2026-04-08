using Dapper;
using Microsoft.Data.Sqlite;
using SV22T1020076.DataLayers.Interfaces;
using SV22T1020076.Models.Common;
using SV22T1020076.Models.HR;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SV22T1020076.DataLayers.SQLite
{
    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly string _connectionString;

        public EmployeeRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public int Count(string searchValue = "")
        {
            int count = 0;
            if (!string.IsNullOrEmpty(searchValue))
                searchValue = "%" + searchValue + "%";

            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"SELECT COUNT(*) FROM Employees 
                            WHERE (@searchValue = '') OR (FullName LIKE @searchValue)";
                count = connection.ExecuteScalar<int>(sql, new { searchValue = searchValue });
            }
            return count;
        }

        public async Task<PagedResult<Employee>> ListAsync(PaginationSearchInput input)
        {
            var searchValue = input.SearchValue ?? "";
            if (!string.IsNullOrEmpty(searchValue))
                searchValue = "%" + searchValue + "%";

            using (var connection = new SqliteConnection(_connectionString))
            {
                var countSql = @"SELECT COUNT(*) FROM Employees 
                                 WHERE (@searchValue = '') OR (FullName LIKE @searchValue)";
                int rowCount = await connection.ExecuteScalarAsync<int>(countSql, new { searchValue = searchValue });

                var dataSql = @"SELECT * FROM Employees 
                                WHERE (@searchValue = '') OR (FullName LIKE @searchValue)
                                ORDER BY FullName";

                if (input.PageSize > 0)
                {
                    dataSql += " LIMIT @PageSize OFFSET (@Page - 1) * @PageSize";
                }

                var data = await connection.QueryAsync<Employee>(dataSql, new
                {
                    searchValue = searchValue,
                    Page = input.Page,
                    PageSize = input.PageSize
                });

                return new PagedResult<Employee>
                {
                    Page = input.Page,
                    PageSize = input.PageSize,
                    SearchValue = input.SearchValue,
                    RowCount = rowCount,
                    DataItems = data.ToList()
                };
            }
        }

        public async Task<Employee?> GetAsync(int id)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"SELECT * FROM Employees WHERE EmployeeID = @employeeId";
                return await connection.QueryFirstOrDefaultAsync<Employee>(sql, new { employeeId = id });
            }
        }

        // ✅ Bổ sung: lấy Employee theo email
        public async Task<Employee?> GetByEmailAsync(string email)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"SELECT * FROM Employees
                            WHERE LOWER(TRIM(Email)) = LOWER(TRIM(@email))";

                return await connection.QueryFirstOrDefaultAsync<Employee>(sql, new { email });
            }
        }

        public async Task<int> AddAsync(Employee data)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"INSERT INTO Employees(FullName, BirthDate, Address, Phone, Email, Password, Photo, IsWorking, RoleNames)
                            VALUES(@FullName, @BirthDate, @Address, @Phone, @Email, @Password, @Photo, @IsWorking, @RoleNames);
                            SELECT last_insert_rowid();";

                var parameters = new
                {
                    FullName = data.FullName ?? "",
                    BirthDate = data.BirthDate,
                    Address = data.Address ?? "",
                    Phone = data.Phone ?? "",
                    Email = data.Email ?? "",
                    Password = data.Password ?? "",
                    Photo = data.Photo ?? "",
                    IsWorking = data.IsWorking,
                    RoleNames = data.RoleNames ?? ""
                };

                return await connection.ExecuteScalarAsync<int>(sql, parameters);
            }
        }

        public async Task<bool> UpdateAsync(Employee data)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"UPDATE Employees 
                            SET FullName = @FullName,
                                BirthDate = @BirthDate,
                                Address = @Address,
                                Phone = @Phone,
                                Email = @Email,
                                Photo = @Photo,
                                IsWorking = @IsWorking,
                                RoleNames = @RoleNames
                            WHERE EmployeeID = @EmployeeID";

                return await connection.ExecuteAsync(sql, data) > 0;
            }
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"DELETE FROM Employees WHERE EmployeeID = @employeeId";
                return await connection.ExecuteAsync(sql, new { employeeId = id }) > 0;
            }
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"SELECT CASE 
                                WHEN EXISTS(SELECT 1 FROM Orders WHERE EmployeeID = @employeeId) 
                                THEN 1 ELSE 0 END;";

                return await connection.ExecuteScalarAsync<bool>(sql, new { employeeId = id });
            }
        }

        public async Task<bool> UpdateRoleAsync(int id, string roleNames)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"UPDATE Employees 
                            SET RoleNames = @roleNames 
                            WHERE EmployeeID = @employeeId";

                return await connection.ExecuteAsync(sql, new { employeeId = id, roleNames = roleNames ?? "" }) > 0;
            }
        }

        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"SELECT COUNT(*) FROM Employees 
                            WHERE Email = @Email AND EmployeeID <> @EmployeeID";

                int count = await connection.ExecuteScalarAsync<int>(sql, new
                {
                    Email = email,
                    EmployeeID = id
                });

                return count == 0;
            }
        }

        // ✅ Bổ sung: cập nhật mật khẩu
        public async Task<bool> UpdatePasswordAsync(int userId, string password)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"UPDATE Employees 
                            SET Password = @password 
                            WHERE EmployeeID = @userId";

                return await connection.ExecuteAsync(sql, new { userId, password }) > 0;
            }
        }
    }
}
