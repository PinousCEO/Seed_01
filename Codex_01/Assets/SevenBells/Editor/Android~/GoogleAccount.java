package com.pinous.sevenbells.mobile;

import android.app.Activity;
import android.os.CancellationSignal;
import androidx.credentials.ClearCredentialStateRequest;
import androidx.credentials.CredentialManager;
import androidx.credentials.CredentialManagerCallback;
import androidx.credentials.CustomCredential;
import androidx.credentials.GetCredentialRequest;
import androidx.credentials.GetCredentialResponse;
import androidx.credentials.exceptions.ClearCredentialException;
import androidx.credentials.exceptions.GetCredentialCancellationException;
import androidx.credentials.exceptions.GetCredentialException;
import com.google.android.libraries.identity.googleid.GetSignInWithGoogleOption;
import com.google.android.libraries.identity.googleid.GoogleIdTokenCredential;
import com.google.firebase.auth.AuthCredential;
import com.google.firebase.auth.FirebaseAuth;
import com.google.firebase.auth.FirebaseUser;
import com.google.firebase.auth.GoogleAuthProvider;

// Identity only. No credentials, mail, names or UIDs are copied into Unity or a local save.
public final class GoogleAccount {
    private static volatile String status = "";
    private GoogleAccount() {}

    public static String state() {
        if ("busy".equals(status)) return "busy";
        if (FirebaseAuth.getInstance().getCurrentUser() != null)
            return "deleteFailed".equals(status) ? "deleteFailed" : "signed";
        return status;
    }

    public static void signIn(Activity activity) { select(activity, false); }
    public static void deleteAccount(Activity activity) { select(activity, true); }

    private static synchronized void select(Activity activity, boolean deleting) {
        if ("busy".equals(status)) return;
        FirebaseUser user = FirebaseAuth.getInstance().getCurrentUser();
        if (deleting != (user != null)) return;
        status = "busy";
        String failed = deleting ? "deleteFailed" : "failed";
        activity.runOnUiThread(() -> {
            try {
                int id = activity.getResources().getIdentifier("default_web_client_id", "string", activity.getPackageName());
                GetCredentialRequest request = new GetCredentialRequest.Builder().addCredentialOption(
                        new GetSignInWithGoogleOption.Builder(activity.getString(id)).build()).build();
                CredentialManager.create(activity).getCredentialAsync(activity, request,
                        new CancellationSignal(), activity::runOnUiThread,
                        new CredentialManagerCallback<GetCredentialResponse, GetCredentialException>() {
                            @Override public void onError(GetCredentialException e) {
                                status = e instanceof GetCredentialCancellationException ? "cancelled" : failed;
                            }

                            @Override public void onResult(GetCredentialResponse response) {
                                try {
                                    if (!(response.getCredential() instanceof CustomCredential)) {
                                        status = failed;
                                        return;
                                    }
                                    CustomCredential credential = (CustomCredential) response.getCredential();
                                    String type = credential.getType();
                                    if (!GoogleIdTokenCredential.TYPE_GOOGLE_ID_TOKEN_CREDENTIAL.equals(type)
                                            && !GoogleIdTokenCredential.TYPE_GOOGLE_ID_TOKEN_SIWG_CREDENTIAL.equals(type)) {
                                        status = failed;
                                        return;
                                    }
                                    String token = GoogleIdTokenCredential.createFrom(credential.getData()).getIdToken();
                                    AuthCredential auth = GoogleAuthProvider.getCredential(token, null);
                                    if (deleting) {
                                        // Wrong account, cancellation or failed reauthentication never deletes anything.
                                        user.reauthenticate(auth).onSuccessTask(ok -> user.delete())
                                                .addOnCompleteListener(task -> {
                                                    if (!task.isSuccessful()) { status = failed; return; }
                                                    clearProvider(activity);
                                                    status = "deleted";
                                                });
                                    } else {
                                        FirebaseAuth.getInstance().signInWithCredential(auth)
                                                .addOnCompleteListener(task -> status = task.isSuccessful() ? "" : failed);
                                    }
                                } catch (Exception invalid) { status = failed; }
                            }
                        });
            } catch (RuntimeException unavailable) { status = failed; }
        });
    }

    public static synchronized void signOut(Activity activity) {
        if ("busy".equals(status)) return;
        boolean signed = FirebaseAuth.getInstance().getCurrentUser() != null;
        FirebaseAuth.getInstance().signOut();
        status = "";
        if (signed) activity.runOnUiThread(() -> clearProvider(activity));
    }

    private static void clearProvider(Activity activity) {
        try {
            CredentialManager.create(activity).clearCredentialStateAsync(new ClearCredentialStateRequest(),
                    null, activity::runOnUiThread, new CredentialManagerCallback<Void, ClearCredentialException>() {
                        @Override public void onResult(Void result) {}
                        @Override public void onError(ClearCredentialException error) {}
                    });
        } catch (RuntimeException unavailable) { /* Firebase session has already ended. */ }
    }
}
