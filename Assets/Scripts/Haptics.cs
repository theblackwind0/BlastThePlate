using UnityEngine;

/// <summary>Short vibration pulses on Android (Handheld.Vibrate is too long for hits).
/// Falls back silently on other platforms or if the vibrator is unavailable.</summary>
public static class Haptics
{
    public static bool Enabled = true;

#if UNITY_ANDROID && !UNITY_EDITOR
    static AndroidJavaObject vibrator;
    static int sdk = -1;
    static bool failed;

    static void Init()
    {
        if (vibrator != null || failed) return;
        try
        {
            using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                sdk = version.GetStatic<int>("SDK_INT");
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            }
        }
        catch { failed = true; }
    }
#endif

    public static void Pulse(long ms)
    {
        if (!Enabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        Init();
        if (vibrator == null)
        {
            // fallback (also keeps the VIBRATE permission in the generated manifest)
            if (ms >= 120) Handheld.Vibrate();
            return;
        }
        try
        {
            if (sdk >= 26)
            {
                using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", ms, -1))
                    vibrator.Call("vibrate", effect);
            }
            else vibrator.Call("vibrate", ms);
        }
        catch { }
#endif
    }
}
