using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class Cpu
{
    public int Id { get; set; }

    public string? Tag { get; set; }

    public string? Brand { get; set; }

    public int? StatusId { get; set; }

    public string? Name { get; set; }

    public int? LocId { get; set; }

    public virtual Status? Status { get; set; }
}
