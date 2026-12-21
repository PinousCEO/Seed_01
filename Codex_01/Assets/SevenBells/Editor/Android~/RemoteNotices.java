package com.pinous.sevenbells.mobile;

import android.app.NotificationManager;
import android.content.Context;
import android.content.SharedPreferences;

import com.google.firebase.messaging.FirebaseMessaging;
import com.google.firebase.messaging.FirebaseMessagingService;
import com.google.firebase.messaging.RemoteMessage;

import java.util.Map;

/** Device-wide public announcements. No player identifier or registration token leaves this bridge. */
public final class RemoteNotices extends FirebaseMessagingService {
    private static final String TOPIC = "sevenbells_notices";
    private static final int TRAY_ID = 1001;
    // Values shared with the Unity settings screen. Persist intent before starting network work.
    private static final int OFF = 0, ON = 1, ENABLING = 2, DISABLING = 3, ENABLE_FAILED = 4, DISABLE_FAILED = 5;
    private static boolean busy;

    private static SharedPreferences preferences(Context context) {
        return context.getSharedPreferences("SevenBells.RemoteNotices", Context.MODE_PRIVATE);
    }

    public static int state(Context context) {
        return preferences(context).getInt("state", OFF);
    }

    private static void save(Context context, int value) {
        preferences(context).edit().putInt("state", value).apply();
    }

    public static synchronized void setEnabled(Context context, boolean enabled) {
        Context app = context.getApplicationContext();
        boolean subscribe = enabled && TownNotifications.allowed(app, TownNotifications.NEWS);
        if (state(app) == (subscribe ? ON : OFF)) return;
        int pending = subscribe ? ENABLING : DISABLING;
        save(app, pending);
        if (!subscribe) app.getSystemService(NotificationManager.class).cancel(TRAY_ID);

        try {
            FirebaseMessaging fcm = FirebaseMessaging.getInstance();
            fcm.setAutoInitEnabled(subscribe);
            // FCM persists and retries topic requests. Serialize opposite requests even if
            // the player taps several times while offline. Delivery is muted immediately.
            if (busy) return;
            busy = true;
            (subscribe ? fcm.subscribeToTopic(TOPIC) : fcm.unsubscribeFromTopic(TOPIC))
                    .addOnCompleteListener(task -> finish(app, pending, task.isSuccessful()));
        } catch (IllegalStateException unavailable) {
            finish(app, pending, false);
        }
    }

    private static synchronized void finish(Context app, int pending, boolean success) {
        busy = false;
        if (state(app) != pending) {
            reconcile(app);
            return;
        }
        if (pending == ENABLING) save(app, success ? ON : ENABLE_FAILED);
        else save(app, success ? OFF : DISABLE_FAILED);
    }

    /** Retry interrupted changes on resume, including a permission revoked in Android settings. */
    public static synchronized void reconcile(Context context) {
        int current = state(context);
        if (current == OFF) return;
        setEnabled(context, current == ON || current == ENABLING || current == ENABLE_FAILED);
    }

    // Token-based FCM mode. The token belongs to the SDK and is never stored in PlayerPrefs.
    @Override public void onNewToken(String token) {
        synchronized (RemoteNotices.class) {
            if (state(this) == ON) save(this, ENABLING);
            reconcile(this);
        }
    }

    @Override public void onMessageReceived(RemoteMessage message) {
        // The sender must use data-only messages. Android displays background notification
        // payloads directly, bypassing this device's in-game preference.
        if (message.getNotification() != null || !("/topics/" + TOPIC).equals(message.getFrom())) return;
        Map<String, String> data = message.getData();
        String title = data.get("title"), body = data.get("body"), id = data.get("notice_id");
        if (title == null || title.trim().isEmpty() || body == null || body.trim().isEmpty()) return;
        if (id == null || id.isEmpty()) id = message.getMessageId();
        synchronized (RemoteNotices.class) {
            if (state(this) != ON || !TownNotifications.allowed(this, TownNotifications.NEWS)) return;
            if (id != null && id.equals(preferences(this).getString("last", null))) return;
            TownNotifications.post(this, TownNotifications.NEWS, TRAY_ID, title, body);
            if (id != null) preferences(this).edit().putString("last", id).apply();
        }
    }
}
