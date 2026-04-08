using SV22T1020076.Models.Partner;
using SV22T1020076.Models.Common;
using System.Threading.Tasks;

namespace SV22T1020076.DataLayers.Interfaces
{
    /// <summary>
    /// Định nghĩa các phép xử lý dữ liệu trên Customer
    /// </summary>
    public interface ICustomerRepository : IGenericRepository<Customer>
    {
        /// <summary>
        /// Kiểm tra xem một địa chỉ email có hợp lệ hay không?
        /// </summary>
        /// <param name="email">Email cần kiểm tra</param>
        /// <param name="id">
        /// Nếu id = 0: Kiểm tra email của khách hàng mới.
        /// Nếu id <> 0: Kiểm tra email đối với khách hàng đã tồn tại
        /// </param>
        /// <returns></returns>
        Task<bool> ValidateEmailAsync(string email, int id = 0);

        /// <summary>
        /// Lấy thông tin khách hàng theo email
        /// </summary>
        /// <param name="email">Email cần tìm</param>
        /// <returns>Customer hoặc null nếu không có</returns>
        Task<Customer?> GetByEmailAsync(string email);
    }
}
