package com.kadirinux.yawa.onizleme;

import android.app.Activity;
import android.os.Bundle;
import android.util.Log;
import android.view.View;
import android.view.ViewGroup;
import android.webkit.RenderProcessGoneDetail;
import android.webkit.ValueCallback;
import android.webkit.WebResourceRequest;
import android.webkit.WebResourceResponse;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import java.io.ByteArrayInputStream;
import java.io.IOException;
import java.io.InputStream;
import java.util.Collections;

/**
 * Tarayıcıda oynanan sürümü telefonda uygulama olarak açar. Oyunun Unity sürümü değildir; kurallar,
 * modeller ve sesler aynı C# kodundan gelir. Eski dx derleyicisiyle çalışsın diye lambda kullanılmaz.
 */
public final class MainActivity extends Activity {
    private static final String TAG = "Yawa";

    /** Android'in paket içi sayfalar için ayırdığı ad; gerçek bir sunucuya gitmez. Değişirse kayıtlar kaybolur. */
    private static final String ORIGIN = "https://appassets.androidplatform.net/";
    private static final String ASSET_FOLDER = "game/";

    /** Yazıyı çok büyüten telefonda düğme yazıları sığmıyor; bu orandan sonrası uygulanmaz. */
    private static final int MAX_TEXT_ZOOM = 115;

    /** Açık bir sayfa ya da kutlama varsa onu kapatır; yoksa false döner. */
    private static final String GO_BACK = "(function(){"
        + "var link=document.querySelector('#link:not([hidden]) [data-link=close]');if(link){link.click();return true;}"
        + "if(!document.querySelector('#pages .page,#party:not([hidden])'))return false;"
        + "dispatchEvent(new KeyboardEvent('keydown',{key:'Escape'}));return true;})()";

    private WebView web;

    @Override
    protected void onCreate(Bundle state) {
        super.onCreate(state);
        openGame();
    }

    private void openGame() {
        web = new WebView(this);
        web.setOverScrollMode(View.OVER_SCROLL_NEVER);
        WebSettings settings = web.getSettings();
        settings.setJavaScriptEnabled(true);
        settings.setDomStorageEnabled(true);
        settings.setMediaPlaybackRequiresUserGesture(false);
        settings.setAllowFileAccess(false);
        settings.setAllowContentAccess(false);
        settings.setTextZoom(Math.min(settings.getTextZoom(), MAX_TEXT_ZOOM));
        web.setWebViewClient(new PackagedPages());
        setContentView(web);
        web.loadUrl(ORIGIN + "index.html");
    }

    @Override
    protected void onPause() {
        // Sayfa gizlendiğini buradan öğrenir ve oyunu kaydeder.
        web.onPause();
        super.onPause();
    }

    @Override
    protected void onResume() {
        super.onResume();
        web.onResume();
    }

    @Override
    protected void onDestroy() {
        web.destroy();
        super.onDestroy();
    }

    @Override
    public void onBackPressed() {
        web.evaluateJavascript(GO_BACK, new ValueCallback<String>() {
            @Override
            public void onReceiveValue(String isHandled) {
                if (!"true".equals(isHandled)) {
                    moveTaskToBack(true);
                }
            }
        });
    }

    /** Her isteği paketteki dosyadan yanıtlar; başka adrese giden istek boş döner. */
    private final class PackagedPages extends WebViewClient {
        @Override
        public boolean shouldOverrideUrlLoading(WebView view, WebResourceRequest request) {
            return !request.getUrl().toString().startsWith(ORIGIN);
        }

        @Override
        public WebResourceResponse shouldInterceptRequest(WebView view, WebResourceRequest request) {
            String path = request.getUrl().getPath();
            if (!request.getUrl().toString().startsWith(ORIGIN) || path == null || path.contains("..")) {
                return createMissing();
            }

            try {
                InputStream file = getAssets().open(ASSET_FOLDER + path.substring(1));
                return new WebResourceResponse(getMime(path), isText(path) ? "utf-8" : null, file);
            } catch (IOException problem) {
                Log.w(TAG, "Pakette yok: " + path);
                return createMissing();
            }
        }

        @Override
        public boolean onRenderProcessGone(WebView view, RenderProcessGoneDetail detail) {
            // Bellek azalınca Android sayfayı kapatabilir; oyun son kayıttan yeniden açılır.
            Log.e(TAG, "Sayfa kapandı, yeniden açılıyor.");
            ((ViewGroup) view.getParent()).removeView(view);
            view.destroy();
            openGame();
            return true;
        }

        private WebResourceResponse createMissing() {
            return new WebResourceResponse(
                "text/plain", "utf-8", 404, "Not Found", Collections.<String, String>emptyMap(), new ByteArrayInputStream(new byte[0]));
        }

        private boolean isText(String path) {
            return !path.endsWith(".woff2");
        }

        private String getMime(String path) {
            if (path.endsWith(".html")) {
                return "text/html";
            }

            if (path.endsWith(".js")) {
                return "text/javascript";
            }

            if (path.endsWith(".css")) {
                return "text/css";
            }

            return path.endsWith(".woff2") ? "font/woff2" : "application/json";
        }
    }
}
