using System;
using System.Collections.Generic;

namespace HRSystem.Infrastructure.Models.Database;

public partial class IntranetEmpStatus
{
    public int? EmpStatusId { get; set; }

    public string? EmpStatusLable { get; set; }

    public int? CompanyId { get; set; }

    public string? Active { get; set; }

    public string? MenuDisplay { get; set; }
}
