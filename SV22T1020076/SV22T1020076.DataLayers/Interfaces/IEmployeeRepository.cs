using SV22T1020076.Models.HR;
using System.Threading.Tasks;

namespace SV22T1020076.DataLayers.Interfaces
{
    public interface IEmployeeRepository : IGenericRepository<Employee>
    {
        Task<Employee?> GetByEmailAsync(string email);
        Task<bool> UpdatePasswordAsync(int userId, string password);
        Task<bool> ValidateEmailAsync(string email, int id = 0);
        Task<bool> UpdateRoleAsync(int id, string roleNames);
    }
}