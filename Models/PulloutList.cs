using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class PulloutList
{
    public int Id { get; set; }

    public int? TypeId { get; set; }

    public string? Date { get; set; }

    public int? InfoId { get; set; }

    public int? Room { get; set; }

    public virtual Information? Info { get; set; }

    public virtual Type? Type { get; set; }
}
