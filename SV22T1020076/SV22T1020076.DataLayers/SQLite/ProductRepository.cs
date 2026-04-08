using Dapper;
using Microsoft.Data.Sqlite;
using SV22T1020076.DataLayers.Interfaces;
using SV22T1020076.Models.Catalog;
using SV22T1020076.Models.Common;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SV22T1020076.DataLayers.SQLite
{
    public class ProductRepository : IProductRepository
    {
        private readonly string _connectionString;

        public ProductRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        #region XỬ LÝ SẢN PHẨM CHÍNH (PRODUCTS)
        public async Task<PagedResult<Product>> ListAsync(ProductSearchInput input)
        {
            var searchValue = input.SearchValue ?? "";
            if (!string.IsNullOrEmpty(searchValue))
                searchValue = "%" + searchValue + "%";

            using (var connection = new SqliteConnection(_connectionString))
            {
                // Xây dựng điều kiện lọc linh hoạt bằng C# để tránh lỗi ép kiểu của SQLite
                string conditionSql = @"(@searchValue = '' OR ProductName LIKE @searchValue)
                                        AND (@CategoryID = 0 OR CategoryID = @CategoryID)
                                        AND (@SupplierID = 0 OR SupplierID = @SupplierID)";

                if (input.MinPrice > 0)
                    conditionSql += " AND Price >= @MinPrice";
                if (input.MaxPrice > 0)
                    conditionSql += " AND Price <= @MaxPrice";

                // ==================== COUNT ====================
                var countSql = $"SELECT COUNT(*) FROM Products WHERE {conditionSql}";

                int rowCount = await connection.ExecuteScalarAsync<int>(countSql, new
                {
                    searchValue,
                    CategoryID = input.CategoryID,
                    SupplierID = input.SupplierID,
                    MinPrice = input.MinPrice,
                    MaxPrice = input.MaxPrice
                });

                // ==================== LẤY DỮ LIỆU ====================
                var dataSql = $@"
                    SELECT 
                        ProductID,
                        ProductName,
                        ProductDescription,
                        SupplierID,
                        CategoryID,
                        Unit,
                        Price,
                        Photo,
                        IsSelling
                    FROM Products
                    WHERE {conditionSql}
                    ORDER BY ProductName";

                if (input.PageSize > 0)
                {
                    dataSql += " LIMIT @PageSize OFFSET (@Page - 1) * @PageSize";
                }

                var parameters = new
                {
                    searchValue,
                    CategoryID = input.CategoryID,
                    SupplierID = input.SupplierID,
                    MinPrice = input.MinPrice,
                    MaxPrice = input.MaxPrice,
                    Page = input.Page,
                    PageSize = input.PageSize
                };

                // Lấy dữ liệu dạng dynamic rồi map thủ công để tránh lỗi tên cột
                var rawData = await connection.QueryAsync<dynamic>(dataSql, parameters);

                var mappedData = rawData.Select(d =>
                {
                    var dict = (IDictionary<string, object>)d;
                    return new Product
                    {
                        ProductID = dict.ContainsKey("ProductID") ? System.Convert.ToInt32(dict["ProductID"] ?? 0) : 0,
                        ProductName = dict.ContainsKey("ProductName") ? dict["ProductName"]?.ToString() ?? "" : "",
                        ProductDescription = dict.ContainsKey("ProductDescription") ? dict["ProductDescription"]?.ToString() : null,
                        SupplierID = dict.ContainsKey("SupplierID") ? System.Convert.ToInt32(dict["SupplierID"] ?? 0) : null,
                        CategoryID = dict.ContainsKey("CategoryID") ? System.Convert.ToInt32(dict["CategoryID"] ?? 0) : null,
                        Unit = dict.ContainsKey("Unit") ? dict["Unit"]?.ToString() ?? "" : "",
                        Price = dict.ContainsKey("Price") ? System.Convert.ToDecimal(dict["Price"] ?? 0) : 0m,
                        Photo = dict.ContainsKey("Photo") ? dict["Photo"]?.ToString() : null,
                        IsSelling = dict.ContainsKey("IsSelling") ? System.Convert.ToBoolean(dict["IsSelling"] ?? false) : false
                    };
                }).ToList();

                // Debug (bạn có thể comment sau khi chạy ổn)
                System.Console.WriteLine($"=== DEBUG PRODUCT LIST ===");
                System.Console.WriteLine($"RowCount: {rowCount} | Số mặt hàng map được: {mappedData.Count}");

                return new PagedResult<Product>
                {
                    Page = input.Page,
                    PageSize = input.PageSize,
                    SearchValue = input.SearchValue,
                    RowCount = rowCount,
                    DataItems = mappedData
                };
            }
        }

        public async Task<Product?> GetAsync(int productID)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = "SELECT * FROM Products WHERE ProductID = @productID";
                return await connection.QueryFirstOrDefaultAsync<Product>(sql, new { productID = productID });
            }
        }

        public async Task<int> AddAsync(Product data)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"INSERT INTO Products(ProductName, ProductDescription, SupplierID, CategoryID, Unit, Price, Photo, IsSelling)
                            VALUES(@ProductName, @ProductDescription, @SupplierID, @CategoryID, @Unit, @Price, @Photo, @IsSelling);
                            SELECT last_insert_rowid();";
                return await connection.ExecuteScalarAsync<int>(sql, data);
            }
        }

        public async Task<bool> UpdateAsync(Product data)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"UPDATE Products
                            SET ProductName = @ProductName,
                                ProductDescription = @ProductDescription,
                                SupplierID = @SupplierID,
                                CategoryID = @CategoryID,
                                Unit = @Unit,
                                Price = @Price,
                                Photo = @Photo,
                                IsSelling = @IsSelling
                            WHERE ProductID = @ProductID";
                return await connection.ExecuteAsync(sql, data) > 0;
            }
        }

        public async Task<bool> DeleteAsync(int productID)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"DELETE FROM ProductPhotos WHERE ProductID = @productID;
                            DELETE FROM ProductAttributes WHERE ProductID = @productID;
                            DELETE FROM Products WHERE ProductID = @productID;";
                return await connection.ExecuteAsync(sql, new { productID = productID }) > 0;
            }
        }

        public async Task<bool> IsUsedAsync(int productID)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"SELECT CASE WHEN EXISTS(SELECT * FROM OrderDetails WHERE ProductID = @productID) THEN 1 ELSE 0 END;";
                return await connection.ExecuteScalarAsync<bool>(sql, new { productID = productID });
            }
        }
        #endregion

        #region XỬ LÝ ẢNH SẢN PHẨM (PHOTOS)
        public async Task<List<ProductPhoto>> ListPhotosAsync(int productID)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = "SELECT * FROM ProductPhotos WHERE ProductID = @productID ORDER BY DisplayOrder";
                var data = await connection.QueryAsync<ProductPhoto>(sql, new { productID = productID });
                return data.ToList();
            }
        }

        public async Task<ProductPhoto?> GetPhotoAsync(long photoID)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = "SELECT * FROM ProductPhotos WHERE PhotoID = @photoID";
                return await connection.QueryFirstOrDefaultAsync<ProductPhoto>(sql, new { photoID = photoID });
            }
        }

        public async Task<long> AddPhotoAsync(ProductPhoto data)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"INSERT INTO ProductPhotos(ProductID, Photo, Description, DisplayOrder, IsHidden)
                            VALUES(@ProductID, @Photo, @Description, @DisplayOrder, @IsHidden);
                            SELECT last_insert_rowid();";
                return await connection.ExecuteScalarAsync<long>(sql, data);
            }
        }

        public async Task<bool> UpdatePhotoAsync(ProductPhoto data)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"UPDATE ProductPhotos
                            SET Photo = @Photo,
                                Description = @Description,
                                DisplayOrder = @DisplayOrder,
                                IsHidden = @IsHidden
                            WHERE PhotoID = @PhotoID";
                return await connection.ExecuteAsync(sql, data) > 0;
            }
        }

        public async Task<bool> DeletePhotoAsync(long photoID)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = "DELETE FROM ProductPhotos WHERE PhotoID = @photoID";
                return await connection.ExecuteAsync(sql, new { photoID = photoID }) > 0;
            }
        }
        #endregion

        #region XỬ LÝ THUỘC TÍNH SẢN PHẨM (ATTRIBUTES)
        public async Task<List<ProductAttribute>> ListAttributesAsync(int productID)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = "SELECT * FROM ProductAttributes WHERE ProductID = @productID ORDER BY DisplayOrder";
                var data = await connection.QueryAsync<ProductAttribute>(sql, new { productID = productID });
                return data.ToList();
            }
        }

        public async Task<ProductAttribute?> GetAttributeAsync(long attributeID)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = "SELECT * FROM ProductAttributes WHERE AttributeID = @attributeID";
                return await connection.QueryFirstOrDefaultAsync<ProductAttribute>(sql, new { attributeID = attributeID });
            }
        }

        public async Task<long> AddAttributeAsync(ProductAttribute data)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"INSERT INTO ProductAttributes(ProductID, AttributeName, AttributeValue, DisplayOrder)
                            VALUES(@ProductID, @AttributeName, @AttributeValue, @DisplayOrder);
                            SELECT last_insert_rowid();";
                return await connection.ExecuteScalarAsync<long>(sql, data);
            }
        }

        public async Task<bool> UpdateAttributeAsync(ProductAttribute data)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = @"UPDATE ProductAttributes
                            SET AttributeName = @AttributeName,
                                AttributeValue = @AttributeValue,
                                DisplayOrder = @DisplayOrder
                            WHERE AttributeID = @AttributeID";
                return await connection.ExecuteAsync(sql, data) > 0;
            }
        }

        public async Task<bool> DeleteAttributeAsync(long attributeID)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                var sql = "DELETE FROM ProductAttributes WHERE AttributeID = @attributeID";
                return await connection.ExecuteAsync(sql, new { attributeID = attributeID }) > 0;
            }
        }
        #endregion
    }
}