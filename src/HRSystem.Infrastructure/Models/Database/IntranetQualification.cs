using System;
using System.Collections.Generic;

namespace HRSystem.Infrastructure.Models.Database;

public partial class IntranetQualification
{
    public int Id { get; set; }

    public int? EmpCode { get; set; }

    public int? DegreeId { get; set; }

    public string? Institution { get; set; }

    public DateTime? DegreeDate { get; set; }

    public string? DegreeValue { get; set; }

    public string? CertCopy { get; set; }

    public string? Active { get; set; }
}
