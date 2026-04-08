using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.Sqlite;
using SV22T1020076.Models.Catalog;
using SV22T1020076.Models.Common;
using SV22T1020076.DataLayers.Interfaces;

namespace SV22T1020076.DataLayers.SQLite
{
    /// <summary>
    /// Các thao tác kết nối cơ sở dữ liệu cho bảng Categories (Loại hàng)
    /// </summary>
    public class CategoryRepository : IGenericRepository<Category>
    {
        private readonly string _connectionString;

        public CategoryRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<int> CountAsync(string searchValue = "")
        {
            int count = 0;
            if (!string.IsNullOrEmpty(searchValue))
                searchValue = "%" + searchValue + "%";

            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"SELECT COUNT(*) FROM Categories 
                            WHERE (@searchValue = '') OR (CategoryName LIKE @searchValue)";
                var parameters = new { searchValue = searchValue };
                count = await connection.ExecuteScalarAsync<int>(sql, parameters);
            }
            return count;
        }

        public async Task<PagedResult<Category>> ListAsync(PaginationSearchInput input)
        {
            var searchValue = input.SearchValue ?? "";
            if (!string.IsNullOrEmpty(searchValue))
                searchValue = "%" + searchValue + "%";

            using (var connection = new SqliteConnection(_connectionString))
            {
                var countSql = @"SELECT COUNT(*) FROM Categories 
                                 WHERE (@searchValue = '') OR (CategoryName LIKE @searchValue)";
                int rowCount = await connection.ExecuteScalarAsync<int>(countSql, new { searchValue = searchValue });

                var dataSql = @"SELECT * FROM Categories 
                                WHERE (@searchValue = '') OR (CategoryName LIKE @searchValue)
                                ORDER BY CategoryName";

                // Phân trang chuẩn SQLite
                if (input.PageSize > 0)
                {
                    dataSql += " LIMIT @PageSize OFFSET (@Page - 1) * @PageSize";
                }

                var data = await connection.QueryAsync<Category>(dataSql, new
                {
                    searchValue = searchValue,
                    Page = input.Page,
                    PageSize = input.PageSize
                });

                return new PagedResult<Category>
                {
                    Page = input.Page,
                    PageSize = input.PageSize,
                    SearchValue = input.SearchValue,
                    RowCount = rowCount,
                    DataItems = data.ToList()
                };
            }
        }

        public async Task<Category?> GetAsync(int id)
        {
            Category? data = null;
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"SELECT * FROM Categories WHERE CategoryID = @categoryId";
                var parameters = new { categoryId = id };
                data = await connection.QueryFirstOrDefaultAsync<Category>(sql, parameters);
            }
            return data;
        }

        public async Task<int> AddAsync(Category data)
        {
            int id = 0;
            using (var connection = new SqliteConnection(_connectionString))
            {
                // Chuẩn SQLite dùng last_insert_rowid()
                var sql = @"INSERT INTO Categories(CategoryName, Description)
                            VALUES(@CategoryName, @Description);
                            SELECT last_insert_rowid();";

                var parameters = new
                {
                    CategoryName = data.CategoryName ?? "",
                    Description = data.Description ?? ""
                };

                id = await connection.ExecuteScalarAsync<int>(sql, parameters);
            }
            return id;
        }

        public async Task<bool> UpdateAsync(Category data)
        {
            bool result = false;
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"UPDATE Categories 
                            SET CategoryName = @CategoryName,
                                Description = @Description
                            WHERE CategoryID = @CategoryID";

                var parameters = new
                {
                    CategoryID = data.CategoryID,
                    CategoryName = data.CategoryName ?? "",
                    Description = data.Description ?? ""
                };

                result = await connection.ExecuteAsync(sql, parameters) > 0;
            }
            return result;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            bool result = false;
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"DELETE FROM Categories WHERE CategoryID = @categoryId";
                var parameters = new { categoryId = id };

                result = await connection.ExecuteAsync(sql, parameters) > 0;
            }
            return result;
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            bool result = false;
            using (var connection = new SqliteConnection(_connectionString))
            {
                // Đã chuyển thành chuẩn CASE WHEN của SQLite
                var sql = @"SELECT CASE WHEN EXISTS(SELECT * FROM Products WHERE CategoryID = @categoryId) THEN 1 ELSE 0 END;";
                var parameters = new { categoryId = id };

                result = await connection.ExecuteScalarAsync<bool>(sql, parameters);
            }
            return result;
        }
    }
}