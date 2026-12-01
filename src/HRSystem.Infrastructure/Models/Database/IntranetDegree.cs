using System;
using System.Collections.Generic;

namespace HRSystem.Infrastructure.Models.Database;

public partial class IntranetDegree
{
    public int DegreeId { get; set; }

    public string DegreeLable { get; set; } = null!;

    public int? CompanyId { get; set; }

    public string? Active { get; set; }
}
