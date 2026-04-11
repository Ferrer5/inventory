using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class DefectiveList
{
    public int Id { get; set; }

    public int? TypeId { get; set; }

    public int? StatusId { get; set; }

    public virtual Status? Status { get; set; }

    public virtual Type? Type { get; set; }
}
