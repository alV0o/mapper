using System;
using System.Collections.Generic;

namespace walker.Models;

public partial class UsersAchievement
{
    public int Id { get; set; }

    public int AchievementId { get; set; }

    public int UserId { get; set; }

    public DateOnly ReceiptDate { get; set; }

    public virtual Achievement Achievement { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
