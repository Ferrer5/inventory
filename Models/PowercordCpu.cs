using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class PowercordCpu : IHasStatus
{
    public int Id { get; set; }

    public string? Tag { get; set; }

    public string? Serialno { get; set; }

    public int? StatusId { get; set; }

    public int? Locid { get; set; }

    public int? From { get; set; }

    public virtual From? FromNavigation { get; set; }

    public virtual Loc? Loc { get; set; }

    public virtual ICollection<Peripernalium> Peripernalia { get; set; } = new List<Peripernalium>();

    public virtual Status? Status { get; set; }
}
