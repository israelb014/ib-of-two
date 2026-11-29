package com.israelb014.iboftwo;

import android.app.Activity;
import android.content.Intent;
import android.net.Uri;
import android.os.Build;
import android.provider.Settings;
import java.io.File;
import androidx.core.content.FileProvider;

/** Opens the system installer for a downloaded APK (asks for the "install unknown apps" permission first if needed). */
public class Installer {
    /** Returns true when the installer was opened, false when the user was sent to grant the permission first. */
    public static boolean install(Activity activity, String path) {
        if (Build.VERSION.SDK_INT >= 26 && !activity.getPackageManager().canRequestPackageInstalls()) {
            Intent s = new Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES, Uri.parse("package:" + activity.getPackageName()));
            s.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            activity.startActivity(s);
            return false;
        }
        File f = new File(path);
        Uri uri = FileProvider.getUriForFile(activity, activity.getPackageName() + ".apk", f);
        Intent i = new Intent(Intent.ACTION_VIEW);
        i.setDataAndType(uri, "application/vnd.android.package-archive");
        i.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION | Intent.FLAG_ACTIVITY_NEW_TASK);
        activity.startActivity(i);
        return true;
    }
}
