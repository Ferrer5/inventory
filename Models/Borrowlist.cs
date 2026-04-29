using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class Borrowlist
{
    public int Id { get; set; }

    public string? Name { get; set; }

    public byte[]? Pic { get; set; }

    public int? Quantity { get; set; }

    public bool? Availability { get; set; }

    public virtual ICollection<Borrow> Borrows { get; set; } = new List<Borrow>();
}
