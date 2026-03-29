using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class Record
{
    public uint Id { get; set; }

    public int? Borrowid { get; set; }

    public DateTime? Dateissued { get; set; }

    public DateTime? Datereturned { get; set; }

    public string? Releasedby { get; set; }

    public virtual Borrow? Borrow { get; set; }
}
