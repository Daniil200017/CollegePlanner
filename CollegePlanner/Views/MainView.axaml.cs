using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;

namespace CollegePlanner.Views;

public partial class MainView : UserControl
{
    int tab;
    DateOnly day = Data.Today;

    readonly string[] tabNames = { "Сегодня", "Расписание", "Задания", "Настройки" };
    readonly string[] types = { "Лекция", "Практика", "Лабораторная", "Консультация", "Экзамен", "Зачёт" };

    public MainView()
    {
        InitializeComponent();

        for (int i = 0; i < tabNames.Length; i++)
        {
            var n = i;
            var text = new TextBlock { Text = tabNames[i], HorizontalAlignment = HorizontalAlignment.Center };
            text.Classes.Add("navtxt");
            var b = new Border { Padding = new Thickness(0, 14), Background = Brushes.Transparent, Child = text };
            b.Tapped += (_, _) =>
            {
                tab = n;
                Show();
            };
            Nav.Children.Add(b);
        }
        Show();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        var top = TopLevel.GetTopLevel(this);
        if (top == null) return;

        top.BackRequested += (_, args) =>
        {
            if (Overlay.IsVisible)
            {
                Close();
                args.Handled = true;
            }
        };

        var insets = top.InsetsManager;
        if (insets != null)
        {
            Root.Margin = insets.SafeAreaPadding;
            insets.SafeAreaChanged += (_, _) => Root.Margin = insets.SafeAreaPadding;
        }
    }

    // ---------- маленькие помощники ----------

    static TextBlock T(string s, string cls = "")
    {
        var t = new TextBlock { Text = s };
        if (cls != "")
        {
            foreach (var c in cls.Split(' ')) t.Classes.Add(c);
        }
        return t;
    }

    static Border Btn(string text, Action click, string cls = "")
    {
        var t = new TextBlock { Text = text, HorizontalAlignment = HorizontalAlignment.Center, FontWeight = FontWeight.SemiBold };
        if (cls == "accent") t.Foreground = Brushes.White;
        if (cls == "danger") t.Foreground = new SolidColorBrush(Color.Parse("#EE6A55"));
        var b = new Border { Child = t };
        b.Classes.Add("btn");
        if (cls != "") b.Classes.Add(cls);
        b.Tapped += (_, _) => click();
        return b;
    }

    static Border Card(Control child)
    {
        var b = new Border { Child = child };
        b.Classes.Add("card");
        return b;
    }

    static string RoomText(string room)
    {
        if (room == "" || room == "+") return "";
        return room.Length <= 5 ? "ауд. " + room : room;
    }

    void Open()
    {
        Form.Children.Clear();
        FormScroll.Offset = new Vector(0, 0);
        Overlay.IsVisible = true;
    }

    void Close()
    {
        Overlay.IsVisible = false;
        Show();
    }

    void Show()
    {
        for (int i = 0; i < Nav.Children.Count; i++)
        {
            var text = (TextBlock)((Border)Nav.Children[i]).Child!;
            if (i == tab) text.Classes.Add("on");
            else text.Classes.Remove("on");
        }

        Main.Children.Clear();
        Scroll.Offset = new Vector(0, 0);

        if (tab == 0) ShowToday();
        else if (tab == 1) ShowSchedule();
        else if (tab == 2) ShowTasks();
        else ShowSettings();
    }

    // ---------- карточки ----------

    void AddLessons(DateOnly d, string emptyText)
    {
        var list = Data.On(d);
        if (list.Count == 0)
        {
            Main.Children.Add(Card(T(emptyText, "muted")));
            return;
        }
        foreach (var l in list) Main.Children.Add(LessonCard(l));
    }

