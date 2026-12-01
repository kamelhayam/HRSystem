using System;
using System.Collections.Generic;

namespace HRSystem.Infrastructure.Models.Database;

public partial class EmpSalary
{
    public int Id { get; set; }

    public int Empcode { get; set; }

    public decimal? F1 { get; set; }

    public decimal? F2 { get; set; }

    public decimal? F2updated { get; set; }

    public decimal? F3 { get; set; }

    public decimal? F4 { get; set; }

    public decimal? F5 { get; set; }

    public decimal? F6 { get; set; }

    public decimal? F7 { get; set; }

    public decimal? F81 { get; set; }

    public decimal? F82 { get; set; }

    public decimal? F83 { get; set; }

    public decimal? F9 { get; set; }

    public decimal? F10 { get; set; }

    public decimal? F11 { get; set; }

    public decimal? F121 { get; set; }

    public decimal? F123 { get; set; }

    public decimal? F122 { get; set; }

    public decimal? F13 { get; set; }

    public decimal? F14 { get; set; }

    public decimal? F15 { get; set; }

    public string? Notes { get; set; }

    public int MonthsId { get; set; }

    public int YearsId { get; set; }

    public int StatusId { get; set; }

    public int CurrencyId { get; set; }

    public string? AccountNo { get; set; }

    public decimal? Late { get; set; }

    public decimal? Absance { get; set; }
}
