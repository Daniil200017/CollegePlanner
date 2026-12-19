namespace CollegePlanner;

public class Lesson
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public DateOnly Date { get; set; }
    public int Pair { get; set; }
    public TimeOnly Start { get; set; }
    public TimeOnly End { get; set; }
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public string Teacher { get; set; } = "";
    public string Room { get; set; } = "";
    public int Group { get; set; }
    public string Note { get; set; } = "";
}

public class TaskItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Subject { get; set; } = "";
    public string Text { get; set; } = "";
    public bool Done { get; set; }
    public DateOnly? Due { get; set; }
}

public class Settings
{
    public bool Dark { get; set; } = true;
    public int Subgroup { get; set; } = 1;
    public bool RemindOn { get; set; } = true;
    public int RemindHour { get; set; } = 20;
    public int RemindMinute { get; set; } = 0;
}

public class AppData
{
    public List<Lesson> Lessons { get; set; } = new();
    public List<TaskItem> Tasks { get; set; } = new();
    public Settings Settings { get; set; } = new();
}

public class Reminder
{
    public DateTime Time { get; set; }
    public DateOnly Due { get; set; }
    public string Subject { get; set; } = "";
    public string Title { get; set; } = "";
    public string Text { get; set; } = "";
}
