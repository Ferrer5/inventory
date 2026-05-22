using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class Building
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public virtual ICollection<Loc> Locs { get; set; } = new List<Loc>();
}
