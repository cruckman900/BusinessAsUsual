using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HR.Application.DTOs;
using HR.Application.Services;

namespace BusinessAsUsual.Web.Modules.HR.Services
{
    /// <summary>
    /// Provides human resources operations for managing employees and their benefits.
    /// </summary>
    /// <remarks>Delegates to the real HR.Application services (<see cref="IEmployeeService"/>) so shell pages
    /// display the seeded HR data from <c>HRDbContext</c> instead of hardcoded in-memory records.</remarks>
    public class HRService : IHRService
    {
        private readonly IEmployeeService _employeeService;

        private static readonly List<Benefit> _benefits = new()
        {
            new Benefit { Name = "Health Insurance", Enabled = true },
            new Benefit { Name = "Retirement Plan", Enabled = true },
            new Benefit { Name = "Gym Membership", Enabled = false },
        };

        public HRService(IEmployeeService employeeService)
        {
            _employeeService = employeeService;
        }

        /// <summary>
        /// Asynchronously retrieves a collection of all employees.
        /// </summary>
        public async Task<IEnumerable<Employee>> GetEmployeesAsync()
        {
            var employees = await _employeeService.GetAllEmployeesAsync();
            return employees.Select(MapToShellEmployee);
        }

        /// <summary>
        /// Asynchronously retrieves the employee with the specified identifier.
        /// </summary>
        public async Task<Employee?> GetEmployeeByIdAsync(Guid id)
        {
            var employee = await _employeeService.GetEmployeeByIdAsync(id);
            return employee == null ? null : MapToShellEmployee(employee);
        }

        /// <summary>
        /// Asynchronously adds the specified employee to the collection.
        /// </summary>
        public async Task AddEmployeeAsync(Employee employee)
        {
            await _employeeService.CreateEmployeeAsync(new CreateEmployeeRequest
            {
                FirstName = employee.FirstName,
                LastName = employee.LastName,
                Email = employee.Email,
                Department = employee.Department
            });
        }

        /// <summary>
        /// Asynchronously retrieves the collection of available benefits.
        /// </summary>
        public Task<IEnumerable<Benefit>> GetBenefitsAsync() => Task.FromResult(_benefits.AsEnumerable());

        private static Employee MapToShellEmployee(EmployeeDto dto) =>
            new(dto.Id, dto.FirstName, dto.LastName, dto.Department ?? string.Empty, dto.Email);
    }
}
