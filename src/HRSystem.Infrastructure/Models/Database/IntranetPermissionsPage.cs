using System;
using System.Collections.Generic;

namespace HRSystem.Infrastructure.Models.Database;

public partial class IntranetPermissionsPage
{
    public int PageId { get; set; }

    public string? PagePath { get; set; }

    public string? PageFolder { get; set; }

    public int? PermissionId { get; set; }

    public string? PageTitle { get; set; }

    public string? PageIcon { get; set; }

    public string? Active { get; set; }
}
