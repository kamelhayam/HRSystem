using System;
using System.Collections.Generic;

namespace HRSystem.Infrastructure.Models.Database;

public partial class IntranetEmployee
{
    public int Empcode { get; set; }

    public int? EmpStatusId { get; set; }

    public int? TitleId { get; set; }

    public string? Fullname { get; set; }

    public int? DeptId { get; set; }

    public int? JobId { get; set; }

    public int? NationalityId { get; set; }

    public int? Religion { get; set; }

    public int? Gender { get; set; }

    public DateTime? Birthdate { get; set; }

    public string? BirthPlace { get; set; }

    public string? BirthCertificateImg { get; set; }

    public string? PrevAddress { get; set; }

    public int? PrevCity { get; set; }

    public int? PrevCountry { get; set; }

    public string? Address { get; set; }

    public int? City { get; set; }

    public int? WorkTypeId { get; set; }

    public int? Country { get; set; }

    public string? PersonalIdnum { get; set; }

    public string? PersonalIdimg { get; set; }

    public string? PassportNum { get; set; }

    public string? PassportImg { get; set; }

    public int? MaritalStatus { get; set; }

    public int? MilitaryStatus { get; set; }

    public string? MilitaryCertificateImg { get; set; }

    public string? CarLicImg { get; set; }

    public string? Cv { get; set; }

    public DateTime? EnrollmentDate { get; set; }

    public string? EnrollmentImg { get; set; }

    public DateTime? ResignDate { get; set; }

    public string? ContractImg { get; set; }

    public string? SocialStatusImg { get; set; }

    public string? CriminalRecordImg { get; set; }

    public string? MedicalExaminationCertImg { get; set; }

    public string? Wifename { get; set; }

    public string? MotherName { get; set; }

    public int? EmpId { get; set; }

    public string? Permission { get; set; }

    public string? Active { get; set; }

    public int? CompanyId { get; set; }

    public string? EmpDeptType { get; set; }

    public string? Email { get; set; }

    public string? CanSign { get; set; }

    public string? Tcpermission { get; set; }

    public string? IsLogin { get; set; }

    public string? Password { get; set; }

    public string? Picture { get; set; }

    public string? MobilePhone { get; set; }

    public string? HomeTelephone { get; set; }

    public string? Ext { get; set; }

    public string? AddedBy { get; set; }

    public int? Degreeid { get; set; }

    public string? DegreeDescription { get; set; }

    public string? DegreeImg { get; set; }

    public int? AttendanceCode { get; set; }

    public int? LateId { get; set; }

    public string? Nickname { get; set; }

    public DateTime? ContractDate { get; set; }

    public DateTime? EndDate { get; set; }

    public string? AccountNo { get; set; }

    public string? BasicSalary { get; set; }

    public string? CostOflivingallowence { get; set; }

    public string? CostofLiving { get; set; }

    public string? Isovertime { get; set; }

    public int? MaxOverEarlyTime { get; set; }

    public int? CurrId { get; set; }

    public int? SectionId { get; set; }

    public string? ShowInReport { get; set; }

    public int? SalLstId { get; set; }

    public int? AddDay { get; set; }

    public int? AddMonth { get; set; }

    public int? AddYear { get; set; }

    public int? Lateallowance { get; set; }

    public int? IsnotDublicated { get; set; }

    public int? CalcAbs { get; set; }
}