    Border LessonCard(Lesson l)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("62,*,Auto") };

        var time = new StackPanel { Spacing = 2 };
        time.Children.Add(new TextBlock { Text = l.Start.ToString("HH:mm"), FontWeight = FontWeight.Bold, FontSize = 16 });
        time.Children.Add(T(l.End.ToString("HH:mm"), "muted"));
        grid.Children.Add(time);

        var info = new StackPanel { Spacing = 3 };
        info.Children.Add(T(l.Name, "name"));
        var line = l.Type;
        var room = RoomText(l.Room);
        if (room != "") line += " · " + room;
        info.Children.Add(T(line, "muted"));
        if (l.Teacher != "") info.Children.Add(T(l.Teacher, "muted"));
        if (l.Group != 0) info.Children.Add(T("Подгруппа " + l.Group, "muted"));
        if (l.Note != "")
        {
            var note = T("Заметка: " + l.Note.Replace("\n", " "), "muted");
            note.TextWrapping = TextWrapping.NoWrap;
            note.TextTrimming = TextTrimming.CharacterEllipsis;
            info.Children.Add(note);
        }
        Grid.SetColumn(info, 1);
        grid.Children.Add(info);

        var open = Data.OpenTasks(l);
        if (open > 0)
        {
            var badge = new Border { Child = new TextBlock { Text = open.ToString(), Foreground = Brushes.White, FontSize = 12, FontWeight = FontWeight.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0) } };
            badge.Classes.Add("badge");
            Grid.SetColumn(badge, 2);
            grid.Children.Add(badge);
        }

        var card = Card(grid);
        var now = DateTime.Now;
        if (l.Date == Data.Today && TimeOnly.FromDateTime(now) >= l.Start && TimeOnly.FromDateTime(now) <= l.End)
            card.Classes.Add("now");
        card.Tapped += (_, _) => ShowLesson(l);
        return card;
    }

    // ---------- сегодня ----------

    void ShowToday()
    {
        var today = Data.Today;
        Title.Text = "Сегодня";
        SubTitle.Text = Data.Capital(Data.DateLong(today));

        Main.Children.Add(T("ПАРЫ СЕГОДНЯ", "h"));
        AddLessons(today, "Пар нет. Живём!");

        var tomorrow = today.AddDays(1);
        Main.Children.Add(T("ЗАВТРА · " + Data.DateLong(tomorrow).ToUpper(), "h"));
        AddLessons(tomorrow, "Завтра свобода");

        if (Data.On(today).Count == 0 && Data.On(tomorrow).Count == 0)
        {
            var later = Data.D.Lessons.Where(l => l.Date > tomorrow && Data.Visible(l)).Select(l => l.Date).OrderBy(d => d).ToList();
            if (later.Count > 0)
            {
                Main.Children.Add(T("БЛИЖАЙШИЙ УЧЕБНЫЙ ДЕНЬ · " + Data.DateLong(later[0]).ToUpper(), "h"));
                AddLessons(later[0], "");
            }
        }

        Main.Children.Add(T("НАПОМИНАНИЯ", "h"));
        var reminders = Data.Reminders();
        if (reminders.Count == 0)
        {
            Main.Children.Add(Card(T("Долгов нет. Подозрительно.", "muted")));
        }
        foreach (var r in reminders)
        {
            var box = new StackPanel { Spacing = 3 };
            box.Children.Add(T(r.Title, "name"));
            box.Children.Add(T(r.Text, "muted"));
            string when;
            if (!Data.S.RemindOn) when = "Напоминания выключены";
            else if (r.Time > DateTime.Now) when = "Напомню " + Data.Relative(DateOnly.FromDateTime(r.Time)) + " в " + r.Time.ToString("HH:mm");
            else when = "Это время уже прошло";
            var w = T(when, "muted");
            w.Foreground = Accent();
            box.Children.Add(w);
            Main.Children.Add(Card(box));
        }
    }

    // ---------- расписание ----------

    void ShowSchedule()
    {
        Title.Text = "Расписание";
        SubTitle.Text = "Группа 3821.9 · подгруппа " + Data.S.Subgroup;

        var monday = day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
        var sunday = monday.AddDays(6);

        var head = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        var prev = Btn("‹", () =>
        {
            day = day.AddDays(-7);
            Show();
        });
        var next = Btn("›", () =>
        {
            day = day.AddDays(7);
            Show();
        });
        var label = T(Data.DateText(monday) + " – " + Data.DateText(sunday), "name");
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(label, 1);
        Grid.SetColumn(next, 2);
        head.Children.Add(prev);
        head.Children.Add(label);
        head.Children.Add(next);
        Main.Children.Add(head);

        var strip = new UniformGrid { Columns = 7 };
        for (int i = 0; i < 7; i++)
        {
            var d = monday.AddDays(i);
            var on = d == day;
            var col = new StackPanel { Spacing = 3, HorizontalAlignment = HorizontalAlignment.Center };
            var a = T(Data.DayShort(d), "muted");
            var b = new TextBlock { Text = d.Day.ToString(), FontWeight = FontWeight.Bold, HorizontalAlignment = HorizontalAlignment.Center };
            var dot = new Border { Width = 5, Height = 5, CornerRadius = new CornerRadius(3), HorizontalAlignment = HorizontalAlignment.Center };
            if (Data.On(d).Count > 0) dot.Background = on ? Brushes.White : new SolidColorBrush(Color.Parse("#A0978B"));
            if (on)
            {
                a.Foreground = Brushes.White;
                b.Foreground = Brushes.White;
            }
            a.HorizontalAlignment = HorizontalAlignment.Center;
            col.Children.Add(a);
            col.Children.Add(b);
            col.Children.Add(dot);
            var chip = new Border { Child = col, Margin = new Thickness(2) };
            chip.Classes.Add("chip");
            if (on) chip.Classes.Add("on");
            chip.Tapped += (_, _) =>
            {
                day = d;
                Show();
            };
            strip.Children.Add(chip);
        }
        Main.Children.Add(strip);

        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        row.Children.Add(T(Data.Capital(Data.DateLong(day)).ToUpper(), "h"));
        var todayBtn = Btn("Сегодня", () =>
        {
            day = Data.Today;
            Show();
        });
        todayBtn.Padding = new Thickness(12, 6);
        Grid.SetColumn(todayBtn, 1);
        row.Children.Add(todayBtn);
        Main.Children.Add(row);

        AddLessons(day, "Пусто, можно гулять");

        var add = Btn("+ Добавить пару", () => EditLesson(null), "accent");
        add.Margin = new Thickness(0, 8, 0, 0);
        Main.Children.Add(add);
    }

    // ---------- пара ----------

    void ShowLesson(Lesson l)
    {
        Open();
        var note = new TextBox { Text = l.Note, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 90, PlaceholderText = "Что взять, что повторить" };

        void Save()
        {
            l.Note = note.Text ?? "";
            Data.Save();
        }

        var back = Btn("‹ Назад", () =>
        {
            Save();
            Close();
        });
        back.HorizontalAlignment = HorizontalAlignment.Left;
        Form.Children.Add(back);

        var title = T(l.Name, "title");
        title.FontSize = 22;
        Form.Children.Add(title);

        var info = new StackPanel { Spacing = 4 };
        info.Children.Add(T(Data.Capital(Data.DateLong(l.Date)), "name"));
        info.Children.Add(T(l.Start.ToString("HH:mm") + " – " + l.End.ToString("HH:mm") + " · " + l.Pair + " пара", "muted"));
        info.Children.Add(T(l.Type, "muted"));
        if (RoomText(l.Room) != "") info.Children.Add(T(RoomText(l.Room), "muted"));
        if (l.Teacher != "") info.Children.Add(T(l.Teacher, "muted"));
        if (l.Group != 0) info.Children.Add(T("Подгруппа " + l.Group, "muted"));
        Form.Children.Add(Card(info));

        Form.Children.Add(T("ЗАМЕТКА", "h"));
        Form.Children.Add(note);

        Form.Children.Add(T("ЗАДАНИЯ К ЭТОЙ ПАРЕ", "h"));
        var here = new StackPanel { Spacing = 6 };
        Form.Children.Add(here);

        var nextLesson = Data.Next(l.Name, l.Date);
        Form.Children.Add(T("ЗАДАНИЯ К СЛЕДУЮЩЕЙ ПАРЕ", "h"));
        Form.Children.Add(T(nextLesson == null ? "Следующей пары нет, задание будет без даты" : "Следующая пара: " + Data.DateLong(nextLesson.Date), "muted"));
        var later = new StackPanel { Spacing = 6 };
        Form.Children.Add(later);

        void Fill()
        {
            FillTasks(here, l.Name, l.Date, Fill);
            if (nextLesson != null) FillTasks(later, l.Name, nextLesson.Date, Fill);
            else FillTasks(later, l.Name, null, Fill);
        }

        var input = new TextBox { PlaceholderText = "Новое задание" };
        var addRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 8 };
        addRow.Children.Add(input);
        var addBtn = Btn("Добавить", () =>
        {
            var text = (input.Text ?? "").Trim();
            if (text == "") return;
            Data.D.Tasks.Add(new TaskItem { Subject = l.Name, Text = text, Due = nextLesson?.Date });
            Data.Save();
            input.Text = "";
            Fill();
        }, "accent");
        Grid.SetColumn(addBtn, 1);
        addRow.Children.Add(addBtn);
        Form.Children.Add(addRow);
        Fill();

        var buttons = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 8, Margin = new Thickness(0, 12, 0, 0) };
        buttons.Children.Add(Btn("Изменить пару", () =>
        {
            Save();
            EditLesson(l);
        }));
        var ready = Btn("Готово", () =>
        {
            Save();
            Close();
        }, "accent");
        Grid.SetColumn(ready, 1);
        buttons.Children.Add(ready);
        Form.Children.Add(buttons);
    }

    void FillTasks(StackPanel box, string subject, DateOnly? due, Action refresh)
    {
        box.Children.Clear();
        var list = Data.D.Tasks.Where(t => t.Subject == subject && t.Due == due).ToList();
        if (list.Count == 0)
        {
            box.Children.Add(T("Пока пусто", "muted"));
            return;
        }
        foreach (var t in list) box.Children.Add(Card(TaskRow(t, false, refresh)));
    }

    Grid TaskRow(TaskItem t, bool showSubject, Action? refresh)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 6 };

        var text = T(t.Text, "name");
        text.FontSize = 15;
        if (t.Done) text.Classes.Add("done");

        var check = new CheckBox { IsChecked = t.Done, VerticalAlignment = VerticalAlignment.Top };
        check.IsCheckedChanged += (_, _) =>
        {
            t.Done = check.IsChecked == true;
            if (t.Done) text.Classes.Add("done");
            else text.Classes.Remove("done");
            Data.Save();
        };
        grid.Children.Add(check);

        var info = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center, Background = Brushes.Transparent };
        info.Children.Add(text);
        if (showSubject)
        {
            var line = t.Subject;
            if (t.Due == null) line += " · без даты";
            else if (t.Due < Data.Today && !t.Done) line += " · к " + Data.DateText(t.Due.Value) + " (просрочено)";
            else line += " · к " + Data.DateText(t.Due.Value);
            info.Children.Add(T(line, "muted"));
            info.Tapped += (_, _) => EditTask(t);
        }
        Grid.SetColumn(info, 1);
        grid.Children.Add(info);

        if (refresh != null)
        {
            var del = new Border { Padding = new Thickness(10, 4), Background = Brushes.Transparent, Child = T("✕", "muted") };
            del.Tapped += (_, _) =>
            {
                Data.D.Tasks.Remove(t);
                Data.Save();
                refresh();
            };
            Grid.SetColumn(del, 2);
            grid.Children.Add(del);
        }
        return grid;
    }

    // ---------- добавить / изменить пару ----------

    void EditLesson(Lesson? lesson)
    {
        var isNew = lesson == null;
        var cur = lesson ?? new Lesson { Date = day, Pair = 1, Type = "Практика" };

        Open();
        Form.Children.Add(T(isNew ? "Новая пара" : "Изменить пару", "title"));

        var name = new TextBox { Text = cur.Name, PlaceholderText = "Название предмета" };
        var pick = new ComboBox { ItemsSource = Data.Subjects(), PlaceholderText = "Или выбери из списка" };
        pick.SelectionChanged += (_, _) =>
        {
            if (pick.SelectedItem is string s) name.Text = s;
        };

        var date = new CalendarDatePicker { SelectedDate = cur.Date.ToDateTime(TimeOnly.MinValue), HorizontalAlignment = HorizontalAlignment.Stretch };

        var pairs = new List<string>();
        for (int i = 0; i < 6; i++)
            pairs.Add((i + 1) + " пара · " + Data.Starts[i].ToString("HH:mm"));
        var pair = new ComboBox { ItemsSource = pairs, SelectedIndex = Math.Clamp(cur.Pair - 1, 0, 5) };

        var type = new ComboBox { ItemsSource = types, SelectedIndex = Math.Max(0, Array.IndexOf(types, cur.Type)) };
        var teacher = new TextBox { Text = cur.Teacher, PlaceholderText = "Преподаватель" };
        var room = new TextBox { Text = cur.Room, PlaceholderText = "Аудитория" };
        var group = new ComboBox { ItemsSource = new[] { "Вся группа", "Подгруппа 1", "Подгруппа 2" }, SelectedIndex = cur.Group };
        var error = T("", "muted");
        error.Foreground = new SolidColorBrush(Color.Parse("#EE6A55"));

        Form.Children.Add(T("ПРЕДМЕТ", "h"));
        Form.Children.Add(name);
        Form.Children.Add(pick);
        Form.Children.Add(T("ДАТА", "h"));
        Form.Children.Add(date);
        Form.Children.Add(T("ВРЕМЯ", "h"));
        Form.Children.Add(pair);
        Form.Children.Add(T("ТИП", "h"));
        Form.Children.Add(type);
        Form.Children.Add(T("ПРЕПОДАВАТЕЛЬ И АУДИТОРИЯ", "h"));
        Form.Children.Add(teacher);
        Form.Children.Add(room);
        Form.Children.Add(T("КТО ИДЁТ", "h"));
        Form.Children.Add(group);
        Form.Children.Add(error);

        var save = Btn("Сохранить", () =>
        {
            var n = (name.Text ?? "").Trim();
            if (n == "")
            {
                error.Text = "А как предмет называется?";
                return;
            }
            if (date.SelectedDate == null)
            {
                error.Text = "Дату забыл";
                return;
            }

            cur.Name = n;
            cur.Date = DateOnly.FromDateTime(date.SelectedDate.Value);
            cur.Pair = pair.SelectedIndex + 1;
            Data.FixTimes(cur);
            cur.Type = types[Math.Max(0, type.SelectedIndex)];
            cur.Teacher = (teacher.Text ?? "").Trim();
            cur.Room = (room.Text ?? "").Trim();
            cur.Group = Math.Max(0, group.SelectedIndex);

            if (isNew) Data.D.Lessons.Add(cur);
            Data.D.Lessons = Data.D.Lessons.OrderBy(l => l.Date).ThenBy(l => l.Pair).ToList();
            Data.FixTasks();
            Data.Save();
            day = cur.Date;
            if (isNew) tab = 1;
            Close();
        }, "accent");
        save.Margin = new Thickness(0, 10, 0, 0);
        Form.Children.Add(save);

        if (!isNew)
        {
            Form.Children.Add(Btn("Удалить пару", () =>
            {
                Data.D.Lessons.Remove(cur);
                Data.FixTasks();
                Data.Save();
                Close();
            }, "danger"));
        }
        Form.Children.Add(Btn("Отмена", Close));
    }

    // ---------- задания ----------

    void ShowTasks()
    {
        var open = Data.D.Tasks.Where(t => !t.Done).OrderBy(t => t.Due ?? DateOnly.MaxValue).ThenBy(t => t.Subject).ToList();
        var done = Data.D.Tasks.Where(t => t.Done).OrderBy(t => t.Subject).ToList();

        Title.Text = "Задания";
        SubTitle.Text = open.Count == 0 ? "Всё сдано, красота" : "Осталось: " + open.Count;

        Main.Children.Add(Btn("+ Добавить задание", () => EditTask(null), "accent"));

        Main.Children.Add(T("НУЖНО СДЕЛАТЬ", "h"));
        if (open.Count == 0) Main.Children.Add(Card(T("Пока чисто", "muted")));
        foreach (var t in open) Main.Children.Add(Card(TaskRow(t, true, null)));

        if (done.Count > 0)
        {
            Main.Children.Add(T("ГОТОВО", "h"));
            foreach (var t in done) Main.Children.Add(Card(TaskRow(t, true, null)));
        }
    }

    void EditTask(TaskItem? task)
    {
        var isNew = task == null;
        var cur = task ?? new TaskItem();

        Open();
        Form.Children.Add(T(isNew ? "Новое задание" : "Задание", "title"));

        var subjects = Data.Subjects();
        var subject = new ComboBox { ItemsSource = subjects, PlaceholderText = "Выбери предмет" };
        if (cur.Subject != "") subject.SelectedItem = cur.Subject;
        var text = new TextBox { Text = cur.Text, PlaceholderText = "Что нужно сделать", AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 80 };
        var due = new CalendarDatePicker { HorizontalAlignment = HorizontalAlignment.Stretch };
        if (cur.Due != null) due.SelectedDate = cur.Due.Value.ToDateTime(TimeOnly.MinValue);

        subject.SelectionChanged += (_, _) =>
        {
            if (isNew && subject.SelectedItem is string s)
            {
                var next = Data.Next(s, Data.Today);
                due.SelectedDate = next?.Date.ToDateTime(TimeOnly.MinValue);
            }
        };

        var error = T("", "muted");
        error.Foreground = new SolidColorBrush(Color.Parse("#EE6A55"));

        Form.Children.Add(T("ПРЕДМЕТ", "h"));
        Form.Children.Add(subject);
        Form.Children.Add(T("ЗАДАНИЕ", "h"));
        Form.Children.Add(text);
        Form.Children.Add(T("К КАКОЙ ПАРЕ (ДАТА)", "h"));
        Form.Children.Add(due);
        Form.Children.Add(T("Дата подставится сама", "muted"));
        Form.Children.Add(error);

        var save = Btn("Сохранить", () =>
        {
            var s = subject.SelectedItem as string;
            var tx = (text.Text ?? "").Trim();
            if (s == null)
            {
                error.Text = "Выбери предмет";
                return;
            }
            if (tx == "")
            {
                error.Text = "Пустое задание — не задание";
                return;
            }
            cur.Subject = s;
            cur.Text = tx;
            cur.Due = due.SelectedDate == null ? null : DateOnly.FromDateTime(due.SelectedDate.Value);
            if (isNew) Data.D.Tasks.Add(cur);
            Data.Save();
            Close();
        }, "accent");
        save.Margin = new Thickness(0, 10, 0, 0);
        Form.Children.Add(save);

        if (!isNew)
        {
            Form.Children.Add(Btn("Удалить", () =>
            {
                Data.D.Tasks.Remove(cur);
                Data.Save();
                Close();
            }, "danger"));
        }
        Form.Children.Add(Btn("Отмена", Close));
    }

    // ---------- настройки ----------

    Grid Row(string title, Control right)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var t = T(title, "name");
        t.VerticalAlignment = VerticalAlignment.Center;
        t.FontSize = 15;
        grid.Children.Add(t);
        Grid.SetColumn(right, 1);
        grid.Children.Add(right);
        return grid;
    }

    IBrush Accent()
    {
        if (this.TryFindResource("Accent", ActualThemeVariant, out var res) && res is IBrush b) return b;
        return Brushes.OrangeRed;
    }

    void ShowSettings()
    {
        Title.Text = "Настройки";
        SubTitle.Text = "Группа 3821.9";

        var theme = new ToggleSwitch { IsChecked = Data.S.Dark, OnContent = "", OffContent = "" };
        theme.IsCheckedChanged += (_, _) =>
        {
            Data.S.Dark = theme.IsChecked == true;
            App.SetTheme(Data.S.Dark);
            Data.Save();
        };

        var sub = new ComboBox { ItemsSource = new[] { "1", "2" }, SelectedIndex = Data.S.Subgroup - 1, MinWidth = 80, HorizontalAlignment = HorizontalAlignment.Right };
        sub.SelectionChanged += (_, _) =>
        {
            if (sub.SelectedIndex < 0) return;
            Data.S.Subgroup = sub.SelectedIndex + 1;
            Data.FixTasks();
            Data.Save();
        };

        Main.Children.Add(T("ВНЕШНИЙ ВИД", "h"));
        Main.Children.Add(Card(Row("Тёмная тема", theme)));

        Main.Children.Add(T("ПОДГРУППА", "h"));
        Main.Children.Add(Card(Row("Моя подгруппа", sub)));

        var remind = new ToggleSwitch { IsChecked = Data.S.RemindOn, OnContent = "", OffContent = "" };
        remind.IsCheckedChanged += (_, _) =>
        {
            Data.S.RemindOn = remind.IsChecked == true;
            Data.Save();
        };

        var timePicker = new TimePicker { ClockIdentifier = "24HourClock", SelectedTime = new TimeSpan(Data.S.RemindHour, Data.S.RemindMinute, 0) };
        timePicker.SelectedTimeChanged += (_, e) =>
        {
            if (e.NewTime == null) return;
            Data.S.RemindHour = e.NewTime.Value.Hours;
            Data.S.RemindMinute = e.NewTime.Value.Minutes;
            Data.Save();
        };

        var remBox = new StackPanel { Spacing = 12 };
        remBox.Children.Add(Row("Напоминать о заданиях", remind));
        var timeTitle = T("Во сколько (накануне)", "name");
        timeTitle.FontSize = 15;
        timePicker.HorizontalAlignment = HorizontalAlignment.Left;
        timePicker.Width = 200;
        remBox.Children.Add(timeTitle);
        remBox.Children.Add(timePicker);
        remBox.Children.Add(T("Накануне вечером напомню, если есть долги", "muted"));

        Main.Children.Add(T("НАПОМИНАНИЯ", "h"));
        Main.Children.Add(Card(remBox));

        if (Data.ShowNow != null)
        {
            Main.Children.Add(Btn("Проверить уведомление", () =>
                Data.ShowNow!("Планировщик", "Эй, там задание горит")));
        }

        var status = T("", "muted");
        status.Foreground = Accent();

        Main.Children.Add(T("РАСПИСАНИЕ", "h"));
        var schedBox = new StackPanel { Spacing = 10 };
        schedBox.Children.Add(T("Расписание из PDF уже внутри. Пары можно править руками, заметки и задания не пропадут.", "muted"));
        schedBox.Children.Add(Btn("Обновить из файла (json)", () => ImportFile(status)));
        schedBox.Children.Add(Btn("Вернуть расписание из PDF", () =>
        {
            Data.ResetSchedule();
            status.Text = "Вернул как в PDF";
        }));
        schedBox.Children.Add(status);
        Main.Children.Add(Card(schedBox));
    }

    async void ImportFile(TextBlock status)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top == null) return;

        var type = new FilePickerFileType("JSON") { Patterns = new[] { "*.json" }, MimeTypes = new[] { "application/json", "text/plain" } };
        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Файл с расписанием",
            AllowMultiple = false,
            FileTypeFilter = new[] { type }
        });
        if (files.Count == 0) return;

        try
        {
            using var stream = await files[0].OpenReadAsync();
            using var reader = new StreamReader(stream);
            var json = await reader.ReadToEndAsync();
            Data.ImportFile(json);
            status.Text = "Расписание обновлено";
        }
        catch
        {
            status.Text = "Файл не читается";
        }
    }
}
