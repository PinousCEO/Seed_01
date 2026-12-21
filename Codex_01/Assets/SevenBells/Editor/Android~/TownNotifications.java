package com.pinous.sevenbells.mobile;

import android.app.Activity;
import android.app.AlarmManager;
import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.os.Build;
import android.provider.Settings;
import java.lang.ref.WeakReference;
import org.json.JSONArray;
import org.json.JSONException;
import org.json.JSONObject;

// One inexact wake-up for the next deadline. Always read the latest plan when
// it fires so that an acceleration or a collection supersedes a queued alarm.
public final class TownNotifications extends BroadcastReceiver {
    static final String TOWN = "sb_town_v1";
    static final String NEWS = "sb_news_v1";
    private static final String PLAN = "pending";
    private static final String MASK = "choices";
    private static final int ALARM = 701;
    private static WeakReference<Activity> game = new WeakReference<>(null);

    private static SharedPreferences prefs(Context c) {
        return c.getSharedPreferences("sevenbells_town_reminders", Context.MODE_PRIVATE);
    }

    public static void setup(Activity activity, boolean english) {
        game = new WeakReference<>(activity);
        prefs(activity).edit().putBoolean("english", english).apply();
        if (Build.VERSION.SDK_INT >= 26) {
            NotificationManager n = activity.getSystemService(NotificationManager.class);
            n.createNotificationChannel(new NotificationChannel(TOWN, english ? "Town" : "마을 소식",
                    NotificationManager.IMPORTANCE_DEFAULT));
            if (hasRemote()) n.createNotificationChannel(new NotificationChannel(NEWS,
                    english ? "Service notices" : "서비스 공지", NotificationManager.IMPORTANCE_DEFAULT));
        }
    }

    public static boolean hasRemote() {
        try {
            Class.forName("com.pinous.sevenbells.mobile.RemoteNotices", false, TownNotifications.class.getClassLoader());
            return true;
        } catch (ClassNotFoundException e) { return false; }
    }

    static boolean allowed(Context c, String channel) {
        NotificationManager n = c.getSystemService(NotificationManager.class);
        if (!n.areNotificationsEnabled()) return false;
        if (Build.VERSION.SDK_INT < 26) return true;
        NotificationChannel ch = n.getNotificationChannel(channel);
        return ch != null && ch.getImportance() != NotificationManager.IMPORTANCE_NONE;
    }

    public static boolean permitted(Context c, boolean remote) {
        return allowed(c, remote ? NEWS : TOWN);
    }

    public static void permissions(Activity activity) {
        Intent intent = Build.VERSION.SDK_INT >= 26
                ? new Intent(Settings.ACTION_APP_NOTIFICATION_SETTINGS)
                    .putExtra(Settings.EXTRA_APP_PACKAGE, activity.getPackageName())
                : new Intent(Settings.ACTION_APPLICATION_DETAILS_SETTINGS,
                    android.net.Uri.parse("package:" + activity.getPackageName()));
        activity.startActivity(intent);
    }

    public static int choices(Context c) { return prefs(c).getInt(MASK, 0); }

    private static int kind(int id) {
        if (id >= 1 && id <= 9) return 1;
        if (id == 20 || id == 21) return 2;
        return id == 22 ? 4 : 0;
    }

    public static synchronized void replace(Context c, int choices, String json) throws JSONException {
        JSONArray rows = new JSONObject(json).getJSONArray("rows");
        JSONArray enabled = new JSONArray();
        for (int i = 0; i < rows.length(); ++i) {
            JSONObject row = rows.getJSONObject(i);
            if ((choices & kind(row.getInt("id"))) != 0) enabled.put(row);
        }
        int disabled = choices(c) & ~choices;
        if (disabled != 0) {
            NotificationManager manager = c.getSystemService(NotificationManager.class);
            manager.cancel(99);
            for (int id = 1; id <= 22; ++id) if ((disabled & kind(id)) != 0) manager.cancel(id);
        }
        prefs(c).edit().putInt(MASK, choices).putString(PLAN, enabled.toString()).apply();
        schedule(c, enabled);
    }

