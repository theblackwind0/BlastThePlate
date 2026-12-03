using UnityEngine;

/// <summary>Bot sprites from two free packs:
/// fighters = "Free Combat Drone" by Sova Digital (free for commercial games, shipped inside the
/// game only), worker UFOs, the helper ship, bursts and the pilot's shield = "Space Shooter
/// Remastered" by Kenney (CC0). The art was cut, outlined and packed by a script into
/// Resources/Bots. Drone atlas: 12 columns x 8 rows = (idle, attack, hurt, death) x (S, SE);
/// SW is SE mirrored.</summary>
public static class BotArt
{
    public enum Anim { Idle = 0, Attack = 1, Hurt = 2, Death = 3 }
    static readonly int[] frames = { 12, 12, 11, 12 };
    static readonly float[] fps = { 16f, 24f, 22f, 20f };
    const int AtlasW = 1584, AtlasH = 832, Cols = 12, Rows = 8;
    /// <summary>Height / width of one drone frame.</summary>
    public const float DroneAspect = 104f / 132f;

    static Texture2D droneStd, droneRed, ufo, ally, burstBlue, burstRed, hitRed, shield;
    static Texture2D Load(ref Texture2D t, string name)
    {
        if (t == null) t = Resources.Load<Texture2D>("Bots/" + name);
        return t;
    }
    public static Texture2D Drone(bool red) => red ? Load(ref droneRed, "drone_red") : Load(ref droneStd, "drone_std");
    public static Texture2D Ufo => Load(ref ufo, "ufo_yellow");
    public static Texture2D AllyShip => Load(ref ally, "ally_ship");
    public static Texture2D BurstBlue => Load(ref burstBlue, "burst_blue");
    public static Texture2D BurstRed => Load(ref burstRed, "burst_red");
    public static Texture2D HitRed => Load(ref hitRed, "hit_red");
    public static Texture2D Shield => Load(ref shield, "shield");

    public static float Duration(Anim a) => frames[(int)a] / fps[(int)a];

    public static int Frame(Anim a, float t, bool loop)
    {
        int n = frames[(int)a];
        int f = Mathf.FloorToInt(Mathf.Max(0f, t) * fps[(int)a]);
        return loop ? f % n : Mathf.Min(f, n - 1);
    }

    static readonly Vector2[] uvs = new Vector2[4];
    static readonly Color[] cols = new Color[4];

    /// <summary>A unit quad (-0.5..0.5) for a sprite, filling the given mesh.</summary>
    public static void MakeQuad(Mesh m)
    {
        m.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0) };
        m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
        m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
        m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        m.RecalculateBounds();
    }

    public static void Tint(Mesh m, Color c)
    {
        for (int i = 0; i < 4; i++) cols[i] = c;
        m.colors = cols;
    }

    /// <summary>Shows one drone frame. dirSign: -1 = facing down-left, 0 = down, 1 = down-right.</summary>
    public static void SetDroneFrame(Mesh m, Anim a, int dirSign, int frame, Color tint)
    {
        int row = (int)a * 2 + (dirSign == 0 ? 0 : 1);
        float cw = 1f / Cols, ch = 1f / Rows, hu = 0.5f / AtlasW, hv = 0.5f / AtlasH;
        float u0 = frame * cw + hu, u1 = (frame + 1) * cw - hu;
        float v1 = 1f - row * ch - hv, v0 = 1f - (row + 1) * ch + hv; // row 0 is at the top of the image
        if (dirSign < 0) { float t = u0; u0 = u1; u1 = t; }
        uvs[0] = new Vector2(u0, v0); uvs[1] = new Vector2(u1, v0); uvs[2] = new Vector2(u1, v1); uvs[3] = new Vector2(u0, v1);
        m.uv = uvs;
        Tint(m, tint);
    }

    // where the beams leave the drone, in frame coordinates (0..1, y down): eye, left gun, right gun
    static readonly Vector2[] muzzleS = { new Vector2(0.515f, 0.635f), new Vector2(0.167f, 0.788f), new Vector2(0.848f, 0.788f) };
    static readonly Vector2[] muzzleSE = { new Vector2(0.591f, 0.644f), new Vector2(0.265f, 0.808f), new Vector2(0.886f, 0.769f) };

    /// <summary>Muzzle in quad-local units (-0.5..0.5, y up). which: 0 = eye, 1/2 = side guns.</summary>
    public static Vector2 Muzzle(int dirSign, int which)
    {
        Vector2 p = dirSign == 0 ? muzzleS[which] : muzzleSE[which];
        var l = new Vector2(p.x - 0.5f, 0.5f - p.y);
        if (dirSign < 0) l.x = -l.x;
        return l;
    }
}
