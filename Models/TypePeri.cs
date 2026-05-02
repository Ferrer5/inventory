using System;
using System.Collections.Generic;

namespace inventoryweb.Models;

public partial class TypePeri
{
    public int Id { get; set; }

    public string? Type { get; set; }

    public string? DisplayName { get; set; }

    public virtual ICollection<Type> Types { get; set; } = new List<Type>();
}