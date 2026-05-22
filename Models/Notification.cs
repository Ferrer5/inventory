using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class Notification
{
    public uint Id { get; set; }

    public string? Notif { get; set; }

    public bool? Read { get; set; }

    public DateTime? Date { get; set; }

    public int? Studentid { get; set; }

    public virtual Studentinfo? Student { get; set; }
}
