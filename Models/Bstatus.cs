using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class Bstatus
{
    public int Id { get; set; }

    public string Sts { get; set; } = null!;

    public virtual ICollection<Borrow> Borrows { get; set; } = new List<Borrow>();
}
