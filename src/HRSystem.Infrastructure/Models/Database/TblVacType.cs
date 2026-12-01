using System;
using System.Collections.Generic;

namespace HRSystem.Infrastructure.Models.Database;

public partial class TblVacType
{
    public decimal TypeId { get; set; }

    public string Description { get; set; } = null!;

    public bool SexRestriction { get; set; }

    public bool Sex { get; set; }

    public byte VacCat { get; set; }

    public bool Paied { get; set; }

    public decimal DeptId { get; set; }

    public string? BalanceView { get; set; }
}
