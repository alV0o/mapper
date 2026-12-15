using System;
using System.Collections.Generic;

namespace walker.Models;

public partial class Task
{
    public int Id { get; set; }

    public string Description { get; set; } = null!;

    public int RewardXp { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public virtual ICollection<UsersTask> UsersTasks { get; set; } = new List<UsersTask>();
}
