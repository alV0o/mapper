using System;
using System.Collections.Generic;

namespace walker.Models;

public partial class WalkedSection
{
    public long Id { get; set; }

    public long SectionId { get; set; }

    public int UserId { get; set; }

    public DateOnly CompletedAt { get; set; }

    public virtual StreetsSection Section { get; set; } = null!;
}
