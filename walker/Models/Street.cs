using System;
using System.Collections.Generic;

namespace walker.Models;

public partial class Street
{
    public int Id { get; set; }

    public int CityId { get; set; }

    public string Name { get; set; } = null!;

    public virtual City City { get; set; } = null!;

    public virtual ICollection<StreetsSection> StreetsSections { get; set; } = new List<StreetsSection>();
}
