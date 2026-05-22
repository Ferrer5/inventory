using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class Peripernalium
{
    public int Id { get; set; }

    public int? AvrId { get; set; }

    public int? LanId { get; set; }

    public int? HdmiId { get; set; }

    public int? PowercordId { get; set; }
    
    public int? PowercordCpuId { get; set; }

    public virtual Avr? Avr { get; set; }

    public virtual Hdmi? Hdmi { get; set; }

    public virtual Lan? Lan { get; set; }

    public virtual Powercord? Powercord { get; set; }
    public virtual PowercordCpu? PowercordCpu { get; set; }

    public virtual ICollection<Unit> Units { get; set; } = new List<Unit>();
}
