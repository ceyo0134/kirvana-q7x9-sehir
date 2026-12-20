package com.ceyo.update;

import android.app.Activity;
import android.content.Intent;
import android.net.Uri;
import android.os.Bundle;
import java.io.File;
import java.io.FileOutputStream;
import java.io.InputStream;

/** Harita dosyasi (.ceyomap) secici: dosyayi uygulamanin onbellegine kopyalar ve oyuna yolunu bildirir. */
public class CeyoPickActivity extends Activity {
    private static final int REQ = 7701;
    private static final long MAX = 300L * 1024 * 1024;

    @Override protected void onCreate(Bundle b) {
        super.onCreate(b);
        if (b != null) return;
        try {
            Intent it = new Intent(Intent.ACTION_OPEN_DOCUMENT);
            it.addCategory(Intent.CATEGORY_OPENABLE);
            it.setType("*/*");
            startActivityForResult(it, REQ);
        } catch (Exception e) {
            send("HATA:Dosya seçici açılamadı.");
            finish();
        }
    }

    @Override protected void onActivityResult(int req, int res, Intent data) {
        super.onActivityResult(req, res, data);
        if (req == REQ && res == RESULT_OK && data != null && data.getData() != null) {
            try {
                Uri u = data.getData();
                File out = new File(getCacheDir(), "gelen.ceyomap");
                InputStream in = getContentResolver().openInputStream(u);
                FileOutputStream os = new FileOutputStream(out);
                byte[] buf = new byte[65536];
                long total = 0;
                int n;
                boolean big = false;
                while ((n = in.read(buf)) > 0) {
                    total += n;
                    if (total > MAX) { big = true; break; }
                    os.write(buf, 0, n);
                }
                os.close();
                in.close();
                if (big) { out.delete(); send("HATA:Dosya 300 MB sınırını aşıyor."); }
                else send(out.getAbsolutePath());
            } catch (Exception e) {
                send("HATA:Dosya okunamadı.");
            }
        }
        finish();
    }

    private void send(String msg) {
        try {
            Class<?> c = Class.forName("com.unity3d.player.UnityPlayer");
            c.getMethod("UnitySendMessage", String.class, String.class, String.class).invoke(null, "HaritaYap", "OnPicked", msg);
        } catch (Exception e) { }
    }
}
