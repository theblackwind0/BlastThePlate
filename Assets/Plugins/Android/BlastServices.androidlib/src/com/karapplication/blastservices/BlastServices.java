package com.karapplication.blastservices;

import android.app.Activity;
import android.content.Intent;
import android.util.Log;

import com.android.billingclient.api.AcknowledgePurchaseParams;
import com.android.billingclient.api.BillingClient;
import com.android.billingclient.api.BillingClientStateListener;
import com.android.billingclient.api.BillingFlowParams;
import com.android.billingclient.api.BillingResult;
import com.android.billingclient.api.ConsumeParams;
import com.android.billingclient.api.PendingPurchasesParams;
import com.android.billingclient.api.ProductDetails;
import com.android.billingclient.api.Purchase;
import com.android.billingclient.api.PurchasesUpdatedListener;
import com.android.billingclient.api.QueryProductDetailsParams;
import com.android.billingclient.api.QueryPurchasesParams;
import com.google.android.gms.games.GamesSignInClient;
import com.google.android.gms.games.PlayGames;
import com.google.android.gms.games.PlayGamesSdk;
import com.google.firebase.FirebaseApp;
import com.google.firebase.FirebaseOptions;
import com.google.firebase.auth.AuthCredential;
import com.google.firebase.auth.FirebaseAuth;
import com.google.firebase.auth.FirebaseUser;
import com.google.firebase.auth.PlayGamesAuthProvider;

import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.concurrent.ConcurrentLinkedQueue;

/**
 * Bridge between the Unity game (PlayServices.cs) and Google's Android SDKs:
 * Play Games Services v2 (sign-in, achievements), Google Play Billing (consumable gold packs)
 * and Firebase Auth (an ID token for the Firestore REST leaderboard).
 *
 * Everything is asynchronous. Results are queued as events "type\u001Fa\u001Fb" that the game
 * reads every frame with poll(), so no callback ever runs on the wrong thread in Unity.
 */
public final class BlastServices {
    private static final String TAG = "BlastServices";
    private static final String SEP = "\u001F";
    private static final int RC_ACHIEVEMENTS = 9003;

    private static final ConcurrentLinkedQueue<String> events = new ConcurrentLinkedQueue<>();
    private static Activity activity;
    private static boolean pgsOn, signedIn;
    private static String webClientId = "";
    private static FirebaseAuth auth;
    private static BillingClient billing;
    private static final Map<String, ProductDetails> products = new HashMap<>();
    private static List<String> productIds = new ArrayList<>();

    private BlastServices() { }

    // ------------------------------------------------------------------ events

    private static void emit(String type, String a, String b) {
        events.add(type + SEP + (a == null ? "" : a) + SEP + (b == null ? "" : b));
    }

    /** Next queued event or null. Called by Unity every frame. */
    public static String poll() {
        return events.poll();
    }

    private static void ui(Runnable r) {
        if (activity != null) activity.runOnUiThread(() -> {
            try { r.run(); } catch (Throwable t) { Log.e(TAG, "error", t); emit("error", t.toString(), ""); }
        });
    }

    // ------------------------------------------------------------------ start-up

    /**
     * @param pgsConfigured  Play Games project id was set at build time
     * @param webClient      OAuth web client id (for Firebase sign-in with Play Games), may be ""
     * @param fbApiKey       Firebase web API key ("" = Firebase off)
     */
    public static void init(Activity act, boolean pgsConfigured, String webClient,
                            String fbApiKey, String fbAppId, String fbProjectId) {
        activity = act;
        webClientId = webClient == null ? "" : webClient;
        ui(() -> {
            if (fbApiKey != null && !fbApiKey.isEmpty() && fbProjectId != null && !fbProjectId.isEmpty()) {
                try {
                    FirebaseApp app;
                    List<FirebaseApp> apps = FirebaseApp.getApps(activity);
                    if (apps.isEmpty()) {
                        FirebaseOptions.Builder ob = new FirebaseOptions.Builder()
                                .setApiKey(fbApiKey).setProjectId(fbProjectId)
                                .setApplicationId(fbAppId == null || fbAppId.isEmpty() ? "1:0:android:0" : fbAppId);
                        app = FirebaseApp.initializeApp(activity, ob.build());
                    } else app = apps.get(0);
                    auth = FirebaseAuth.getInstance(app);
                } catch (Throwable t) {
                    Log.e(TAG, "firebase init", t);
                    emit("error", "firebase: " + t, "");
                }
            }
            if (pgsConfigured) {
                try {
                    PlayGamesSdk.initialize(activity);
                    pgsOn = true;
                } catch (Throwable t) {
                    Log.e(TAG, "pgs init", t);
                    emit("error", "pgs: " + t, "");
                }
            }
            if (pgsOn) {
                // v2 signs the player in automatically at launch; just read the result
                PlayGames.getGamesSignInClient(activity).isAuthenticated().addOnCompleteListener(t -> {
                    boolean ok = t.isSuccessful() && t.getResult().isAuthenticated();
                    onSignInResult(ok);
                });
            } else {
                emit("signin", "0", "off");
                firebaseAnonymous();
            }
        });
    }

