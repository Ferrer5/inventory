using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class Borrow
{
    public int Id { get; set; }

    public int Studentid { get; set; }

    public int? ItemId { get; set; }

    public int? Quantity { get; set; }

    public int? Borrowstatus { get; set; }

    public DateTime Datecreated { get; set; }

    public DateTime? Duedate { get; set; }

    public int? RecordId { get; set; }

    public virtual Bstatus? BorrowstatusNavigation { get; set; }

    public virtual Borrowlist? Item { get; set; }

    public virtual ICollection<Record> Records { get; set; } = new List<Record>();
}
