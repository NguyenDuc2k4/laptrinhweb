using Dapper;
using Microsoft.Data.Sqlite;
using SV22T1020076.DataLayers.Interfaces;
using SV22T1020076.Models.Common;
using SV22T1020076.Models.Sales;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SV22T1020076.DataLayers.SQLite
{
    public class OrderRepository : IOrderRepository
    {
        private readonly string _connectionString;

        public OrderRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<PagedResult<OrderViewInfo>> ListAsync(OrderSearchInput input)
        {
            var searchValue = input.SearchValue ?? "";
            if (!string.IsNullOrEmpty(searchValue))
                searchValue = "%" + searchValue + "%";

            using (var connection = new SqliteConnection(_connectionString))
            {
                // 1. Dựng khung điều kiện cố định
                string conditionSql = @"(@Status = 0 OR o.Status = @Status)
                                   AND (@searchValue = '' OR c.CustomerName LIKE @searchValue OR c.ContactName LIKE @searchValue OR o.DeliveryAddress LIKE @searchValue)";

                // 2. Chèn thêm điều kiện Ngày tháng một cách linh hoạt
                if (input.FromTime.HasValue)
                {
                    conditionSql += " AND o.OrderTime >= @FromTime";
                }

                DateTime? finalToTime = input.ToTime;
                if (input.ToTime.HasValue)
                {
                    // Nếu nhập vào đến ngày 15/12/2024, ta phải tính thành <= 15/12/2024 23:59:59 
                    // Nếu không nó sẽ tự hiểu là <= 15/12/2024 00:00:00 (làm mất các đơn hàng trong ngày 15)
                    finalToTime = input.ToTime.Value.Date.AddDays(1).AddTicks(-1);
                    conditionSql += " AND o.OrderTime <= @ToTime";
                }

                // ==================== ĐẾM SỐ LƯỢNG (COUNT) ====================
                var countSql = $@"SELECT COUNT(*) 
                                 FROM Orders as o
                                 LEFT JOIN Customers as c ON o.CustomerID = c.CustomerID
                                 LEFT JOIN Employees as e ON o.EmployeeID = e.EmployeeID
                                 LEFT JOIN Shippers as s ON o.ShipperID = s.ShipperID
                                 WHERE {conditionSql}";

                int rowCount = await connection.ExecuteScalarAsync<int>(countSql, new
                {
                    Status = input.Status,
                    searchValue = searchValue,
                    FromTime = input.FromTime,
                    ToTime = finalToTime
                });

                // ==================== LẤY DANH SÁCH DỮ LIỆU ====================
                var dataSql = $@"SELECT o.*, 
                                       c.CustomerName, c.ContactName as CustomerContactName, c.Address as CustomerAddress, c.Phone as CustomerPhone, c.Email as CustomerEmail,
                                       e.FullName as EmployeeName,
                                       s.ShipperName, s.Phone as ShipperPhone
                                FROM Orders as o
                                LEFT JOIN Customers as c ON o.CustomerID = c.CustomerID
                                LEFT JOIN Employees as e ON o.EmployeeID = e.EmployeeID
                                LEFT JOIN Shippers as s ON o.ShipperID = s.ShipperID
                                WHERE {conditionSql}
                                ORDER BY o.OrderTime DESC";

                if (input.PageSize > 0)
                {
                    dataSql += " LIMIT @PageSize OFFSET (@Page - 1) * @PageSize";
                }

                var data = await connection.QueryAsync<OrderViewInfo>(dataSql, new
                {
                    Status = input.Status,
                    searchValue = searchValue,
                    FromTime = input.FromTime,
                    ToTime = finalToTime,
                    Page = input.Page,
                    PageSize = input.PageSize
                });

                return new PagedResult<OrderViewInfo>
                {
                    Page = input.Page,
                    PageSize = input.PageSize,
                    SearchValue = input.SearchValue,
                    RowCount = rowCount,
                    DataItems = data.ToList()
                };
            }
        }

        public async Task<OrderViewInfo?> GetAsync(int orderID)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"SELECT o.*, 
                                   c.CustomerName, c.ContactName as CustomerContactName, c.Address as CustomerAddress, c.Phone as CustomerPhone, c.Email as CustomerEmail,
                                   e.FullName as EmployeeName,
                                   s.ShipperName, s.Phone as ShipperPhone
                            FROM Orders as o
                            LEFT JOIN Customers as c ON o.CustomerID = c.CustomerID
                            LEFT JOIN Employees as e ON o.EmployeeID = e.EmployeeID
                            LEFT JOIN Shippers as s ON o.ShipperID = s.ShipperID
                            WHERE o.OrderID = @orderID";

                return await connection.QueryFirstOrDefaultAsync<OrderViewInfo>(sql, new { orderID });
            }
        }

        public async Task<int> AddAsync(Order data)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"INSERT INTO Orders(CustomerID, OrderTime, DeliveryProvince, DeliveryAddress, EmployeeID, Status)
                            VALUES(@CustomerID, @OrderTime, @DeliveryProvince, @DeliveryAddress, @EmployeeID, @Status);
                            SELECT last_insert_rowid();";

                return await connection.ExecuteScalarAsync<int>(sql, data);
            }
        }

        public async Task<bool> UpdateAsync(Order data)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"UPDATE Orders
                            SET CustomerID = @CustomerID,
                                OrderTime = @OrderTime,
                                DeliveryProvince = @DeliveryProvince,
                                DeliveryAddress = @DeliveryAddress,
                                EmployeeID = @EmployeeID,
                                AcceptTime = @AcceptTime,
                                ShipperID = @ShipperID,
                                ShippedTime = @ShippedTime,
                                FinishedTime = @FinishedTime,
                                Status = @Status
                            WHERE OrderID = @OrderID";

                return await connection.ExecuteAsync(sql, data) > 0;
            }
        }

        public async Task<bool> DeleteAsync(int orderID)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"DELETE FROM OrderDetails WHERE OrderID = @orderID;
                            DELETE FROM Orders WHERE OrderID = @orderID;";

                return await connection.ExecuteAsync(sql, new { orderID }) > 0;
            }
        }

        public async Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"SELECT od.*, p.ProductName, p.Photo, p.Unit
                            FROM OrderDetails AS od
                            JOIN Products AS p ON od.ProductID = p.ProductID
                            WHERE od.OrderID = @orderID";

                var data = await connection.QueryAsync<OrderDetailViewInfo>(sql, new { orderID });
                return data.ToList();
            }
        }

        public async Task<OrderDetailViewInfo?> GetDetailAsync(int orderID, int productID)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"SELECT od.*, p.ProductName, p.Photo, p.Unit
                            FROM OrderDetails AS od
                            JOIN Products AS p ON od.ProductID = p.ProductID
                            WHERE od.OrderID = @orderID AND od.ProductID = @productID";

                return await connection.QueryFirstOrDefaultAsync<OrderDetailViewInfo>(
                    sql,
                    new { orderID, productID }
                );
            }
        }

        public async Task<bool> AddDetailAsync(OrderDetail data)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"INSERT INTO OrderDetails(OrderID, ProductID, Quantity, SalePrice)
                            VALUES(@OrderID, @ProductID, @Quantity, @SalePrice)";

                return await connection.ExecuteAsync(sql, data) > 0;
            }
        }

        public async Task<bool> UpdateDetailAsync(OrderDetail data)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"UPDATE OrderDetails
                            SET Quantity = @Quantity, SalePrice = @SalePrice
                            WHERE OrderID = @OrderID AND ProductID = @ProductID";

                return await connection.ExecuteAsync(sql, data) > 0;
            }
        }

        public async Task<bool> DeleteDetailAsync(int orderID, int productID)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"DELETE FROM OrderDetails 
                            WHERE OrderID = @OrderID AND ProductID = @ProductID";

                return await connection.ExecuteAsync(sql, new
                {
                    OrderID = orderID,
                    ProductID = productID
                }) > 0;
            }
        }
    }
}