using System;
using System.Collections.Generic;

namespace HRSystem.Infrastructure.Models.Database;

public partial class TblRequest
{
    public int? MgrId { get; set; }
    public decimal ReqId { get; set; }

    public decimal EmpCode { get; set; }

    public string StartDate { get; set; } = null!;

    public string EndDate { get; set; } = null!;

    public string StartTime { get; set; } = null!;

    public string EndTime { get; set; } = null!;

    public string? Description { get; set; }

    public string? Comments { get; set; }

    public bool? Paied { get; set; }

    public string? Status { get; set; }

    public bool? MgrConfirm { get; set; }

    public bool? AltEmpConfirm { get; set; }

    public int? AddBy { get; set; }
}
