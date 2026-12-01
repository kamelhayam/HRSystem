using System;
using System.Collections.Generic;

namespace HRSystem.Infrastructure.Models.Database;

public partial class EmpOfficialVac
{
    public int OfficialVacId { get; set; }

    public string? Description { get; set; }

    public string? StartDate { get; set; }

    public string? EndDate { get; set; }

    public string? VacYear { get; set; }

    public int? CompanyId { get; set; }
}
