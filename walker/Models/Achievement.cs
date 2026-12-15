using System;
using System.Collections.Generic;

namespace walker.Models;

public partial class Achievement
{
    public int Id { get; set; }

    public string Label { get; set; } = null!;

    public string Description { get; set; } = null!;

    public virtual ICollection<UsersAchievement> UsersAchievements { get; set; } = new List<UsersAchievement>();
}
