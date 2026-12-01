using System.ComponentModel.DataAnnotations; using HRSystem.Domain.Common; using HRSystem.Domain.Enums;
namespace HRSystem.Domain.Entities;
public class Employee:BaseEntity {
 [Required,MaxLength(30)] public string EmployeeNumber{get;set;}="";
 [Required,MaxLength(150)] public string FullNameAr{get;set;}="";
 [Required,MaxLength(150)] public string FullNameEn{get;set;}="";
 [MaxLength(14)] public string? NationalId{get;set;}
 [EmailAddress,MaxLength(150)] public string? WorkEmail{get;set;}
 [Phone,MaxLength(30)] public string? Mobile{get;set;}
 [DataType(DataType.Date)] public DateTime HiringDate{get;set;}=DateTime.Today;
 public EmploymentStatus Status{get;set;}=EmploymentStatus.Active;
 public int DepartmentId{get;set;} public Department Department{get;set;}=null!;
 public int JobTitleId{get;set;} public JobTitle JobTitle{get;set;}=null!;
 public int? ManagerId{get;set;} public Employee? Manager{get;set;}
 public ICollection<Employee> DirectReports{get;set;}=new List<Employee>();
}
