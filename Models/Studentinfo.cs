using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class Studentinfo
{
    public int Studentid { get; set; }

    public string? Studentfname { get; set; }

    public string? Mobilenum { get; set; }

    public string? Email { get; set; }

    public int? Yearandsection { get; set; }

    public string? Studentmname { get; set; }

    public string? Studentlname { get; set; }

    public virtual ICollection<Account> Accounts { get; set; } = new List<Account>();

    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public virtual Yand? YearandsectionNavigation { get; set; }
}
