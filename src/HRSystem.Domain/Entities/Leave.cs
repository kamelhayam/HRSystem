using System.ComponentModel.DataAnnotations; using HRSystem.Domain.Common;
namespace HRSystem.Domain.Entities;
public class LeaveType:BaseEntity { [Required,MaxLength(100)] public string Name{get;set;}=""; public decimal AnnualAllowance{get;set;} }
public class LeaveRequest:BaseEntity { public int EmployeeId{get;set;} public Employee Employee{get;set;}=null!; public int LeaveTypeId{get;set;} public LeaveType LeaveType{get;set;}=null!; public DateTime StartDate{get;set;} public DateTime EndDate{get;set;} [MaxLength(500)] public string? Reason{get;set;} public string Status{get;set;}="Pending"; }
