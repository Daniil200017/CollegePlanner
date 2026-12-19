using System.Text.Json;
using Avalonia.Platform;

namespace CollegePlanner;

public static class Data
{
    public static AppData D = new();
    public static Action<List<Reminder>>? Schedule;
    public static Action<string, string>? ShowNow;

    static readonly string[] Months = { "января", "февраля", "марта", "апреля", "мая", "июня", "июля", "августа", "сентября", "октября", "ноября", "декабря" };
    static readonly string[] Days = { "воскресенье", "понедельник", "вторник", "среда", "четверг", "пятница", "суббота" };
    static readonly string[] DaysShort = { "Вс", "Пн", "Вт", "Ср", "Чт", "Пт", "Сб" };

    public static readonly TimeOnly[] Starts =
    {
        new(9, 0), new(10, 40), new(12, 20), new(14, 30), new(16, 10), new(17, 50)
    };

    static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    static string FilePath
    {
        get
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "college-planner");
            Directory.CreateDirectory(folder);
            return Path.Combine(folder, "data.json");
        }
    }

    public static Settings S => D.Settings;

    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    public static string DateText(DateOnly d) => d.Day + " " + Months[d.Month - 1];

    public static string DateLong(DateOnly d) => Days[(int)d.DayOfWeek] + ", " + DateText(d);

    public static string DayShort(DateOnly d) => DaysShort[(int)d.DayOfWeek];

    public static string Capital(string s) => s.Length == 0 ? s : char.ToUpper(s[0]) + s.Substring(1);

    public static string Relative(DateOnly d)
    {
        if (d == Today) return "сегодня";
        if (d == Today.AddDays(1)) return "завтра";
        return DateText(d);
    }

    public static void Load()
    {
        var ok = false;
        try
        {
            if (File.Exists(FilePath))
            {
                var loaded = JsonSerializer.Deserialize<AppData>(File.ReadAllText(FilePath));
                if (loaded != null)
                {
                    D = loaded;
                    ok = true;
                }
            }
        }
        catch
        {
            ok = false;
        }

        if (!ok)
        {
            D = new AppData();
            D.Lessons = ReadSeed();
        }
        Save();
    }

    static List<Lesson> ReadSeed()
    {
        using var stream = AssetLoader.Open(new Uri("avares://CollegePlanner/Assets/schedule.json"));
        return JsonSerializer.Deserialize<List<Lesson>>(stream) ?? new List<Lesson>();
    }

    public static void Save()
    {
        try
        {
            File.WriteAllText(FilePath, JsonSerializer.Serialize(D, Options));
        }
        catch
        {
        }
        var now = DateTime.Now;
        var list = S.RemindOn ? Reminders().Where(r => r.Time > now).ToList() : new List<Reminder>();
        Schedule?.Invoke(list);
    }

    public static bool Visible(Lesson l) => l.Group == 0 || l.Group == S.Subgroup;

    public static List<Lesson> On(DateOnly d)
    {
        return D.Lessons.Where(l => l.Date == d && Visible(l)).OrderBy(l => l.Pair).ToList();
    }

    public static List<string> Subjects()
    {
        return D.Lessons.Select(l => l.Name).Distinct().OrderBy(n => n).ToList();
    }

    public static Lesson? Next(string subject, DateOnly after)
    {
        return D.Lessons
            .Where(l => l.Name == subject && l.Date > after && Visible(l))
            .OrderBy(l => l.Date).ThenBy(l => l.Pair)
            .FirstOrDefault();
    }

    public static List<TaskItem> TasksFor(Lesson l)
    {
        return D.Tasks.Where(t => t.Subject == l.Name && t.Due == l.Date).ToList();
    }

    public static int OpenTasks(Lesson l) => TasksFor(l).Count(t => !t.Done);

    public static TimeOnly RemindTime => new(S.RemindHour, S.RemindMinute);

    public static List<Reminder> Reminders()
    {
        var result = new List<Reminder>();
        var groups = D.Tasks
            .Where(t => !t.Done && t.Due != null && t.Due >= Today)
            .GroupBy(t => new { t.Subject, Due = t.Due!.Value });

        foreach (var g in groups)
        {
            var time = g.Key.Due.AddDays(-1).ToDateTime(RemindTime);
            var texts = g.Select(t => t.Text).ToList();
            result.Add(new Reminder
            {
                Time = time,
                Due = g.Key.Due,
                Subject = g.Key.Subject,
                Title = Capital(Relative(g.Key.Due)) + " пара: " + g.Key.Subject,
                Text = string.Join("; ", texts)
            });
        }
        return result.OrderBy(r => r.Due).ThenBy(r => r.Subject).ToList();
    }

    public static void FixTimes(Lesson l)
    {
        if (l.Pair >= 1 && l.Pair <= 6)
        {
            l.Start = Starts[l.Pair - 1];
            l.End = l.Start.AddMinutes(90);
        }
    }

    public static void Merge(List<Lesson> fresh)
    {
        if (fresh.Count == 0) return;
        foreach (var l in fresh)
        {
            if (l.Start == default) FixTimes(l);
            var old = D.Lessons.FirstOrDefault(o => o.Date == l.Date && o.Pair == l.Pair && o.Name == l.Name && o.Group == l.Group);
            if (old != null && l.Note == "") l.Note = old.Note;
        }

        var dates = fresh.Select(l => l.Date).ToHashSet();
        D.Lessons.RemoveAll(l => dates.Contains(l.Date));
        D.Lessons.AddRange(fresh);
        D.Lessons = D.Lessons.OrderBy(l => l.Date).ThenBy(l => l.Pair).ToList();
        FixTasks();
        Save();
    }

    public static void ResetSchedule()
    {
        var fresh = ReadSeed();
        var notes = D.Lessons.Where(l => l.Note != "").ToList();
        foreach (var l in fresh)
        {
            var old = notes.FirstOrDefault(o => o.Date == l.Date && o.Pair == l.Pair && o.Name == l.Name);
            if (old != null) l.Note = old.Note;
        }
        D.Lessons = fresh;
        FixTasks();
        Save();
    }

    public static void ImportFile(string json)
    {
        var fresh = JsonSerializer.Deserialize<List<Lesson>>(json) ?? new List<Lesson>();
        Merge(fresh);
    }

    public static void FixTasks()
    {
        foreach (var t in D.Tasks.Where(t => !t.Done && t.Due != null))
        {
            var due = t.Due!.Value;
            var exists = D.Lessons.Any(l => l.Name == t.Subject && l.Date == due);
            if (!exists)
            {
                t.Due = Next(t.Subject, due.AddDays(-1))?.Date;
            }
        }
    }
}
