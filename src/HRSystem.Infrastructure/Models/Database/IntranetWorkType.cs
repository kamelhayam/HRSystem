using System;
using System.Collections.Generic;

namespace HRSystem.Infrastructure.Models.Database;

public partial class IntranetWorkType
{
    public int? WorkTypeId { get; set; }

    public int? CompanyId { get; set; }

    public string? WorkTypeLable { get; set; }

    public string? SalaryName { get; set; }

    public string? Active { get; set; }
}
