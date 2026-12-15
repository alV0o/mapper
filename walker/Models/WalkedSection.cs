using System;
using System.Collections.Generic;

namespace walker.Models;

public partial class WalkedSection
{
    public int Id { get; set; }

    public int SectionId { get; set; }

    public int UserId { get; set; }

    public DateOnly CompletedAt { get; set; }

    public virtual StreetsSection Section { get; set; } = null!;
}
