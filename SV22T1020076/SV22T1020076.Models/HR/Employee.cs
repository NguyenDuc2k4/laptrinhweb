namespace SV22T1020076.Models.HR
{
    public class Employee
    {
        public int EmployeeID { get; set; }

        public string FullName { get; set; } = string.Empty;

        public DateTime? BirthDate { get; set; }

        public string? Address { get; set; }

        public string? Phone { get; set; }

        public string Email { get; set; } = string.Empty;

        // ✅ THÊM DÒNG NÀY
        public string Password { get; set; } = string.Empty;

        public string? Photo { get; set; }

        public bool? IsWorking { get; set; }

        public string RoleNames { get; set; } = string.Empty;
    }
}