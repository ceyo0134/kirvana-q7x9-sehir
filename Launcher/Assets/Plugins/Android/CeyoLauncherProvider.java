package com.ceyo.launcher;

import android.content.ContentProvider;
import android.content.ContentValues;
import android.database.Cursor;
import android.database.MatrixCursor;
import android.net.Uri;
import android.os.ParcelFileDescriptor;
import java.io.File;
import java.io.FileNotFoundException;

/** Launcher'in indirip dogruladigi oyun APK'sini sadece Android'in kurulum ekranina okutur. */
public class CeyoLauncherProvider extends ContentProvider {
    private File bul(Uri uri) throws FileNotFoundException {
        String ad = uri.getLastPathSegment();
        if (ad == null || !ad.matches("[0-9.]+[.]apk")) throw new FileNotFoundException();
        File[] kok = new File[] { getContext().getExternalFilesDir(null), getContext().getFilesDir() };
        for (File k : kok) {
            if (k == null) continue;
            File f = new File(new File(k, "indirilen"), ad);
            if (f.exists()) return f;
        }
        throw new FileNotFoundException(ad);
    }

    @Override public boolean onCreate() { return true; }
    @Override public ParcelFileDescriptor openFile(Uri uri, String mode) throws FileNotFoundException { return ParcelFileDescriptor.open(bul(uri), ParcelFileDescriptor.MODE_READ_ONLY); }
    @Override public Cursor query(Uri uri, String[] p, String s, String[] a, String o) {
        try {
            File f = bul(uri);
            MatrixCursor c = new MatrixCursor(new String[] { "_display_name", "_size" });
            c.addRow(new Object[] { f.getName(), f.length() });
            return c;
        } catch (FileNotFoundException e) { return null; }
    }
    @Override public String getType(Uri uri) { return "application/vnd.android.package-archive"; }
    @Override public Uri insert(Uri uri, ContentValues v) { return null; }
    @Override public int delete(Uri uri, String s, String[] a) { return 0; }
    @Override public int update(Uri uri, ContentValues v, String s, String[] a) { return 0; }
}
