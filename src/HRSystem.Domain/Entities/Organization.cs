using System.ComponentModel.DataAnnotations; using HRSystem.Domain.Common;
namespace HRSystem.Domain.Entities;
public class Company:BaseEntity { [Required,MaxLength(150)] public string Name {get;set;}=""; [MaxLength(20)] public string? Code{get;set;} public ICollection<Branch> Branches{get;set;}=new List<Branch>(); }
public class Branch:BaseEntity { [Required,MaxLength(150)] public string Name{get;set;}=""; public int CompanyId{get;set;} public Company Company{get;set;}=null!; public ICollection<Department> Departments{get;set;}=new List<Department>(); }
public class Department:BaseEntity { [Required,MaxLength(150)] public string Name{get;set;}=""; public int BranchId{get;set;} public Branch Branch{get;set;}=null!; public ICollection<Employee> Employees{get;set;}=new List<Employee>(); }
public class JobTitle:BaseEntity { [Required,MaxLength(150)] public string Name{get;set;}=""; public ICollection<Employee> Employees{get;set;}=new List<Employee>(); }
