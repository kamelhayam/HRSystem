using System;
using System.Collections.Generic;

namespace HRSystem.Infrastructure.Models.Database;

public partial class TblLate
{
    public int LateId { get; set; }

    public string Description { get; set; } = null!;

    public string AllowablePeriod { get; set; } = null!;

    public double Rate { get; set; }

    public string SubtractPeriod { get; set; } = null!;
}
