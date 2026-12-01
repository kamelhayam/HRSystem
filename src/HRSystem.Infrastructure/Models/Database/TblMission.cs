using System;
using System.Collections.Generic;

namespace HRSystem.Infrastructure.Models.Database;

public partial class TblMission
{
    public decimal MissionId { get; set; }

    public decimal? EmpCode { get; set; }

    public string? Description { get; set; }

    public string? StartDate { get; set; }

    public string? StartTime { get; set; }

    public string? EndDate { get; set; }

    public string? EndTime { get; set; }

    public string? Notes { get; set; }

    public string? Status { get; set; }

    public bool? MgrConfirm { get; set; }

    public bool? AltEmpConfirm { get; set; }

    public int? AddBy { get; set; }
    public int? MgrId { get; set; }

}
