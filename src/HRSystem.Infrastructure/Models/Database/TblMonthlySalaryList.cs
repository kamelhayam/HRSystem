using System;
using System.Collections.Generic;

namespace HRSystem.Infrastructure.Models.Database;

public partial class TblMonthlySalaryList
{
    public int Id { get; set; }

    public int? MonthId { get; set; }

    public int? YearId { get; set; }

    public int? StatusId { get; set; }

    public int? ListId { get; set; }

    public string? Details { get; set; }

    public string? Sdate { get; set; }

    public string? Edate { get; set; }
}
