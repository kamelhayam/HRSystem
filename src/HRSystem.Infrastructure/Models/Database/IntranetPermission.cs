using System;
using System.Collections.Generic;

namespace HRSystem.Infrastructure.Models.Database;

public partial class IntranetPermission
{
    public int AdminLevelId { get; set; }

    public int? CompanyId { get; set; }

    public int? ParentId { get; set; }

    public string? PermIcon { get; set; }

    public string? AdminLevelLable { get; set; }

    public string? AdminLevelLetter { get; set; }

    public string? PermType { get; set; }

    public string? PageInitial { get; set; }

    public string? Active { get; set; }
}
