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
    public class ShipperRepository : IGenericRepository<Shipper>
    {
        private readonly string _connectionString;

        public ShipperRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<PagedResult<Shipper>> ListAsync(PaginationSearchInput input)
        {
            var searchValue = input.SearchValue ?? "";
            if (!string.IsNullOrEmpty(searchValue))
                searchValue = "%" + searchValue + "%";

            using (var connection = new SqliteConnection(_connectionString))
            {
                var countSql = @"SELECT COUNT(*) FROM Shippers 
                                 WHERE (@searchValue = '') OR (ShipperName LIKE @searchValue)";
                int rowCount = await connection.ExecuteScalarAsync<int>(countSql, new { searchValue = searchValue });

                var dataSql = @"SELECT * FROM Shippers 
                                WHERE (@searchValue = '') OR (ShipperName LIKE @searchValue)
                                ORDER BY ShipperName";

                if (input.PageSize > 0)
                {
                    dataSql += " LIMIT @PageSize OFFSET (@Page - 1) * @PageSize";
                }

                var data = await connection.QueryAsync<Shipper>(dataSql, new
                {
                    searchValue = searchValue,
                    Page = input.Page,
                    PageSize = input.PageSize
                });

                return new PagedResult<Shipper>
                {
                    Page = input.Page,
                    PageSize = input.PageSize,
                    SearchValue = input.SearchValue,
                    RowCount = rowCount,
                    DataItems = data.ToList()
                };
            }
        }

        public async Task<Shipper?> GetAsync(int id)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"SELECT * FROM Shippers WHERE ShipperID = @id";
                return await connection.QueryFirstOrDefaultAsync<Shipper>(sql, new { id = id });
            }
        }

        public async Task<int> AddAsync(Shipper data)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"INSERT INTO Shippers(ShipperName, Phone)
                            VALUES(@ShipperName, @Phone);
                            SELECT last_insert_rowid();";
                var parameters = new
                {
                    ShipperName = data.ShipperName ?? "",
                    Phone = data.Phone ?? ""
                };
                return await connection.ExecuteScalarAsync<int>(sql, parameters);
            }
        }

        public async Task<bool> UpdateAsync(Shipper data)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"UPDATE Shippers 
                            SET ShipperName = @ShipperName,
                                Phone = @Phone
                            WHERE ShipperID = @ShipperID";
                var parameters = new
                {
                    ShipperID = data.ShipperID,
                    ShipperName = data.ShipperName ?? "",
                    Phone = data.Phone ?? ""
                };
                return await connection.ExecuteAsync(sql, parameters) > 0;
            }
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"DELETE FROM Shippers WHERE ShipperID = @id";
                return await connection.ExecuteAsync(sql, new { id = id }) > 0;
            }
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"SELECT CASE WHEN EXISTS(SELECT * FROM Orders WHERE ShipperID = @id) THEN 1 ELSE 0 END;";
                return await connection.ExecuteScalarAsync<bool>(sql, new { id = id });
            }
        }
    }
}