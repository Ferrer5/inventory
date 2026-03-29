using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class Loc
{
    public int Id { get; set; }

    public string? Room { get; set; }

    public string? Building { get; set; }

    public string? Floor { get; set; }

    public virtual ICollection<PulloutList> PulloutLists { get; set; } = new List<PulloutList>();
}
