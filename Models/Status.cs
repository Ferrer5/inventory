using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class Status
{
    public int Id { get; set; }

    public string? Status1 { get; set; }

    public virtual ICollection<Avr> Avrs { get; set; } = new List<Avr>();

    public virtual ICollection<Cpu> Cpus { get; set; } = new List<Cpu>();

    public virtual ICollection<DefectiveList> DefectiveLists { get; set; } = new List<DefectiveList>();

    public virtual ICollection<Hdmi> Hdmis { get; set; } = new List<Hdmi>();

    public virtual ICollection<Information> Information { get; set; } = new List<Information>();

    public virtual ICollection<Keyboard> Keyboards { get; set; } = new List<Keyboard>();

    public virtual ICollection<Lan> Lans { get; set; } = new List<Lan>();

    public virtual ICollection<Mouse> Mice { get; set; } = new List<Mouse>();

    public virtual ICollection<Monitor> Monitors { get; set; } = new List<Monitor>();

    public virtual ICollection<Powercord> Powercords { get; set; } = new List<Powercord>();

    public virtual ICollection<TemplateNewAsset> TemplateNewAssets { get; set; } = new List<TemplateNewAsset>();

    public virtual ICollection<TemplateNewAssetsPeri> TemplateNewAssetsPeris { get; set; } = new List<TemplateNewAssetsPeri>();
}
