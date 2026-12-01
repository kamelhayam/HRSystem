using System;
using System.Collections.Generic;

namespace HRSystem.Infrastructure.Models.Database;

public partial class TblEmpVac
{
    public decimal VacId { get; set; }

    public decimal EmpCode { get; set; }

    public decimal? VacType { get; set; }

    public string StartDate { get; set; } = null!;

    public string? EndDate { get; set; }

    public string? Notes { get; set; }

    public bool? Status { get; set; }

    public bool? MgrConfirm { get; set; }

    public bool? AltEmpConfirm { get; set; }

    public int? AddBy { get; set; }

    public int? MgrId { get; set; }

    public DateTime? ReqDate { get; set; }

    public int? Duration { get; set; }

    public int? AlterEmpId { get; set; }

    public string? Guid { get; set; }
}
