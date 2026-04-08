using Dapper;
using Microsoft.Data.Sqlite;
using SV22T1020076.Models.Common;
using SV22T1020076.Models.Partner;
using SV22T1020076.DataLayers.Interfaces;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SV22T1020076.DataLayers.SQLite
{
    public class SupplierRepository : IGenericRepository<Supplier>
    {
        private readonly string _connectionString;

        public SupplierRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<PagedResult<Supplier>> ListAsync(PaginationSearchInput input)
        {
            var searchValue = input.SearchValue ?? "";
            if (!string.IsNullOrEmpty(searchValue))
                searchValue = "%" + searchValue + "%";

            using (var connection = new SqliteConnection(_connectionString))
            {
                var countSql = @"SELECT COUNT(*) FROM Suppliers 
                                 WHERE (@searchValue = '') OR (SupplierName LIKE @searchValue)";
                int rowCount = await connection.ExecuteScalarAsync<int>(countSql, new { searchValue = searchValue });

                var dataSql = @"SELECT * FROM Suppliers 
                                WHERE (@searchValue = '') OR (SupplierName LIKE @searchValue)
                                ORDER BY SupplierName";

                if (input.PageSize > 0)
                {
                    dataSql += " LIMIT @PageSize OFFSET (@Page - 1) * @PageSize";
                }

                var data = await connection.QueryAsync<Supplier>(dataSql, new
                {
                    searchValue = searchValue,
                    Page = input.Page,
                    PageSize = input.PageSize
                });

                return new PagedResult<Supplier>
                {
                    Page = input.Page,
                    PageSize = input.PageSize,
                    SearchValue = input.SearchValue,
                    RowCount = rowCount,
                    DataItems = data.ToList()
                };
            }
        }

        public async Task<Supplier?> GetAsync(int id)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"SELECT * FROM Suppliers WHERE SupplierID = @id";
                return await connection.QueryFirstOrDefaultAsync<Supplier>(sql, new { id = id });
            }
        }

        public async Task<int> AddAsync(Supplier data)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"INSERT INTO Suppliers(SupplierName, ContactName, Province, Address, Phone, Email)
                            VALUES(@SupplierName, @ContactName, @Province, @Address, @Phone, @Email);
                            SELECT last_insert_rowid();";
                var parameters = new
                {
                    SupplierName = data.SupplierName ?? "",
                    ContactName = data.ContactName ?? "",
                    Province = data.Province ?? "",
                    Address = data.Address ?? "",
                    Phone = data.Phone ?? "",
                    Email = data.Email ?? ""
                };
                return await connection.ExecuteScalarAsync<int>(sql, parameters);
            }
        }

        public async Task<bool> UpdateAsync(Supplier data)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"UPDATE Suppliers 
                            SET SupplierName = @SupplierName,
                                ContactName = @ContactName,
                                Province = @Province,
                                Address = @Address,
                                Phone = @Phone,
                                Email = @Email
                            WHERE SupplierID = @SupplierID";
                var parameters = new
                {
                    SupplierID = data.SupplierID,
                    SupplierName = data.SupplierName ?? "",
                    ContactName = data.ContactName ?? "",
                    Province = data.Province ?? "",
                    Address = data.Address ?? "",
                    Phone = data.Phone ?? "",
                    Email = data.Email ?? ""
                };
                return await connection.ExecuteAsync(sql, parameters) > 0;
            }
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"DELETE FROM Suppliers WHERE SupplierID = @id";
                return await connection.ExecuteAsync(sql, new { id = id }) > 0;
            }
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"SELECT CASE WHEN EXISTS(SELECT * FROM Products WHERE SupplierID = @id) THEN 1 ELSE 0 END;";
                return await connection.ExecuteScalarAsync<bool>(sql, new { id = id });
            }
        }
    }
}