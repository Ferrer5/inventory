using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class Yand
{
    public int Id { get; set; }

    public string? Yearandsection { get; set; }

    public virtual ICollection<Studentinfo> Studentinfos { get; set; } = new List<Studentinfo>();
}
