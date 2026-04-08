using Dapper;
using Microsoft.Data.Sqlite;
using SV22T1020076.DataLayers.Interfaces;
using SV22T1020076.Models.DataDictionary;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SV22T1020076.DataLayers.SQLite
{
    public class ProvinceRepository : IDataDictionaryRepository<Province>
    {
        private readonly string _connectionString;

        public ProvinceRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<int> CountAsync(string searchValue = "")
        {
            if (!string.IsNullOrEmpty(searchValue))
                searchValue = "%" + searchValue + "%";

            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"SELECT COUNT(*) FROM Provinces
                            WHERE (@searchValue = '') OR (ProvinceName LIKE @searchValue)";

                return await connection.ExecuteScalarAsync<int>(sql, new { searchValue });
            }
        }

        public async Task<bool> InUsedAsync(string provinceName)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"SELECT CASE
                                WHEN EXISTS(SELECT * FROM Customers WHERE Province = @provinceName)
                                  OR EXISTS(SELECT * FROM Suppliers WHERE Province = @provinceName)
                                THEN 1 ELSE 0 END;";

                return await connection.ExecuteScalarAsync<bool>(sql, new { provinceName });
            }
        }

        public async Task<List<Province>> ListAsync()
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                // Đã xóa ProvinceID, chỉ select ProvinceName theo đúng DB thực tế
                var sql = @"SELECT 
                                ProvinceName 
                            FROM Provinces 
                            ORDER BY ProvinceName";

                var data = await connection.QueryAsync<Province>(sql);
                return data.ToList();
            }
        }
    }
}