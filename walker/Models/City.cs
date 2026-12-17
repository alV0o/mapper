using System;
using System.Collections.Generic;

namespace walker.Models;

public partial class City
{
    public long Id { get; set; }

    public string Name { get; set; } = null!;

    public virtual ICollection<Street> Streets { get; set; } = new List<Street>();
}
