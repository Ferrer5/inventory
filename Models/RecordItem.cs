using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class RecordItem
{
    public int Id { get; set; }
    public int RecordId { get; set; }
    public string TableName { get; set; } = null!;
    public int ItemId { get; set; }
    public string? Tag { get; set; } 
    public virtual Record? Record { get; set; }
}