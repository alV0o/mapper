using System;
using System.Collections.Generic;

namespace walker.Models;

public partial class User
{
    public int Id { get; set; }

    public string Username { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string Password { get; set; } = null!;

    public long Xp { get; set; }

    public virtual ICollection<UsersAchievement> UsersAchievements { get; set; } = new List<UsersAchievement>();

    public virtual ICollection<UsersTask> UsersTasks { get; set; } = new List<UsersTask>();
}
