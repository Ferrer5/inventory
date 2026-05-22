namespace inventoryweb.Models.ViewModels;

public class UnitViewModel
{
    public int? Id { get; set; }
    public string? Tag { get; set; }
    
    public string? MonitorTag { get; set; }
    public string? MonitorStatus { get; set; }
    
    public string? KeyboardTag { get; set; }
    public string? KeyboardStatus { get; set; }
    
    public string? MouseTag { get; set; }
    public string? MouseStatus { get; set; }
    
    public string? AvrTag { get; set; }
    public string? AvrStatus { get; set; }
    
    public string? HdmiTag { get; set; }
    public string? HdmiStatus { get; set; }
    
    public string? LanTag { get; set; }
    public string? LanStatus { get; set; }
    
    public string? PowercordTag { get; set; }
    public string? PowercordStatus { get; set; }
    
    public int? UnitStatus { get; set; }
    public int? RoomNo { get; set; }
}