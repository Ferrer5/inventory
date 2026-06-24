using System;
using System.Collections.Generic;
 
namespace inventoryweb.Models;
 
public partial class Unit
{
    public int Id { get; set; }
 
    public string? Tag { get; set; }
 
    public int? StatusId { get; set; }
    public int? Locid { get; set; }
    public int? From { get; set; }
 
    // ── Slot columns (unique keys, mapping tables FK into these) ──────────────
    public int? SysunitId { get; set; }
    public int? MonitorId { get; set; }
    public int? KeyboardId { get; set; }
    public int? MouseId { get; set; }
    public int? AvrId { get; set; }
    public int? LanId { get; set; }
    public int? HdmiId { get; set; }
    public int? PowercordId { get; set; }
    public int? PowercordCpuId { get; set; }
 
    // ── Navigation properties ─────────────────────────────────────────────────
    public virtual From? FromNavigation { get; set; }
    public virtual Loc? Loc { get; set; }
    public virtual Status? Status { get; set; }
}