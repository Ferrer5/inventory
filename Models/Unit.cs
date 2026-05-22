using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class Unit
{
    public int Id { get; set; }

    public string? Tag { get; set; }
    public int? Sysunitid { get; set; }

    public int? MonitorId { get; set; }

    public int? KeyboardId { get; set; }

    public int? MouseId { get; set; }

    public int? PeriId { get; set; }

    public int? StatusId { get; set; }

    public int? Locid { get; set; }

    public int? From { get; set; }

    public virtual From? FromNavigation { get; set; }

    public virtual Keyboard? Keyboard { get; set; }

    public virtual Loc? Loc { get; set; }

    public virtual Monitor? Monitor { get; set; }

    public virtual Mouse? Mouse { get; set; }
    public virtual Status? Status { get; set; }

    public virtual Peripernalium? Peri { get; set; }

    public virtual Sysunit? Sysunit { get; set; }
}
