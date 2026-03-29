using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class Borrow
{
    public int Id { get; set; }

    public int Studentid { get; set; }

    public string? Materialborrowedname { get; set; }

    public int? Quantity { get; set; }

    public int? Borrowstatus { get; set; }

    public int? Picture { get; set; }

    public DateTime? Datecreated { get; set; }

    public virtual Bstatus? BorrowstatusNavigation { get; set; }

    public virtual Borrowlist? PictureNavigation { get; set; }

    public virtual ICollection<Record> Records { get; set; } = new List<Record>();

    public virtual Studentinfo? Studentinfo { get; set; }
}
