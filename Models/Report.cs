using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class Report
{
    public int Id { get; set; }

    public int? Room { get; set; }

    public int? Unit { get; set; }

    public int? Keyboard { get; set; }

    public int? NucOrIntel { get; set; }

    public int? Monitor { get; set; }

    public int? Avr { get; set; }

    public int? Mouse { get; set; }

    public int? Router { get; set; }

    public int? Camera { get; set; }

    public int? Switch { get; set; }

    public int? Speaker { get; set; }

    public int? Powersupply { get; set; }

    public int? Powercord { get; set; }

    public int? Cpufans { get; set; }
}
