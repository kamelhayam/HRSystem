using System;
using System.Collections.Generic;

namespace HRSystem.Infrastructure.Models.Database;

public partial class IntranetPermissionsUser
{
    public int? UserId { get; set; }

    public int? IntranetPermissionsId { get; set; }
}
