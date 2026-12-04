using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum UIIcon { RotLeft, RotRight, Minus, Plus, Morph, Drop, Pause, Star, Left, Right }

/// <summary>Procedural UI sprites and small helpers for building uGUI from code.</summary>
public static class UIKit
{
    static Font font;
    static Sprite rounded, circle;
    static readonly System.Collections.Generic.Dictionary<UIIcon, Sprite> icons =
        new System.Collections.Generic.Dictionary<UIIcon, Sprite>();

    public static Font Font
    {
        get
        {
            // the active language decides the font (Chinese, Hindi and Arabic need OS fonts)
            return Loc.Font;
        }
    }

    public static Sprite Rounded
    {
        get
        {
            if (rounded == null)
            {
                const int S = 64; const float R = 26f;
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, R, S - R), cy = Mathf.Clamp(y + 0.5f, R, S - R);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    byte a = (byte)(Mathf.Clamp01(R - d + 0.5f) * 255);
                    px[y * S + x] = new Color32(255, 255, 255, a);
                }
                tex.SetPixels32(px); tex.Apply();
                rounded = Sprite.Create(tex, new UnityEngine.Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100, 0,
                    SpriteMeshType.FullRect, new Vector4(28, 28, 28, 28));
            }
            return rounded;
        }
    }

    public static Sprite Circle
    {
        get
        {
            if (circle == null) circle = Paint(p => p.magnitude < 0.96f, 64);
            return circle;
        }
    }

    public static Sprite Icon(UIIcon k)
    {
        if (icons.TryGetValue(k, out var s)) return s;
        System.Func<Vector2, bool> f;
        switch (k)
        {
            case UIIcon.RotRight: f = RotArrow; break;
            case UIIcon.RotLeft: f = p => RotArrow(new Vector2(-p.x, p.y)); break;
            case UIIcon.Minus: f = p => Box(p, Vector2.zero, new Vector2(0.62f, 0.13f)); break;
            case UIIcon.Plus:
                f = p => Box(p, Vector2.zero, new Vector2(0.62f, 0.13f)) || Box(p, Vector2.zero, new Vector2(0.13f, 0.62f));
                break;
            case UIIcon.Morph:
                f = p =>
                {
                    var star = new System.Collections.Generic.List<Vector2>();
                    for (int i = 0; i < 10; i++)
                    {
                        float a = Mathf.PI / 2 + Mathf.PI * i / 5;
                        star.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? 0.62f : 0.27f));
                    }
                    float r = p.magnitude;
                    return Geo.Inside(star, p) || (r > 0.78f && r < 0.92f && Mathf.Abs(Mathf.Atan2(p.y, p.x)) > 0.5f);
                };
                break;
            case UIIcon.Drop:
                f = p => Box(p, new Vector2(0, 0.35f), new Vector2(0.13f, 0.42f)) ||
                         Tri(p, new Vector2(-0.55f, 0.0f), new Vector2(0.55f, 0.0f), new Vector2(0, -0.7f));
                break;
            case UIIcon.Left:
                f = p => Box(p, new Vector2(0.2f, 0), new Vector2(0.4f, 0.13f)) || Tri(p, new Vector2(-0.1f, 0.55f), new Vector2(-0.1f, -0.55f), new Vector2(-0.7f, 0));
                break;
            case UIIcon.Right:
                f = p => Box(p, new Vector2(-0.2f, 0), new Vector2(0.4f, 0.13f)) || Tri(p, new Vector2(0.1f, 0.55f), new Vector2(0.1f, -0.55f), new Vector2(0.7f, 0));
                break;
            case UIIcon.Pause:
                f = p => Box(p, new Vector2(-0.28f, 0), new Vector2(0.13f, 0.55f)) ||
                         Box(p, new Vector2(0.28f, 0), new Vector2(0.13f, 0.55f));
                break;
            default:
                f = p =>
                {
                    var star = new System.Collections.Generic.List<Vector2>();
                    for (int i = 0; i < 10; i++)
                    {
                        float a = Mathf.PI / 2 + Mathf.PI * i / 5;
                        star.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? 0.95f : 0.42f));
                    }
                    return Geo.Inside(star, p);
                };
                break;
        }
        s = Paint(f, 72);
        icons[k] = s;
        return s;
    }

    static bool RotArrow(Vector2 p)
    {
        const float R = 0.52f, T = 0.12f;
        float r = p.magnitude;
        float ang = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
        if (ang < 0) ang += 360;
        bool arc = r > R - T && r < R + T && ang > 45 && ang < 330;
        float a = 45 * Mathf.Deg2Rad;
        Vector2 P = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * R;
        Vector2 tan = new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
        Vector2 nrm = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        bool head = Tri(p, P + nrm * T * 2.6f, P - nrm * T * 2.6f, P + tan * T * 3.2f);
        return arc || head;
    }

    static bool Box(Vector2 p, Vector2 c, Vector2 h) => Mathf.Abs(p.x - c.x) < h.x && Mathf.Abs(p.y - c.y) < h.y;

    static bool Tri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = Cross(p, a, b), d2 = Cross(p, b, c), d3 = Cross(p, c, a);
        bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
        return !(neg && pos);
    }

    static float Cross(Vector2 p, Vector2 a, Vector2 b) => (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);

    static Sprite Paint(System.Func<Vector2, bool> inside, int S)
    {
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[S * S];
        const int SS = 3;
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            int hit = 0;
            for (int sy = 0; sy < SS; sy++)
            for (int sx = 0; sx < SS; sx++)
            {
                var p = new Vector2((x + (sx + 0.5f) / SS) / S * 2 - 1, (y + (sy + 0.5f) / SS) / S * 2 - 1);
                if (inside(p)) hit++;
            }
            px[y * S + x] = new Color32(255, 255, 255, (byte)(hit * 255 / (SS * SS)));
        }
        tex.SetPixels32(px); tex.Apply();
        return Sprite.Create(tex, new UnityEngine.Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100);
    }

    // ---------- builders ----------

    public static RectTransform Rect(Transform parent, string name, Vector2 aMin, Vector2 aMax,
        Vector2 offMin = default, Vector2 offMax = default)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.offsetMin = offMin; rt.offsetMax = offMax;
        return rt;
    }

    public static RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var rt = Rect(parent, name, anchor, anchor);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        return rt;
    }

    public static Text Label(Transform parent, string text, int size, Color color,
        TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
    {
        var rt = Rect(parent, "Text", Vector2.zero, Vector2.one);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Font; t.text = text; t.fontSize = size; t.color = color;
        t.alignment = align; t.fontStyle = style; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        var sh = rt.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0, 0, 0, 0.35f);
        sh.effectDistance = new Vector2(0, -4);
        return t;
    }

    public static Image Img(Transform parent, Sprite sprite, Color color, bool sliced = false)
    {
        var rt = Rect(parent, "Image", Vector2.zero, Vector2.one);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite; img.color = color;
        if (sliced) img.type = Image.Type.Sliced;
        img.raycastTarget = false;
        return img;
    }

    public static UnityEngine.UI.Button Button(Transform parent, string label, Color color, Vector2 anchor, Vector2 pos,
        Vector2 size, System.Action onClick, int fontSize = 58)
    {
        var rt = Box(parent, label + "Btn", anchor, pos, size);
        var shadow = Img(rt, Rounded, new Color(0, 0, 0, 0.25f), true);
        shadow.rectTransform.offsetMin = new Vector2(0, -12); shadow.rectTransform.offsetMax = new Vector2(0, -12);
        var bg = rt.gameObject.AddComponent<Image>();
        bg.sprite = Rounded; bg.type = Image.Type.Sliced; bg.color = color;
        var b = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
        b.targetGraphic = bg;
        var cb = b.colors; cb.pressedColor = new Color(0.8f, 0.8f, 0.8f); b.colors = cb;
        b.onClick.AddListener(() => { onClick?.Invoke(); });
        rt.gameObject.AddComponent<PressScale>();
        Label(rt, label, fontSize, Color.white);
        return b;
    }

    public static HoldButton IconButton(Transform parent, UIIcon icon, Color color, Vector2 anchor,
        Vector2 pos, Vector2 size)
    {
        var rt = Box(parent, icon + "Btn", anchor, pos, size);
        var shadow = Img(rt, Rounded, new Color(0, 0, 0, 0.25f), true);
        shadow.rectTransform.offsetMin = new Vector2(0, -10); shadow.rectTransform.offsetMax = new Vector2(0, -10);
        var bg = rt.gameObject.AddComponent<Image>();
        bg.sprite = Rounded; bg.type = Image.Type.Sliced; bg.color = color;
        var ic = Img(rt, Icon(icon), Color.white);
        ic.preserveAspect = true;
        ic.rectTransform.offsetMin = new Vector2(22, 22); ic.rectTransform.offsetMax = new Vector2(-22, -22);
        var hb = rt.gameObject.AddComponent<HoldButton>();
        hb.bg = bg;
        return hb;
    }

    public static IEnumerator PopIn(Transform t, float dur = 0.35f, float delay = 0f)
    {
        if (t == null) yield break;
        t.localScale = Vector3.zero;
        if (delay > 0) yield return new WaitForSecondsRealtime(delay);
        float e = 0;
        while (e < dur)
        {
            if (t == null) yield break; // its window closed meanwhile
            e += Time.unscaledDeltaTime;
            t.localScale = Vector3.one * Ease.OutBack(Mathf.Clamp01(e / dur));
            yield return null;
        }
        if (t != null) t.localScale = Vector3.one;
    }
}

