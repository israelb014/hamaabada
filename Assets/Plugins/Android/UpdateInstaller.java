package com.ibfix.hamaabada;

import android.app.Activity;
import android.content.Intent;
import android.net.Uri;
import android.os.Build;
import android.provider.Settings;
import java.io.File;

/** Opens the system package installer for a downloaded update APK (served through ApkProvider). */
public class UpdateInstaller {
    public static boolean canInstall(Activity a) {
        if (Build.VERSION.SDK_INT >= 26) return a.getPackageManager().canRequestPackageInstalls();
        return true;
    }

    public static void openSettings(Activity a) {
        Intent i = new Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES, Uri.parse("package:" + a.getPackageName()));
        i.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
        a.startActivity(i);
    }

    public static void install(Activity a, String path) {
        File f = new File(path);
        Uri uri = Uri.parse("content://" + a.getPackageName() + ".apk/" + f.getName());
        ApkProvider.file = f;
        Intent i = new Intent(Intent.ACTION_VIEW);
        i.setDataAndType(uri, "application/vnd.android.package-archive");
        i.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION | Intent.FLAG_ACTIVITY_NEW_TASK);
        a.startActivity(i);
    }
}
