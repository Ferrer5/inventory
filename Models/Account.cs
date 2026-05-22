using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class Account
{
    public uint Id { get; set; }

    public int? Userid { get; set; }

    public string? Password { get; set; }

    public virtual Studentinfo? User { get; set; }
}
