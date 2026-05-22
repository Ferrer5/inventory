using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class Record
{
    public int Id { get; set; }

    public int? Borrowid { get; set; }

    public DateTime? Dateissued { get; set; }

    public DateTime? Datereturned { get; set; }

    public string? Releasedby { get; set; }

    public virtual Borrow? Borrow { get; set; }
    public int? Borrowitem { get; set; }
    public virtual RecordItem? BorrowitemNavigation { get; set; }
    public virtual ICollection<RecordItem> RecordItems { get; set; } = new List<RecordItem>();
}
