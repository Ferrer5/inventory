using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class Keyboard : IHasStatus
{
    public int Id { get; set; }

    public string? Tag { get; set; }

    public string? Serialno { get; set; }

    public int? StatusId { get; set; }

    public int? Locid { get; set; }

    public int? From { get; set; }

    public virtual From? FromNavigation { get; set; }

    public virtual Loc? Loc { get; set; }

    public virtual Status? Status { get; set; }

    public virtual ICollection<Unit> Units { get; set; } = new List<Unit>();
}
