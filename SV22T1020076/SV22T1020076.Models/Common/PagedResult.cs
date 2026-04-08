using System;
using System.Collections.Generic;
using System.Linq;

namespace SV22T1020076.Models.Common
{
    /// <summary>
    /// Lớp dùng để biểu diễn kết quả truy vấn dữ liệu dưới dạng phân trang
    /// </summary>
    /// <typeparam name="T">Kiểu dữ liệu (Mặt hàng, Khách hàng, ...)</typeparam>
    public class PagedResult<T> where T : class
    {
        /// <summary>
        /// Trang đang hiển thị
        /// </summary>
        public int Page { get; set; } = 1;

        /// <summary>
        /// Số dòng trên mỗi trang
        /// </summary>
        public int PageSize { get; set; }

        /// <summary>
        /// Giá trị tìm kiếm (tránh null để không lỗi khi render)
        /// </summary>
        public string SearchValue { get; set; } = string.Empty;

        /// <summary>
        /// Tổng số dòng tìm thấy trong CSDL
        /// </summary>
        public int RowCount { get; set; }

        /// <summary>
        /// Danh sách dữ liệu của trang hiện tại
        /// </summary>
        public List<T> DataItems { get; set; } = new List<T>();

        /// <summary>
        /// Tính toán tổng số trang dựa trên RowCount và PageSize
        /// </summary>
        public int PageCount
        {
            get
            {
                if (PageSize <= 0) return 1;
                return (int)Math.Ceiling((decimal)RowCount / PageSize);
            }
        }

        public bool HasPreviousPage => Page > 1;
        public bool HasNextPage => Page < PageCount;

        /// <summary>
        /// Thuật toán lấy danh sách các số trang cần hiển thị trên giao diện
        /// </summary>
        /// <param name="n">Số lượng trang hiển thị lân cận trang hiện tại</param>
        public List<PageItem> GetDisplayPages(int n = 2)
        {
            var result = new List<PageItem>();
            if (PageCount <= 0) return result;

            int currentPage = Page < 1 ? 1 : (Page > PageCount ? PageCount : Page);

            // Xác định dải trang bắt đầu và kết thúc (VD: n=2 thì hiển thị 5 số trang quanh trang hiện tại)
            int startPage = currentPage - n;
            int endPage = currentPage + n;

            if (startPage < 1)
            {
                endPage += (1 - startPage);
                startPage = 1;
            }

            if (endPage > PageCount)
            {
                startPage -= (endPage - PageCount);
                endPage = PageCount;
            }

            if (startPage < 1) startPage = 1;

            // 1. Thêm trang đầu và dấu "..." nếu cần
            if (startPage > 1)
            {
                result.Add(new PageItem(1, currentPage == 1));
                if (startPage > 2) result.Add(new PageItem(0)); // Dấu "..."
            }

            // 2. Thêm các trang ở giữa
            for (int i = startPage; i <= endPage; i++)
            {
                result.Add(new PageItem(i, i == currentPage));
            }

            // 3. Thêm dấu "..." và trang cuối nếu cần
            if (endPage < PageCount)
            {
                if (endPage < PageCount - 1) result.Add(new PageItem(0)); // Dấu "..."
                result.Add(new PageItem(PageCount, currentPage == PageCount));
            }

            return result;
        }
    }
}