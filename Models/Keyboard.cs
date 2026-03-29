using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class Keyboard
{
    public int Id { get; set; }

    public string? Tag { get; set; }

    public string? Serialno { get; set; }

    public string? Brand { get; set; }

    public int? StatusId { get; set; }

    public virtual Status? Status { get; set; }

    public virtual ICollection<Unit> Units { get; set; } = new List<Unit>();
}
