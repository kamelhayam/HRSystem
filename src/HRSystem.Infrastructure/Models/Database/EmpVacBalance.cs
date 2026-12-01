using System;
using System.Collections.Generic;

namespace HRSystem.Infrastructure.Models.Database;

public partial class EmpVacBalance
{
    public int EmpCode { get; set; }

    public int? VacYear { get; set; }

    public int? VacType { get; set; }

    public double? StartBalance { get; set; }

    public int Id { get; set; }
}
