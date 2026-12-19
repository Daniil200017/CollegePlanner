using System;
using System.Collections.Generic;
using System.Linq;
using Android.App;
using Android.Content;
using Android.OS;
using AndroidX.Core.App;

namespace CollegePlanner.Android;

[BroadcastReceiver(Enabled = true, Exported = false)]
public class ReminderReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context == null || intent == null) return;
        var title = intent.GetStringExtra("title") ?? "Напоминание";
        var text = intent.GetStringExtra("text") ?? "";
        var id = intent.GetIntExtra("id", 1);
        Notifier.Show(context, title, text, id);
    }
}

[BroadcastReceiver(Enabled = true, Exported = true)]
[IntentFilter(new[] { Intent.ActionBootCompleted })]
public class BootReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        try
        {
            Data.Schedule = Notifier.Schedule;
            Data.Load();
        }
        catch
        {
        }
    }
}

public static class Notifier
{
    const string Channel = "reminders";

    public static void Schedule(List<Reminder> list)
    {
        var ctx = global::Android.App.Application.Context;
        var alarm = (AlarmManager?)ctx.GetSystemService(Context.AlarmService);
        if (alarm == null) return;

        var prefs = ctx.GetSharedPreferences("alarms", FileCreationMode.Private)!;
        var old = prefs.GetInt("count", 0);
        for (int i = 0; i < old; i++)
        {
            alarm.Cancel(Pending(ctx, i, "", ""));
        }

        var n = 0;
        foreach (var r in list.Take(50))
        {
            var ms = new DateTimeOffset(r.Time).ToUnixTimeMilliseconds();
            alarm.SetAndAllowWhileIdle(AlarmType.RtcWakeup, ms, Pending(ctx, n, r.Title, r.Text));
            n++;
        }
        prefs.Edit()!.PutInt("count", n)!.Apply();
    }

    static PendingIntent Pending(Context ctx, int code, string title, string text)
    {
        var intent = new Intent(ctx, typeof(ReminderReceiver));
        intent.PutExtra("title", title);
        intent.PutExtra("text", text);
        intent.PutExtra("id", code + 100);
        return PendingIntent.GetBroadcast(ctx, code, intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;
    }

    public static void Show(Context ctx, string title, string text, int id)
    {
        var manager = (NotificationManager?)ctx.GetSystemService(Context.NotificationService);
        if (manager == null) return;

        if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
        {
            var channel = new NotificationChannel(Channel, "Напоминания", NotificationImportance.High);
            manager.CreateNotificationChannel(channel);
        }

        var open = new Intent(ctx, typeof(MainActivity));
        var tap = PendingIntent.GetActivity(ctx, 0, open, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

        var builder = new NotificationCompat.Builder(ctx, Channel)
            .SetSmallIcon(ctx.Resources!.GetIdentifier("notify", "drawable", ctx.PackageName))
            .SetContentTitle(title)
            .SetContentText(text)
            .SetStyle(new NotificationCompat.BigTextStyle().BigText(text))
            .SetPriority(NotificationCompat.PriorityHigh)
            .SetContentIntent(tap)
            .SetAutoCancel(true);

        manager.Notify(id, builder.Build());
    }
}
