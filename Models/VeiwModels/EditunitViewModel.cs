using Microsoft.AspNetCore.Mvc.Rendering;

namespace inventoryweb.Models.ViewModels;

public class EditUnitViewModel
{
    // Unit
    public int? UnitId { get; set; }
    public string? Tag { get; set; }
    public int? RoomNo { get; set; }
    public int? UnitStatusId { get; set; }

    // Monitor
    public string? MonitorTag { get; set; }
    public int? MonitorStatusId { get; set; }

    // Keyboard
    public string? KeyboardTag { get; set; }
    public int? KeyboardStatusId { get; set; }

    // Mouse
    public string? MouseTag { get; set; }
    public int? MouseStatusId { get; set; }

    // AVR
    public string? AvrTag { get; set; }
    public int? AvrStatusId { get; set; }

    // HDMI
    public string? HdmiTag { get; set; }
    public int? HdmiStatusId { get; set; }

    // LAN
    public string? LanTag { get; set; }
    public int? LanStatusId { get; set; }

    // Powercord
    public string? PowercordTag { get; set; }
    public int? PowercordStatusId { get; set; }

    // Status dropdown
    public SelectList? StatusOptions { get; set; }
}