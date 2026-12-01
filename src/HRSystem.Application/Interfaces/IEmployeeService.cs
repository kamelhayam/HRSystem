using HRSystem.Application.DTOs;

namespace HRSystem.Application.Interfaces;

public interface IEmployeeService
{
    Task<IReadOnlyList<EmployeeDto>> GetAllAsync(string? search = null  ,       int page = 1,  int pageSize = 10   );

    Task<int> GetCountAsync( string? search = null);
    Task<EmployeeDto?> GetByIdAsync(int id);

    Task<int> CreateAsync(
        EmployeeDto dto,
        string? userId);

    Task UpdateAsync(
        EmployeeDto dto,
        string? userId);

    Task DeleteAsync(
        int id,
        string? userId);
}