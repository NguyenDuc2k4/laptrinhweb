using SV22T1020076.Models.Common;
using System;

namespace SV22T1020076.Models.Sales
{
    /// <summary>
    /// Đầu vào tìm kiếm, phân trang đơn hàng
    /// </summary>
    public class OrderSearchInput : PaginationSearchInput
    {
        public DateTime? FromTime { get; set; }
        public DateTime? ToTime { get; set; }
        public int Status { get; set; } = 0;

        /// <summary>
        /// Mã khách hàng (để lọc chỉ đơn của khách đang login)
        /// </summary>
        public int CustomerID { get; set; } = 0;
    }
}