    private static void schedule(Context c, JSONArray rows) throws JSONException {
        Intent intent = new Intent(c, TownNotifications.class);
        PendingIntent pending = PendingIntent.getBroadcast(c, ALARM, intent,
                PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE);
        AlarmManager alarms = c.getSystemService(AlarmManager.class);
        long next = Long.MAX_VALUE;
        for (int i = 0; i < rows.length(); ++i)
            next = Math.min(next, rows.getJSONObject(i).getLong("unixMs"));
        if (next == Long.MAX_VALUE || !allowed(c, TOWN)) alarms.cancel(pending);
        else alarms.setAndAllowWhileIdle(AlarmManager.RTC_WAKEUP, next, pending);
    }

    @Override public void onReceive(Context c, Intent intent) {
        synchronized (TownNotifications.class) {
            try {
                JSONArray rows = new JSONArray(prefs(c).getString(PLAN, "[]"));
                if (rows.length() == 0) return;
                long now = System.currentTimeMillis();
                JSONArray future = new JSONArray();
                JSONArray due = new JSONArray();
                Activity activity = game.get();
                boolean visible = activity != null && activity.hasWindowFocus();
                for (int i = 0; i < rows.length(); ++i) {
                    JSONObject row = rows.getJSONObject(i);
                    int id = row.getInt("id");
                    if ((kind(id) & choices(c)) == 0) continue;
                    // A delayed mill reminder may outlive the upgrade that collected its gold.
                    long expires = row.optLong("expiresUnixMs", 0);
                    if (expires > 0 && now >= expires) continue;
                    if (row.getLong("unixMs") > now) future.put(row);
                    else if (!visible) due.put(row);
                }
                prefs(c).edit().putString(PLAN, future.toString()).apply();
                schedule(c, future);
                if (due.length() == 1) {
                    JSONObject row = due.getJSONObject(0);
                    post(c, TOWN, row.getInt("id"), row.getString("title"), row.getString("body"));
                } else if (due.length() > 1) {
                    StringBuilder lines = new StringBuilder();
                    for (int i = 0; i < due.length(); i++) {
                        if (i > 0) lines.append('\n');
                        lines.append(due.getJSONObject(i).getString("title"));
                    }
                    post(c, TOWN, 99, prefs(c).getBoolean("english", false)
                            ? "Town updates" : "마을에 새 소식이 있어요", lines.toString());
                }
            } catch (JSONException invalid) {
                prefs(c).edit().remove(PLAN).apply();
            }
        }
    }

    static void post(Context c, String channel, int id, String title, String body) {
        if (!allowed(c, channel)) return;
        Intent launch = c.getPackageManager().getLaunchIntentForPackage(c.getPackageName());
        if (launch == null) return;
        launch.addFlags(Intent.FLAG_ACTIVITY_SINGLE_TOP | Intent.FLAG_ACTIVITY_CLEAR_TOP);
        PendingIntent tap = PendingIntent.getActivity(c, id, launch,
                PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE);
        Notification.Builder b = Build.VERSION.SDK_INT >= 26
                ? new Notification.Builder(c, channel) : new Notification.Builder(c);
        int icon = c.getResources().getIdentifier("sb_notification_bell", "drawable", c.getPackageName());
        b.setSmallIcon(icon != 0 ? icon : android.R.drawable.ic_popup_reminder)
         .setColor(0xff297669).setContentTitle(title).setContentText(body)
         .setStyle(new Notification.BigTextStyle().bigText(body)).setContentIntent(tap)
         .setAutoCancel(true).setOnlyAlertOnce(true).setVisibility(Notification.VISIBILITY_PRIVATE);
        try { c.getSystemService(NotificationManager.class).notify(id, b.build()); }
        catch (SecurityException revoked) { /* The user changed notification permissions. */ }
    }
}
