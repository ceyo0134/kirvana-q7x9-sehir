package com.ceyo.update;

import android.content.ContentProvider;
import android.content.ContentValues;
import android.database.Cursor;
import android.database.MatrixCursor;
import android.net.Uri;
import android.os.ParcelFileDescriptor;
import java.io.File;
import java.io.FileNotFoundException;

/** Oyun ici guncelleme: indirilen APK'yi kurulum ekranina okuma izniyle sunar (androidx gerektirmez). */
public class CeyoApkProvider extends ContentProvider {
    private File find(Uri uri) throws FileNotFoundException {
        String name = uri.getLastPathSegment();
        if (name == null || !(name.endsWith(".apk") || name.endsWith(".ceyomap")) || name.contains("/") || name.contains("..")) throw new FileNotFoundException();
        File[] dirs = new File[] { getContext().getExternalCacheDir(), getContext().getCacheDir() };
        for (File d : dirs) {
            if (d == null) continue;
            File f = new File(d, name);
            if (f.exists()) return f;
        }
        throw new FileNotFoundException(name);
    }

    @Override public boolean onCreate() { return true; }

    @Override public ParcelFileDescriptor openFile(Uri uri, String mode) throws FileNotFoundException {
        return ParcelFileDescriptor.open(find(uri), ParcelFileDescriptor.MODE_READ_ONLY);
    }

    @Override public Cursor query(Uri uri, String[] projection, String selection, String[] selectionArgs, String sortOrder) {
        try {
            File f = find(uri);
            String[] cols = new String[] { "_display_name", "_size" };
            MatrixCursor c = new MatrixCursor(cols);
            c.addRow(new Object[] { f.getName(), f.length() });
            return c;
        } catch (FileNotFoundException e) { return null; }
    }

    @Override public String getType(Uri uri) { String n = uri.getLastPathSegment(); return n != null && n.endsWith(".ceyomap") ? "application/octet-stream" : "application/vnd.android.package-archive"; }
    @Override public Uri insert(Uri uri, ContentValues values) { return null; }
    @Override public int delete(Uri uri, String selection, String[] selectionArgs) { return 0; }
    @Override public int update(Uri uri, ContentValues values, String selection, String[] selectionArgs) { return 0; }
}