    // ------------------------------------------------------------------ Play Games

    /** Shows the Play Games sign-in screen (button in the leaderboard window). */
    public static void signIn() {
        if (!pgsOn) { emit("signin", "0", "off"); return; }
        ui(() -> PlayGames.getGamesSignInClient(activity).signIn().addOnCompleteListener(t -> {
            boolean ok = t.isSuccessful() && t.getResult().isAuthenticated();
            onSignInResult(ok);
        }));
    }

    private static void onSignInResult(boolean ok) {
        signedIn = ok;
        emit("signin", ok ? "1" : "0", "");
        if (!ok) { firebaseAnonymous(); return; }
        PlayGames.getPlayersClient(activity).getCurrentPlayer().addOnCompleteListener(t -> {
            if (t.isSuccessful() && t.getResult() != null)
                emit("player", t.getResult().getDisplayName(), t.getResult().getPlayerId());
        });
        if (auth != null && !webClientId.isEmpty()) {
            GamesSignInClient c = PlayGames.getGamesSignInClient(activity);
            c.requestServerSideAccess(webClientId, false).addOnCompleteListener(t -> {
                if (t.isSuccessful() && t.getResult() != null) firebaseWithPlayGames(t.getResult());
                else {
                    Log.w(TAG, "server auth code failed", t.getException());
                    firebaseAnonymous();
                }
            });
        } else firebaseAnonymous();
    }

    public static void unlockAchievement(String id) {
        if (!pgsOn || !signedIn || id == null || id.isEmpty()) return;
        ui(() -> PlayGames.getAchievementsClient(activity).unlock(id));
    }

    public static void showAchievements() {
        if (!pgsOn || !signedIn) { emit("signin", "0", "need"); return; }
        ui(() -> PlayGames.getAchievementsClient(activity).getAchievementsIntent().addOnCompleteListener(t -> {
            if (t.isSuccessful() && t.getResult() != null) {
                Intent i = t.getResult();
                activity.startActivityForResult(i, RC_ACHIEVEMENTS);
            }
        }));
    }

    // ------------------------------------------------------------------ Firebase Auth

    private static void firebaseWithPlayGames(String serverAuthCode) {
        if (auth == null) return;
        AuthCredential cred = PlayGamesAuthProvider.getCredential(serverAuthCode);
        auth.signInWithCredential(cred).addOnCompleteListener(t -> {
            if (t.isSuccessful()) emitUser();
            else {
                Log.w(TAG, "firebase play games sign-in failed", t.getException());
                firebaseAnonymous();
            }
        });
    }

    private static void firebaseAnonymous() {
        if (auth == null) { emit("fbuser", "", "off"); return; }
        if (auth.getCurrentUser() != null) { emitUser(); return; }
        auth.signInAnonymously().addOnCompleteListener(t -> {
            if (t.isSuccessful()) emitUser();
            else emit("fbuser", "", "fail: " + t.getException());
        });
    }

    private static void emitUser() {
        FirebaseUser u = auth.getCurrentUser();
        emit("fbuser", u == null ? "" : u.getUid(), u != null && u.isAnonymous() ? "anon" : "pgs");
    }

    /** Emits "token" with a fresh (or cached, still valid) Firebase ID token. */
    public static void requestToken() {
        ui(() -> {
            FirebaseUser u = auth == null ? null : auth.getCurrentUser();
            if (u == null) { emit("token", "", ""); return; }
            u.getIdToken(false).addOnCompleteListener(t -> {
                if (t.isSuccessful() && t.getResult() != null) emit("token", t.getResult().getToken(), u.getUid());
                else emit("token", "", "");
            });
        });
    }

    // ------------------------------------------------------------------ Google Play Billing

    private static final PurchasesUpdatedListener purchasesListener = (result, purchases) -> {
        int code = result.getResponseCode();
        if (code == BillingClient.BillingResponseCode.OK && purchases != null) {
            for (Purchase p : purchases) handlePurchase(p);
        } else if (code == BillingClient.BillingResponseCode.USER_CANCELED) {
            emit("buy_cancel", "", "");
        } else if (code == BillingClient.BillingResponseCode.ITEM_ALREADY_OWNED) {
            queryPurchases(); // an unconsumed pack: deliver it now
        } else {
            emit("buy_fail", String.valueOf(code), result.getDebugMessage());
        }
    };

