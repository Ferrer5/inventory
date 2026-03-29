using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class Information
{
    public int Id { get; set; }

    public int? Status { get; set; }

    public int? Quantity { get; set; }

    public virtual ICollection<PulloutList> PulloutLists { get; set; } = new List<PulloutList>();

    public virtual Status? StatusNavigation { get; set; }
}
