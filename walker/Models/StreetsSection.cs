using System;
using System.Collections.Generic;
using NetTopologySuite.Geometries;

namespace walker.Models;

public partial class StreetsSection
{
    public long Id { get; set; }

    public long StreetId { get; set; }

    public long StartId { get; set; }

    public long EndId { get; set; }

    public LineString Geometry { get; set; } = null!;

    public virtual Street Street { get; set; } = null!;

    public virtual ICollection<WalkedSection> WalkedSections { get; set; } = new List<WalkedSection>();
}
