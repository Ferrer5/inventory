using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class Status
{
    public int Id { get; set; }

    public string? Status1 { get; set; }

    public virtual ICollection<Avr> Avrs { get; set; } = new List<Avr>();


    public virtual ICollection<Hdmi> Hdmis { get; set; } = new List<Hdmi>();

    public virtual ICollection<Keyboard> Keyboards { get; set; } = new List<Keyboard>();

    public virtual ICollection<Lan> Lans { get; set; } = new List<Lan>();

    public virtual ICollection<Mouse> Mice { get; set; } = new List<Mouse>();
    public virtual ICollection<Sysunit> Sysunits { get; set; } = new List<Sysunit>();
    public virtual ICollection<Unit> Units { get; set; } = new List<Unit>();
    public virtual ICollection<Monitor> Monitors { get; set; } = new List<Monitor>();

    public virtual ICollection<Powercord> Powercords { get; set; } = new List<Powercord>();
    public virtual ICollection<PowercordCpu> PowercordCpus { get; set; } = new List<PowercordCpu>();

    public virtual ICollection<TemplateNewAsset> TemplateNewAssets { get; set; } = new List<TemplateNewAsset>();
}
