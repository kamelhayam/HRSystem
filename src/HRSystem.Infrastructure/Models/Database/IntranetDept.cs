using System;
using System.Collections.Generic;

namespace HRSystem.Infrastructure.Models.Database;

public partial class IntranetDept
{
    public int DeptId { get; set; }

    public string DeptName { get; set; } = null!;

    public decimal? ManagerId { get; set; }

    public string? EventFlag { get; set; }

    public string? DeptNameConf { get; set; }

    public int? ParentId { get; set; }

    public decimal? CompanyId { get; set; }

    public string? Active { get; set; }

    public int? AltMgrId1 { get; set; }

    public int? AltMgrId2 { get; set; }

    public int? AltMgrId3 { get; set; }

    public string? CombinedRevenues { get; set; }

    public int? AssistantMgr { get; set; }

    public int? Istraining { get; set; }
}
