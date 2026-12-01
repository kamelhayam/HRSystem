using System;
using System.Collections.Generic;

namespace HRSystem.Infrastructure.Models.Database;

public partial class IntranetTitle
{
    public int TitleId { get; set; }

    public string? TitleLable { get; set; }

    public string? TitleShort { get; set; }

    public int? CompanyId { get; set; }

    public string? Active { get; set; }
}
