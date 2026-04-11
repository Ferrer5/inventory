using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class Type
{
    public int Id { get; set; }

    public int? Type1 { get; set; }

    public int? LocId { get; set; }

    public virtual ICollection<DefectiveList> DefectiveLists { get; set; } = new List<DefectiveList>();

    public virtual ICollection<PulloutList> PulloutLists { get; set; } = new List<PulloutList>();

    public virtual TypePeri? Type1Navigation { get; set; }
}
