using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class Powercord
{
    public int Id { get; set; }

    public string? Tag { get; set; }

    public string? Serialno { get; set; }

    public int? StatusId { get; set; }

    public virtual ICollection<Peripernalium> Peripernalia { get; set; } = new List<Peripernalium>();

    public virtual Status? Status { get; set; }
}