    /** Connects to Play Billing, loads the prices and delivers any unconsumed purchases. */
    public static void billingStart(String csvIds) {
        productIds = new ArrayList<>();
        for (String s : csvIds.split(",")) if (!s.trim().isEmpty()) productIds.add(s.trim());
        ui(() -> {
            if (billing == null) {
                billing = BillingClient.newBuilder(activity)
                        .setListener(purchasesListener)
                        .enablePendingPurchases(PendingPurchasesParams.newBuilder().enableOneTimeProducts().build())
                        .enableAutoServiceReconnection()
                        .build();
            }
            billing.startConnection(new BillingClientStateListener() {
                @Override
                public void onBillingSetupFinished(BillingResult r) {
                    if (r.getResponseCode() == BillingClient.BillingResponseCode.OK) {
                        emit("billing", "1", "");
                        queryProducts();
                        queryPurchases();
                    } else emit("billing", "0", r.getResponseCode() + " " + r.getDebugMessage());
                }

                @Override
                public void onBillingServiceDisconnected() {
                    // automatic service reconnection is on; calls reconnect on demand
                }
            });
        });
    }

    private static void queryProducts() {
        if (productIds.isEmpty()) return;
        List<QueryProductDetailsParams.Product> list = new ArrayList<>();
        for (String id : productIds)
            list.add(QueryProductDetailsParams.Product.newBuilder()
                    .setProductId(id).setProductType(BillingClient.ProductType.INAPP).build());
        QueryProductDetailsParams params = QueryProductDetailsParams.newBuilder().setProductList(list).build();
        billing.queryProductDetailsAsync(params, (r, result) -> {
            if (r.getResponseCode() != BillingClient.BillingResponseCode.OK || result == null) {
                emit("billing", "0", "products " + r.getResponseCode());
                return;
            }
            for (ProductDetails d : result.getProductDetailsList()) {
                products.put(d.getProductId(), d);
                ProductDetails.OneTimePurchaseOfferDetails o = d.getOneTimePurchaseOfferDetails();
                if (o != null) emit("price", d.getProductId(), o.getFormattedPrice());
            }
        });
    }

    private static void queryPurchases() {
        if (billing == null) return;
        billing.queryPurchasesAsync(QueryPurchasesParams.newBuilder()
                .setProductType(BillingClient.ProductType.INAPP).build(), (r, list) -> {
            if (r.getResponseCode() == BillingClient.BillingResponseCode.OK && list != null)
                for (Purchase p : list) handlePurchase(p);
        });
    }

    private static void handlePurchase(Purchase p) {
        String id = p.getProducts().isEmpty() ? "" : p.getProducts().get(0);
        if (p.getPurchaseState() == Purchase.PurchaseState.PURCHASED) {
            // the game grants the gold (once per token) and then calls consume(token)
            emit("purchased", id + "|" + p.getQuantity(), p.getPurchaseToken());
        } else if (p.getPurchaseState() == Purchase.PurchaseState.PENDING) {
            emit("pending", id, "");
        }
    }

    /** Opens the Play purchase sheet for one product. */
    public static void buy(String productId) {
        ui(() -> {
            ProductDetails d = products.get(productId);
            if (billing == null || d == null) {
                emit("buy_fail", "no_product", productId);
                if (billing != null) queryProducts();
                return;
            }
            List<BillingFlowParams.ProductDetailsParams> pl = new ArrayList<>();
            pl.add(BillingFlowParams.ProductDetailsParams.newBuilder().setProductDetails(d).build());
            BillingResult r = billing.launchBillingFlow(activity,
                    BillingFlowParams.newBuilder().setProductDetailsParamsList(pl).build());
            if (r.getResponseCode() != BillingClient.BillingResponseCode.OK)
                emit("buy_fail", String.valueOf(r.getResponseCode()), r.getDebugMessage());
        });
    }

    /** Consumes a delivered pack so it can be bought again (and is not delivered twice). */
    public static void consume(String token) {
        ui(() -> {
            if (billing == null) return;
            billing.consumeAsync(ConsumeParams.newBuilder().setPurchaseToken(token).build(), (r, t) -> {
                if (r.getResponseCode() == BillingClient.BillingResponseCode.OK) emit("consumed", t, "");
                else Log.w(TAG, "consume failed " + r.getResponseCode());
            });
        });
    }
}