public static class Ease
{
    public static float OutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1;
        return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2);
    }

    public static float OutCubic(float x) => 1 - Mathf.Pow(1 - x, 3);
    public static float InCubic(float x) => x * x * x;
}

public class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public void OnPointerDown(PointerEventData e) { transform.localScale = Vector3.one * 0.92f; }
    public void OnPointerUp(PointerEventData e) { transform.localScale = Vector3.one; }
    public void OnPointerExit(PointerEventData e) { transform.localScale = Vector3.one; }
}

public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public bool held;
    public System.Action onDown;
    public Image bg;

    public void OnPointerDown(PointerEventData e)
    {
        held = true;
        transform.localScale = Vector3.one * 0.9f;
        onDown?.Invoke();
    }

    public void OnPointerUp(PointerEventData e) { Release(); }
    public void OnPointerExit(PointerEventData e) { Release(); }

    public void Release()
    {
        held = false;
        transform.localScale = Vector3.one;
    }

    void OnDisable() { Release(); }
}

/// <summary>Forwards press and drag positions (screen space) to a callback; used by the
/// beam power slider.</summary>
public class PointerDrag : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    public System.Action<Vector2> onPointer;
    public void OnPointerDown(PointerEventData e) { onPointer?.Invoke(e.position); }
    public void OnDrag(PointerEventData e) { onPointer?.Invoke(e.position); }
}
/// <summary>Tap = onTap; holding for a moment shows a description (onHold true) and hides it
/// on release without triggering.</summary>
public class AbilityPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public System.Action onTap;
    public System.Action<bool> onHold;
    float downAt = -1f;
    bool holding;

    public void OnPointerDown(PointerEventData e) { downAt = Time.unscaledTime; holding = false; transform.localScale = Vector3.one * 0.9f; }

    public void OnPointerUp(PointerEventData e)
    {
        transform.localScale = Vector3.one;
        if (downAt < 0f) return;
        if (holding) onHold?.Invoke(false); else onTap?.Invoke();
        downAt = -1f; holding = false;
    }

    public void OnPointerExit(PointerEventData e)
    {
        transform.localScale = Vector3.one;
        if (holding) onHold?.Invoke(false);
        downAt = -1f; holding = false;
    }

    void Update()
    {
        if (downAt >= 0f && !holding && Time.unscaledTime - downAt > 0.35f) { holding = true; onHold?.Invoke(true); }
    }

    void OnDisable() { if (holding) onHold?.Invoke(false); downAt = -1f; holding = false; }
}
