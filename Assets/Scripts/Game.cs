using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public enum GameState { Menu, Playing, Paused, LevelComplete, GameOver }

/// <summary>Core loop: a 3D procedural piece falls toward a plate with a hole (the mold).
/// A ray gun floating in the middle of the screen turns toward the player's finger
/// (one finger = precise beam, two fingers = overdrive) and carves the piece. Score depends
/// on how well the carved piece matches the hole (intersection over union).</summary>
public class Game : MonoBehaviour
{
    struct LevelCfg
    {
        public ShapeFamily[] fams;
        public int count, minCorners, maxCorners, parts, target;
        public bool timed;
        public float timeLimit;
        public bool sameAsMold;
        public float speed, pass, mult, guideAlpha, margin, rotOffset, beamPower, beamRadius;
        public float userMin, userMax; // range of the player's beam power for this level
        public float overdriveSeconds;
        public bool craft;
        public int cornerSpread; // extra corner/teeth variety on late levels
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindAnyObjectByType<Game>() == null) new GameObject("Game").AddComponent<Game>();
    }

    const float PieceZ = -1.1f, GunZ = -2.0f, HoleDepth = 2.2f, PlateDepth = 3f;
    const float Fov = 32f, Tilt = 21f;
    const float BeamGrowSpeed = 28f;

    Camera cam;
    Vector3 camBase;
    Material mat, litMat;
    float halfW = 4.5f, screenBottomY, screenTopY;
    GradientBackground bg;
    UIManager ui;
    Sfx sfx;
    ParticleSystem debris;

    // plate and mold
    MeshObj plate, burst, guide;
    float plateTop, plateBottom, moldY;
    Mold mold;
    MetalShape? lastShape;
    float moldX, moldRot, moldScale = 1f, moldAnim = 1f;
    List<Vector2> moldLocal = new List<Vector2>();
    float plateBounce;
    Color holeEdge, holeCenter, rimColor, plateLow, plateHigh, plateTopCol;

    // falling piece
    Carvable piece;
    Vector3 shapePos;
    float shapeRot;
    Color shapeColor;
    bool shapeActive;

    // ray gun
    MeshObj gunBase, gunHead, beamGlow, beamCore, impact;
    Vector2 gunPos;
    Vector2 aim, lastAim;
    float gunAngle = 90f, recoil;
    // Gun handling: press on the gun and drag it; it stays exactly where you let go.
    // Touching the piece fires at the touched point. When idle the barrel tracks the piece.
    const float GunScale = 1.35f;
    int gunFinger = -1;
    Vector2 gunGrabOffset;
    readonly HashSet<int> shapeTouches = new HashSet<int>();
    bool gunGrabbed;
    Vector2 gunMin, gunMax;
    MeshObj gunRing;
    float gunRingGlow, beamReach;

    bool OnGun(Vector2 screen) => Vector2.Distance(ScreenToPlane(screen, GunZ), gunPos) < 0.95f * GunScale;

    /// <summary>A touch counts as "on the piece" anywhere inside its footprint that is close
    /// to material, including notches already carved into it.</summary>
    bool OnPiece(Vector2 screen)
    {
        if (!shapeActive) return false;
        Vector2 w = ScreenToPlane(screen, PieceZ);
        Vector2 local = piece.tr.InverseTransformPoint(new Vector3(w.x, w.y, PieceZ));
        if (Mathf.Abs(local.x) > piece.half + 0.3f || Mathf.Abs(local.y) > piece.half + 0.3f) return false;
        return piece.NearSolid(local, 0.8f);
    }

    void DragGunTo(Vector2 screen)
    {
        // the finger sets where to go; the pilot walks the gun there quickly (UpdateWalk)
        Vector2 w = ScreenToPlane(screen, GunZ) + gunGrabOffset;
        gunGoal = new Vector2(Mathf.Clamp(w.x, gunMin.x, gunMax.x), Mathf.Clamp(w.y, gunMin.y, gunMax.y));
        gunWalking = true;
    }

    // ---- walking: the pilot carries the gun to where it was dragged at a brisk walk, its legs
    // stepping in turn with little dust puffs, and a marker shows where it is heading
    Vector2 gunGoal, walkVel;
    bool gunWalking;
    float walkPhase, walkAmt;
    int walkStep;
    const float WalkSpeed = 8.5f;
    readonly Vector3[] charFootW = new Vector3[2];
    MeshObj walkMarker;
    ParticleSystem dust;

    void UpdateWalk()
    {
        float udt = Mathf.Min(RealDt, 0.05f); // the same pace whatever the time abilities do
        float moving = 0f;
        walkVel = Vector2.zero;
        if (gunWalking)
        {
            Vector2 to = gunGoal - gunPos;
            float d = to.magnitude;
            if (d < 0.015f)
            {
                gunPos = gunGoal;
                if (gunFinger < 0) gunWalking = false;
            }
            else
            {
                float speed = Mathf.Min(WalkSpeed, 1.6f + d * 7f); // eases in as it arrives
                Vector2 step = Vector2.ClampMagnitude(to, speed * udt);
                gunPos += step;
                walkVel = step / Mathf.Max(udt, 0.0001f);
                moving = Mathf.Clamp01(walkVel.magnitude / 2.5f);
            }
        }
        walkAmt = Mathf.MoveTowards(walkAmt, moving, udt * (moving > walkAmt ? 9f : 5f));
        if (walkAmt > 0.01f)
        {
            // brisk steps, quicker the faster it goes
            walkPhase += udt * Mathf.Lerp(11f, 21f, Mathf.Clamp01(walkVel.magnitude / WalkSpeed));
            int stepNow = Mathf.FloorToInt(walkPhase / Mathf.PI);
            if (stepNow != walkStep)
            {
                walkStep = stepNow;
                if (walkAmt > 0.3f) FootDust(charFootW[(stepNow + 1) & 1]);
            }
        }
        else walkPhase = Mathf.MoveTowards(walkPhase, Mathf.Round(walkPhase / Mathf.PI) * Mathf.PI, udt * 6f);

        // the destination marker: a pulsing ring with four ticks
        bool showMarker = gunWalking && state == GameState.Playing && (gunGoal - gunPos).magnitude > 0.25f;
        if (walkMarker == null)
        {
            walkMarker = new MeshObj("WalkMarker", mat, 28);
            var mb = new MeshBuilder();
            mb.Ring(MeshBuilder.CirclePts(Vector2.zero, 0.86f, 40), MeshBuilder.CirclePts(Vector2.zero, 1f, 40), new Color(1f, 0.86f, 0.35f, 0.9f), new Color(1f, 0.86f, 0.35f, 0.9f));
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI / 2f;
                Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), n = new Vector2(-d.y, d.x);
                Color tc = new Color(1f, 0.95f, 0.7f, 1f);
                Vector2 p0 = d * 1.08f - n * 0.07f, p1 = d * 1.38f - n * 0.07f, p2 = d * 1.38f + n * 0.07f, p3 = d * 1.08f + n * 0.07f;
                mb.Quad3(p0, p1, p2, p3, Vector3.back, tc, tc, tc, tc);
            }
            mb.Circle(Vector2.zero, 0.8f, 32, new Color(1f, 0.86f, 0.35f, 0.18f), new Color(1f, 0.86f, 0.35f, 0.02f));
            mb.Apply(walkMarker.mesh);
        }
        if (walkMarker.go.activeSelf != showMarker) walkMarker.go.SetActive(showMarker);
        if (showMarker)
        {
            float pulse = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 9f);
            walkMarker.tr.position = new Vector3(gunGoal.x, gunGoal.y, GunZ + 0.05f);
            walkMarker.tr.rotation = Quaternion.Euler(0, 0, Time.unscaledTime * 60f);
            walkMarker.tr.localScale = Vector3.one * 0.42f * GunScale * pulse;
        }
    }

    /// <summary>A small puff of dust where a foot lands.</summary>
    void FootDust(Vector3 at)
    {
        if (dust == null) dust = CreateDust();
        Color c = bg != null ? Color.Lerp(bg.Current.bottom, Color.white, 0.6f) : new Color(0.9f, 0.9f, 0.9f);
        for (int i = 0; i < 4; i++)
        {
            c.a = Random.Range(0.45f, 0.7f);
            var ep = new ParticleSystem.EmitParams
            {
                position = at + new Vector3(Random.Range(-0.12f, 0.12f), Random.Range(-0.03f, 0.05f), 0.05f),
                velocity = new Vector3(Random.Range(-0.9f, 0.9f) - walkVel.x * 0.08f, Random.Range(0.2f, 0.6f), 0f),
                startColor = c,
                startSize = Random.Range(0.16f, 0.26f),
                startLifetime = Random.Range(0.35f, 0.55f),
            };
            dust.Emit(ep, 1);
        }
    }

    ParticleSystem CreateDust()
    {
        var go = new GameObject("Dust");
        go.SetActive(false);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true; main.playOnAwake = true; main.duration = 5f;
        main.startSpeed = 0f; main.gravityModifier = -0.05f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 300;
        var em = ps.emission; em.enabled = false;
        var sh = ps.shape; sh.enabled = false;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
        col.color = new ParticleSystem.MinMaxGradient(g);
        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.6f));
        var lim = ps.limitVelocityOverLifetime;
        lim.enabled = true; lim.limit = 0.2f; lim.dampen = 0.08f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        var dm = new Material(texShader);
        const int S = 32;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float d = new Vector2(x + 0.5f - S * 0.5f, y + 0.5f - S * 0.5f).magnitude / (S * 0.5f);
            px[y * S + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d) * 255));
        }
        tex.SetPixels32(px); tex.Apply();
        dm.mainTexture = tex;
        r.sharedMaterial = dm;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.sortingOrder = 31; // over the pilot's shadow, behind the pilot
        go.SetActive(true);
        ps.Play();
        return ps;
    }
    bool wasFiring;
    float energy = 1f, hapticTimer;
    int power;
    readonly List<Vector2> removedCells = new List<Vector2>();

    GameState state = GameState.Menu;
    int level = 1, score, levelStartScore, lives, shapesTotal, shapesDone, combo, best;
    float sumIoU, fitTimer, liveFit;
    FitState liveState;
    // The hole is a little forgiving: up to StrictGrow outside its outline still counts as a
    // clean fit; up to LooseGrow (a small sliver) still goes through but loses 20% of the points.
    // The visible hole is drawn StrictGrow larger than the target shape, so a piece trimmed to
    // the target always sits inside the hole's outline with a small visible margin.
    const float StrictGrow = 0.12f, LooseGrow = 0.32f, TightPenalty = 0.8f;

    List<Vector2> GrownMold(float grow) => mold.Grown(grow / Mathf.Max(0.3f, moldScale));
    enum FitState { Clean = 0, Tight = 1, Overflow = 2 }

    // Blast: excess left around the shape up to 10% of the shape's area still goes through the
    // hole (it is blasted off); it only costs points, up to 55% at the limit
    const float BlastExcessOk = 0.10f, BlastExcessMaxCut = 0.55f;
    float lastExcess; // excess area / shape area at the last evaluation

    FitState Classify(int overStrict, int overLoose)
    {
        lastExcess = 0f;
        if (overStrict <= MaxOverflowCells) return FitState.Clean;
        float tightArea = overStrict * piece.CellSize * piece.CellSize;
        lastExcess = tightArea / Mathf.Max(0.0001f, MoldArea);
        if (!Craft) return lastExcess <= BlastExcessOk ? FitState.Tight : FitState.Overflow;
        if (overLoose <= MaxOverflowCells && tightArea <= MoldArea * 0.12f) return FitState.Tight;
        return FitState.Overflow;
    }

    /// <summary>Score multiplier for a piece that went through with some excess left.</summary>
    float TightMult => Craft ? TightPenalty : 1f - BlastExcessMaxCut * Mathf.Clamp01(lastExcess / BlastExcessOk);

    // Blast levels 31–50: the -20% tolerance band slowly gets narrower
    float LooseGrowNow => !Craft && level > 30 ? Mathf.Lerp(LooseGrow, 0.22f, (level - 30) / 20f) : LooseGrow;

    float EvaluateFit(bool mark, out FitState fs)
    {
        float f;
        int os, ol;
        if (piece.ZonesReady) f = piece.EvaluateZones(MoldArea, mark, out os, out ol);
        else f = piece.Evaluate(MoldInPieceSpace(moldY), MoldInPieceSpace(moldY, StrictGrow), MoldInPieceSpace(moldY, LooseGrowNow),
            MoldArea, mark, out os, out ol);
        fs = Classify(os, ol);
        return f;
    }
    // the Nişancı gun forgives one more overflowing cell
    int MaxOverflowCells => gun != null && gun.fx == GunFx.Sniper ? 3 : 2;
    LevelCfg cfg;
    float shake;
    readonly HashSet<int> uiTouches = new HashSet<int>();

    static readonly Color BeamBlue = new Color(0.35f, 0.95f, 1f);
    static readonly Color BeamHot = new Color(1f, 0.35f, 0.75f);

    void Awake()
    {
        Loc.Init();
        AudioListener.volume = PlayerPrefs.GetInt("sound", 1) == 1 ? 1f : 0f;
        // automated test runs (batch mode, screenshot tours) stay completely silent
        foreach (var arg in System.Environment.GetCommandLineArgs())
            if (arg == "-autotour" || arg == "-autoshot" || arg == "-introtour" || arg == "-balancetest" || arg == "-mute") { AudioListener.volume = 0f; AudioListener.pause = true; }
        if (Application.isBatchMode) { AudioListener.volume = 0f; AudioListener.pause = true; }
        Haptics.Enabled = PlayerPrefs.GetInt("vibration", 1) == 1;
        Application.targetFrameRate = 60;
        LowEnd = (SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize <= 3072) || SystemInfo.processorCount <= 4;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Input.multiTouchEnabled = true;

        mat = new Material(Shader.Find("BlastThePlate/VertexColorUnlit"));
        litMat = new Material(Shader.Find("BlastThePlate/Lit"));
        texShader = Shader.Find("BlastThePlate/TexturedUnlit");

        SetupCamera();

        sfx = gameObject.AddComponent<Sfx>();
        ui = gameObject.AddComponent<UIManager>();
        ui.Build(this);
        // Google Play: Play Games sign-in, achievements, gold packs, Firestore leaderboard
        PlayServices.Create(gameObject);
        PlayServices.RemoteBest += v =>
        {
            if (v <= best) return;
            best = v;
            if (state == GameState.Menu) ShowMenuUi();
        };

        BuildPlate();
        BuildGun();
        debris = CreateDebris();

        level = Mathf.Max(1, PlayerPrefs.GetInt("level", 1));
        best = PlayerPrefs.GetInt("best", 0);
        cfg = MakeCfg(level, false);
        bg.SetLevel(level, true);
        ApplyPlateColors();
        NewMold(true);
        SetupCharacterForLevel();
        ShowMenu();

        var args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-autoshot") ui.StartCoroutine(AutoShot(args[i + 1]));
            if (args[i] == "-autotour") ui.StartCoroutine(AutoTour(args[i + 1]));
            if (args[i] == "-introtour") ui.StartCoroutine(IntroTour(args[i + 1]));
            if (args[i] == "-balancetest") ui.StartCoroutine(BalanceTest(args[i + 1]));
        }
    }

    void SetupCamera()
    {
        cam = Camera.main;
        if (cam == null)
        {
            var cgo = new GameObject("Main Camera") { tag = "MainCamera" };
            cam = cgo.AddComponent<Camera>();
            cgo.AddComponent<AudioListener>();
        }
        float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
        float tanHalf = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
        float dist = Mathf.Max(4.6f / (tanHalf * aspect), 7.2f / tanHalf);
        cam.orthographic = false;
        cam.fieldOfView = Fov;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane = 1f;
        cam.farClipPlane = dist + 80f;
        var rot = Quaternion.Euler(Tilt, 0, 0);
        camBase = Vector3.zero - rot * Vector3.forward * dist;
        cam.transform.SetPositionAndRotation(camBase, rot);

        screenBottomY = ScreenToPlane(new Vector2(Screen.width * 0.5f, 0), 0).y;
        screenTopY = ScreenToPlane(new Vector2(Screen.width * 0.5f, Screen.height), PieceZ).y;
        halfW = ScreenToPlane(new Vector2(Screen.width, Screen.height * 0.5f), 0).x;

        float bgDist = dist + 40f;
        float bgHalfH = bgDist * tanHalf + 2f;
        bg = gameObject.AddComponent<GradientBackground>();
        bg.Init(mat, bgHalfH * aspect + 2f, bgHalfH, cam.transform, bgDist);
    }

    Vector2 ScreenToPlane(Vector2 screen, float zPlane)
    {
        var ray = cam.ScreenPointToRay(new Vector3(screen.x, screen.y, 0));
        float t = (zPlane - ray.origin.z) / ray.direction.z;
        Vector3 p = ray.origin + ray.direction * t;
        return new Vector2(p.x, p.y);
    }

    // ------------------------------------------------------------------ setup

    void BuildPlate()
    {
        plateBottom = ScreenToPlane(new Vector2(Screen.width * 0.5f, Screen.height * ui.BottomBarFraction()), 0).y + 0.3f;
        plateTop = plateBottom + 4.4f;
        moldY = (plateTop + plateBottom) * 0.5f;
        float hudY = ScreenToPlane(new Vector2(Screen.width * 0.5f, Screen.height * (1f - ui.TopBarFraction())), GunZ).y;
        gunPos = new Vector2(0, Mathf.Lerp(plateTop, hudY, 0.6f));
        float gunLeft = ScreenToPlane(new Vector2(0, Screen.height * 0.5f), GunZ).x;
        float gunBottom = ScreenToPlane(new Vector2(Screen.width * 0.5f, Screen.height * ui.BottomBarFraction()), GunZ).y;
        gunMin = new Vector2(gunLeft + 0.6f, gunBottom + 0.7f);
        gunMax = new Vector2(-gunLeft - 0.6f, hudY - 0.4f);

        plate = new MeshObj("Plate", litMat, 0);
        burst = new MeshObj("Burst", mat, 3);
        guide = new MeshObj("Guide", mat, 12);
        burst.go.SetActive(false);
        guide.go.SetActive(false);
        piece = new Carvable(litMat, 10);
        piece.SetVisible(false);
    }

    void BuildGun()
    {
        gunBase = new MeshObj("GunBase", litMat, 31);
        gunHead = new MeshObj("GunHead", litMat, 30);
        beamGlow = new MeshObj("BeamGlow", mat, 25);
        beamCore = new MeshObj("BeamCore", mat, 26);
        impact = new MeshObj("Impact", mat, 27);
        gunRing = new MeshObj("GunRing", mat, 29);
        var rb = new MeshBuilder();
        rb.Ring(MeshBuilder.CirclePts(Vector2.zero, 0.72f, 40), MeshBuilder.CirclePts(Vector2.zero, 0.86f, 40),
            Color.white, new Color(1, 1, 1, 0));
        rb.Ring(MeshBuilder.CirclePts(Vector2.zero, 0.6f, 40), MeshBuilder.CirclePts(Vector2.zero, 0.72f, 40),
            new Color(1, 1, 1, 0), Color.white);
        rb.Apply(gunRing.mesh);

        Color dark = new Color(0.2f, 0.22f, 0.32f), mid = new Color(0.42f, 0.45f, 0.62f), light = new Color(0.8f, 0.84f, 0.98f);

        // hover platform: an octagonal deck with four thruster pods, a neon energy ring and a
        // glowing reactor core (glow colours carry alpha 0.5 so gun skins leave them lit)
        var mb = new MeshBuilder();
        Color neon = new Color(BeamBlue.r, BeamBlue.g, BeamBlue.b, 0.5f), neonSoft = new Color(0.2f, 0.55f, 0.75f, 0.5f);
        mb.Extrude(MeshBuilder.CirclePts(Vector2.zero, 0.5f, 8), Vector2.zero, -0.12f, 0.25f, mid, dark);
        for (int i = 0; i < 4; i++)
        {
            float a = (45f + i * 90f) * Mathf.Deg2Rad;
            Vector2 c = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.47f;
            mb.Extrude(MeshBuilder.CirclePts(c, 0.1f, 6), c, -0.2f, 0.1f, light, dark);
            mb.z = -0.21f;
            mb.Circle(c, 0.045f, 10, neon, neonSoft);
        }
        mb.z = -0.13f;
        mb.Ring(MeshBuilder.CirclePts(Vector2.zero, 0.36f, 32), MeshBuilder.CirclePts(Vector2.zero, 0.42f, 32), neon, neonSoft);
        mb.Extrude(MeshBuilder.CirclePts(Vector2.zero, 0.3f, 6), Vector2.zero, -0.2f, -0.12f, light, mid);
        mb.z = -0.21f;
        mb.Circle(Vector2.zero, 0.14f, 20, new Color(1f, 1f, 1f, 0.5f), neon);
        mb.Apply(gunBase.mesh);

        BuildGunHead(Guns.All[0]);

        beamGlow2 = new MeshObj("BeamGlow2", mat, 25);
        beamCore2 = new MeshObj("BeamCore2", mat, 26);
        impact2 = new MeshObj("Impact2", mat, 27);
        fxBeam[0] = new MeshObj("FxBeam", mat, 26);
        fxBeam[1] = new MeshObj("FxBeam2", mat, 26);
        foreach (var core in new[] { beamCore, beamCore2 })
        {
            mb = new MeshBuilder();
            mb.Quad(new Vector2(-0.5f, 0), new Vector2(0.5f, 1), Color.white, Color.white);
            mb.Apply(core.mesh);
        }
        Color clear = new Color(1, 1, 1, 0);
        foreach (var glow in new[] { beamGlow, beamGlow2 })
        {
            mb = new MeshBuilder();
            mb.Quad3(new Vector3(-0.5f, 0), new Vector3(0, 0), new Vector3(0, 1), new Vector3(-0.5f, 1), Vector3.back, clear, Color.white, Color.white, clear);
            mb.Quad3(new Vector3(0, 0), new Vector3(0.5f, 0), new Vector3(0.5f, 1), new Vector3(0, 1), Vector3.back, Color.white, clear, clear, Color.white);
            mb.Apply(glow.mesh);
        }
        foreach (var imp in new[] { impact, impact2 })
        {
            mb = new MeshBuilder();
            mb.Circle(Vector2.zero, 1f, 24, Color.white, new Color(1, 1, 1, 0));
            mb.Apply(imp.mesh);
        }
        SetBeamVisible(false);
        PlaceGun(0f);
    }

    /// <summary>The rotating head of the equipped gun: barrel along +Y. Every gun has its own
    /// look (long sniper barrel, plasma funnel, twin barrels, coils, a void sphere...).</summary>
    void BuildGunHead(GunDef g)
    {
        Color acc = g.color;
        Color dark = new Color(0.2f, 0.22f, 0.32f), mid = new Color(0.42f, 0.45f, 0.62f), light = new Color(0.8f, 0.84f, 0.98f);
        if (g.fx == GunFx.Midas) { dark = new Color(0.55f, 0.38f, 0.08f); mid = new Color(0.85f, 0.62f, 0.15f); light = new Color(1f, 0.86f, 0.35f); }
        if (g.fx == GunFx.Ember || g.fx == GunFx.BlackHole) { dark = new Color(0.1f, 0.09f, 0.12f); mid = new Color(0.22f, 0.2f, 0.26f); light = new Color(0.4f, 0.38f, 0.45f); }
        Color accDark = Color.Lerp(acc, Color.black, 0.45f);
        var mb = new MeshBuilder();
        tipLen = 1.05f;
        // every gun sits in a sci-fi turret housing: a chamfered armoured body over the hover
        // base, swept-back fins in the gun's colour, neon strips and a glowing power cell
        // (glow colours carry alpha 0.5 so gun skins leave them lit)
        Color neon = Color.Lerp(acc, Color.white, 0.45f); neon.a = 0.5f;
        Color neonDim = Color.Lerp(acc, Color.black, 0.2f); neonDim.a = 0.5f;
        mb.Extrude(GunHousing, new Vector2(0f, 0.22f), -0.38f, -0.1f, mid, dark);
        foreach (float sx in new[] { -1f, 1f })
        {
            var fin = new List<Vector2> { new Vector2(0.28f * sx, 0.36f), new Vector2(0.56f * sx, 0.02f), new Vector2(0.54f * sx, -0.14f), new Vector2(0.3f * sx, 0.06f) };
            if (sx < 0) fin.Reverse();
            mb.Extrude(fin, new Vector2(0.42f * sx, 0.08f), -0.34f, -0.16f, acc, accDark);
            mb.z = -0.395f;
            mb.Quad(new Vector2(0.2f * sx - 0.02f, 0.04f), new Vector2(0.2f * sx + 0.02f, 0.38f), neonDim, neon);
        }
        mb.z = -0.4f;
        mb.Circle(new Vector2(0f, 0.02f), 0.075f, 16, new Color(1f, 1f, 1f, 0.5f), neon);
        switch (g.fx)
        {
            case GunFx.Sniper:
                mb.Extrude(Rect(-0.08f, 0.1f, 0.08f, 1.3f), new Vector2(0, 0.7f), -0.42f, -0.18f, light, mid);
                mb.Extrude(Rect(0.1f, 0.35f, 0.24f, 0.75f), new Vector2(0.17f, 0.55f), -0.48f, -0.2f, dark, dark); // scope
                mb.Extrude(Rect(-0.14f, 0.55f, 0.14f, 0.66f), new Vector2(0, 0.6f), -0.46f, -0.16f, acc, accDark);
                mb.Extrude(Rect(-0.11f, 1.3f, 0.11f, 1.4f), new Vector2(0, 1.35f), -0.44f, -0.16f, acc, accDark);
                tipLen = 1.38f;
                break;
            case GunFx.Plasma:
                mb.Extrude(Rect(-0.15f, 0.1f, 0.15f, 0.7f), new Vector2(0, 0.4f), -0.42f, -0.18f, light, mid);
                mb.Extrude(new List<Vector2> { new Vector2(-0.16f, 0.7f), new Vector2(0.16f, 0.7f), new Vector2(0.34f, 1.08f), new Vector2(-0.34f, 1.08f) },
                    new Vector2(0, 0.9f), -0.46f, -0.16f, acc, accDark);
                mb.Extrude(Rect(-0.22f, 0.4f, 0.22f, 0.52f), new Vector2(0, 0.46f), -0.46f, -0.16f, dark, dark);
                break;
            case GunFx.Twin:
                mb.Extrude(Rect(-0.22f, 0.1f, -0.03f, 1.0f), new Vector2(-0.12f, 0.55f), -0.42f, -0.18f, light, mid);
                mb.Extrude(Rect(0.03f, 0.1f, 0.22f, 1.0f), new Vector2(0.12f, 0.55f), -0.42f, -0.18f, light, mid);
                mb.Extrude(Rect(-0.26f, 0.55f, 0.26f, 0.68f), new Vector2(0, 0.6f), -0.46f, -0.16f, acc, accDark);
                mb.Extrude(Rect(-0.25f, 1.0f, 0.25f, 1.1f), new Vector2(0, 1.05f), -0.44f, -0.16f, mid, dark);
                break;
            case GunFx.Cryo:
                mb.Extrude(Rect(-0.12f, 0.1f, 0.12f, 0.95f), new Vector2(0, 0.5f), -0.42f, -0.18f, light, mid);
                foreach (var cy in new[] { 0.45f, 0.8f })
                    mb.Extrude(new List<Vector2> { new Vector2(0, cy - 0.16f), new Vector2(0.24f, cy), new Vector2(0, cy + 0.16f), new Vector2(-0.24f, cy) },
                        new Vector2(0, cy), -0.47f, -0.16f, acc, Color.Lerp(acc, Color.white, 0.4f));
                mb.Extrude(Rect(-0.16f, 0.95f, 0.16f, 1.08f), new Vector2(0, 1.0f), -0.44f, -0.16f, Color.white, acc);
                break;
            case GunFx.Pulsar:
                mb.Extrude(Rect(-0.12f, 0.1f, 0.12f, 1.0f), new Vector2(0, 0.5f), -0.42f, -0.18f, light, mid);
                for (int i = 0; i < 4; i++)
                {
                    float y = 0.35f + i * 0.17f;
                    mb.Extrude(Rect(-0.21f, y, 0.21f, y + 0.07f), new Vector2(0, y + 0.035f), -0.46f, -0.16f, acc, accDark);
                }
                break;
            case GunFx.Tesla:
                mb.Extrude(Rect(-0.11f, 0.1f, 0.11f, 0.9f), new Vector2(0, 0.5f), -0.42f, -0.18f, light, mid);
                var copper = new Color(0.85f, 0.5f, 0.25f);
                for (int i = 0; i < 5; i++)
                {
                    float y = 0.25f + i * 0.12f;
                    mb.Extrude(Rect(-0.19f, y, 0.19f, y + 0.06f), new Vector2(0, y + 0.03f), -0.45f, -0.17f, copper, copper * 0.6f);
                }
                mb.z = -0.47f;
                mb.Circle(new Vector2(0, 1.0f), 0.14f, 16, Color.white, acc);
                break;
            case GunFx.Ember:
                mb.Extrude(Rect(-0.13f, 0.1f, 0.13f, 0.95f), new Vector2(0, 0.5f), -0.42f, -0.18f, light, mid);
                mb.Extrude(new List<Vector2> { new Vector2(-0.13f, 0.4f), new Vector2(-0.13f, 0.75f), new Vector2(-0.32f, 0.55f) }, new Vector2(-0.19f, 0.57f), -0.44f, -0.2f, acc, accDark);
                mb.Extrude(new List<Vector2> { new Vector2(0.13f, 0.4f), new Vector2(0.32f, 0.55f), new Vector2(0.13f, 0.75f) }, new Vector2(0.19f, 0.57f), -0.44f, -0.2f, acc, accDark);
                mb.Extrude(Rect(-0.18f, 0.95f, 0.18f, 1.1f), new Vector2(0, 1.02f), -0.44f, -0.16f, acc, accDark);
                break;
            case GunFx.Prism:
                mb.Extrude(Rect(-0.12f, 0.1f, 0.12f, 0.8f), new Vector2(0, 0.45f), -0.42f, -0.18f, light, mid);
                mb.Extrude(new List<Vector2> { new Vector2(-0.24f, 0.78f), new Vector2(0.24f, 0.78f), new Vector2(0, 1.12f) }, new Vector2(0, 0.9f), -0.48f, -0.16f,
                    Color.white, new Color(0.7f, 0.85f, 1f));
                break;
            case GunFx.BlackHole:
                mb.Extrude(Rect(-0.12f, 0.1f, 0.12f, 0.75f), new Vector2(0, 0.42f), -0.42f, -0.18f, light, mid);
                mb.Extrude(MeshBuilder.CirclePts(new Vector2(0, 0.92f), 0.24f, 20), new Vector2(0, 0.92f), -0.48f, -0.16f, acc, accDark);
                mb.z = -0.49f;
                mb.Circle(new Vector2(0, 0.92f), 0.14f, 16, new Color(0f, 0f, 0f, 0.5f), new Color(0.05f, 0f, 0.1f, 0.5f));
                tipLen = 1.12f;
                break;
            case GunFx.Vortex:
            case GunFx.Photon:
            case GunFx.Galaxy:
            case GunFx.Quasar:
            {
                // classic body with an orb/star-shaped emitter
                mb.Extrude(Rect(-0.12f, 0.1f, 0.12f, 0.8f), new Vector2(0, 0.45f), -0.42f, -0.18f, light, mid);
                var head = new List<Vector2>();
                int pts = g.fx == GunFx.Quasar ? 8 : g.fx == GunFx.Galaxy ? 10 : 20;
                for (int i = 0; i < pts; i++)
                {
                    float a = Mathf.PI * 2f * i / pts;
                    float rr = g.fx == GunFx.Quasar ? (i % 2 == 0 ? 0.32f : 0.13f) : g.fx == GunFx.Galaxy ? (i % 2 == 0 ? 0.27f : 0.2f) : 0.24f;
                    head.Add(new Vector2(0, 0.95f) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr);
                }
                mb.Extrude(head, new Vector2(0, 0.95f), -0.48f, -0.16f, acc, accDark);
                mb.z = -0.49f;
                mb.Circle(new Vector2(0, 0.95f), g.fx == GunFx.Vortex ? 0.13f : 0.09f, 16, g.fx == GunFx.Vortex ? dark : Color.white, g.fx == GunFx.Vortex ? accDark : acc);
                tipLen = 1.12f;
                break;
            }
            case GunFx.Meteor:
            {
                mb.Extrude(Rect(-0.14f, 0.1f, 0.14f, 0.75f), new Vector2(0, 0.42f), -0.42f, -0.18f, light, mid);
                var rock = new List<Vector2>();
                float[] rr = { 0.3f, 0.24f, 0.33f, 0.22f, 0.29f, 0.26f, 0.31f };
                for (int i = 0; i < rr.Length; i++) { float a = Mathf.PI * 2f * i / rr.Length; rock.Add(new Vector2(0, 0.95f) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr[i]); }
                mb.Extrude(rock, new Vector2(0, 0.95f), -0.48f, -0.16f, acc, accDark);
                tipLen = 1.2f;
                break;
            }
            case GunFx.Scalpel:
                mb.Extrude(Rect(-0.05f, 0.1f, 0.05f, 1.35f), new Vector2(0, 0.7f), -0.42f, -0.2f, Color.white, light);
                mb.Extrude(new List<Vector2> { new Vector2(-0.07f, 1.35f), new Vector2(0.07f, 1.35f), new Vector2(0, 1.55f) }, new Vector2(0, 1.42f), -0.44f, -0.18f, acc, mid);
                mb.Extrude(Rect(-0.15f, 0.3f, 0.15f, 0.42f), new Vector2(0, 0.36f), -0.46f, -0.16f, dark, dark);
                tipLen = 1.55f;
                break;
            case GunFx.Sonic:
                mb.Extrude(Rect(-0.12f, 0.1f, 0.12f, 0.7f), new Vector2(0, 0.4f), -0.42f, -0.18f, light, mid);
                mb.Extrude(new List<Vector2> { new Vector2(-0.12f, 0.7f), new Vector2(0.12f, 0.7f), new Vector2(0.42f, 1.0f), new Vector2(-0.42f, 1.0f) }, new Vector2(0, 0.85f), -0.46f, -0.16f, acc, accDark);
                for (int i = 0; i < 2; i++) { float y = 0.35f + i * 0.15f; mb.Extrude(Rect(-0.18f, y, 0.18f, y + 0.06f), new Vector2(0, y + 0.03f), -0.45f, -0.17f, acc, accDark); }
                break;
            case GunFx.Whip:
                mb.Extrude(Rect(-0.13f, 0.1f, 0.13f, 0.6f), new Vector2(0, 0.35f), -0.42f, -0.18f, light, mid);
                for (int i = 0; i < 4; i++)
                {
                    float y = 0.62f + i * 0.13f, x = Mathf.Sin(i * 1.3f) * 0.06f;
                    mb.Extrude(Rect(x - 0.09f, y, x + 0.09f, y + 0.1f), new Vector2(x, y + 0.05f), -0.45f, -0.17f, acc, accDark);
                }
                tipLen = 1.15f;
                break;
            case GunFx.Toxic:
                mb.Extrude(Rect(-0.2f, 0.1f, 0.2f, 0.62f), new Vector2(0, 0.36f), -0.44f, -0.16f, acc, accDark); // canister
                mb.Extrude(Rect(-0.2f, 0.3f, 0.2f, 0.36f), new Vector2(0, 0.33f), -0.45f, -0.15f, dark, dark);
                mb.Extrude(Rect(-0.08f, 0.62f, 0.08f, 1.05f), new Vector2(0, 0.84f), -0.42f, -0.18f, light, mid);
                break;
            case GunFx.Storm:
                foreach (float x in new[] { -0.12f, 0.12f })
                {
                    mb.Extrude(Rect(x - 0.06f, 0.1f, x + 0.06f, 0.9f), new Vector2(x, 0.5f), -0.42f, -0.18f, light, mid);
                    for (int i = 0; i < 4; i++) { float y = 0.3f + i * 0.13f; mb.Extrude(Rect(x - 0.1f, y, x + 0.1f, y + 0.05f), new Vector2(x, y + 0.025f), -0.45f, -0.17f, new Color(0.85f, 0.5f, 0.25f), new Color(0.5f, 0.3f, 0.15f)); }
                    mb.z = -0.47f;
                    mb.Circle(new Vector2(x, 0.98f), 0.1f, 14, Color.white, acc);
                }
                break;
            default: // standard and Midas share the classic body
                mb.Extrude(Rect(-0.13f, 0.1f, 0.13f, 0.95f), new Vector2(0, 0.5f), -0.42f, -0.18f, light, mid);
                mb.Extrude(Rect(-0.2f, 0.62f, 0.2f, 0.78f), new Vector2(0, 0.7f), -0.46f, -0.16f, g.fx == GunFx.Midas ? acc : dark, dark);
                mb.Extrude(Rect(-0.17f, 0.95f, 0.17f, 1.1f), new Vector2(0, 1.02f), -0.44f, -0.16f, mid, dark);
                break;
        }
        if (g.fx != GunFx.Tesla && g.fx != GunFx.BlackHole && g.fx != GunFx.Storm && g.fx != GunFx.Vortex && g.fx != GunFx.Photon && g.fx != GunFx.Galaxy && g.fx != GunFx.Quasar)
        {
            mb.z = -0.49f;
            Color tipC = g.fx == GunFx.None ? BeamBlue : acc;
            mb.Circle(new Vector2(0, tipLen - 0.03f), 0.08f, 12, new Color(1f, 1f, 1f, 0.5f), new Color(tipC.r, tipC.g, tipC.b, 0.5f));
        }
        mb.Apply(gunHead.mesh);
    }

    /// <summary>The armoured turret body every gun sits in (chamfered octagon, gun units).</summary>
    static readonly List<Vector2> GunHousing = new List<Vector2>
    {
        new Vector2(-0.24f, -0.12f), new Vector2(0.24f, -0.12f), new Vector2(0.33f, 0.0f), new Vector2(0.3f, 0.36f),
        new Vector2(0.17f, 0.5f), new Vector2(-0.17f, 0.5f), new Vector2(-0.3f, 0.36f), new Vector2(-0.33f, 0.0f),
    };

    static List<Vector2> Rect(float x0, float y0, float x1, float y1) =>
        new List<Vector2> { new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1) };

    void PlaceGun(float dt)
    {
        float bob = Mathf.Sin(Time.time * 2.2f) * 0.08f;
        Vector2 p = gunPos + new Vector2(0, bob);
        gunBase.tr.position = new Vector3(p.x, p.y, GunZ);
        gunBase.tr.localScale = Vector3.one * GunScale;
        gunBase.tr.rotation = Quaternion.Euler(0, 0, Time.time * 40f);
        Vector2 dir = new Vector2(Mathf.Cos(gunAngle * Mathf.Deg2Rad), Mathf.Sin(gunAngle * Mathf.Deg2Rad));
        float jitter = recoil > 0 ? Random.Range(-1f, 1f) * recoil * 0.4f : 0f;
        Vector2 hp = p - dir * (recoil + jitter);
        gunHead.tr.position = new Vector3(hp.x, hp.y, GunZ);
        gunHead.tr.localScale = Vector3.one * GunScale;
        gunHead.tr.rotation = Quaternion.Euler(0, 0, gunAngle - 90f);

        // ring: soft white when locked, pulsing gold while the gun is being carried
        bool carrying = gunGrabbed;
        gunRingGlow = Mathf.MoveTowards(gunRingGlow, carrying ? 1f : 0f, Mathf.Max(dt, 0.016f) * 6f);
        bool playing = state == GameState.Playing;
        gunRing.go.SetActive(playing);
        if (playing)
        {
            float pulse = 0.28f + 0.12f * Mathf.Sin(Time.time * 4f);
            float gold = 0.6f + 0.35f * Mathf.Sin(Time.time * 8f);
            gunRing.tr.position = new Vector3(p.x, p.y, GunZ - 0.05f);
            gunRing.tr.localScale = Vector3.one * GunScale * (1f + gunRingGlow * (0.12f + 0.06f * Mathf.Sin(Time.time * 8f)));
            Color rc = Color.Lerp(new Color(1, 1, 1, pulse), new Color(1f, 0.85f, 0.3f, gold), gunRingGlow);
            SetMeshTint(gunRing, rc);
        }
        PlaceCharacter(dt); // after the gun, so the hands sit on the gun's current position
    }

    Vector2 GunTip()
    {
        Vector2 dir = new Vector2(Mathf.Cos(gunAngle * Mathf.Deg2Rad), Mathf.Sin(gunAngle * Mathf.Deg2Rad));
        return (Vector2)gunHead.tr.position + dir * tipLen * GunScale;
    }

    void SetBeamVisible(bool on)
    {
        beamGlow.go.SetActive(on);
        beamCore.go.SetActive(on);
        impact.go.SetActive(on);
        if (!on)
        {
            SetBeam2Visible(false);
            foreach (var f in fxBeam) if (f != null) f.go.SetActive(false);
        }
    }

    void SetBeam2Visible(bool on)
    {
        if (beamGlow2 == null) return;
        beamGlow2.go.SetActive(on && gun.fx == GunFx.None);
        beamCore2.go.SetActive(on && gun.fx == GunFx.None);
        impact2.go.SetActive(on);
        if (!on && fxBeam[1] != null) fxBeam[1].go.SetActive(false);
    }

    void ApplyPlateColors()
    {
        float h = GradientBackground.ForLevel(level).hue;
        plateTopCol = Color.HSVToRGB(h, 0.08f, 1f);
        plateHigh = Color.HSVToRGB(h, 0.12f, 1f);
        plateLow = Color.HSVToRGB(h, 0.22f, 0.8f);
        holeEdge = Color.HSVToRGB(h, 0.5f, 0.45f);
        holeCenter = Color.HSVToRGB(h, 0.6f, 0.12f);
        rimColor = Color.HSVToRGB(h, 0.2f, 0.75f);
        RebuildPlate();
    }

    static Vector2 RayHit(Vector2 o, Vector2 d, IList<Vector2> poly)
    {
        float best = float.MaxValue;
        for (int i = 0; i < poly.Count; i++)
        {
            Vector2 a = poly[i], e = poly[(i + 1) % poly.Count] - a;
            float den = d.x * e.y - d.y * e.x;
            if (Mathf.Abs(den) < 1e-7f) continue;
            Vector2 ao = a - o;
            float t = (ao.x * e.y - ao.y * e.x) / den;
            float u = (ao.x * d.y - ao.y * d.x) / den;
            if (t >= 0 && u >= -1e-4f && u <= 1.0001f && t < best) best = t;
        }
        return best == float.MaxValue ? o : o + d * best;
    }

    static Vector2 RayRect(Vector2 o, Vector2 d, Vector2 min, Vector2 max)
    {
        float t = float.MaxValue;
        if (d.x > 1e-6f) t = Mathf.Min(t, (max.x - o.x) / d.x);
        if (d.x < -1e-6f) t = Mathf.Min(t, (min.x - o.x) / d.x);
        if (d.y > 1e-6f) t = Mathf.Min(t, (max.y - o.y) / d.y);
        if (d.y < -1e-6f) t = Mathf.Min(t, (min.y - o.y) / d.y);
        return o + d * t;
    }

    /// <summary>Plate = a thick slab whose front face has the mold cut into it, with a dark
    /// cavity behind the hole.</summary>
    // Plate geometry of the current mold in mold-local units (before the grow-in animation):
    // the hole, a white rim line around it, a convex outline around both (the part of the
    // plate face near the hole is triangulated once per mold, the rest is built radially).
    List<Vector2> plHole, plRim, plOuter, plBand;
    List<int> plBandTris, plFloorTris;

    void PreparePlateGeometry()
    {
        float sc = Mathf.Max(0.3f, moldScale);
        plHole = GrownMold(StrictGrow);
        plRim = PolyUtil.Offset(plHole, 0.09f / sc);
        plOuter = PolyUtil.Offset(PolyUtil.Hull(plRim), 0.14f / sc);
        plBand = PolyUtil.Bridge(plOuter, plHole);
        plBandTris = PolyUtil.EarClip(plBand);
        plFloorTris = PolyUtil.EarClip(plHole);
    }

    void RebuildPlate()
    {
        if (plHole == null) return;
        float s = moldScale * (moldAnim < 1f ? Mathf.Max(0.001f, Ease.OutBack(moldAnim)) : 1f);
        Vector2 C = new Vector2(moldX, moldY);
        var holeW = Geo.Transform(plHole, C, moldRot, s);
        var rimW = Geo.Transform(plRim, C, moldRot, s);
        var outerW = Geo.Transform(plOuter, C, moldRot, s);
        var bandW = Geo.Transform(plBand, C, moldRot, s);
        Vector2 min = new Vector2(-halfW - 1.5f, screenBottomY - 2f), max = new Vector2(halfW + 1.5f, plateTop);

        var angles = new List<float>();
        foreach (var p in outerW) angles.Add(Mathf.Atan2(p.y - C.y, p.x - C.x));
        foreach (var p in new[] { min, new Vector2(max.x, min.y), max, new Vector2(min.x, max.y) })
            angles.Add(Mathf.Atan2(p.y - C.y, p.x - C.x));
        angles.Sort();

        var mb = new MeshBuilder();
        int cnt = angles.Count;
        var R = new Vector2[cnt]; var E = new Vector2[cnt];
        for (int i = 0; i < cnt; i++)
        {
            Vector2 d = new Vector2(Mathf.Cos(angles[i]), Mathf.Sin(angles[i]));
            R[i] = RayHit(C, d, outerW);
            E[i] = RayRect(C, d, min, max);
        }
        float hgt = plateTop - plateBottom;
        Color rimLine = new Color(0.98f, 0.98f, 1f);
        System.Func<Vector2, Color> grad = p => Color.Lerp(plateLow, plateHigh, Mathf.Clamp01((p.y - plateBottom) / hgt));
        // far part of the plate face (outside the convex outline)
        for (int i = 0; i < cnt; i++)
        {
            int j = (i + 1) % cnt;
            mb.Quad3(R[i], R[j], E[j], E[i], Vector3.back, grad(R[i]), grad(R[j]), grad(E[j]), grad(E[i]));
        }
        // near part: between the convex outline and the (possibly concave) hole
        mb.Tris(bandW, plBandTris, grad);
        // bright rim line so the hole's outline is always clearly visible
        mb.z = -0.004f;
        mb.Ring(holeW, rimW, rimLine, rimLine);
        mb.z = 0f;
        // top face of the slab
        mb.Quad3(new Vector3(min.x, plateTop, 0), new Vector3(max.x, plateTop, 0), new Vector3(max.x, plateTop, PlateDepth),
            new Vector3(min.x, plateTop, PlateDepth), Vector3.up, plateTopCol, plateTopCol, plateHigh, plateHigh);
        // cavity
        mb.Walls(holeW, 0f, HoleDepth, holeEdge, holeCenter, true);
        mb.z = HoleDepth;
        mb.Tris(holeW, plFloorTris, p => holeCenter * 0.75f);
        mb.z = 0f;
        // bolts
        Color bolt = Color.Lerp(plateLow, Color.gray, 0.4f);
        foreach (float bx in new[] { -halfW + 0.45f, halfW - 0.45f })
        foreach (float by in new[] { plateBottom + 0.5f, plateTop - 0.5f })
            mb.Extrude(MeshBuilder.CirclePts(new Vector2(bx, by), 0.16f, 14), new Vector2(bx, by), -0.1f, 0f, plateHigh, bolt);
        mb.Apply(plate.mesh);
    }

    Color[] guideBase, guideCols;

    void RebuildGuide()
    {
        // solid line = the hole's outline (clean fit inside it); faint orange line = how far a
        // piece may stick out and still go through with the 20% penalty
        var mb = new MeshBuilder();
        float sc = Mathf.Max(0.3f, moldScale);
        float w = 0.035f / sc;
        var strict = GrownMold(StrictGrow);
        mb.Ring(PolyUtil.Offset(strict, -w), PolyUtil.Offset(strict, w), Color.white, Color.white);
        float w2 = 0.018f / sc;
        var orange = new Color(1f, 0.65f, 0.2f, 0.55f);
        var loose = GrownMold(LooseGrowNow);
        mb.Ring(PolyUtil.Offset(loose, -w2), PolyUtil.Offset(loose, w2), orange, orange);
        mb.Apply(guide.mesh);
        guideBase = guide.mesh.colors;
    }

    ParticleSystem CreateDebris()
    {
        var go = new GameObject("Debris");
        go.SetActive(false);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.duration = 5f;
        main.startLifetime = 1f;
        main.startSpeed = 0f;
        main.startSize = 0.2f;
        main.gravityModifier = 2.2f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 2500;
        var em = ps.emission; em.enabled = false;
        var sh = ps.shape; sh.enabled = false;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.6f), new GradientAlphaKey(0, 1) });
        col.color = new ParticleSystem.MinMaxGradient(g);
        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.25f));
        var rol = ps.rotationOverLifetime;
        rol.enabled = true;
        rol.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.sortingOrder = 28;
        go.SetActive(true);
        ps.Play();
        return ps;
    }

    // weaker phones (little memory or few cores) draw every other spark: less overdraw
    static bool LowEnd; // set in Awake
    int emitCount;

    void Emit(Vector2 pos, Vector2 vel, Color c, float size, float life = -1f)
    {
        if (LowEnd && (++emitCount & 1) == 0) return;
        var ep = new ParticleSystem.EmitParams
        {
            position = new Vector3(pos.x, pos.y, PieceZ - 0.15f),
            velocity = new Vector3(vel.x, vel.y, Random.Range(-1.5f, 0.5f)),
            startColor = c,
            startSize = size,
            startLifetime = life > 0 ? life : Random.Range(0.6f, 1.2f),
            rotation = Random.Range(0f, 360f)
        };
        debris.Emit(ep, 1);
    }

    // ------------------------------------------------------------------ difficulty

    const int MaxShapes = 8;

    /// <summary>Pieces fall a little faster every level (about 0.55% per level, at most 28%).</summary>
    float LevelFallFactor => Mathf.Max(0.72f, 1f - 0.0055f * (level - 1));

    static LevelCfg MakeCfg(int L, bool craft)
    {
        if (craft) return MakeCraftCfg(L);
        var fams = new List<ShapeFamily> { ShapeFamily.Polygon };
        if (L >= 5) fams.Add(ShapeFamily.Star);
        if (L >= 7) fams.Add(ShapeFamily.Cross);
        if (L >= 9) fams.Add(ShapeFamily.Gear);
        if (L >= 11) fams.Add(ShapeFamily.Blob);
        if (L >= 12)
        {
            // late levels: no more oversized pieces, instead compact shapes with busy edges
            fams = new List<ShapeFamily> { ShapeFamily.Jagged, ShapeFamily.Gear, ShapeFamily.Star, ShapeFamily.Cross };
        }
        // never more than 8 shapes in a level (time attack target included)
        int target = Mathf.Min(3 + L / 6, 8);
        return new LevelCfg
        {
            fams = fams.ToArray(),
            count = Mathf.Min(3 + (L - 1) / 5, MaxShapes),
            // every third level (from 3) is a TIME ATTACK: pieces keep coming until time runs out
            timed = L >= 3 && L % 3 == 0,
            // pieces fall 1.5x slower than before, so the timer is 1.5x longer as well;
            // levels 24, 27 and 30 are 15 s shorter on top of that
            // shorter overall time than before, a little tighter every level
            timeLimit = Mathf.Max(45f, target * 11f + 8f) * Mathf.Lerp(1.6f, 1.3f, (L - 1) / 49f),
            target = target,
            // friendly start: squares/pentagons first, sharp triangles only from level 3
            minCorners = L <= 2 ? 4 : 3,
            maxCorners = L <= 1 ? 5 : L <= 2 ? 6 : L <= 4 ? 6 : L <= 30 ? 8 : 8 + (L - 30) / 4,
            cornerSpread = L > 30 ? (L - 30) / 5 : 0,
            sameAsMold = L <= 2,
            parts = L >= 12 ? 1 : L >= 10 ? 3 : L >= 6 ? 2 : 1,
            margin = L >= 12 ? 1.08f : Mathf.Min(1.0f + 0.02f * (L - 1), 1.25f),
            rotOffset = L <= 2 ? 25f : 180f,
            speed = Mathf.Min(0.6f + 0.06f * (L - 1), 1.8f),
            // Beam strength is tied to the level: it grows with the fall speed (less time to
            // carve) and with the extra material to remove, so the job stays doable in time.
            beamPower = Mathf.Min(1f + 0.08f * (L - 1), 2.5f),
            beamRadius = Mathf.Min(1f + 0.03f * (L - 1), 1.5f),
            userMin = 0.5f,
            userMax = Mathf.Min(2f + 0.1f * (L - 1), 3f),
            // the last five levels keep the 2x beam three times longer
            overdriveSeconds = L >= UIManager.LevelCount - 4 ? 9f : 3f,
            pass = Mathf.Min(0.5f + 0.02f * (L - 1), 0.75f),
            mult = 1f + 0.1f * (L - 1),
            guideAlpha = Mathf.Max(0.55f, 0.95f - 0.03f * (L - 1))
        };
    }

    /// <summary>Craft mode levels: power is capped at 1x, pieces get SLOWER as levels go up
    /// while their number grows, and shapes slowly become more detailed.</summary>
    static LevelCfg MakeCraftCfg(int L)
    {
        var fams = new List<ShapeFamily> { ShapeFamily.Polygon };
        if (L >= 4) fams.Add(ShapeFamily.Star);
        if (L >= 8) fams.Add(ShapeFamily.Gear);
        if (L >= 13) { fams.Add(ShapeFamily.Jagged); fams.Add(ShapeFamily.Cross); }
        if (L > 30) fams = new List<ShapeFamily> { ShapeFamily.Jagged, ShapeFamily.Gear, ShapeFamily.Star, ShapeFamily.Cross };
        return new LevelCfg
        {
            craft = true,
            fams = fams.ToArray(),
            count = Mathf.Min(3 + (L - 1) / 6, MaxShapes),
            timed = false,
            target = 0,
            minCorners = L <= 2 ? 4 : 3,
            maxCorners = L <= 2 ? 5 : L <= 6 ? 6 : L <= 30 ? 8 : 8 + (L - 30) / 4,
            cornerSpread = L > 30 ? (L - 30) / 5 : 0,
            sameAsMold = L <= 3,
            parts = 1,
            margin = Mathf.Min(1.05f + 0.01f * (L - 1), 1.2f),
            rotOffset = L <= 3 ? 20f : 180f,
            beamPower = 1f,
            beamRadius = 1f,
            userMin = 0.5f,
            // craft power is capped at 1x; only the last five levels allow 1.5x
            userMax = L >= UIManager.LevelCount - 4 ? 1.5f : 1f,
            overdriveSeconds = 3f,
            mult = 1f + 0.05f * (L - 1),
            guideAlpha = 0.95f
        };
    }

    ShapeSpec RandomSpec()
    {
        var fam = cfg.fams[Random.Range(0, cfg.fams.Length)];
        int lo = Mathf.Max(ShapeGen.MinCorners(fam), cfg.minCorners);
        int hi = Mathf.Clamp(cfg.maxCorners, lo, ShapeGen.MaxCorners(fam));
        if (fam != ShapeFamily.Polygon) hi = Mathf.Min(hi, lo + 2 + cfg.cornerSpread);
        return new ShapeSpec(fam, Random.Range(lo, hi + 1), Random.Range(0, 100000));
    }

    // ------------------------------------------------------------------ flow

    void ShowMenu()
    {
        state = GameState.Menu;
        Time.timeScale = 1f;
        piece.SetVisible(false);
        guide.go.SetActive(false);
        StopBeam();
        ShowMenuUi();
    }

    string ProgressKey => Craft ? "craft_level" : "level";
    string StarsKey(int n) => (Craft ? "craft_stars_" : "stars_") + n;
    int MaxUnlocked => UnlockedFor(mode);
    static int UnlockedFor(PlayMode m) =>
        Mathf.Clamp(PlayerPrefs.GetInt(m == PlayMode.Craft ? "craft_level" : "level", 1), 1, UIManager.LevelCount);

    // Admin build (ADMIN_BUILD define): levels and guns keep their normal locks, but tapping a
    // locked level or gun unlocks it (only in this build).
#if ADMIN_BUILD
    public static readonly bool AdminBuild = true;
#else
    public static readonly bool AdminBuild = false;
#endif
    int LevelsOpen => MaxUnlocked;

    /// <summary>A level button was tapped: open levels start; in the admin build a locked
    /// level is unlocked (with every level before it) instead.</summary>
    public void OnLevelButton(int n)
    {
        if (AdminBuild && n > MaxUnlocked)
        {
            sfx.Play(sfx.perfect);
            Haptics.Pulse(20);
            PlayerPrefs.SetInt(ProgressKey, Mathf.Clamp(n, 1, UIManager.LevelCount));
            PlayerPrefs.Save();
            ui.ShowLevels(mode, LevelsOpen, k => PlayerPrefs.GetInt(StarsKey(k), 0), false);
            return;
        }
        OnSelectLevel(n);
    }

    void ShowMenuUi() => ui.ShowMenu(UnlockedFor(PlayMode.Blast), UnlockedFor(PlayMode.Craft), best);

    public void OnPlay(PlayMode m)
    {
        sfx.Play(sfx.click);
        mode = m;
        score = 0;
        level = MaxUnlocked;
        StartLevel();
    }

    public void OnSettings()
    {
        sfx.Play(sfx.click);
        ui.ShowSettings(AudioListener.volume > 0f, Haptics.Enabled);
    }

    public void OnSetLanguage(string code)
    {
        sfx.Play(sfx.click);
        Loc.Set(code);
        ShowMenuUi();
        ui.ShowSettings(AudioListener.volume > 0f, Haptics.Enabled);
    }

    public void OnToggleSound()
    {
        bool on = AudioListener.volume <= 0f;
        AudioListener.volume = on ? 1f : 0f;
        PlayerPrefs.SetInt("sound", on ? 1 : 0);
        sfx.Play(sfx.click);
        ui.ShowSettings(on, Haptics.Enabled);
    }

    public void OnToggleVibration()
    {
        Haptics.Enabled = !Haptics.Enabled;
        PlayerPrefs.SetInt("vibration", Haptics.Enabled ? 1 : 0);
        Haptics.Pulse(40);
        sfx.Play(sfx.click);
        ui.ShowSettings(AudioListener.volume > 0f, Haptics.Enabled);
    }

    public void OnLevels(PlayMode m)
    {
        mode = m;
        sfx.Play(sfx.click);
        ui.ShowLevels(mode, LevelsOpen, n => PlayerPrefs.GetInt(StarsKey(n), 0));
    }

    public void OnSelectLevel(int n)
    {
        sfx.Play(sfx.click);
        score = 0;
        level = Mathf.Clamp(n, 1, UIManager.LevelCount);
        StartLevel();
    }

    public void OnNext()
    {
        sfx.Play(sfx.click);
        level = Mathf.Min(level + 1, UIManager.LevelCount);
        StartLevel();
    }

    public void OnRetry()
    {
        sfx.Play(sfx.click);
        score = levelStartScore;
        StartLevel();
    }

    public void OnMenu()
    {
        sfx.Play(sfx.click);
        StopAllCoroutines();
        shapeActive = false;
        ShowMenu();
    }

    public void OnPause()
    {
        if (state != GameState.Playing) return;
        sfx.Play(sfx.click);
        state = GameState.Paused;
        Time.timeScale = 0f;
        StopBeam();
        ui.ShowPause(true);
    }

    public void OnResume()
    {
        sfx.Play(sfx.click);
        state = GameState.Playing;
        Time.timeScale = BaseTimeScale;
        ui.ShowPause(false);
    }

    void OnApplicationPause(bool paused)
    {
        if (paused) OnPause();
    }

    void StartLevel()
    {
        StopAllCoroutines();
        Time.timeScale = 1f;
        cfg = MakeCfg(level, Craft);
        ApplyGun();
        SetupAbilitiesForLevel();
        lives = 3;
        SetupCharacterForLevel();
        SetupFightersForLevel();
        craftSum = 0f;
        shapesDone = 0;
        shapesTotal = cfg.timed ? 0 : cfg.count;
        timeLeft = cfg.timeLimit;
        timeUp = false;
        fitsCount = 0;
        combo = 0;
        sumIoU = 0;
        levelStartScore = score;
        shapeActive = false;
        piece.SetVisible(false);
        guide.go.SetActive(false);
        bg.SetLevel(level);
        ApplyPlateColors();
        state = GameState.Playing;
        ui.ShowHud();
        ui.SetupDots(shapesTotal);
        ui.SetTimer(cfg.timed ? Loc.T("timer", FormatTime(timeLeft), 0, cfg.target) : "");
        ui.SetInfo("");
        userPower = Mathf.Clamp(PlayerPrefs.GetFloat("beam_power", 1f), cfg.userMin, cfg.userMax);
        RefreshPowerLabel();
        gunFinger = -1;
        energy = 1f;
        tracing = false;
        tutorialOn = !Craft && level == 1 && PlayerPrefs.GetInt("tutorial_done", 0) == 0;
        tutT = 0f;
        shapeTouches.Clear();
        uiTouches.Clear();
        ui.UpdateHud(level, score, lives, combo);
        RefreshLiveGold();
        ui.SetFit(false, 0, 0, 0);
        if (Craft)
            ui.Banner(Loc.T("craft_banner", level) + "\n<size=50>" + Loc.T("craft_sub", cfg.count, Mathf.RoundToInt(100f / cfg.count)) + "</size>");
        else if (cfg.timed)
            ui.Banner(Loc.T("time_attack") + "\n<size=50>" + Loc.T("time_sub", Mathf.RoundToInt(cfg.timeLimit), cfg.target) + "</size>");
        else
            ui.Banner(Loc.T("level_banner", level));
        StartCoroutine(BeginLevel());
    }

    IEnumerator BeginLevel()
    {
        yield return new WaitForSeconds(0.9f);
        NextShape();
    }

    void NewMold(bool instant)
    {
        // the hole is one of the 20 metal objects; the old geometric shapes are only used
        // for the raw material pieces now
        // the next mold is prepared on a worker thread while the current piece falls, so a new
        // piece never waits for the outline maths
        mold = null;
        if (nextMold != null && nextMoldLevel == level && nextMoldCraft == Craft)
        {
            try { mold = nextMold.Result; } catch (System.Exception) { mold = null; }
        }
        if (mold == null) mold = new Mold(MetalShapes.Pick(level, Craft, lastShape));
        lastShape = mold.spec.shape;
        var nextSpec = MetalShapes.Pick(level, Craft, lastShape);
        nextMoldLevel = level; nextMoldCraft = Craft;
        nextMold = System.Threading.Tasks.Task.Run(() => new Mold(nextSpec));
        moldLocal = mold.Outline;
        // holes grow a little level by level (the piece is built around the hole)
        float lo = Mathf.Min(0.78f + 0.012f * (level - 1), 0.95f);
        float hi = Mathf.Min(lo + 0.1f, 1.05f);
        if (Craft) { lo = 0.85f; hi = 1.0f; }
        moldScale = Random.Range(lo, hi);
        moldRot = Random.Range(0f, 360f);
        moldX = Random.Range(-1f, 1f) * Mathf.Max(0f, halfW - 2.1f);
        moldAnim = instant ? 1f : 0f;
        BuildTracePath();
        PreparePlateGeometry();
        RebuildPlate();
        RebuildGuide();
    }

    System.Threading.Tasks.Task<Mold> nextMold;
    int nextMoldLevel;
    bool nextMoldCraft;

    /// <summary>Builds a raw material piece big enough to cover the mold. Early levels use a
    /// slightly enlarged copy of the hole (little to carve); later levels use a generic
    /// block of material (polygon, star, gear...) stretched along long objects, plus extra
    /// parts on some levels, so more carving is needed.</summary>
    List<List<Vector2>> MakePiecePolys(out float half, float extra = 1f)
    {
        var units = new List<List<Vector2>>();
        bool copy = cfg.sameAsMold;
        if (copy)
        {
            float g = 0.22f * cfg.margin * extra / moldScale;
            units.Add(Geo.Transform(mold.Grown(g), Vector2.zero, moldRot, moldScale));
        }
        else
        {
            // main block: the convex hull of the object (always covers it, never oversized)
            // plus a generic lump of material (polygon, star, gear...) for a varied outline
            float g = Random.Range(0.12f, 0.26f) / moldScale;
            var hull = PolyUtil.Hull(mold.Grown(g));
            Vector2 bmin = new Vector2(float.MaxValue, float.MaxValue), bmax = -bmin;
            foreach (var p in moldLocal) { bmin = Vector2.Min(bmin, p); bmax = Vector2.Max(bmax, p); }
            Vector2 bc = (bmin + bmax) * 0.5f, ext = (bmax - bmin) * 0.5f;
            float lump = Mathf.Clamp(Mathf.Min(ext.x, ext.y) * 1.25f + 0.25f, 0.6f, 1.25f) / 0.87f;
            var o = Geo.Transform(ShapeGen.Outline(RandomSpec()), bc + Random.insideUnitCircle * 0.2f, Random.Range(0f, 360f), lump);
            units.Add(Geo.Transform(hull, Vector2.zero, moldRot, moldScale));
            units.Add(Geo.Transform(o, Vector2.zero, moldRot, moldScale));
            // harder levels: spiky outgrowths (stars, gears, jagged bits) stuck around the
            // outline, so the excess gets more complex instead of the level getting longer
            int spikes = Mathf.Clamp((level - 3) / 7, 0, 5);
            for (int i = 0; i < spikes && hull.Count > 2; i++)
            {
                Vector2 at = hull[Random.Range(0, hull.Count)];
                Vector2 outDir = (at - bc).sqrMagnitude > 0.0001f ? (at - bc).normalized : Random.insideUnitCircle.normalized;
                var fam = new[] { ShapeFamily.Star, ShapeFamily.Jagged, ShapeFamily.Gear, ShapeFamily.Cross }[Random.Range(0, 4)];
                int lo = ShapeGen.MinCorners(fam);
                var spec = new ShapeSpec(fam, Random.Range(lo, lo + 3), Random.Range(0, 100000));
                float sz = Random.Range(0.28f, 0.45f) * Mathf.Clamp(Mathf.Max(ext.x, ext.y), 0.6f, 1.2f);
                var sp = Geo.Transform(ShapeGen.Outline(spec), at + outDir * sz * 0.35f, Random.Range(0f, 360f), sz);
                units.Add(Geo.Transform(sp, Vector2.zero, moldRot, moldScale));
            }
            for (int i = 1; i < cfg.parts; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                Vector2 off = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(0.55f, 0.85f) * moldScale;
                units.Add(Geo.Transform(ShapeGen.Outline(RandomSpec()), off, Random.Range(0f, 360f), Random.Range(0.45f, 0.65f) * moldScale));
            }
        }
        // the hull already covers the object; margin and 'extra' only add material
        List<List<Vector2>> polys = copy ? units : ScalePolys(units, cfg.margin * extra);
        half = 0.2f;
        foreach (var poly in polys)
        foreach (var p in poly)
            half = Mathf.Max(half, Mathf.Abs(p.x) + 0.15f, Mathf.Abs(p.y) + 0.15f);
        return polys;
    }

    static List<List<Vector2>> ScalePolys(List<List<Vector2>> units, float k)
    {
        var r = new List<List<Vector2>>();
        foreach (var u in units)
        {
            var q = new List<Vector2>(u.Count);
            foreach (var p in u) q.Add(p * k);
            r.Add(q);
        }
        return r;
    }

    void NextShape()
    {
        jokerPiece = false;
        ResetWorkers();
        botAim = Vector2.zero;
        botHasTarget = false;
        NewMold(false);
        sfx.Play(sfx.click, 0.6f);

        float pal = GradientBackground.ForLevel(level).hue;
        shapeColor = Color.HSVToRGB(Mathf.Repeat(pal + 0.5f + Random.Range(-0.08f, 0.08f), 1f), 0.65f, 1f);
        // time attack: now and then a golden piece worth double points
        golden = cfg.timed && Random.value < 0.18f;
        if (golden) shapeColor = new Color(1f, 0.8f, 0.18f);
        // Every piece must stick out of the hole somewhere, so there is always something to
        // trim: if the excess is too small, rebuild it a bit larger.
        var moldAligned = Geo.Transform(moldLocal, Vector2.zero, moldRot, moldScale);
        float minExcess = MoldArea * (Craft ? 0.12f : level >= 12 ? 0.22f : Mathf.Min(0.1f + 0.012f * (level - 1), 0.35f));
        float extra = 1f;
        for (int attempt = 0; attempt < 6; attempt++)
        {
            var polys = MakePiecePolys(out float h, extra);
            piece.Build(polys, h, shapeColor);
            int over = piece.CountOutside(moldAligned);
            if (over * piece.CellSize * piece.CellSize >= minExcess) break;
            extra *= 1.12f;
        }
        // where every cell lies relative to the hole never changes during the fall
        piece.SetZones(moldAligned, Geo.Transform(mold.Grown(StrictGrow * 0.5f / moldScale), Vector2.zero, moldRot, moldScale),
            Geo.Transform(mold.Grown(StrictGrow / moldScale), Vector2.zero, moldRot, moldScale),
            Geo.Transform(mold.Grown(LooseGrowNow / moldScale), Vector2.zero, moldRot, moldScale));
        float half = piece.half;

        shapeRot = 0f;
        // keep pieces away from the screen edges so the gun can get beside them
        float maxX = Mathf.Max(0f, Mathf.Min(halfW - half - 0.4f, halfW - 1.8f));
        // the piece always falls straight above its hole, so the guide lines drawn on it are
        // exactly the hole's outline; shift the hole if the piece would leave the screen
        if (Mathf.Abs(moldX) > maxX) { moldX = Mathf.Clamp(moldX, -maxX, maxX); RebuildPlate(); }
        float spawnX = moldX;
        shapePos = new Vector3(spawnX, screenTopY + half, PieceZ);
        curSpeed = FallSpeedFor(shapePos.y - moldY);
        shapeActive = true;
        piece.SetVisible(true);
        guide.go.SetActive(true);
        piece.tr.localScale = Vector3.one;
        ApplyShapeTransform();
    }

    float curSpeed = 1f, curFallTime = 10f;
    bool golden;

    float curHardness = 1f, curCarveTime;

    /// <summary>
    /// Balances fall time, beam strength and material hardness for the current piece:
    /// 1. The level sets the fall time (shorter as levels go up).
    /// 2. From the single-finger beam's strength (damage/s and radius) we compute how long it
    ///    needs to remove this piece's excess material at hardness 1.
    /// 3. Hardness is then chosen so that this carve time, times a safety margin that shrinks
    ///    with level, fits in the fall time minus a reaction allowance.
    /// Result: a long fall means tougher material, a short fall means softer material, and the
    /// job always stays doable while getting tighter level by level.
    /// </summary>
    // ------------------------------------------------------------------ craft mode

    public enum PlayMode { Blast, Craft }
    PlayMode mode = PlayMode.Blast;
    bool Craft => mode == PlayMode.Craft;
    float craftSum;               // sum of each piece's result (0..1); level result = sum / count
    bool tracing;
    int traceSeg;
    float traceT, detachTimer;
    List<Vector2> tracePath = new List<Vector2>();   // in mold-local units
    const float CraftTraceSpeed = 1.15f, CraftRadius = 0.16f, CraftDps = 14f;

    /// <summary>The path the craft beam follows: just outside the clean shape's outline.</summary>
    void BuildTracePath()
    {
        tracePath = GrownMold(StrictGrow * 0.5f + CraftRadius * 0.7f);
        // only real corners make the beam 'bounce' (curved parts have many small steps)
        int n = tracePath.Count;
        traceCorner = new bool[n];
        for (int i = 0; i < n; i++)
        {
            Vector2 a = tracePath[(i - 1 + n) % n], b = tracePath[i], c = tracePath[(i + 1) % n];
            traceCorner[i] = Vector2.Angle(b - a, c - b) > 28f;
        }
    }

    bool[] traceCorner = new bool[0];

    Vector2 TraceToWorld(Vector2 p)
    {
        float r = moldRot * Mathf.Deg2Rad, cs = Mathf.Cos(r), sn = Mathf.Sin(r);
        p *= moldScale;
        return new Vector2(moldX + p.x * cs - p.y * sn, shapePos.y + p.x * sn + p.y * cs);
    }

    static float PathLength(List<Vector2> pts, float scale)
    {
        float len = 0f;
        for (int i = 0; i < pts.Count; i++) len += Vector2.Distance(pts[i], pts[(i + 1) % pts.Count]) * scale;
        return len;
    }

    /// <summary>Craft pieces fall slower on later levels (more of them, though); the fall always
    /// leaves time for the beam to go round the outline about one and a half times.</summary>
    float CraftFallSpeed(float distance, float sizeFactor)
    {
        piece.SetHardness(1f);
        // craft falls take one third of the original time; the beam speed is unchanged, so a
        // fall never gets shorter than one full trip of the beam around the outline
        float loop = PathLength(tracePath, moldScale) / CraftTraceSpeed;
        curFallTime = 16f * Mathf.Sqrt(sizeFactor) / 3f * LevelFallFactor;
        curFallTime = Mathf.Max(curFallTime, loop * 1.05f + 0.8f) * CraftSlowdown;
        UpdateCraftInfo();
        return distance / curFallTime;
    }

    const float CraftSlowdown = 1.15f; // Craft pieces fall a bit slower

    void UpdateCraftInfo()
    {
        int done = Mathf.Min(shapesDone, shapesTotal);
        int pct = Mathf.RoundToInt(craftSum / Mathf.Max(1, shapesTotal) * 100f);
        ui.SetInfo(Loc.T("craft_info", Mathf.Min(done + 1, shapesTotal), shapesTotal, pct));
    }

    /// <summary>Craft beam: while the player holds the piece, the beam slowly runs along the
    /// hole's outline, turning at every corner, and cuts only outside the clean shape. Material
    /// that gets separated from the shape drops away, leaving the clean original shape.</summary>
    void CraftBeam(float dt, bool firing, Vector2 touch)
    {
        if (!firing || !shapeActive || tracePath.Count < 3)
        {
            tracing = false;
            StopBeam();
            if (shapeActive) ui.SetHint(Loc.T("craft_hint"));
            return;
        }
        int n = tracePath.Count;
        if (!tracing)
        {
            // start at the corner closest to where the player touched
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                float d = (TraceToWorld(tracePath[i]) - touch).sqrMagnitude;
                if (d < best) { best = d; traceSeg = i; }
            }
            traceT = 0f;
            tracing = true;
            beamReach = 0f;
        }

        if (gun.fx == GunFx.Prism) prismPower = Mathf.Min(2f, prismPower + dt * 0.75f);
        float cp = gun.fx == GunFx.Prism ? CraftPrismPower : userPower;
        float remaining = CraftTraceSpeed * cp * GunSpeed * (rapidT > 0f ? 2f : 1f) * dt;
        int guard = 0;
        while (remaining > 0f && guard++ < 64)
        {
            Vector2 a = TraceToWorld(tracePath[traceSeg]), b = TraceToWorld(tracePath[(traceSeg + 1) % n]);
            float segLen = Mathf.Max(0.0001f, Vector2.Distance(a, b));
            float left = (1f - traceT) * segLen;
            if (remaining < left) { traceT += remaining / segLen; remaining = 0f; }
            else
            {
                remaining -= left;
                traceSeg = (traceSeg + 1) % n;
                traceT = 0f;
                if (traceSeg < traceCorner.Length && traceCorner[traceSeg]) CornerBounce(TraceToWorld(tracePath[traceSeg]), b - a);
            }
        }
        Vector2 pa = TraceToWorld(tracePath[traceSeg]), pb = TraceToWorld(tracePath[(traceSeg + 1) % n]);
        Vector2 p = Vector2.Lerp(pa, pb, traceT);

        power = 1;
        aim = p;
        wasFiring = true;
        sfx.Beam(1);
        ui.SetPower(0);
        ui.SetHint("");

        Vector2 toAim = aim - gunPos;
        if (toAim.sqrMagnitude > 0.05f)
            gunAngle = Mathf.LerpAngle(gunAngle, Mathf.Atan2(toAim.y, toAim.x) * Mathf.Rad2Deg, Mathf.Clamp01(dt * 30f));
        recoil = Mathf.Lerp(recoil, 0.02f, dt * 20f);
        PlaceGun(dt);
        Vector2 tip = GunTip();

        // cut around the trace point, never inside the clean shape; the gun changes the
        // cutting width and strength (and its special trait applies here too)
        List<Vector2> protect = null; // the precomputed zones protect the clean shape
        float cRadius = CraftRadius * Mathf.Clamp(gun.width * upWidth, 0.75f, 1.6f) * Mathf.Sqrt(cp);
        if (gun.fx == GunFx.Vortex) { vortexHold += dt; cRadius *= 1f + 0.5f * Mathf.Min(1f, vortexHold); }
        if (megaT > 0f) cRadius *= 1.5f; // Dev Işın
        float cDps = CraftDps * cp * gun.damage * upDmg * PulseFactor(dt, out bool pulseOn) * (rapidT > 0f ? 2f : 1f);
        bool twin = gun.fx == GunFx.Twin || doubleShot;
        Vector2 p2 = p;
        if (twin)
        {
            // the second barrel cuts on the opposite side of the outline at the same time
            int s2 = (traceSeg + n / 2) % n;
            p2 = Vector2.Lerp(TraceToWorld(tracePath[s2]), TraceToWorld(tracePath[(s2 + 1) % n]), traceT);
        }
        removedCells.Clear();
        Vector2 local = piece.tr.InverseTransformPoint(new Vector3(p.x, p.y, PieceZ));
        bool hit = piece.DamageOutside(local, cRadius, cDps * (twin ? 0.5f : 1f) * dt, removedCells, protect);
        bool hit2 = false;
        if (twin)
        {
            Vector2 local2 = piece.tr.InverseTransformPoint(new Vector3(p2.x, p2.y, PieceZ));
            hit2 = piece.DamageOutside(local2, cRadius, cDps * 0.5f * dt, removedCells, protect);
        }
        if (gun.fx == GunFx.BlackHole) CrumbScore(removedCells.Count);
        for (int i = 0; i < Mathf.Min(removedCells.Count, 3); i++)
        {
            Vector2 wp = piece.tr.TransformPoint(removedCells[Random.Range(0, removedCells.Count)]);
            Vector2 vel = gun.fx == GunFx.BlackHole ? (tip - wp) * 2f : Random.insideUnitCircle * 2f;
            Emit(wp, vel, gun.fx == GunFx.None ? new Color(1f, 0.6f, 0.2f) : Color.Lerp(gun.color, Color.white, 0.3f), Random.Range(0.04f, 0.08f));
        }
        if (hit) GunHitFx(p, (p - tip).normalized, cRadius, cDps, dt, protect);
        detachTimer -= dt;
        if (removedCells.Count > 0 && detachTimer <= 0f)
        {
            detachTimer = 0.15f;
            removedCells.Clear();
            if (piece.RemoveDetached(protect, removedCells) > 0)
            {
                // cut-off chunks drop away
                for (int i = 0; i < Mathf.Min(removedCells.Count, 120); i++)
                {
                    Vector2 wp = piece.tr.TransformPoint(removedCells[Random.Range(0, removedCells.Count)]);
                    Emit(wp, new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(-1f, 1.5f)), Color.Lerp(shapeColor, Color.white, 0.15f), Random.Range(0.1f, 0.22f), 1.4f);
                }
                sfx.Play(sfx.pop, 0.35f);
                Haptics.Pulse(15);
            }
        }

        // beam visuals: a calm cutting beam in the gun's colour (standard gun: green)
        Color beamCol = BeamColor(false);
        float vis = gun.fx == GunFx.Pulsar ? (pulseOn ? 1.3f : 0.4f) : 1f;
        float r0 = 0.15f * Mathf.Clamp(gun.width, 0.75f, 1.5f) * (megaT > 0f ? 1.6f : 1f);
        DrawBeam(beamGlow, beamCore, impact, tip, p, (p - tip).normalized, r0, beamCol, hit, vis);
        if (twin)
        {
            SetBeam2Visible(true);
            DrawBeam(beamGlow2, beamCore2, impact2, tip, p2, (p2 - tip).normalized, r0, beamCol, hit2, vis);
        }
        else SetBeam2Visible(false);
    }

    /// <summary>Kara Delik: every 10 crumbs it swallows are worth 1 point.</summary>
    void CrumbScore(int cells)
    {
        if (cells <= 0) return;
        crumbAcc += cells;
        int pts = Mathf.FloorToInt(crumbAcc / 10f);
        if (pts <= 0) return;
        crumbAcc -= pts * 10f;
        score += pts;
        ui.UpdateHud(level, score, lives, combo);
        RefreshLiveGold();
    }

    /// <summary>The craft beam 'bounces' off each corner of the outline: a small spark burst.</summary>
    void CornerBounce(Vector2 corner, Vector2 incoming)
    {
        Vector2 back = -incoming.normalized;
        for (int i = 0; i < 6; i++)
            Emit(corner, (back + Random.insideUnitCircle * 0.8f) * Random.Range(1.5f, 3f), new Color(0.7f, 1f, 0.8f), 0.05f, 0.35f);
        Haptics.Pulse(6);
    }

    const float BlastSlowdown = 1.7f; // was 1.875: Blast pieces now fall a little faster

    float FallSpeedFor(float distance)
    {
        int over = piece.CountOutsideTarget();
        float cs = piece.CellSize;
        float excess = over * cs * cs;

        // bigger pieces fall clearly slower (time grows with the piece's area)
        float sizeFactor = Mathf.Clamp(Mathf.Pow(piece.SolidArea / 2.4f, 0.8f), 0.8f, 1.9f);
        if (Craft) return CraftFallSpeed(distance, sizeFactor);
        curFallTime = Mathf.Clamp(14f - 0.5f * (level - 1), 6f, 14f) * sizeFactor;
        float react = Mathf.Max(1.2f, 3.2f - 0.15f * (level - 1));
        float slack = Mathf.Max(1.3f, 3.0f - 0.15f * (level - 1));

        float radius = BeamRadiusBase(1);
        float dps = BeamDpsBase(1);
        // time to break one layer of cells at hardness 1 (average falloff ~0.7), and how deep
        // the beam digs per second; the frame rate caps it at roughly one layer per frame
        float layerTime = 1f / (dps * 0.7f);
        float depthSpeed = Mathf.Min(cs / layerTime, cs * 60f);
        float areaRate = 2f * radius * depthSpeed * 0.6f; // the player sweeps, not a perfect line
        float carveTime1 = excess / Mathf.Max(0.01f, areaRate);

        if (cfg.timed)
        {
            // time attack: every piece gets 7–15 s depending on how much there is to carve
            float difficulty = Mathf.Clamp01(carveTime1 * sizeFactor / 6f);
            curFallTime = Mathf.Lerp(7f, 15f, difficulty);
        }
        curFallTime *= LevelFallFactor;
        float available = Mathf.Max(1f, curFallTime - react);
        curHardness = carveTime1 < 0.05f ? 1f : Mathf.Clamp(available / (carveTime1 * slack), 0.35f, 4f);
        // if even the softest material cannot be carved in time, stretch the fall instead
        curCarveTime = carveTime1 * curHardness;
        float need = react + curCarveTime * slack;
        if (need > curFallTime) curFallTime = Mathf.Min(need, (cfg.timed ? 15f : 26f) * LevelFallFactor);
        // all Blast pieces fall 1/3 slower: 1.5x the time (timed levels: 10.5–22.5 s per piece)
        curFallTime *= BlastSlowdown;

        piece.SetHardness(curHardness);
        ui.SetInfo(Loc.T("info", Mathf.RoundToInt(curFallTime),
                   curHardness.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)));
        return distance / curFallTime;
    }

    // the beam is a bit stronger than the material is tuned for, so cutting feels punchy
    const float BeamBoostDps = 1.35f, BeamBoostRadius = 1.12f;
    float BeamRadiusBase(int pw) => (pw == 2 ? 0.34f : 0.24f) * cfg.beamRadius;
    float BeamDpsBase(int pw) => (pw == 2 ? 90f : 60f) * cfg.beamPower;
    // the player's slider: higher = faster but wider (less precise) cutting
    float BeamRadius(int pw) => BeamRadiusBase(1) * BeamBoostRadius * Mathf.Sqrt(EffectivePower) * gun.width * upWidth * (megaT > 0f ? 1.7f : 1f);
    float BeamDps(int pw) => BeamDpsBase(1) * BeamBoostDps * EffectivePower * gun.damage * upDmg;

    float userPower = 1f;

    // equipped gun and the state of its special trait
    GunDef gun = Guns.All[0];
    float tipLen = 1.05f, prismPower = 0.5f, pulseT, lockTimer, crumbAcc;
    bool cryoSlow;
    int bonusGold;
    MeshObj beamGlow2, beamCore2, impact2;
    float Recharge => gun.recharge > 0f ? gun.recharge : 5f;

    /// <summary>Equips the gun chosen for the current mode (separate for Blast and Craft).</summary>
    void ApplyGun()
    {
        gunIndex = Progress.Equipped(Craft);
        gun = Guns.Get(gunIndex);
        BuildGunHead(gun);
        ApplyUpgradesAndSkin();
        prismPower = 0.5f; pulseT = 0f; lockTimer = 0f; crumbAcc = 0f; cryoSlow = false; bonusGold = 0;
        embers.Clear();
        if (!Craft)
        {
            // the gun sets the power range; late levels still add their extra headroom on top
            float levelBonus = Mathf.Max(0f, cfg.userMax - 2f);
            cfg.userMin = gun.pMin;
            cfg.userMax = gun.pMax + levelBonus;
            cfg.overdriveSeconds = gun.odSeconds * (cfg.overdriveSeconds / 3f) + Cosmetics.UpActive(gunIndex, UpgradeKind.Overdrive);
        }
    }

    /// <summary>Tapping the power label steps through 0.5x, 1.0x, 1.5x ... within this level's
    /// limits. 2.0x and above is OVERDRIVE: it only runs while the 3 s energy bar lasts, then
    /// the beam drops back to 1.5x until the bar has recharged.</summary>
    public void OnCyclePower()
    {
        sfx.Play(sfx.click, 0.6f);
        if (gun.fx == GunFx.Prism) return; // Prizma sets its power by itself
        float next = userPower + 0.5f;
        if (next > cfg.userMax + 0.01f) next = cfg.userMin;
        userPower = Mathf.Clamp(Mathf.Round(next * 2f) / 2f, cfg.userMin, cfg.userMax);
        PlayerPrefs.SetFloat("beam_power", userPower);
        RefreshPowerLabel();
    }

    float EffectivePower => gun.fx == GunFx.Prism ? (Craft ? CraftPrismPower : prismPower)
        : power == 2 ? userPower : Mathf.Min(userPower, 1.5f);

    float CraftPrismPower => Mathf.Lerp(0.5f, cfg.userMax * 1.3f, Mathf.InverseLerp(0.5f, 2f, prismPower));

    void RefreshPowerLabel()
    {
        if (gun.fx == GunFx.Prism)
        {
            ui.SetPowerLabel(Craft ? CraftPrismPower : prismPower, wasFiring ? 1 : 0);
            return;
        }
        int st = 0;
        if (lockTimer > 0f) st = 2;
        else if (userPower >= 2f) st = wasFiring && power == 2 ? 1 : energy < 0.05f ? 2 : 0;
        ui.SetPowerLabel(userPower, st);
    }

    void ApplyShapeTransform()
    {
        piece.tr.position = shapePos;
        piece.tr.rotation = Quaternion.Euler(0, 0, shapeRot);
    }

    List<Vector2> MoldInPieceSpace(float pieceY, float grow = 0f)
    {
        var outline = grow > 0f ? mold.Grown(grow / moldScale) : moldLocal;
        var world = Geo.Transform(outline, new Vector2(moldX, moldY), moldRot, moldScale);
        Vector2 o = new Vector2(shapePos.x, pieceY);
        for (int i = 0; i < world.Count; i++) world[i] -= o;
        return Geo.Transform(world, Vector2.zero, -shapeRot, 1f);
    }

    float MoldArea => (mold != null ? mold.Area : ShapeGen.TargetArea) * moldScale * moldScale;

    // ------------------------------------------------------------------ update

    void Update()
    {
        float dt = Time.deltaTime;

        if (state == GameState.Playing)
        {
            HandleControls(dt);
            cryoSlow = false;
            if (lockTimer > 0f) lockTimer = Mathf.Max(0f, lockTimer - dt);
            UpdateWalk();
            HandleGun(dt);
            UpdateEmbers(dt);
            UpdateAbilities();
            UpdateBot(dt);
            UpdateWorkers(dt);
            UpdateFighters(dt);
            UpdateRings(dt);
            UpdateTimer(dt);
            if (shapeActive) Fall(dt);
            if (power != 2 || !wasFiring) energy = Mathf.Min(1f, energy + dt / Recharge);
            if (gun.fx == GunFx.Prism) ui.SetEnergy(1f, false);
            else ui.SetEnergy(energy, wasFiring && power == 2, gun.fx == GunFx.Ember);
            RefreshPowerLabel();
            UpdateTutorial(dt);
        }
        else
        {
            StopBeam();
            walkAmt = 0f; walkVel = Vector2.zero;
            if (state != GameState.Paused) gunWalking = false;
            if (walkMarker != null && walkMarker.go.activeSelf) walkMarker.go.SetActive(false);
            // a 2x time ability never outlives its level
            if (state != GameState.Paused && (warpT > 0f || slowT > 0f)) { warpT = slowT = 0f; Time.timeScale = 1f; }
            if (bot != null && bot.go.activeSelf && state != GameState.Paused) { bot.go.SetActive(false); botBeam.go.SetActive(false); }
            if (state != GameState.Paused) HideEnemyBots();
        }

        // idle: the gun keeps whatever direction the player gave it
        if (!wasFiring) recoil = Mathf.MoveTowards(recoil, 0f, dt);
        PlaceGun(dt);
        // texture every frame, side walls every other frame (the expensive part)
        piece.Refresh((Time.frameCount & 1) == 0 || !shapeActive);

        if (moldAnim < 1f)
        {
            moldAnim = Mathf.Min(1f, moldAnim + dt / 0.35f);
            RebuildPlate();
        }
        plateBounce = Mathf.MoveTowards(plateBounce, 0f, dt * 3f);
        float bounce = Mathf.Sin(plateBounce * Mathf.PI * 3f) * plateBounce * 0.12f;
        plate.tr.position = new Vector3(0, -bounce, 0);

        if (shake > 0)
        {
            shake = Mathf.Max(0, shake - Time.unscaledDeltaTime);
            cam.transform.position = camBase + new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0) * shake * 0.5f;
        }
        else cam.transform.position = camBase;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (state == GameState.Playing) OnPause();
            else if (state == GameState.Paused) OnResume();
        }
    }

    void HandleControls(float dt)
    {
        // pieces fall straight onto their hole; there is no sideways move or rotation any more
        return;
    }

    void HandleControlsOld(float dt)
    {
        if (!shapeActive) return;
        if (ui.rot.held || Input.GetKey(KeyCode.Q)) shapeRot += 120f * dt;
        if (Input.GetKey(KeyCode.E)) shapeRot -= 120f * dt;
        if (ui.moveL.held || Input.GetKey(KeyCode.A)) shapePos.x -= 4f * dt;
        if (ui.moveR.held || Input.GetKey(KeyCode.D)) shapePos.x += 4f * dt;
        shapePos.x = Mathf.Clamp(shapePos.x, -halfW + 0.4f, halfW - 0.4f);
    }

    readonly List<int> ptrIds = new List<int>(8);
    readonly List<Vector2> ptrPos = new List<Vector2>(8);
    readonly List<bool> ptrBegan = new List<bool>(8), ptrEnds = new List<bool>(8);

    void HandleGun(float dt)
    {
        var es = EventSystem.current;
        int fingers = 0;
        Vector2 screenSum = Vector2.zero;
        bool held = false;

        // gather pointers: real touches, or the mouse as finger 1000 in the editor (the lists
        // are kept between frames: no garbage every frame)
        var ids = ptrIds; var poss = ptrPos; var began = ptrBegan; var ends = ptrEnds;
        ids.Clear(); poss.Clear(); began.Clear(); ends.Clear();
        for (int i = 0; i < Input.touchCount; i++)
        {
            var t = Input.GetTouch(i);
            ids.Add(t.fingerId); poss.Add(t.position);
            began.Add(t.phase == TouchPhase.Began);
            ends.Add(t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled);
        }
        bool mouseOverdrive = false;
        if (Input.touchCount == 0 && (Input.GetMouseButton(0) || Input.GetMouseButtonDown(0) || Input.GetMouseButtonUp(0)))
        {
            ids.Add(1000); poss.Add(Input.mousePosition);
            began.Add(Input.GetMouseButtonDown(0)); ends.Add(Input.GetMouseButtonUp(0));
            mouseOverdrive = Input.GetMouseButton(1) || Input.GetKey(KeyCode.LeftShift);
        }

        for (int i = 0; i < ids.Count; i++)
        {
            int id = ids[i];
            Vector2 sp = poss[i];
            if (began[i])
            {
                bool overUi = es != null && (id == 1000 ? es.IsPointerOverGameObject() : es.IsPointerOverGameObject(id));
                if (overUi) uiTouches.Add(id);
                else if (gunFinger < 0 && OnGun(sp))
                {
                    gunFinger = id;
                    gunGrabOffset = gunPos - ScreenToPlane(sp, GunZ);
                    sfx.Play(sfx.click, 0.5f);
                }
                else if (!Craft && FighterAt(sp) >= 0) fighterTouches.Add(id);
                else if (!Craft && WorkerAt(sp) >= 0) workerTouches.Add(id);
                else if (OnPiece(sp)) shapeTouches.Add(id);
            }

            if (ends[i])
            {
                uiTouches.Remove(id);
                shapeTouches.Remove(id);
                fighterTouches.Remove(id);
                workerTouches.Remove(id);
                if (id == gunFinger) gunFinger = -1; // released: the gun stays here
                continue;
            }
            if (uiTouches.Contains(id)) continue;
            if (id == gunFinger) { DragGunTo(sp); held = true; }
            else if (shapeTouches.Contains(id)) { fingers++; screenSum += sp; }
            else if (fighterTouches.Contains(id)) fighterAimScreen = sp;
            else if (workerTouches.Contains(id)) workerAimScreen = sp;
        }
        // a finger on a fighter bot: the gun shoots the bot instead of the piece
        if (!Craft && fighterTouches.Count > 0 && autoFingers == 0)
        {
            int fi = FighterAt(fighterAimScreen);
            if (fi >= 0) { ShootFighter(dt, fi); return; }
        }
        // a finger on a worker bot: zap it off the piece
        if (!Craft && workerTouches.Count > 0 && autoFingers == 0)
        {
            int wi = WorkerAt(workerAimScreen);
            if (wi >= 0) { ShootWorker(dt, wi); return; }
        }
        if (fingers == 1 && mouseOverdrive) fingers = 2;
        gunGrabbed = held || autoFingers > 0;
        ui.SetHint("");

        if (fingers == 0 && autoFingers == 0)
        {
            // idle: the barrel turns quickly to follow the falling piece
            Vector2 look = (shapeActive ? (Vector2)shapePos : new Vector2(moldX, moldY)) - gunPos;
            if (look.sqrMagnitude > 0.01f)
                gunAngle = Mathf.LerpAngle(gunAngle, Mathf.Atan2(look.y, look.x) * Mathf.Rad2Deg, Mathf.Clamp01(dt * 18f));
        }
        if (Craft)
        {
            bool firing = fingers > 0 || autoFingers > 0;
            Vector2 touch = fingers > 0 ? ScreenToPlane(screenSum / fingers, PieceZ) : autoAim;
            CraftBeam(dt, firing, touch);
            return;
        }

        Vector2 target;
        if (autoFingers > 0)
        {
            fingers = autoFingers;
            target = autoAim;
        }
        else if (fingers > 0)
        {
            target = ScreenToPlane(screenSum / fingers, PieceZ);
        }
        else
        {
            StopBeam();
            return;
        }

        // Kor overheated: the gun is locked for a moment
        if (lockTimer > 0f)
        {
            StopBeam();
            ui.SetHint(Loc.T("overheat"));
            return;
        }

        // OVERDRIVE = power set to 2.0x or more; it runs on the gun's energy bar that recharges.
        // Prizma has no overdrive: its power climbs by itself while the beam is held.
        power = gun.HasOverdrive && userPower >= 2f && energy > 0.01f ? 2 : 1;
        if (power == 2)
        {
            energy = Mathf.Max(0f, energy - dt / Mathf.Max(0.5f, cfg.overdriveSeconds));
            if (gun.fx == GunFx.Ember && energy <= 0.01f) { lockTimer = 2f; energy = 0f; }
        }
        if (gun.fx == GunFx.Prism) prismPower = Mathf.Min(2f, prismPower + dt * 0.75f);
        if (!wasFiring) { lastAim = target; aim = target; beamReach = 0f; beamInShape = false; }
        // while the beam is biting into the shape itself it moves slowly (and cuts weaker), so
        // the target outline is hard to ruin by accident
        aim = beamInShape ? Vector2.MoveTowards(aim, target, 2.2f * dt) : target;
        wasFiring = true;
        sfx.Beam(power);
        ui.SetPower(power);

        // the gun turns freely (360°) toward the target point; faster guns follow quicker
        Vector2 toAim = aim - gunPos;
        if (toAim.sqrMagnitude > 0.05f)
            gunAngle = Mathf.LerpAngle(gunAngle, Mathf.Atan2(toAim.y, toAim.x) * Mathf.Rad2Deg,
                Mathf.Clamp01(dt * 25f * GunSpeed * (beamInShape ? 0.35f : 1f)));
        recoil = Mathf.Lerp(recoil, power == 2 ? 0.07f : 0.03f, dt * 20f);
        PlaceGun(dt);
        Vector2 tip = GunTip();
        Vector2 aimShot = aim;
        if (gun.fx == GunFx.Whip)
        {
            // Kamçı: the beam lashes from side to side, sweeping a wider strip
            Vector2 d0 = (aim - tip).sqrMagnitude > 0.0001f ? (aim - tip).normalized : Vector2.up;
            aimShot += new Vector2(-d0.y, d0.x) * Mathf.Sin(Time.time * 7f) * 0.45f;
        }
        Vector2 dir = (aimShot - tip).sqrMagnitude > 0.0001f ? (aimShot - tip).normalized : Vector2.up;

        // The beam shoots out and keeps growing until it reaches the piece, however far it is.
        // It stops at the first edge it meets and only erodes exposed edge cells.
        float radius = BeamRadius(power);
        if (gun.fx == GunFx.Vortex)
        {
            // Girdap: holding on one spot widens the vortex up to +50%
            if ((target - vortexAnchor).magnitude < 0.45f) vortexHold += dt; else { vortexHold = 0f; vortexAnchor = target; }
            radius *= 1f + 0.5f * Mathf.Min(1f, vortexHold);
        }
        if (gun.fx == GunFx.Sonic) radius *= 1f + Mathf.Clamp01(Vector2.Distance(tip, aim) / 6f) * 0.6f; // the wave widens with distance
        float dps = BeamDps(power) * PulseFactor(dt, out bool pulseOn) * (rapidT > 0f ? 2f : 1f);
        beamReach += BeamGrowSpeed * GunSpeed * dt;
        beamInShapeNow = false;
        float maxLen = Mathf.Min(beamReach, Vector2.Distance(tip, aim) + 0.6f);
        Color beamCol = BeamColor(power == 2);
        float widthVis = gun.fx == GunFx.Pulsar ? (pulseOn ? 1.35f : 0.35f) : 1f;

        if (gun.fx == GunFx.Twin || doubleShot)
        {
            // two parallel beams (İkiz: 60% each; the double-shot upgrade: 75% each)
            if (gun.fx != GunFx.Twin) dps *= 1.5f;
            else if (doubleShot) dps *= 1.2f;
            Vector2 perp = new Vector2(-dir.y, dir.x) * Mathf.Max(0.1f, radius * 0.85f);
            bool h1 = CastBeam(tip + perp, dir, maxLen, radius, dps * 0.5f, dt, out Vector2 e1);
            bool h2 = CastBeam(tip - perp, dir, maxLen, radius, dps * 0.5f, dt, out Vector2 e2);
            DrawBeam(beamGlow, beamCore, impact, tip + perp, e1, dir, radius, beamCol, h1, 0.8f);
            SetBeam2Visible(true);
            DrawBeam(beamGlow2, beamCore2, impact2, tip - perp, e2, dir, radius, beamCol, h2, 0.8f);
            BeamHitsWorkers(tip, e1);
        }
        else
        {
            bool hit = CastBeam(tip, dir, maxLen, radius, dps, dt, out Vector2 end);
            SetBeam2Visible(false);
            DrawBeam(beamGlow, beamCore, impact, tip, end, dir, radius, beamCol, hit, widthVis);
            BeamHitsWorkers(tip, end);
            if (hit) GunHitFx(end, dir, radius, dps, dt, null);
        }
        beamInShape = beamInShapeNow;
        lastAim = aim;
    }

    bool beamInShape, beamInShapeNow;

    // ------------------------------------------------------------------ gun traits

    /// <summary>Casts one beam: it stops at the first solid cell and erodes the edge there.</summary>
    bool CastBeam(Vector2 from, Vector2 dir, float maxLen, float radius, float dps, float dt, out Vector2 end)
    {
        end = from + dir * maxLen;
        if (!shapeActive) return false;
        bool hit = false;
        float step = piece.CellSize * 0.35f;
        for (float d = 0f; d <= maxLen; d += step)
        {
            Vector2 p = from + dir * d;
            Vector2 local = piece.tr.InverseTransformPoint(new Vector3(p.x, p.y, PieceZ));
            if (piece.SolidAt(local)) { end = p; hit = true; break; }
        }
        if (!hit) return false;
        removedCells.Clear();
        Vector2 localHit = piece.tr.InverseTransformPoint(new Vector3(end.x, end.y, PieceZ));
        // the beam is biting into the target shape itself: it slows down (see HandleGun)
        if (piece.ZonesReady && piece.ZoneAt(localHit) <= 1) beamInShapeNow = true;
        if (dps > 0f) BlastDamage(localHit, radius, dps * dt, true);
        AfterCut(dir, from);
        return true;
    }

    /// <summary>Blast: the part of the piece that has to stay (the target shape) resists the beam:
    /// very hard on early levels (×0.06), slowly easier up to ×0.22 at level 50, Neşter halves
    /// it again. The excess around it breaks 2.2x as easily as before.</summary>
    float InsideResist => Mathf.Lerp(0.06f, 0.22f, Mathf.Clamp01((level - 1) / 49f)) * (gun != null && gun.fx == GunFx.Scalpel ? 0.5f : 1f);
    const float ExcessEase = 2.2f;

    /// <summary>Damage to the piece in Blast, per cell: easy on the excess, hard on the shape.</summary>
    void BlastDamage(Vector2 local, float r, float amount, bool edgesOnly)
    {
        // Hassas Kesim: while it runs the shape itself takes no damage at all
        piece.Damage(local, r, amount * ExcessEase, removedCells, edgesOnly, precT > 0f ? 0f : InsideResist / ExcessEase);
    }

    /// <summary>Debris, haptics and the Kara Delik crumb score for the cells just removed.</summary>
    void AfterCut(Vector2 dir, Vector2 tip)
    {
        hapticTimer -= Time.deltaTime;
        if (removedCells.Count > 0 && hapticTimer <= 0f) { Haptics.Pulse(power == 2 ? 12 : 7); hapticTimer = 0.12f; }
        if (gun.fx == GunFx.BlackHole) CrumbScore(removedCells.Count);
        int emit = Mathf.Min(removedCells.Count, power == 2 ? 5 : 3);
        for (int i = 0; i < emit; i++)
        {
            Vector2 c = removedCells[Random.Range(0, removedCells.Count)];
            Vector2 wp = piece.tr.TransformPoint(c);
            Vector2 vel;
            Color col;
            if (gun.fx == GunFx.BlackHole)
            {
                // crumbs get sucked back into the barrel
                vel = (tip - wp) * Random.Range(1.6f, 2.4f);
                col = Random.value < 0.5f ? shapeColor : gun.color;
            }
            else
            {
                vel = (-dir + Random.insideUnitCircle * 0.8f).normalized * Random.Range(1.2f, 2.8f);
                col = Random.value < 0.5f ? shapeColor : gun.fx == GunFx.Cryo ? new Color(0.8f, 0.95f, 1f) : new Color(1f, 0.6f, 0.2f);
            }
            Emit(wp, vel, col, Random.Range(0.04f, 0.08f));
        }
    }

    /// <summary>Per-hit traits: Tesla side arcs, Kriyo slow-down, Kor burning edges, sparks.</summary>
    void GunHitFx(Vector2 end, Vector2 dir, float radius, float dps, float dt, List<Vector2> protect)
    {
        Color beamCol = BeamColor(power == 2);
        if (Random.value < (power == 2 ? 0.6f : 0.35f))
            Emit(end, Random.insideUnitCircle * 2f - dir * 1.2f, Color.Lerp(beamCol, Color.white, 0.6f), 0.035f, 0.2f);
        Vector2 localHit = piece.tr.InverseTransformPoint(new Vector3(end.x, end.y, PieceZ));
        switch (gun.fx)
        {
            case GunFx.Cryo:
                cryoSlow = true;
                if (Random.value < 0.4f) Emit(end, Random.insideUnitCircle * 1.2f, new Color(0.85f, 0.97f, 1f), 0.06f, 0.6f);
                break;
            case GunFx.Tesla:
            case GunFx.Storm:
            {
                // extra arcs jump to nearby edges: Tesla 2 × 40%, Fırtına 3 × 35%
                bool storm = gun.fx == GunFx.Storm;
                for (int k = 0; k < (storm ? 3 : 2); k++)
                {
                    Vector2 lp = localHit + Random.insideUnitCircle * 0.6f;
                    if (!piece.NearSolid(lp, 0.12f)) continue;
                    removedCells.Clear();
                    float f = storm ? 0.35f : 0.4f;
                    if (Craft) piece.DamageOutside(lp, radius * 0.8f, dps * f * dt, removedCells, null);
                    else BlastDamage(lp, radius * 0.8f, dps * f * dt, true);
                    Vector2 wp = piece.tr.TransformPoint(lp);
                    for (int s = 0; s < 2; s++)
                        Emit(Vector2.Lerp(end, wp, Random.value) + Random.insideUnitCircle * 0.08f, Random.insideUnitCircle, Color.Lerp(gun.color, Color.white, 0.5f), 0.045f, 0.15f);
                }
                break;
            }
            case GunFx.Ember:
            case GunFx.Toxic:
            {
                // Kor: edges burn 0.5 s more; Toksik: acid keeps eating for 1 s over a wider spot
                bool acid = gun.fx == GunFx.Toxic;
                emberTick -= dt;
                if (emberTick <= 0f && embers.Count < 48)
                {
                    emberTick = 0.06f;
                    embers.Add(new Ember { p = localHit, age = 0f, r = radius * (acid ? 1.05f : 0.8f), dps = dps * (acid ? 0.35f : 0.5f), life = acid ? 1f : 0.5f });
                }
                break;
            }
            case GunFx.Meteor:
                // every 0.4 s a meteor slams in: a wide blast around the hit point
                meteorTimer -= dt;
                if (meteorTimer <= 0f)
                {
                    meteorTimer = 0.4f;
                    removedCells.Clear();
                    if (Craft) piece.DamageOutside(localHit, radius * 2.2f, dps * 0.35f, removedCells, null);
                    else BlastDamage(localHit, radius * 2.2f, dps * 0.35f, true);
                    shake = Mathf.Max(shake, 0.06f);
                    for (int q = 0; q < 14; q++)
                        Emit(end, Random.insideUnitCircle * 4f, Color.Lerp(new Color(1f, 0.3f, 0.05f), new Color(1f, 0.9f, 0.3f), Random.value), Random.Range(0.06f, 0.16f), 0.5f);
                }
                break;
        }
    }

    struct Ember { public Vector2 p; public float age, r, dps, life; }
    float meteorTimer, vortexHold;
    Vector2 vortexAnchor;
    readonly List<Ember> embers = new List<Ember>();
    float emberTick;

    /// <summary>Kor: edges keep burning for 0.5 s after the beam has passed.</summary>
    void UpdateEmbers(float dt)
    {
        if (embers.Count == 0) return;
        if (!shapeActive) { embers.Clear(); return; }
        for (int i = embers.Count - 1; i >= 0; i--)
        {
            var e = embers[i];
            e.age += dt;
            if (e.age > e.life) { embers.RemoveAt(i); continue; }
            embers[i] = e;
            removedCells.Clear();
            if (Craft) piece.DamageOutside(e.p, e.r, e.dps * dt, removedCells, null);
            else BlastDamage(e.p, e.r, e.dps * dt, true);
            if (Random.value < 0.25f)
                Emit(piece.tr.TransformPoint(e.p), Vector2.up * Random.Range(0.5f, 1.5f) + Random.insideUnitCircle * 0.5f,
                    gun.fx == GunFx.Toxic ? Color.Lerp(new Color(0.4f, 1f, 0.1f), new Color(0.8f, 1f, 0.4f), Random.value)
                        : Color.Lerp(new Color(1f, 0.35f, 0.05f), new Color(1f, 0.85f, 0.3f), Random.value), 0.05f, 0.4f);
        }
    }

    /// <summary>Pulsar: the beam fires in 0.08 s pulses every 0.25 s, each about 3x as strong.</summary>
    float PulseFactor(float dt, out bool on)
    {
        on = true;
        if (gun.fx != GunFx.Pulsar) return 1f;
        pulseT += dt;
        on = Mathf.Repeat(pulseT, 0.25f) < 0.08f;
        return on ? 0.25f / 0.08f : 0f;
    }

    Color BeamColor(bool overdrive)
    {
        if (gun.fx == GunFx.None) return Craft ? new Color(0.45f, 1f, 0.6f) : overdrive ? BeamHot : BeamBlue;
        if (gun.fx == GunFx.Prism) return Color.HSVToRGB(Mathf.Repeat(Time.time * 0.9f, 1f), 0.55f, 1f);
        if (gun.fx == GunFx.BlackHole) return overdrive ? new Color(0.85f, 0.4f, 1f) : gun.color;
        return overdrive ? Color.Lerp(gun.color, Color.white, 0.35f) : gun.color;
    }

    void DrawBeam(MeshObj glow, MeshObj core, MeshObj imp, Vector2 tip, Vector2 end, Vector2 dir, float radius, Color beamCol, bool hit, float widthMul)
    {
        imp.go.SetActive(true);
        float len = Mathf.Max(0.01f, (end - tip).magnitude);
        float flick = 1f + Mathf.Sin(Time.time * 50f) * 0.08f + Random.Range(-0.05f, 0.05f);
        const float bz = PieceZ - 0.08f;
        int slot = glow == beamGlow2 ? 1 : 0;
        if (gun.fx == GunFx.None)
        {
            // the standard gun keeps the classic straight beam
            fxBeam[slot].go.SetActive(false);
            glow.go.SetActive(true); core.go.SetActive(true);
            float bAng = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            float coreW = radius * 0.3f * flick * widthMul;
            float glowW = radius * 1.2f * flick * widthMul;
            core.tr.position = new Vector3(tip.x, tip.y, bz - 0.01f);
            core.tr.rotation = Quaternion.Euler(0, 0, bAng);
            core.tr.localScale = new Vector3(coreW, len, 1);
            glow.tr.position = new Vector3(tip.x, tip.y, bz);
            glow.tr.rotation = Quaternion.Euler(0, 0, bAng);
            glow.tr.localScale = new Vector3(glowW, len, 1);
            SetMeshTint(glow, new Color(beamCol.r, beamCol.g, beamCol.b, 0.55f));
            SetMeshTint(core, Color.Lerp(beamCol, Color.white, 0.8f));
        }
        else
        {
            glow.go.SetActive(false); core.go.SetActive(false);
            fxBeam[slot].go.SetActive(true);
            BuildFxBeam(fxBeam[slot], tip, end, dir, len, radius * widthMul, beamCol, slot);
        }
        imp.tr.position = new Vector3(end.x, end.y, bz - 0.02f);
        imp.tr.localScale = Vector3.one * (hit ? radius * 2.2f : 0.08f) * flick * Mathf.Max(0.6f, widthMul);
        SetMeshTint(imp, new Color(beamCol.r, beamCol.g, beamCol.b, hit ? 0.85f : 0.35f));
    }

    // ------------------------------------------------------------------ gun beam effects

    readonly MeshObj[] fxBeam = new MeshObj[2];
    readonly MeshBuilder fxMb = new MeshBuilder();
    readonly List<Vector2> fxPts = new List<Vector2>();
    readonly List<float> fxW = new List<float>();
    readonly List<Color> fxC = new List<Color>();

    /// <summary>Every market gun draws its own beam: a ribbon along the beam whose path,
    /// width and colours depend on the gun, plus particles.</summary>
    void BuildFxBeam(MeshObj m, Vector2 tip, Vector2 end, Vector2 dir, float len, float r, Color col, int slot)
    {
        var mb = fxMb;
        mb.Clear();
        mb.z = 0f;
        Vector2 perp = new Vector2(-dir.y, dir.x);
        float t = Time.time;
        int K = Mathf.Clamp(Mathf.CeilToInt(len / 0.12f), 8, 48);
        Color white = Color.white;
        switch (gun.fx)
        {
            case GunFx.Sniper:
                Ribbon(mb, tip, dir, perp, len, K, s => 0f, s => r * 0.9f, s => new Color(col.r, col.g, col.b, 0.45f));
                Ribbon(mb, tip, dir, perp, len, K, s => 0f, s => r * 0.16f, s => Color.Lerp(col, white, 0.85f));
                if (Random.value < 0.5f) Emit(tip + dir * len * Random.value, dir * 6f, Color.Lerp(col, white, 0.5f), 0.04f, 0.1f);
                if (Random.value < 0.3f) Emit(tip, dir * 2f + Random.insideUnitCircle, Color.Lerp(col, white, 0.6f), 0.09f, 0.08f);
                break;
            case GunFx.Plasma:
                Ribbon(mb, tip, dir, perp, len, K, s => Mathf.Sin(s * 14f - t * 18f) * r * 0.15f,
                    s => r * (1.25f + 0.3f * Mathf.Sin(s * 22f - t * 25f)), s => Color.Lerp(new Color(1f, 0.45f, 0.1f, 0.6f), new Color(1f, 0.85f, 0.2f, 0.6f), s));
                Ribbon(mb, tip, dir, perp, len, K, s => Mathf.Sin(s * 14f - t * 18f) * r * 0.15f, s => r * 0.45f, s => new Color(1f, 0.95f, 0.7f));
                if (Random.value < 0.6f) Emit(tip + dir * len * Random.value + perp * Random.Range(-r, r), dir * 4f, new Color(1f, Random.Range(0.4f, 0.8f), 0.1f), Random.Range(0.07f, 0.14f), 0.25f);
                break;
            case GunFx.Twin:
                Ribbon(mb, tip, dir, perp, len, K, s => 0f, s => r * 0.8f, s => new Color(col.r, col.g, col.b, 0.5f));
                Ribbon(mb, tip, dir, perp, len, K, s => Mathf.Sin(s * 30f + t * 40f) * r * 0.08f, s => r * 0.22f, s => Color.Lerp(col, white, 0.75f));
                if (slot == 1 && Random.value < 0.4f) Emit(tip + dir * len * Random.value, Random.insideUnitCircle * 1.5f, Color.Lerp(col, white, 0.5f), 0.04f, 0.15f);
                break;
            case GunFx.Cryo:
                Ribbon(mb, tip, dir, perp, len, K, s => 0f, s => r * (0.75f + 0.45f * Mathf.Repeat(s * 9f + t * 3f, 1f)), s => new Color(0.6f, 0.9f, 1f, 0.45f));
                Ribbon(mb, tip, dir, perp, len, K, s => 0f, s => r * 0.28f, s => new Color(0.92f, 0.99f, 1f));
                if (Random.value < 0.5f) Emit(tip + dir * len * Random.value + perp * Random.Range(-r, r), Random.insideUnitCircle * 0.6f + Vector2.down * 0.5f, new Color(0.9f, 0.98f, 1f), Random.Range(0.04f, 0.08f), 0.7f);
                break;
            case GunFx.Pulsar:
            {
                float phase = t * 30f;
                Ribbon(mb, tip, dir, perp, len, K * 2, s => 0f, s => r * (0.35f + 1.1f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(s * len * 7f - phase)), 6f)),
                    s => new Color(col.r, col.g, col.b, 0.55f));
                Ribbon(mb, tip, dir, perp, len, K, s => 0f, s => r * 0.15f, s => Color.Lerp(col, white, 0.8f));
                break;
            }
            case GunFx.Tesla:
            {
                // a real zigzag bolt, re-rolled every frame, plus a short side branch
                var rnd = new System.Random(Time.frameCount * 7 + slot);
                int segs = Mathf.Clamp(Mathf.CeilToInt(len / 0.25f), 4, 24);
                var offs = new float[segs + 1];
                for (int i = 1; i < segs; i++) offs[i] = ((float)rnd.NextDouble() - 0.5f) * 0.38f * Mathf.Sin(Mathf.PI * i / segs);
                System.Func<float, float> zig = s =>
                {
                    float f = s * segs; int i0 = Mathf.Min(segs - 1, (int)f);
                    return Mathf.Lerp(offs[i0], offs[i0 + 1], f - i0);
                };
                Ribbon(mb, tip, dir, perp, len, segs * 2, zig, s => r * 0.75f, s => new Color(col.r, col.g, col.b, 0.5f));
                Ribbon(mb, tip, dir, perp, len, segs * 2, zig, s => r * 0.14f, s => Color.Lerp(col, white, 0.85f));
                float bs = 0.3f + (float)rnd.NextDouble() * 0.5f;
                Vector2 b0 = tip + dir * len * bs + perp * zig(bs);
                Vector2 bdir = (dir + perp * ((float)rnd.NextDouble() - 0.5f) * 2f).normalized;
                Ribbon(mb, b0, bdir, new Vector2(-bdir.y, bdir.x), len * 0.25f, 6, s => ((float)rnd.NextDouble() - 0.5f) * 0.15f, s => r * 0.1f * (1f - s), s => Color.Lerp(col, white, 0.6f));
                if (Random.value < 0.5f) Emit(tip + dir * len * Random.value, Random.insideUnitCircle * 0.5f, Color.Lerp(col, white, 0.6f), 0.04f, 0.12f);
                break;
            }
            case GunFx.Ember:
                // a flame cone that widens toward the target
                Ribbon(mb, tip, dir, perp, len, K, s => Mathf.Sin(s * 10f - t * 22f) * r * 0.25f * s,
                    s => r * (0.25f + 1.5f * s) * (0.9f + 0.2f * Mathf.Sin(s * 30f - t * 30f)), s => Color.Lerp(new Color(1f, 0.85f, 0.2f, 0.75f), new Color(1f, 0.25f, 0.05f, 0.35f), s));
                Ribbon(mb, tip, dir, perp, len, K, s => 0f, s => r * (0.12f + 0.4f * s), s => Color.Lerp(new Color(1f, 1f, 0.8f), new Color(1f, 0.6f, 0.15f, 0.8f), s));
                for (int i = 0; i < 2; i++)
                    Emit(tip + dir * len * Random.Range(0.3f, 1f) + perp * Random.Range(-r, r), dir * 2f + Vector2.up * Random.Range(1f, 2.5f),
                        Color.Lerp(new Color(1f, 0.3f, 0.05f), new Color(1f, 0.85f, 0.3f), Random.value), Random.Range(0.06f, 0.13f), 0.45f);
                break;
            case GunFx.Prism:
            {
                // three coloured rays converging on the target, around a white core
                Color[] rgb = { new Color(1f, 0.25f, 0.3f, 0.85f), new Color(0.3f, 1f, 0.4f, 0.85f), new Color(0.3f, 0.5f, 1f, 0.85f) };
                for (int k = 0; k < 3; k++)
                {
                    float o = (k - 1) * r * 0.75f;
                    Color c = rgb[k];
                    Ribbon(mb, tip, dir, perp, len, K, s => o * (1f - s), s => r * 0.22f, s => c);
                }
                Ribbon(mb, tip, dir, perp, len, K, s => 0f, s => r * 0.9f, s => Color.HSVToRGB(Mathf.Repeat(s - t * 0.8f, 1f), 0.5f, 1f) * new Color(1, 1, 1, 0.35f));
                break;
            }
            case GunFx.BlackHole:
                Ribbon(mb, tip, dir, perp, len, K, s => Mathf.Sin(s * 20f + t * 15f) * r * 0.3f, s => r * 1.2f, s => new Color(0.6f, 0.25f, 1f, 0.5f));
                Ribbon(mb, tip, dir, perp, len, K, s => Mathf.Sin(s * 20f + t * 15f) * r * 0.3f, s => r * 0.42f, s => new Color(0.04f, 0f, 0.08f));
                if (Random.value < 0.6f)
                {
                    Vector2 sp = tip + dir * len * Random.Range(0.4f, 1f) + perp * Random.Range(-1f, 1f) * r * 2f;
                    Emit(sp, (tip - sp) * 2.5f + perp * Random.Range(-1f, 1f), new Color(0.75f, 0.45f, 1f), 0.05f, 0.35f);
                }
                break;
            case GunFx.Vortex:
            {
                // a double helix that spins around the beam axis
                float tw = t * 12f, f = len * 5f;
                Ribbon(mb, tip, dir, perp, len, K, s => 0f, s => r * 1.1f, s => new Color(col.r, col.g, col.b, 0.25f));
                Ribbon(mb, tip, dir, perp, len, K * 2, s => Mathf.Sin(s * f - tw) * r * 0.8f, s => r * 0.16f, s => Color.Lerp(col, Color.white, 0.6f));
                Ribbon(mb, tip, dir, perp, len, K * 2, s => Mathf.Sin(s * f - tw + Mathf.PI) * r * 0.8f, s => r * 0.16f, s => new Color(0.75f, 0.5f, 1f));
                if (Random.value < 0.4f) Emit(tip + dir * len * Random.value, perp * Random.Range(-2f, 2f), Color.Lerp(col, white, 0.5f), 0.04f, 0.2f);
                break;
            }
            case GunFx.Meteor:
                Ribbon(mb, tip, dir, perp, len, K, s => Mathf.Sin(s * 9f - t * 16f) * r * 0.12f, s => r * (0.5f + 0.9f * s), s => Color.Lerp(new Color(1f, 0.8f, 0.2f, 0.7f), new Color(1f, 0.25f, 0.05f, 0.45f), s));
                Ribbon(mb, tip, dir, perp, len, K, s => 0f, s => r * 0.22f, s => new Color(1f, 0.95f, 0.7f));
                if (Random.value < 0.5f) Emit(tip + dir * len * Random.Range(0.2f, 1f), dir * 5f + Random.insideUnitCircle, new Color(1f, Random.Range(0.3f, 0.7f), 0.1f), Random.Range(0.08f, 0.18f), 0.3f);
                break;
            case GunFx.Scalpel:
                Ribbon(mb, tip, dir, perp, len, K, s => 0f, s => r * 0.7f, s => new Color(0.6f, 0.9f, 1f, 0.3f));
                Ribbon(mb, tip, dir, perp, len, K, s => 0f, s => r * 0.09f, s => white);
                // a bright scanning dot running up and down the beam
                Emit(tip + dir * len * Mathf.PingPong(t * 2.5f, 1f), Vector2.zero, new Color(0.85f, 1f, 1f), 0.07f, 0.06f);
                break;
            case GunFx.Sonic:
            {
                float ph = t * 18f;
                Ribbon(mb, tip, dir, perp, len, K * 2, s => 0f, s => r * (0.4f + 0.6f * s) * (0.6f + 0.8f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(s * len * 4f - ph)), 3f)),
                    s => new Color(col.r, col.g, col.b, 0.5f));
                Ribbon(mb, tip, dir, perp, len, K, s => 0f, s => r * 0.12f, s => Color.Lerp(col, white, 0.8f));
                break;
            }
            case GunFx.Whip:
                Ribbon(mb, tip, dir, perp, len, K * 2, s => Mathf.Sin(s * 10f - t * 14f) * r * 0.9f * s, s => r * 0.75f, s => new Color(col.r, col.g, col.b, 0.45f));
                Ribbon(mb, tip, dir, perp, len, K * 2, s => Mathf.Sin(s * 10f - t * 14f) * r * 0.9f * s, s => r * 0.2f * (1.2f - s * 0.5f), s => Color.Lerp(col, white, 0.7f));
                if (Random.value < 0.4f) Emit(tip + dir * len, Random.insideUnitCircle * 3f, Color.Lerp(col, white, 0.4f), 0.05f, 0.2f);
                break;
            case GunFx.Quasar:
            {
                float tw = t * 9f, f = len * 3f;
                Ribbon(mb, tip, dir, perp, len, K, s => 0f, s => r * 1.4f, s => new Color(1f, 0.9f, 0.5f, 0.3f));
                Ribbon(mb, tip, dir, perp, len, K * 2, s => Mathf.Sin(s * f - tw) * r * 0.6f, s => r * 0.14f, s => new Color(1f, 0.95f, 0.75f));
                Ribbon(mb, tip, dir, perp, len, K * 2, s => -Mathf.Sin(s * f - tw) * r * 0.6f, s => r * 0.14f, s => new Color(1f, 0.95f, 0.75f));
                Ribbon(mb, tip, dir, perp, len, K, s => 0f, s => r * 0.28f, s => white);
                if (Random.value < 0.5f) Emit(tip + dir * len * Random.value + perp * Random.Range(-r, r), Random.insideUnitCircle * 1.5f, new Color(1f, 0.95f, 0.6f), 0.05f, 0.3f);
                break;
            }
            case GunFx.Toxic:
                Ribbon(mb, tip, dir, perp, len, K, s => Mathf.Sin(s * 16f - t * 10f) * r * 0.2f, s => r * (1f + 0.25f * Mathf.Sin(s * 30f + t * 8f)), s => new Color(0.5f, 1f, 0.15f, 0.45f));
                Ribbon(mb, tip, dir, perp, len, K, s => Mathf.Sin(s * 16f - t * 10f) * r * 0.2f, s => r * 0.3f, s => new Color(0.85f, 1f, 0.6f));
                if (Random.value < 0.5f) Emit(tip + dir * len * Random.value, Vector2.down * Random.Range(1f, 2.5f), new Color(0.55f, 1f, 0.2f), Random.Range(0.05f, 0.1f), 0.6f);
                break;
            case GunFx.Photon:
            {
                // a stream of light bullets
                float ph = t * 14f;
                Ribbon(mb, tip, dir, perp, len, K, s => 0f, s => r * 0.5f, s => new Color(col.r, col.g, col.b, 0.22f));
                Ribbon(mb, tip, dir, perp, len, Mathf.Clamp(Mathf.CeilToInt(len / 0.05f), 16, 160), s => 0f,
                    s => Mathf.Repeat(s * len * 3f - ph, 1f) < 0.35f ? r * 0.38f : r * 0.04f, s => white);
                break;
            }
            case GunFx.Storm:
            {
                // three lightning bolts at once
                for (int b = 0; b < 3; b++)
                {
                    var rnd = new System.Random(Time.frameCount * 13 + b * 101 + slot);
                    int segs = Mathf.Clamp(Mathf.CeilToInt(len / 0.22f), 4, 26);
                    var offs = new float[segs + 1];
                    float spread = (b - 1) * r * 0.9f;
                    for (int i = 1; i < segs; i++) offs[i] = ((float)rnd.NextDouble() - 0.5f) * 0.45f * Mathf.Sin(Mathf.PI * i / segs) + spread * Mathf.Sin(Mathf.PI * i / segs);
                    System.Func<float, float> zig = q => { float fq = q * segs; int i0 = Mathf.Min(segs - 1, (int)fq); return Mathf.Lerp(offs[i0], offs[i0 + 1], fq - i0); };
                    Ribbon(mb, tip, dir, perp, len, segs * 2, zig, q => r * 0.55f, q => new Color(col.r, col.g, col.b, 0.4f));
                    Ribbon(mb, tip, dir, perp, len, segs * 2, zig, q => r * 0.1f, q => Color.Lerp(col, white, 0.85f));
                }
                if (Random.value < 0.4f) Emit(tip + dir * len * Random.value, Random.insideUnitCircle, Color.Lerp(col, white, 0.7f), 0.05f, 0.1f);
                break;
            }
            case GunFx.Galaxy:
                Ribbon(mb, tip, dir, perp, len, K, s => Mathf.Sin(s * 7f - t * 6f) * r * 0.3f, s => r * 1.5f,
                    s => Color.HSVToRGB(Mathf.Repeat(0.75f + 0.25f * Mathf.Sin(s * 6f - t * 3f), 1f), 0.6f, 1f) * new Color(1, 1, 1, 0.35f));
                Ribbon(mb, tip, dir, perp, len, K, s => Mathf.Sin(s * 7f - t * 6f) * r * 0.3f, s => r * 0.32f, s => new Color(1f, 0.92f, 1f));
                for (int q = 0; q < 2; q++)
                    Emit(tip + dir * len * Random.value + perp * Random.Range(-1.5f, 1.5f) * r, Random.insideUnitCircle * 0.4f,
                        Color.HSVToRGB(Random.Range(0.6f, 0.95f), 0.4f, 1f), Random.Range(0.03f, 0.07f), 0.7f);
                break;
            default: // Midas
                Ribbon(mb, tip, dir, perp, len, K, s => 0f, s => r * (1.0f + 0.15f * Mathf.Sin(s * 18f - t * 12f)), s => new Color(1f, 0.78f, 0.2f, 0.5f));
                Ribbon(mb, tip, dir, perp, len, K, s => 0f, s => r * 0.3f, s => new Color(1f, 0.97f, 0.75f));
                if (Random.value < 0.6f) Emit(tip + dir * len * Random.value + perp * Random.Range(-r, r), Random.insideUnitCircle * 0.8f + Vector2.down, new Color(1f, Random.Range(0.75f, 0.95f), 0.25f), Random.Range(0.05f, 0.1f), 0.6f);
                break;
        }
        mb.Apply(m.mesh);
        m.tr.position = new Vector3(0, 0, PieceZ - 0.09f);
    }

    /// <summary>A ribbon along a (possibly wavy) beam: two quads per step, soft edges.</summary>
    static void Ribbon(MeshBuilder mb, Vector2 tip, Vector2 dir, Vector2 perp, float len, int K,
        System.Func<float, float> offset, System.Func<float, float> width, System.Func<float, Color> color)
    {
        Vector2 prevC = Vector2.zero; float prevW = 0; Color prevCol = Color.clear;
        for (int i = 0; i <= K; i++)
        {
            float s = (float)i / K;
            Vector2 c = tip + dir * (len * s) + perp * offset(s);
            float w = Mathf.Max(0.002f, width(s));
            Color col = color(s);
            if (i > 0)
            {
                Color e0 = new Color(prevCol.r, prevCol.g, prevCol.b, 0f), e1 = new Color(col.r, col.g, col.b, 0f);
                mb.Quad3(prevC - perp * prevW, c - perp * w, c, prevC, Vector3.back, e0, e1, col, prevCol);
                mb.Quad3(prevC, c, c + perp * w, prevC + perp * prevW, Vector3.back, prevCol, col, e1, e0);
            }
            prevC = c; prevW = w; prevCol = col;
        }
    }

    /// <summary>A solid band of half-width w (with a thin soft rim) along a line of points,
    /// with round ends.</summary>
    static void PolyRibbon(MeshBuilder mb, List<Vector2> pts, float w, Color col)
    {
        Color edge = new Color(col.r, col.g, col.b, 0f);
        float f = Mathf.Min(w * 0.3f, 0.014f), wi = w - f; // solid core, then the soft rim
        int n = pts.Count;
        Vector2 prevC = pts[0], prevN = Vector2.zero;
        for (int i = 0; i < n; i++)
        {
            Vector2 c = pts[i];
            Vector2 tan = pts[Mathf.Min(n - 1, i + 1)] - pts[Mathf.Max(0, i - 1)];
            if (tan.sqrMagnitude < 1e-10f) tan = pts[n - 1] - pts[0];
            tan.Normalize();
            Vector2 nn = new Vector2(-tan.y, tan.x);
            if (i > 0)
            {
                mb.Quad3(prevC - prevN * wi, c - nn * wi, c + nn * wi, prevC + prevN * wi, Vector3.back, col, col, col, col);
                mb.Quad3(prevC - prevN * w, c - nn * w, c - nn * wi, prevC - prevN * wi, Vector3.back, edge, edge, col, col);
                mb.Quad3(prevC + prevN * wi, c + nn * wi, c + nn * w, prevC + prevN * w, Vector3.back, col, col, edge, edge);
            }
            prevC = c; prevN = nn;
        }
        foreach (var e in new[] { pts[0], pts[n - 1] })
        {
            mb.Circle(e, w, 14, col, edge);
            mb.Circle(e, wi, 14, col, col);
        }
    }

    static void SetMeshTint(MeshObj m, Color c)
    {
        var cols = m.mesh.colors;
        for (int i = 0; i < cols.Length; i++) cols[i] = new Color(c.r, c.g, c.b, c.a * (cols[i].a > 0.01f ? 1f : 0f));
        m.mesh.colors = cols;
    }

    void StopBeam()
    {
        prismPower = 0.5f;
        vortexHold = 0f;
        if (!wasFiring) return;
        wasFiring = false;
        SetBeamVisible(false);
        sfx.Beam(0);
        ui.SetPower(0);
    }

    void Fall(float dt)
    {
        bool fast = ui.drop.held || Input.GetKey(KeyCode.DownArrow);
        // Kriyo: while its beam touches the piece, the piece falls 30% slower
        // Dondurucu: the piece hangs frozen in the air while it runs
        shapePos.y -= curSpeed * (fast ? 5f : cryoSlow ? 0.7f : 1f) * dt;
        bool landed = shapePos.y <= moldY;
        if (landed) shapePos.y = moldY;
        ApplyShapeTransform();

        // guide: the hole's outline projected onto the falling piece
        guide.tr.position = new Vector3(moldX, shapePos.y, PieceZ - 0.05f);
        guide.tr.rotation = Quaternion.Euler(0, 0, moldRot);
        guide.tr.localScale = Vector3.one * moldScale;
        float pulse = Mathf.Max(cfg.guideAlpha, precT > 0f ? 0.95f : 0f) * (0.75f + 0.25f * Mathf.Sin(Time.time * 5f));
        if (guideBase != null)
        {
            if (guideCols == null || guideCols.Length != guideBase.Length) guideCols = new Color[guideBase.Length];
            for (int i = 0; i < guideBase.Length; i++) { var c = guideBase[i]; c.a *= pulse; guideCols[i] = c; }
            guide.mesh.colors = guideCols;
        }

        fitTimer -= dt;
        if (fitTimer <= 0)
        {
            fitTimer = 0.12f;
            liveFit = EvaluateFit(true, out liveState);
        }
        float topScreen = cam.WorldToScreenPoint(new Vector3(0, plateTop, 0)).y;
        ui.SetFit(true, liveFit, (int)liveState, topScreen, Mathf.RoundToInt((1f - TightMult) * 100f));

        if (landed) StartCoroutine(Resolve());
    }

    IEnumerator Resolve()
    {
        shapeActive = false;
        guide.go.SetActive(false);
        ui.SetFit(false, 0, 0, 0);

        var moldPiece = MoldInPieceSpace(moldY);
        // Rule: the piece must fit inside the hole. If it fits, the score is how much of the
        // hole it fills; a thin sliver sticking out costs 20%; more than that scores nothing.
        float fill = EvaluateFit(true, out FitState fitState);
        bool pass = fitState != FitState.Overflow && piece.solid > 0;
        bool tight = fitState == FitState.Tight;
        float iou = pass ? fill : 0f;
        int pct = Mathf.RoundToInt(fill * 100);
        int index = shapesDone;
        shapesDone++;
        sumIoU += iou;
        // craft: every piece is worth an equal share of the level (shares add up to 100%)
        if (Craft) craftSum += pass ? (tight ? fill * TightPenalty : fill) : 0f;
        ui.MarkDot(index, iou, pass);
        Vector3 center = new Vector3(moldX, moldY, 0);

        if (pass)
        {
            combo++;
            fitsCount++;
            int pts = Mathf.RoundToInt(pct * cfg.mult * (1f + 0.2f * Mathf.Min(combo - 1, 5)));
            bool perfect = pct >= 90 && !tight;
            if (perfect) pts += Mathf.RoundToInt(50 * cfg.mult);
            int cutPct = tight ? Mathf.RoundToInt((1f - TightMult) * 100f) : 0;
            if (tight) pts = Mathf.RoundToInt(pts * TightMult);
            if (golden) pts *= 2;
            // gun bonuses: Nişancı +15% on a 90%+ fit, Midas +25% on everything
            if (gun.fx == GunFx.Sniper && pct >= 90) pts = Mathf.RoundToInt(pts * 1.15f);
            if (gun.fx == GunFx.Galaxy) pts = Mathf.RoundToInt(pts * 1.35f);
            if (gun.fx == GunFx.Midas)
            {
                pts = Mathf.RoundToInt(pts * 1.25f);
                if (perfect)
                {
                    bonusGold += 5;
                    for (int i = 0; i < 60; i++)
                        Emit(new Vector2(moldX + Random.Range(-2f, 2f), moldY + Random.Range(2f, 4f)), new Vector2(Random.Range(-1f, 1f), Random.Range(-3f, 0f)),
                            new Color(1f, Random.Range(0.75f, 0.9f), 0.2f), Random.Range(0.08f, 0.16f), 1.6f);
                }
            }
            score += pts;
            sfx.Play(perfect ? sfx.perfect : sfx.pop);
            string word = tight ? Loc.T("tightfit_n", cutPct) : Loc.T(perfect ? "perfect" : pct >= 70 ? "great" : pct >= 40 ? "good" : "fitsw");
            Color wc = tight ? new Color(1f, 0.65f, 0.25f) : perfect ? new Color(1f, 0.9f, 0.3f) : pct >= 72 ? new Color(0.5f, 1f, 0.65f) : Color.white;
            ui.Feedback(word, wc);
            ui.Popup("+" + pts + (golden ? "  " + Loc.T("gold") : "") + (cutPct > 0 ? "  (-" + cutPct + "%)" : "") + "\n" + Loc.T("filled", pct), center + Vector3.up * 2.6f, golden ? new Color(1f, 0.85f, 0.3f) : Color.white);
            Haptics.Pulse(perfect ? 45 : 25);
            if (perfect) { ui.Flash(new Color(1f, 0.95f, 0.7f, 0.55f)); ui.StartCoroutine(SlowMo(0.3f, 0.35f)); }
            else ui.StartCoroutine(SlowMo(0.5f, 0.2f));
            plateBounce = 1f;

            // whatever does not fit through the hole gets blasted off the plate
            removedCells.Clear();
            piece.RemoveOutsideZone(2, removedCells);
            BlastCells(removedCells, 160);
            piece.Refresh();
            StartCoroutine(Burst(perfect ? new Color(1f, 0.9f, 0.4f) : Color.white));
            StartCoroutine(SinkPiece());
        }
        else
        {
            combo = 0;
            if (!Craft) lives--; // craft has no lives: a failed piece just scores 0% of its share
            sfx.Play(sfx.blast);
            shake = 0.35f;
            Haptics.Pulse(160);
            ui.Feedback(Loc.T(piece.solid > 0 ? "overflow_fb" : "empty"), new Color(1f, 0.4f, 0.4f));
            removedCells.Clear();
            piece.RemoveWhere(c => true, removedCells);
            BlastCells(removedCells, 220);
            piece.SetVisible(false);
        }
        ui.UpdateHud(level, score, lives, combo);
        RefreshLiveGold();
        if (Craft) UpdateCraftInfo();

        yield return new WaitForSeconds(0.9f);

        if (lives <= 0)
        {
            state = GameState.GameOver;
            StopBeam();
            SaveBest();
            sfx.Play(sfx.lose);
            var rw = GiveRewards(sumIoU / Mathf.Max(1, shapesDone), false);
            ui.ShowOver(score, best, null, rw);
        }
        else if (cfg.timed ? timeUp : shapesDone >= shapesTotal) CompleteLevel();
        else NextShape();
    }

    float timeLeft;
    bool timeUp;
    int fitsCount;

    static string FormatTime(float t)
    {
        int s = Mathf.Max(0, Mathf.CeilToInt(t));
        return (s / 60) + ":" + (s % 60).ToString("00");
    }

    void UpdateTimer(float dt)
    {
        if (!cfg.timed || timeUp) return;
        timeLeft -= dt;
        ui.SetTimer(Loc.T("timer", FormatTime(timeLeft), fitsCount, cfg.target), timeLeft < 10f);
        if (timeLeft > 0f) return;
        timeUp = true;
        if (shapeActive)
        {
            // time is up while a piece is falling: it simply shatters, no penalty
            shapeActive = false;
            guide.go.SetActive(false);
            ui.SetFit(false, 0, 0, 0);
            removedCells.Clear();
            piece.RemoveWhere(c => true, removedCells);
            BlastCells(removedCells, 160);
            piece.SetVisible(false);
            CompleteLevel();
        }
        // otherwise the running Resolve() finishes the level
    }

    void CompleteLevel()
    {
        if (state != GameState.Playing) return;
        StopAllCoroutines();
        {
            state = GameState.LevelComplete;
            StopBeam();
            float acc = sumIoU / Mathf.Max(1, cfg.timed ? shapesDone : shapesTotal);
            int starCount = cfg.timed
                ? (fitsCount >= cfg.target ? 3 : fitsCount >= Mathf.CeilToInt(cfg.target * 0.6f) ? 2 : 1)
                : (acc >= 0.75f ? 3 : acc >= 0.55f ? 2 : 1);
            if (Craft)
            {
                // craft result = sum of the equal shares of all pieces
                acc = craftSum / Mathf.Max(1, shapesTotal);
                if (acc < 0.5f)
                {
                    state = GameState.GameOver;
                    SaveBest();
                    sfx.Play(sfx.lose);
                    var fr = GiveRewards(acc, false);
                    ui.ShowOver(score, best, Loc.T("craft_fail", Mathf.RoundToInt(acc * 100)), fr);
                    return;
                }
                starCount = acc >= 0.85f ? 3 : acc >= 0.65f ? 2 : 1;
            }
            PlayerPrefs.SetInt(ProgressKey, Mathf.Min(UIManager.LevelCount, Mathf.Max(MaxUnlocked, level + 1)));
            PlayerPrefs.SetInt(StarsKey(level), Mathf.Max(PlayerPrefs.GetInt(StarsKey(level), 0), starCount));
            if (starCount >= 3) PlayerPrefs.SetInt("ach_3star", 1);
            SaveBest();
            sfx.Play(sfx.win);
            for (int i = 0; i < 90; i++)
                Emit(new Vector2(Random.Range(-halfW, halfW), screenTopY + 0.5f), new Vector2(Random.Range(-2f, 2f), Random.Range(-6f, -1f)),
                    Color.HSVToRGB(Random.value, 0.7f, 1f), Random.Range(0.12f, 0.28f), 2f);
            var rw = GiveRewards(cfg.timed && !Craft ? Mathf.Clamp01((float)fitsCount / Mathf.Max(1, cfg.target)) : acc, true);
            ui.ShowComplete(level, score, starCount, Craft ? Loc.T("craft_score", Mathf.RoundToInt(acc * 100)) : Loc.T("accuracy", Mathf.RoundToInt(acc * 100)), rw);
        }
    }

    // ------------------------------------------------------------------ upgrades and gun skins

    Shader texShader;
    float upDmg = 1f, upWidth = 1f, upSpeed = 1f;
    bool doubleShot;
    float GunSpeed => gun.speed * upSpeed;
    Material gunSkinMat; // the gun wearing a skin (LitSkin shader)

    /// <summary>Per-gun upgrades bought in the market (and switched on in the inventory) plus the
    /// 2D skin that covers the whole gun.</summary>
    void ApplyUpgradesAndSkin()
    {
        // upgrades count in Blast only; skins and the pilot's look apply to both modes
        bool blast = !Craft;
        upDmg = blast ? 1f + 0.15f * Cosmetics.UpActive(gunIndex, UpgradeKind.Power) : 1f;
        upWidth = blast ? 1f + 0.1f * Cosmetics.UpActive(gunIndex, UpgradeKind.Width) : 1f;
        upSpeed = blast ? 1f + 0.1f * Cosmetics.UpActive(gunIndex, UpgradeKind.Speed) : 1f;
        doubleShot = blast && Cosmetics.UpActive(gunIndex, UpgradeKind.DoubleShot) > 0;
        int skin = Cosmetics.SkinOn(gunIndex);
        // the skin covers the whole gun (barrel, body and base); without one the gun keeps its
        // own colours
        if (skin >= 0)
        {
            if (gunSkinMat == null) gunSkinMat = new Material(Shader.Find("BlastThePlate/LitSkin"));
            gunSkinMat.mainTexture = GunArt.SkinFullTexture(skin);
        }
        Material m = skin >= 0 ? gunSkinMat : litMat;
        gunHead.mr.sharedMaterial = m;
        gunBase.mr.sharedMaterial = m;
    }

    // ------------------------------------------------------------------ the alien pilot

    MeshObj character, charShadow;
    float charHp, charMaxHp = 200f; // pilot health; a fighter beam takes 25 (twin: 35)

    /// <summary>The pilot's health grows with the fighters it faces. Tuned with the balance
    /// test (-balancetest, every level several runs): an average player who dodges about half
    /// of the shots always gets through a level (worst run ends with 100+ health left), while
    /// standing still under fire loses on the later levels. 200 up to one fighter, then in
    /// step with all the beams a level fires at the pilot: 350 (2 fighters), 450 (twin
    /// beams), 600 (3), 750 (3 shots a visit), 950 (4), 1150 (5).</summary>
    static float CharMaxHpFor(int L)
    {
        int n = FightersFor(L);
        if (n <= 1) return 200f;
        float perShot = L >= 30 ? 35f : 25f;               // twin beams from level 30
        float shotsPerFighter = L >= 35 ? 10.5f : 7.5f;   // 3 shots a visit from level 35
        float incoming = n * shotsPerFighter * perShot;    // every beam of a level, none dodged
        return Mathf.Max(200f, Mathf.Ceil((150f + incoming * 0.52f) / 50f) * 50f);
    }
    float charFlash;
    Vector2 charPos;                 // the helmet's centre (fighters aim here)
    const float CharSize = 2.35f;
    // Kenney's astronaut fills the quad from its feet (bottom edge) up to its helmet top; the
    // helmet is a circle at this height and radius, the figure's middle sits at CharMidY
    // (all in the quad's local units)
    const float CharMidY = -0.12f, CharHelmetY = -0.047f, CharHelmetR = 0.305f;
    // the pilot stands upright at the back of the gun (opposite the barrel), this much room
    // (world units) between the gun base and the nearest part of the pilot
    const float CharGap = 0.24f;
    // the point of the pilot (quad units, chest height) that sits on the gun's axis line
    static readonly Vector2 CharAnchor = new Vector2(0f, -0.17f);
    // where the pilot's fists grip the gun: the back tips of the two side fins (gun units)
    static readonly Vector2 GunGrip = new Vector2(0.52f, -0.07f);

    // which way the pilot faces: front (gun aims down, toward the camera), side (gun aims left
    // or right; the side art faces right and is mirrored for the left) or back (gun aims up)
    int charView = GunArt.ViewBack, charShownKey = -1;
    bool charLeft;
    float charLean, charTurn;
    // the pilot quad is cut in three: the two legs (each one can step) and the body above them
    const float LegCut = -0.383f, LegOverlap = 0.035f;
    readonly Vector3[] charVerts = new Vector3[12];
    readonly Vector2[] charUvs = new Vector2[12];
    readonly Vector2[] legOff = new Vector2[2];
    bool charMirror, charMirrorWant, charUvSet;

    /// <summary>Rebuilds the pilot's three quads: legs moved by legOff, the body raised by
    /// bodyBob; mirror flips the art (the side view facing left).</summary>
    void UpdatePilotMesh(float bodyBob, bool mirror, bool force = false)
    {
        // a leg keeps its top where it joins the body (no seam) and only its foot moves: lifted
        // (the leg shortens like a bent knee) and swung forward or back
        for (int k = 0; k < 2; k++)
        {
            PilotQuad(k, k == 0 ? -0.5f : 0f, -0.5f, k == 0 ? 0f : 0.5f, LegCut + LegOverlap, Vector2.zero, mirror);
            charVerts[k * 4] += (Vector3)legOff[k];
            charVerts[k * 4 + 1] += (Vector3)legOff[k];
        }
        PilotQuad(2, -0.5f, LegCut, 0.5f, 0.5f, new Vector2(0f, bodyBob), mirror);
        var m = character.mesh;
        m.vertices = charVerts;
        if (force || !charUvSet || mirror != charMirror)
        {
            charMirror = mirror; charUvSet = true;
            m.uv = charUvs;
        }
    }

    void PilotQuad(int q, float x0, float y0, float x1, float y1, Vector2 off, bool mirror)
    {
        int b = q * 4;
        charVerts[b] = new Vector3(x0 + off.x, y0 + off.y, 0f);
        charVerts[b + 1] = new Vector3(x1 + off.x, y0 + off.y, 0f);
        charVerts[b + 2] = new Vector3(x1 + off.x, y1 + off.y, 0f);
        charVerts[b + 3] = new Vector3(x0 + off.x, y1 + off.y, 0f);
        float u0 = x0 + 0.5f, u1 = x1 + 0.5f;
        if (mirror) { u0 = 1f - u0; u1 = 1f - u1; }
        charUvs[b] = new Vector2(u0, y0 + 0.5f);
        charUvs[b + 1] = new Vector2(u1, y0 + 0.5f);
        charUvs[b + 2] = new Vector2(u1, y1 + 0.5f);
        charUvs[b + 3] = new Vector2(u0, y1 + 0.5f);
    }

    void SetupCharacterForLevel()
    {
        if (character == null)
        {
            character = new MeshObj("Alien", new Material(texShader), 33);
            var m = character.mesh;
            UpdatePilotMesh(0f, false, true);
            var cols = new Color[12];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
            m.colors = cols;
            // legs first, the body last: a lifted leg slides up behind the body
            var tris = new int[18];
            for (int q = 0; q < 3; q++)
            {
                int b = q * 4;
                tris[q * 6] = b; tris[q * 6 + 1] = b + 2; tris[q * 6 + 2] = b + 1;
                tris[q * 6 + 3] = b; tris[q * 6 + 4] = b + 3; tris[q * 6 + 5] = b + 2;
            }
            m.triangles = tris;
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 2f);
            charShadow = new MeshObj("AlienShadow", mat, 29);
            var mb = new MeshBuilder();
            mb.Circle(Vector2.zero, 0.5f, 20, new Color(0, 0, 0, 0.35f), new Color(0, 0, 0, 0f));
            mb.Apply(charShadow.mesh);
        }
        RefreshPilotArt();
        charMaxHp = Craft ? 200f : CharMaxHpFor(level);
        charHp = charMaxHp;
        charFlash = 0f;
        ui.SetCharHp(charHp, charMaxHp, FightersFor(level) > 0 && !Craft, Cosmetics.CharEquipped);
    }

    /// <summary>Builds the pilot's three views for the equipped skin and outfit up front (so a
    /// turn never stalls a frame) and makes the next frame show the right one.</summary>
    void RefreshPilotArt()
    {
        if (character == null) return;
        int ci = Cosmetics.CharEquipped, oi = Cosmetics.OutfitEquipped;
        for (int v = 0; v < 3; v++) GunArt.AlienTexture(ci, oi, v);
        charShownKey = -1;
    }

    MeshObj charParts, charArms;        // eyes and fists, and the arms (rebuilt every frame)
    readonly MeshBuilder charMb = new MeshBuilder(), charArmsMb = new MeshBuilder();
    readonly Vector2[] handPos = new Vector2[2];
    readonly float[] handSide = new float[2];
    readonly List<Vector2> armPts = new List<Vector2>(32);
    readonly Vector2[] armGw = new Vector2[2], armGl = new Vector2[2];
    float blinkT = 3f, blinkLeft;
    Vector2 lookDir = Vector2.up;

    /// <summary>The view the pilot should face for a gun angle (degrees, 90 = up), with a little
    /// hysteresis around the current one so it never flickers between two.</summary>
    static int PilotViewFor(float a, int cur)
    {
        const float m = 8f;
        float wb = cur == GunArt.ViewBack ? m : 0f, wf = cur == GunArt.ViewFront ? m : 0f;
        if (a > 50f - wb && a < 130f + wb) return GunArt.ViewBack;
        if (a < -50f + wf && a > -130f - wf) return GunArt.ViewFront;
        return GunArt.ViewSide;
    }

    /// <summary>A vector in the pilot quad's units (upright, leaning by lean degrees, scaled)
    /// as it lands on the screen plane: the quad faces the camera, so the tilt squashes y.</summary>
    static Vector2 PilotVec(Vector2 l, float lean, float sx, float sy)
    {
        float c = Mathf.Cos(lean * Mathf.Deg2Rad), s = Mathf.Sin(lean * Mathf.Deg2Rad);
        float x = l.x * sx, y = l.y * sy;
        return new Vector2(x * c - y * s, (x * s + y * c) * TiltCos);
    }

    /// <summary>How far the pilot's silhouette (helmet circle, body, feet) reaches from its
    /// anchor along a world direction.</summary>
    static float PilotReach(Vector2 u, float lean, float sx, float sy)
    {
        float best = 0f;
        for (int i = 0; i < 16; i++)
        {
            float ang = i * Mathf.PI / 8f;
            Vector2 q = new Vector2(Mathf.Cos(ang) * CharHelmetR, CharHelmetY + Mathf.Sin(ang) * CharHelmetR);
            best = Mathf.Max(best, Vector2.Dot(PilotVec(q - CharAnchor, lean, sx, sy), u));
        }
        foreach (var q in BodyPts) best = Mathf.Max(best, Vector2.Dot(PilotVec(q - CharAnchor, lean, sx, sy), u));
        return best;
    }
    static readonly Vector2[] BodyPts = { new Vector2(-0.19f, -0.5f), new Vector2(0.19f, -0.5f), new Vector2(-0.21f, -0.38f), new Vector2(0.21f, -0.38f) };

    /// <summary>The alien pilot: it stands upright at the back of the gun (the gun between it
    /// and the shot), moves around the gun as it turns and turns its head toward the shot: seen
    /// from behind when the gun aims up, from the side when it aims left or right and from the
    /// front when it aims down. Both hands grip the tips of the gun's side fins, the eyes follow
    /// the shot and blink now and then.</summary>
    void PlaceCharacter(float dt)
    {
        if (character == null) return;
        bool show = state == GameState.Playing || state == GameState.Paused;
        character.go.SetActive(show); charShadow.go.SetActive(show);
        if (charParts == null) charParts = new MeshObj("AlienParts", mat, 35);
        if (charArms == null) charArms = new MeshObj("AlienArms", mat, 32); // drawn before the pilot: behind its body
        charParts.go.SetActive(show); charArms.go.SetActive(show);
        bool shieldOn = show && charInvuln > 0f && !Craft;
        if (shieldOn && charShield == null) charShield = SpriteObj("PilotShield", BotArt.Shield, 34);
        if (charShield != null && charShield.go.activeSelf != shieldOn) charShield.go.SetActive(shieldOn);
        if (!show) return;
        float step = Mathf.Max(dt, 0.016f);
        float t = Time.time;
        Vector2 dir = new Vector2(Mathf.Cos(gunAngle * Mathf.Deg2Rad), Mathf.Sin(gunAngle * Mathf.Deg2Rad));
        Vector2 gunSide = new Vector2(dir.y, -dir.x); // the gun's right
        int ci = Cosmetics.CharEquipped, oi = Cosmetics.OutfitEquipped;

        // ---- facing: pick the view for the gun's direction; a quick squash hides the switch
        float a = Mathf.DeltaAngle(0f, gunAngle);
        bool snap = charShownKey < 0;
        int view = PilotViewFor(a, snap ? -1 : charView);
        bool left = view == GunArt.ViewSide ? Mathf.Abs(a) > 90f : charLeft;
        int wantKey = view * 2 + (left ? 1 : 0);
        if (snap) charTurn = 0f;
        else if (wantKey != charShownKey && charTurn <= 0f) charTurn = 1f;
        if (charTurn > 0f) charTurn = Mathf.Max(0f, charTurn - step * 7f);
        if (wantKey != charShownKey && (snap || charTurn <= 0.5f))
        {
            charView = view; charLeft = left; charShownKey = wantKey;
            character.mr.sharedMaterial.mainTexture = GunArt.AlienTexture(ci, oi, view);
            charMirrorWant = view == GunArt.ViewSide && left;
        }
        // a slight lean toward the gun's direction within the view
        float leanTo = charView == GunArt.ViewBack ? (a - 90f) * 0.3f
            : charView == GunArt.ViewFront ? Mathf.DeltaAngle(-90f, a) * 0.3f
            : charLeft ? Mathf.DeltaAngle(180f, a) * 0.22f : a * 0.22f;
        leanTo = Mathf.Clamp(leanTo, -16f, 16f);
        charLean = snap ? leanTo : Mathf.Lerp(charLean, leanTo, Mathf.Clamp01(step * 7f));

        // ---- position: locked to the gun. The pilot's chest sits on the gun's axis line behind
        // the gun, its nearest part CharGap from the gun base, so it circles the gun as the gun
        // turns and follows it (and its recoil) when it moves
        charKnock = Vector2.Lerp(charKnock, Vector2.zero, Mathf.Clamp01(step * 8f));
        Vector2 pivot = (Vector2)gunHead.tr.position + charKnock;
        float baseR = 0.5f * GunScale;
        float breathe = 1f + Mathf.Sin(t * 3f) * 0.02f;
        float sx = CharSize * (2f - breathe) * (1f - 0.3f * Mathf.Sin(charTurn * Mathf.PI)), sy = CharSize * breathe;

        // ---- walking: the legs step in turn (a lifted foot swings forward), the body bobs on
        // every step and the pilot leans into the walk
        float wa = walkAmt, ph = walkPhase;
        float wdir = Mathf.Abs(walkVel.x) > 0.3f ? Mathf.Sign(walkVel.x) : 1f;
        float swingAmp = charView == GunArt.ViewSide ? 0.045f : 0.024f;
        for (int k = 0; k < 2; k++)
        {
            float f = ph + k * Mathf.PI;
            legOff[k] = new Vector2(-Mathf.Cos(f) * swingAmp * wa * wdir, Mathf.Max(0f, Mathf.Sin(f)) * 0.05f * wa);
        }
        float bodyBob = Mathf.Abs(Mathf.Sin(ph)) * 0.022f * wa;
        sy *= 1f + 0.03f * Mathf.Cos(ph * 2f) * wa;
        UpdatePilotMesh(bodyBob, charMirrorWant);
        float dist = baseR + CharGap + PilotReach(dir, charLean, CharSize, CharSize);
        Vector2 p = pivot - dir * dist - PilotVec(CharAnchor, charLean, CharSize, CharSize); // the quad's centre
        float rotZ = charLean + Mathf.Sin(t * 2.3f) * 1.5f + charKnock.x * -20f - Mathf.Clamp(walkVel.x * 1.2f, -9f, 9f) * wa;
        character.tr.position = new Vector3(p.x, p.y, GunZ + 0.6f);
        character.tr.rotation = Quaternion.Euler(Tilt, 0, rotZ);
        character.tr.localScale = new Vector3(sx, sy, 1f);
        charPos = p + PilotVec(new Vector2(0f, CharHelmetY), charLean, CharSize, CharSize);
        Vector2 feet = character.tr.TransformPoint(new Vector3(0f, -0.5f, 0f));
        for (int k = 0; k < 2; k++) charFootW[k] = character.tr.TransformPoint(new Vector3(k == 0 ? -0.09f : 0.09f, -0.47f, 0f));
        charShadow.tr.position = new Vector3(feet.x, feet.y - 0.05f, GunZ + 0.7f);
        charShadow.tr.localScale = new Vector3(1.2f, 0.36f, 1f);
        charFlash = Mathf.Max(0f, charFlash - step);
        character.mr.sharedMaterial.color = charFlash > 0f && Mathf.Repeat(t * 14f, 1f) < 0.5f ? new Color(1f, 0.45f, 0.45f, 0.55f) : Color.white;
        if (shieldOn)
        {
            // Kenney's shield dome over the pilot during the short safety window after a hit;
            // it blinks out in the last moments
            float fadeOut = charInvuln < 0.35f ? (Mathf.Repeat(t * 16f, 1f) < 0.5f ? 0.25f : 0.8f) : 0.8f;
            Vector2 mid = character.tr.TransformPoint(new Vector3(0f, CharMidY, 0f));
            charShield.tr.position = new Vector3(mid.x, mid.y, GunZ + 0.2f);
            charShield.tr.rotation = Quaternion.Euler(Tilt, 0, charLean);
            float pulse = 1f + 0.03f * Mathf.Sin(t * 9f);
            charShield.tr.localScale = new Vector3(CharSize * 0.9f * pulse, CharSize * 0.92f * pulse, 1f);
            BotArt.Tint(charShield.mesh, new Color(0.65f, 0.9f, 1f, fadeOut));
        }

        // the quad's own axes on the screen plane (for local <-> world in 2D)
        Vector2 c0 = character.tr.position;
        Vector2 ax = character.tr.TransformVector(Vector3.right), ay = character.tr.TransformVector(Vector3.up);
        float det = ax.x * ay.y - ax.y * ay.x;

        // ---- arms: short Kenney-style arms with the art's dark outline. Each one comes out
        // from behind the pilot's helmet (or body) on the side of its own grip, a little turned
        // away from the other arm so the two never cross, and reaches straight with a slight bow
        // to the back tip of one of the gun's side fins. The arms mesh is drawn before the pilot
        // (the helmet and body cover where the arms start) and just above the hover deck, so the
        // arms lie over the spinning base but under the gun's housing and fins; the fists are
        // drawn on top of the fins, so the pilot visibly holds the gun
        Color sleeve = GunArt.ArmColor(ci, oi), hand = GunArt.HandColor(ci, oi), outline = GunArt.PilotOutline;
        float armW = 0.03f * CharSize, lineW = 0.016f * CharSize;
        const float partsZ = GunZ + 0.3f; // eyes: in front of the pilot, behind the gun
        const float armsZ = GunZ - 0.2f;  // above the hover deck (top at -0.16), under the fins
        const float fistZ = GunZ - 0.58f; // on top of the housing and fins (fronts at -0.46/-0.51)
        Vector2 gunC = gunHead.tr.position;
        Vector2 C = new Vector2(0f, CharHelmetY + bodyBob);
        Vector2[] gw = armGw, gl = armGl;
        for (int k = 0; k < 2; k++)
        {
            float gs = k == 0 ? -1f : 1f;
            gw[k] = gunC + gunSide * (gs * GunGrip.x * GunScale) + dir * (GunGrip.y * GunScale);
            Vector2 w = gw[k] - c0;
            gl[k] = new Vector2((w.x * ay.y - w.y * ay.x) / det, (ax.x * w.y - ax.y * w.x) / det); // in the quad's units
        }
        var am = charArmsMb;
        am.Clear();
        am.z = 0f;
        for (int pass = 0; pass < 2; pass++) // outlines of both arms first, then the fills over them
        for (int k = 0; k < 2; k++)
        {
            Vector2 G = gl[k], other = gl[1 - k];
            Vector2 d = (G - C).normalized, dOther = (other - C).normalized;
            // turn the start away from the other arm's direction
            float away = (d.x * dOther.y - d.y * dOther.x) >= 0f ? -1f : 1f;
            float ang = Mathf.Atan2(d.y, d.x) + away * 30f * Mathf.Deg2Rad;
            Vector2 S = C + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (CharHelmetR * 0.78f);
            Vector2 along = G - S, side = new Vector2(-along.y, along.x).normalized * away;
            Vector2 mid = (S + G) * 0.5f + side * Mathf.Min(0.05f, along.magnitude * 0.08f);
            armPts.Clear();
            for (int i = 0; i <= 12; i++)
            {
                float q = i / 12f, u = 1f - q;
                Vector2 l = u * u * S + 2f * u * q * mid + q * q * G;
                armPts.Add(c0 + ax * l.x + ay * l.y);
            }
            armPts[armPts.Count - 1] = gw[k];
            if (pass == 0)
            {
                PolyRibbon(am, armPts, armW + lineW, outline);
                handPos[k] = gw[k]; handSide[k] = k == 0 ? -1f : 1f;
            }
            else
                PolyRibbon(am, armPts, armW, k == 0 ? Color.Lerp(sleeve, Color.black, 0.1f) : sleeve);
        }
        am.Apply(charArms.mesh);
        charArms.tr.position = new Vector3(0f, 0f, armsZ);

        var mb = charMb;
        mb.Clear();
        // the fists gripping the fin tips, with a knuckle line across them
        mb.z = fistZ - partsZ;
        for (int k = 0; k < 2; k++)
        {
            float gs = handSide[k];
            float r = armW * 1.5f;
            mb.Circle(handPos[k], r + lineW, 16, outline, outline);
            mb.Circle(handPos[k], r, 16, Color.Lerp(hand, Color.white, 0.12f), hand);
            Vector2 k0 = handPos[k] - gunSide * (gs * r * 0.55f) + dir * (r * 0.2f);
            Ribbon(mb, k0, gunSide * gs, dir, r * 1.1f, 6, q => Mathf.Sin(q * Mathf.PI) * r * 0.18f, q => lineW * 0.32f, q => outline);
        }
        mb.z = 0f;

        // ---- eyes: Kenney's dark round eyes with a soft highlight; they turn toward the shot
        // (or the falling piece) and blink now and then. From the side the face has slid toward
        // where the pilot looks and the far eye is a little smaller; from behind there are none
        Vector2 lookAt = wasFiring ? aim : shapeActive ? (Vector2)shapePos : new Vector2(moldX, moldY);
        blinkT -= step;
        if (blinkT <= 0f) { blinkLeft = 0.13f; blinkT = Random.Range(2.5f, 5f); }
        blinkLeft = Mathf.Max(0f, blinkLeft - step);
        float rWorld = 0.039f * CharSize * (wasFiring ? 0.92f : 1f);
        Vector2 upW = ((Vector2)character.tr.up).normalized;
        Vector2 sideW = new Vector2(upW.y, -upW.x); // the art's +x in the world
        Color eyeCol = GunArt.PilotOutline, shine = new Color(0.4f, 0.4f, 0.45f);
        for (int k = 0; k < 2 && charView != GunArt.ViewBack; k++)
        {
            float ex = k == 0 ? -GunArt.PilotEyeX : GunArt.PilotEyeX;
            float er = rWorld;
            if (charView == GunArt.ViewSide)
            {
                ex += GunArt.PilotSideShift;
                if (k == 0) er *= 0.85f; // the far eye
                if (charLeft) ex = -ex;  // the side art is mirrored for the left
            }
            Vector3 ec = character.tr.TransformPoint(new Vector3(ex, GunArt.PilotEyeY + bodyBob, 0f));
            mb.z = ec.z - 0.02f - partsZ; // on the pilot's face
            if (blinkLeft > 0f)
            {
                // closed: a short curved lid line
                Vector2 e0 = (Vector2)ec - sideW * er * 0.95f;
                Ribbon(mb, e0, sideW, upW, er * 1.9f, 8, q => -Mathf.Sin(q * Mathf.PI) * er * 0.35f, q => er * 0.22f, q => eyeCol);
                continue;
            }
            Vector2 toLook = lookAt - (Vector2)ec;
            Vector2 look = toLook.sqrMagnitude > 0.0001f ? toLook.normalized : Vector2.down;
            lookDir = Vector2.Lerp(lookDir, look, Mathf.Clamp01(step * 14f));
            Vector2 c = (Vector2)ec + lookDir * er * 0.22f;
            mb.Circle(c, er, 18, eyeCol, eyeCol);
            mb.Circle(c + sideW * er * 0.36f + upW * er * 0.22f, er * 0.42f, 12, shine, shine);
        }
        // (no health bar on the pilot itself: its health shows only in the HUD)
        mb.Apply(charParts.mesh);
        charParts.tr.position = new Vector3(0f, 0f, partsZ);
    }

    static Vector2 Hermite(Vector2 p0, Vector2 t0, Vector2 p1, Vector2 t1, float s)
    {
        float s2 = s * s, s3 = s2 * s;
        return (2f * s3 - 3f * s2 + 1f) * p0 + (s3 - 2f * s2 + s) * t0 + (-2f * s3 + 3f * s2) * p1 + (s3 - s2) * t1;
    }

    Vector2 charKnock;

    // ------------------------------------------------------------------ worker bots (Blast)

    // From level 5, little worker robots ride on the falling piece and weld back the excess the
    // player has cut away. Hitting one with the beam knocks it out for a while, and they always
    // jump off shortly before the piece lands, so a last-moment weld never costs a life.
    class Worker { public MeshObj m, shadow; public Vector2 local, target, aimLocal; public float weld, stun, delay, hp, hitFlash, spin; public bool hasTarget, gone; }
    readonly HashSet<int> workerTouches = new HashSet<int>();
    Vector2 workerAimScreen;
    readonly List<Worker> workers = new List<Worker>();
    bool workersLastPiece; // the previous piece had workers (early levels then give a quiet one)
    MeshObj weldBeam;
    readonly MeshBuilder weldMb = new MeshBuilder();

    // Bot numbers keep growing on later Blast levels:
    // workers per visit: 1 at level 5, one more every 5 levels, 10 at level 50
    static int WorkersFor(int L) => L < 5 ? 0 : Mathf.Min(MaxWorkers, 1 + (L - 5) / 5);
    // fighters: 1 from level 16, one more every 8 levels (2 at 24, 3 at 32, 4 at 40, 5 at 48)
    static int FightersFor(int L) => L <= 15 ? 0 : Mathf.Min(MaxFighters, 1 + (L - 16) / 8);
    const int MaxWorkers = 10, MaxFighters = 5;
    static readonly float[] WorkerSpawnX = { -0.6f, 0.6f, -1.2f, 1.2f, 0f, -0.3f, 0.9f, -0.9f, 0.3f, 1.5f };

    Mesh botShadowMesh;

    /// <summary>Soft round shadow under the sprite bots (shared mesh).</summary>
    Mesh BotShadowMesh()
    {
        if (botShadowMesh != null) return botShadowMesh;
        var mb = new MeshBuilder();
        mb.Circle(Vector2.zero, 0.5f, 22, new Color(0f, 0f, 0.05f, 0.32f), new Color(0f, 0f, 0.05f, 0f));
        botShadowMesh = new Mesh { name = "BotShadow" };
        mb.Apply(botShadowMesh);
        return botShadowMesh;
    }

    /// <summary>The bot sprites pick up a little of the level's sky colour, so they sit in every
    /// background instead of looking pasted on.</summary>
    Color BotTint()
    {
        Color sky = bg != null ? bg.Current.top : Color.white;
        Color c = Color.Lerp(Color.white, Color.Lerp(sky, Color.white, 0.35f), 0.22f);
        c.a = 1f;
        return c;
    }

    /// <summary>A sprite bot: a textured quad with its own material.</summary>
    MeshObj SpriteObj(string name, Texture2D tex, int order)
    {
        var o = new MeshObj(name, new Material(texShader), order);
        BotArt.MakeQuad(o.mesh);
        o.mr.sharedMaterial.mainTexture = tex;
        return o;
    }

    void ResetWorkers()
    {
        int n = Craft ? 0 : WorkersFor(level);
        while (workers.Count < n)
        {
            // worker bots: Kenney's yellow UFO with a repair beam
            var w = new Worker { m = SpriteObj("Worker", BotArt.Ufo, 32), shadow = new MeshObj("WorkerShadow", mat, 31) };
            w.shadow.go.GetComponent<MeshFilter>().sharedMesh = BotShadowMesh();
            workers.Add(w);
        }
        // Workers only visit some pieces: rarely at level 5 (about 1 in 5), more often later
        // (3 in 4 at level 50), never two pieces in a row before level 25. On a visit they
        // keep coming one after another, more of them on later levels (WorkersFor, at most 10),
        // the first a while after the piece starts falling (sooner on later levels).
        float k = Mathf.Clamp01((level - 5) / 45f);
        float chance = workersLastPiece && level < 25 ? 0f : Mathf.Lerp(0.2f, 0.75f, k);
        bool visit = n > 0 && Random.value < chance;
        float first = Random.Range(Mathf.Lerp(4.5f, 2.3f, k), Mathf.Lerp(6.5f, 4.2f, k));
        float gap = Mathf.Lerp(2.2f, 1.0f, k);
        for (int i = 0; i < workers.Count; i++)
        {
            var w = workers[i];
            w.m.go.SetActive(false);
            w.shadow.go.SetActive(false);
            w.hasTarget = false; w.stun = 0f; w.weld = 0f; w.hp = 1f; w.hitFlash = 0f;
            w.gone = !visit || i >= n;
            w.delay = first + i * gap + Random.Range(0f, 0.6f);
            // they drop in from above the piece
            w.local = new Vector2(WorkerSpawnX[i % WorkerSpawnX.Length], 2.5f);
        }
        workersLastPiece = visit;
        if (weldBeam != null) weldBeam.go.SetActive(false);
    }

    void UpdateWorkers(float dt)
    {
        int n = Craft ? 0 : WorkersFor(level);
        if (weldBeam == null) weldBeam = new MeshObj("WeldBeam", mat, 31);
        weldMb.Clear();
        bool anyWeld = false;
        float timeLeft = curSpeed > 0.01f ? (shapePos.y - moldY) / curSpeed : 0f;
        for (int i = 0; i < workers.Count; i++)
        {
            var w = workers[i];
            if (i >= n || !shapeActive || jokerPiece || w.gone) { w.m.go.SetActive(false); continue; }
            if (w.delay > 0f) { w.delay -= dt; w.m.go.SetActive(false); continue; }
            w.hitFlash = Mathf.Max(0f, w.hitFlash - dt);
            if (timeLeft < 1.3f)
            {
                // jump off before the piece lands
                w.gone = true;
                Vector2 wp0 = piece.tr.TransformPoint(w.local);
                for (int q = 0; q < 16; q++) Emit(wp0, Random.insideUnitCircle * 2.5f + Vector2.up, new Color(1f, 0.85f, 0.35f), 0.06f, 0.5f);
                w.m.go.SetActive(false);
                continue;
            }
            w.m.go.SetActive(true);
            float k = Mathf.Clamp01((level - 5) / 45f);
            float speed = Mathf.Lerp(1.6f, 2.25f, k);      // a little faster on later levels
            float weldTime = Mathf.Lerp(0.32f, 0.23f, k);  // seconds per welded spot
            if (w.stun > 0f)
            {
                w.stun -= dt;
                w.local += Vector2.down * dt * 0.5f;
                PlaceWorker(w, true);
                if (Random.value < 0.2f) Emit(piece.tr.TransformPoint(w.local) + Vector3.up * 0.3f, Random.insideUnitCircle * 0.6f, new Color(0.7f, 0.9f, 1f), 0.04f, 0.3f);
                continue;
            }
            if (!w.hasTarget || piece.SolidAt(w.target))
                w.hasTarget = piece.FindRestorable(w.local, out w.target);
            if (w.hasTarget)
            {
                // hover a little off the edge and aim the repair beam at the gap
                Vector2 off = (w.target - Vector2.zero).sqrMagnitude > 0.001f ? w.target.normalized * 0.55f : Vector2.up * 0.55f;
                w.aimLocal = w.target;
                w.local = Vector2.MoveTowards(w.local, w.target + off, speed * dt);
                bool close = (w.local - (w.target + off)).magnitude < 0.08f;
                if (close)
                {
                    w.weld += dt;
                    anyWeld = true;
                    // welding flame from the torch to the cell being rebuilt
                    Vector2 a = piece.tr.TransformPoint(w.local + (w.target - w.local).normalized * 0.22f);
                    Vector2 b = piece.tr.TransformPoint(w.target);
                    Vector2 d = b - a; float len = Mathf.Max(0.02f, d.magnitude); d /= len;
                    Ribbon(weldMb, a, d, new Vector2(-d.y, d.x), len, 6, q => 0f, q => 0.09f, q => new Color(1f, 0.7f, 0.2f, 0.4f));
                    Ribbon(weldMb, a, d, new Vector2(-d.y, d.x), len, 6, q => 0f, q => 0.025f + 0.012f * Mathf.Sin(Time.time * 60f), q => new Color(1f, 0.95f, 0.7f));
                    if (Random.value < 0.5f) Emit(b, Random.insideUnitCircle * 1.6f + Vector2.up * 0.5f, new Color(1f, Random.Range(0.6f, 0.95f), 0.3f), 0.035f, 0.25f);
                    if (w.weld >= weldTime)
                    {
                        w.weld = 0f;
                        if (piece.Restore(w.target))
                        {
                            if (balanceRun) balanceRestores++;
                            if (Random.value < 0.35f) sfx.Play(sfx.weld, 0.25f);
                            w.hasTarget = piece.FindRestorable(w.local, out w.target);
                        }
                    }
                }
            }
            PlaceWorker(w, false);
        }
        foreach (var w in workers) if (w.shadow.go.activeSelf != w.m.go.activeSelf) w.shadow.go.SetActive(w.m.go.activeSelf);
        weldBeam.go.SetActive(anyWeld);
        if (anyWeld) { weldMb.Apply(weldBeam.mesh); weldBeam.tr.position = new Vector3(0, 0, PieceZ - 0.3f); }
    }

    void PlaceWorker(Worker w, bool stunned)
    {
        Vector3 wp = piece.tr.TransformPoint(w.local);
        Vector2 jit = w.hitFlash > 0f ? Random.insideUnitCircle * 0.06f : Vector2.zero;
        float bob = Mathf.Sin(Time.time * 5f + w.local.x) * 0.04f;
        w.m.tr.position = new Vector3(wp.x + jit.x, wp.y + jit.y + bob, PieceZ - 0.25f);
        // the saucer turns slowly while it works and spins wildly when knocked out
        w.spin += Time.deltaTime * (stunned ? 720f : 70f);
        w.m.tr.rotation = Quaternion.Euler(0, 0, w.spin);
        float size = level >= 20 ? 0.95f : 0.85f;
        w.m.tr.localScale = new Vector3(size, size, 1f);
        Color tint = BotTint();
        if (stunned) tint = Color.Lerp(tint, new Color(0.6f, 0.75f, 1f), 0.45f);
        if (w.hitFlash > 0f && Mathf.Repeat(Time.time * 18f, 1f) < 0.5f) tint = new Color(1f, 0.55f, 0.45f);
        BotArt.Tint(w.m.mesh, tint);
        w.shadow.tr.position = new Vector3(wp.x + 0.1f, wp.y - 0.14f + bob * 0.3f, PieceZ - 0.2f);
        w.shadow.tr.localScale = new Vector3(size, size * 0.8f, 1f);
    }

    /// <summary>The player's beam knocks out a worker it passes near.</summary>
    void BeamHitsWorkers(Vector2 tip, Vector2 end)
    {
        foreach (var w in workers)
        {
            if (!w.m.go.activeSelf || w.stun > 0f) continue;
            Vector2 wp = piece.tr.TransformPoint(w.local);
            Vector2 ab = end - tip;
            float t = Mathf.Clamp01(Vector2.Dot(wp - tip, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            if ((wp - (tip + ab * t)).magnitude < 0.32f)
            {
                w.stun = 2.5f;
                w.hasTarget = false;
                sfx.Play(sfx.pop, 0.5f);
                Haptics.Pulse(20);
                for (int q = 0; q < 14; q++) Emit(wp, Random.insideUnitCircle * 3f, new Color(1f, 0.8f, 0.2f), 0.06f, 0.4f);
            }
        }
    }

    // ------------------------------------------------------------------ fighter bots (Blast)

    // After level 15, enemy beam guns hover at the sides and shoot beams at the alien pilot. Each
    // shot is announced: a thin red aiming line locks on for a moment, then the beam fires along
    // it. Move the gun (and the pilot with it) off the line to dodge. Three hits and the pilot is
    // down. Stronger fighters on later levels fire thicker, twin beams. Touch a fighter to shoot
    // it down; it comes back a few seconds later.
    class Fighter
    {
        public MeshObj m, beam, shadow, flashA, flashB;
        public Vector2 pos, home, lockFrom, lockDir, lockTarget;
        public float hp, cooldown, respawn, hitFlash, fireT, animT, attackT, dieT, roll;
        public bool alive, locked, twin, leaving;
        public int shotsLeft, dirSign;
        // where each beam starts (the drone's eye, or its two side guns) and where it goes
        public readonly Vector2[] org = new Vector2[2], bdir = new Vector2[2];
        public int Beams => twin ? 2 : 1;
    }
    readonly List<Fighter> fighters = new List<Fighter>();
    readonly HashSet<int> fighterTouches = new HashSet<int>();
    readonly MeshBuilder fighterMb = new MeshBuilder();
    Vector2 fighterAimScreen;
    float charInvuln;
    const float LockTime = 0.75f, FireTime = 0.3f;

    /// <summary>Fighter tier: twin, thicker beams from level 30.</summary>
    bool FighterTwin => level >= 30;

    void SetupFightersForLevel()
    {
        int n = Craft ? 0 : FightersFor(level);
        charInvuln = 0f;
        workersLastPiece = false;
        while (fighters.Count < n)
        {
            // fighter bots: Sova's combat drone (animated), with a red burst on each muzzle
            var nf = new Fighter
            {
                m = SpriteObj("Fighter", BotArt.Drone(false), 32),
                beam = new MeshObj("FighterBeam", mat, 34),
                shadow = new MeshObj("FighterShadow", mat, 30),
                flashA = SpriteObj("FighterFlash", BotArt.BurstRed, 35),
                flashB = SpriteObj("FighterFlash", BotArt.BurstRed, 35),
            };
            nf.shadow.go.GetComponent<MeshFilter>().sharedMesh = BotShadowMesh();
            fighters.Add(nf);
        }
        for (int i = 0; i < fighters.Count; i++)
        {
            var f = fighters[i];
            f.alive = i < n;
            f.twin = FighterTwin;
            // stronger twin-beam fighters wear the red faction colours
            f.m.mr.sharedMaterial.mainTexture = BotArt.Drone(f.twin);
            HideFighter(f);
            // keep each drone (and its sway) on screen and clear of the ability buttons on the right
            float keep = FighterW(f) * 0.5f + 0.15f + 0.45f;
            float leftX = ScreenToPlane(new Vector2(0f, Screen.height * 0.6f), GunZ).x + keep;
            float rightX = ScreenToPlane(new Vector2(Screen.width * 0.84f, Screen.height * 0.6f), GunZ).x - keep;
            // up to 5 drones, each on its own spot: under the HUD, clear of the ability buttons
            // on the right (drones on that side stay above them) and never on top of each other
            var sl = FighterSlots[i % FighterSlots.Length];
            float hx = sl.x < 0f ? Mathf.Min(leftX, -1.2f) + sl.y : Mathf.Max(rightX, 1.2f) - sl.y;
            f.home = new Vector2(hx, Mathf.Lerp(plateTop + 2.2f, screenTopY - 1.2f, sl.z));
            f.pos = f.home + Vector2.up * 4f;   // they fly in from above
            f.hp = 1f; f.cooldown = 3f; f.hitFlash = 0f; f.locked = false; f.fireT = 0f; f.leaving = false;
            f.dieT = 0f; f.attackT = 0f; f.animT = Random.value; f.dirSign = 0; f.roll = 0f;
            // fighters arrive one at a time, a while after the level starts
            f.alive = false;
            // the first visit comes later on early fighter levels, sooner later on
            float kv = Mathf.Clamp01((level - 16) / 34f);
            f.respawn = Mathf.Lerp(12f, 6f, kv) + i * Mathf.Lerp(16f, 9f, kv) * (n >= 3 ? 0.8f : 1f) + Random.Range(0f, 3f);
        }
        int hintLevel = WorkersFor(level) > 0 && PlayerPrefs.GetInt("hint_workers", 0) == 0 ? 1 : n > 0 && PlayerPrefs.GetInt("hint_fighters", 0) == 0 ? 2 : 0;
        if (!Craft && hintLevel > 0) StartCoroutine(BotHint(hintLevel == 2));
    }

    // home spots of the drones: side (-1 left, 1 right), distance in from that side, height
    // (0 just above the plate .. 1 just under the HUD)
    static readonly Vector3[] FighterSlots =
    {
        new Vector3(-1f, 0f, 0.56f), new Vector3(1f, 0f, 0.76f), new Vector3(-1f, 0.1f, 0.83f),
        new Vector3(-1f, 0.15f, 0.31f), new Vector3(1f, 1.9f, 0.66f),
    };

    /// <summary>On-screen width of a fighter drone (twin-beam ones are bigger).</summary>
    static float FighterW(Fighter f) => f.twin ? 1.9f : 1.6f;
    static readonly float TiltCos = Mathf.Cos(Tilt * Mathf.Deg2Rad);

    void HideFighter(Fighter f)
    {
        if (f.m.go.activeSelf) f.m.go.SetActive(false);
        if (f.beam.go.activeSelf) f.beam.go.SetActive(false);
        if (f.shadow.go.activeSelf) f.shadow.go.SetActive(false);
        if (f.flashA.go.activeSelf) f.flashA.go.SetActive(false);
        if (f.flashB.go.activeSelf) f.flashB.go.SetActive(false);
    }

    /// <summary>Angle from straight down to the target, + = to the right of the drone.</summary>
    static float FacingOff(Fighter f, Vector2 target)
    {
        Vector2 d = target - f.pos;
        return Mathf.DeltaAngle(-90f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
    }

    /// <summary>Which way the drone faces: -1 down-left, 0 down, 1 down-right, with a little
    /// hysteresis so it never flickers between two frames.</summary>
    static int DirSignTo(Fighter f, Vector2 target)
    {
        float off = FacingOff(f, target);
        const float enter = 13f, exit = 7f;
        if (f.dirSign == 0) return off > enter ? 1 : off < -enter ? -1 : 0;
        if (f.dirSign == 1) return off >= exit ? 1 : off < -enter ? -1 : 0;
        return off <= -exit ? -1 : off > enter ? 1 : 0;
    }

    static Vector2 Rot(Vector2 v, float deg)
    {
        float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), sn = Mathf.Sin(r);
        return new Vector2(v.x * c - v.y * sn, v.x * sn + v.y * c);
    }

    // the turned (SE/SW) drone frame looks about this far off straight down
    const float DroneTurnDeg = 26f;

    /// <summary>The drone also leans (rolls) the rest of the way so its eye and guns point right
    /// at the pilot, not just roughly that way.</summary>
    static float RollTo(Fighter f, Vector2 target)
    {
        float rest = FacingOff(f, target) - f.dirSign * DroneTurnDeg;
        return Mathf.Clamp(rest, -24f, 24f);
    }

    /// <summary>Faces the pilot: picks the frame and eases the lean toward it.</summary>
    void FaceTarget(Fighter f, Vector2 target, float dt)
    {
        f.dirSign = DirSignTo(f, target);
        f.roll = Mathf.LerpAngle(f.roll, RollTo(f, target), Mathf.Clamp01(dt * 10f));
    }

    /// <summary>Beam origins on the sprite (eye, or both side guns) aimed at the locked target.</summary>
    void ComputeMuzzles(Fighter f)
    {
        float w = FighterW(f), h = w * BotArt.DroneAspect * TiltCos;
        for (int i = 0; i < f.Beams; i++)
        {
            Vector2 l = BotArt.Muzzle(f.dirSign, f.twin ? 1 + i : 0);
            // the sprite leans by f.roll (in its own plane, before the tilt)
            Vector2 q = Rot(new Vector2(l.x * w, l.y * w * BotArt.DroneAspect), f.roll);
            f.org[i] = f.pos + new Vector2(q.x, q.y * TiltCos);
            Vector2 d = f.lockTarget - f.org[i];
            f.bdir[i] = d.sqrMagnitude > 0.0001f ? d.normalized : Vector2.down;
        }
        Vector2 mid = f.Beams == 2 ? (f.org[0] + f.org[1]) * 0.5f : f.org[0];
        f.lockDir = (f.lockTarget - mid).sqrMagnitude > 0.0001f ? (f.lockTarget - mid).normalized : Vector2.down;
    }

    /// <summary>The first time a bot type shows up, a short banner explains how to deal with it.</summary>
    IEnumerator BotHint(bool fightersHint)
    {
        yield return new WaitForSeconds(1.3f);
        PlayerPrefs.SetInt(fightersHint ? "hint_fighters" : "hint_workers", 1);
        ui.Banner(Loc.T(fightersHint ? "hint_fighters" : "hint_workers") + "\n<size=44>" + Loc.T(fightersHint ? "hint_fighters_sub" : "hint_workers_sub") + "</size>");
    }

    void UpdateFighters(float dt)
    {
        int n = Craft ? 0 : FightersFor(level);
        float k = Mathf.Clamp01((level - 16) / 34f);
        charInvuln = Mathf.Max(0f, charInvuln - dt);
        for (int i = 0; i < fighters.Count; i++)
        {
            var f = fighters[i];
            if (i >= n) { HideFighter(f); continue; }
            if (!f.alive)
            {
                if (f.dieT > 0f)
                {
                    // shot down: the drone breaks apart and drops while the explosion plays
                    f.dieT -= dt;
                    f.pos += Vector2.down * 1.4f * dt;
                    if (f.beam.go.activeSelf) f.beam.go.SetActive(false);
                    f.flashA.go.SetActive(false); f.flashB.go.SetActive(false);
                    Color c = BotTint(); c.a = Mathf.Clamp01(f.dieT / 0.25f);
                    DrawFighterSprite(f, BotArt.Anim.Death, BotArt.Duration(BotArt.Anim.Death) - f.dieT, false, c);
                }
                else HideFighter(f);
                f.respawn -= dt;
                if (f.respawn <= 0f && f.dieT <= 0f && state == GameState.Playing)
                {
                    // a new visit: fly in, fire 2 (later 3) times, then leave
                    f.alive = true; f.leaving = false; f.hp = 1f; f.pos = f.home + Vector2.up * 4f; f.cooldown = 2.8f; f.locked = false; f.fireT = 0f;
                    f.attackT = 0f; f.dirSign = DirSignTo(f, charPos); f.roll = RollTo(f, charPos);
                    f.shotsLeft = level >= 35 ? 3 : 2;
                }
                continue;
            }
            f.hitFlash = Mathf.Max(0f, f.hitFlash - dt);
            f.attackT = Mathf.Max(0f, f.attackT - dt);
            f.animT += dt;
            if (f.leaving)
            {
                f.pos += Vector2.up * 4f * dt;
                DrawFighter(f, 0f);
                if (f.pos.y > screenTopY + 3f)
                {
                    f.alive = false;
                    HideFighter(f);
                    f.respawn = Mathf.Lerp(26f, 11f, k) + Random.Range(0f, 5f); // long, varied gaps between visits, shorter on later levels
                }
                continue;
            }
            Vector2 hover = f.home + new Vector2(Mathf.Sin(Time.time * 0.7f + i) * 0.45f, Mathf.Sin(Time.time * 1.1f + i * 2f) * 0.4f);
            if (!f.locked && f.fireT <= 0f) f.pos = Vector2.Lerp(f.pos, hover, Mathf.Clamp01(dt * 1.5f));
            f.cooldown -= dt;

            // 1) lock on: the drone freezes, its guns start to glow and a thin red line shows
            //    where the beam will go
            if (!f.locked && f.fireT <= 0f && f.cooldown <= LockTime && f.shotsLeft > 0 && state == GameState.Playing)
            {
                f.locked = true;
                f.lockFrom = f.pos;
                f.lockTarget = charPos;
                f.dirSign = DirSignTo(f, charPos);
                f.roll = RollTo(f, charPos);
                ComputeMuzzles(f);
                sfx.Play(sfx.click, 0.35f);
            }
            // 2) fire along the locked line(s)
            if (f.locked && f.cooldown <= 0f)
            {
                f.locked = false;
                f.fireT = FireTime;
                f.attackT = BotArt.Duration(BotArt.Anim.Attack);
                f.shotsLeft--;
                if (balanceRun) balanceShots++;
                f.cooldown = Mathf.Lerp(5f, 4f, k) + Random.Range(0f, 1.2f); // spaced shots, never a storm
                sfx.Play(sfx.zap, 0.6f);
                shake = Mathf.Max(shake, 0.05f);
            }
            float width = (f.twin ? 0.16f : 0.12f) * Mathf.Lerp(1f, 1.3f, k);
            DrawFighter(f, width);
            if (f.shotsLeft <= 0 && f.fireT <= 0f && !f.locked && f.cooldown < 3.5f) f.leaving = true;
            if (f.fireT > 0f)
            {
                f.fireT -= dt;
                if (charInvuln <= 0f && OnFighterBeam(f, charPos, width + 0.42f)) CharacterHit(f.lockDir, f.twin ? 35f : 25f);
            }
        }
    }

    float BeamLen(Fighter f) => (halfW + Mathf.Abs(screenTopY) + 12f);

    bool OnFighterBeam(Fighter f, Vector2 p, float hitWidth)
    {
        for (int i = 0; i < f.Beams; i++)
        {
            Vector2 a = f.org[i], d = f.bdir[i], perp = new Vector2(-d.y, d.x);
            if (Vector2.Dot(p - a, d) < 0f) continue;
            if (Mathf.Abs(Vector2.Dot(p - a, perp)) < hitWidth) return true;
        }
        return false;
    }

    /// <summary>The drone sprite: one frame of its animation, facing the pilot, with a soft
    /// shadow below.</summary>
    void DrawFighterSprite(Fighter f, BotArt.Anim anim, float t, bool loop, Color tint)
    {
        float w = FighterW(f);
        bool still = f.locked || f.fireT > 0f || !f.alive;
        float bob = still ? 0f : Mathf.Sin(Time.time * 2.2f + f.home.x) * 0.05f;
        float jx = f.hitFlash > 0f ? Random.Range(-0.05f, 0.05f) : 0f;
        if (!f.m.go.activeSelf) f.m.go.SetActive(true);
        f.m.tr.position = new Vector3(f.pos.x + jx, f.pos.y + bob, GunZ + 0.05f);
        f.m.tr.rotation = Quaternion.Euler(Tilt, 0, 0) * Quaternion.Euler(0, 0, f.roll);
        f.m.tr.localScale = new Vector3(w, w * BotArt.DroneAspect, 1f);
        BotArt.SetDroneFrame(f.m.mesh, anim, f.dirSign, BotArt.Frame(anim, t, loop), tint);
        if (!f.shadow.go.activeSelf) f.shadow.go.SetActive(true);
        float sh = f.alive ? 1f : tint.a;
        f.shadow.tr.position = new Vector3(f.pos.x + 0.15f, f.pos.y - w * 0.55f, GunZ + 0.1f);
        f.shadow.tr.localScale = new Vector3(w * 0.7f * sh, w * 0.2f * sh, 1f);
    }

    void DrawFighter(Fighter f, float width)
    {
        bool hurt = f.hitFlash > 0f;
        // always turned toward the pilot, also while flying in and leaving; frozen on the
        // locked line while it aims and fires
        if (!f.locked && f.fireT <= 0f) FaceTarget(f, charPos, Time.deltaTime);
        var anim = hurt ? BotArt.Anim.Hurt : f.attackT > 0f ? BotArt.Anim.Attack : BotArt.Anim.Idle;
        float at = anim == BotArt.Anim.Attack ? BotArt.Duration(BotArt.Anim.Attack) - f.attackT : f.animT;
        Color tint = BotTint();
        if (hurt && Mathf.Repeat(Time.time * 18f, 1f) < 0.5f) tint = Color.Lerp(tint, new Color(1f, 0.5f, 0.45f), 0.6f);
        else if (f.locked) tint = Color.Lerp(tint, new Color(1f, 0.75f, 0.75f), 0.25f + 0.25f * Mathf.Sin(Time.time * 30f));
        DrawFighterSprite(f, anim, at, anim != BotArt.Anim.Attack, tint);

        bool damaged = f.hp < 0.999f;
        bool armed = f.locked || f.fireT > 0f;
        bool show = armed || damaged;
        f.beam.go.SetActive(show);
        if (damaged && Random.value < (1f - f.hp) * 0.4f)
            Emit(f.pos + Random.insideUnitCircle * 0.25f, Vector2.up * Random.Range(0.4f, 1f), new Color(0.25f, 0.25f, 0.3f, 0.8f), Random.Range(0.08f, 0.16f), 0.7f);

        // muzzle bursts: they charge up while the drone aims and flare while it fires
        float urgency = f.locked ? 1f - Mathf.Clamp01(f.cooldown / LockTime) : 1f;
        for (int i = 0; i < 2; i++)
        {
            var fl = i == 0 ? f.flashA : f.flashB;
            bool on = armed && i < f.Beams;
            if (fl.go.activeSelf != on) fl.go.SetActive(on);
            if (!on) continue;
            float s = f.locked ? Mathf.Lerp(0.18f, 0.45f, urgency) * (1f + 0.15f * Mathf.Sin(Time.time * 40f)) : Random.Range(0.55f, 0.75f) * (f.twin ? 1.1f : 1f);
            fl.tr.position = new Vector3(f.org[i].x, f.org[i].y, GunZ - 0.55f);
            fl.tr.rotation = Quaternion.Euler(0, 0, f.locked ? Time.time * 220f : Random.Range(0f, 90f));
            fl.tr.localScale = new Vector3(s, s, 1f);
            BotArt.Tint(fl.mesh, new Color(1f, 1f, 1f, f.locked ? 0.5f + 0.5f * urgency : Mathf.Clamp01(f.fireT / FireTime * 1.3f)));
        }
        if (!show) return;
        var mb = fighterMb;
        mb.Clear();
        if (damaged) HpBar(mb, f.pos + new Vector2(0, FighterW(f) * 0.5f), 0.9f, f.hp, -0.6f);
        float len = BeamLen(f);
        if (armed)
            for (int i = 0; i < f.Beams; i++)
            {
                Vector2 a = f.org[i], dir = f.bdir[i], perp = new Vector2(-dir.y, dir.x);
                if (f.locked)
                {
                    // aiming line: thin, dashed, getting brighter as the shot comes
                    Ribbon(mb, a, dir, perp, len, Mathf.CeilToInt(len / 0.18f), q => 0f,
                        q => Mathf.Repeat(q * len * 3f - Time.time * 8f, 1f) < 0.55f ? 0.025f : 0.004f, q => new Color(1f, 0.25f, 0.3f, 0.35f + 0.5f * urgency));
                }
                else
                {
                    float fade = Mathf.Clamp01(f.fireT / FireTime);
                    Ribbon(mb, a, dir, perp, len, 24, q => 0f, q => width * 2.2f, q => new Color(1f, 0.2f, 0.35f, 0.45f * fade));
                    Ribbon(mb, a, dir, perp, len, 24, q => 0f, q => width * 0.55f, q => new Color(1f, 0.85f, 0.85f, fade));
                    if (Random.value < 0.4f) Emit(a, Random.insideUnitCircle * 2f, new Color(1f, 0.5f, 0.5f), 0.06f, 0.2f);
                }
            }
        mb.Apply(f.beam.mesh);
        f.beam.tr.position = new Vector3(0, 0, GunZ - 0.5f);
    }

    int FighterAt(Vector2 screen)
    {
        Vector2 w = ScreenToPlane(screen, GunZ);
        for (int i = 0; i < fighters.Count; i++)
            if (fighters[i].alive && fighters[i].m.go.activeSelf && (fighters[i].pos - w).magnitude < Mathf.Max(0.8f, FighterW(fighters[i]) * 0.5f)) return i;
        return -1;
    }

    /// <summary>The gun turns on a fighter the player touches; 0.8 s of beam (1.2 s for the
    /// stronger twin ones) brings it down.</summary>
    void ShootFighter(float dt, int fi)
    {
        var f = fighters[fi];
        aim = f.pos;
        wasFiring = true;
        power = 1;
        sfx.Beam(1);
        Vector2 toAim = aim - gunPos;
        gunAngle = Mathf.LerpAngle(gunAngle, Mathf.Atan2(toAim.y, toAim.x) * Mathf.Rad2Deg, Mathf.Clamp01(dt * 25f));
        PlaceGun(dt);
        Vector2 tip = GunTip();
        Vector2 dir = (aim - tip).normalized;
        SetBeam2Visible(false);
        DrawBeam(beamGlow, beamCore, impact, tip, aim, dir, 0.2f, BeamColor(false), true, 1f);
        f.hp -= dt / (f.twin ? 1.2f : 0.8f) * upDmg;
        f.hitFlash = 0.12f;
        BotHitFx(f.pos, new Color(1f, 0.55f, 0.3f));
        if (f.hp > 0f) return;
        KillFighter(f);
        StopBeam();
    }

    /// <summary>A fighter breaks apart: points, explosion, and a long pause before the next visit.</summary>
    void KillFighter(Fighter f)
    {
        f.alive = false;
        f.locked = false; f.fireT = 0f; f.leaving = false;
        f.dieT = BotArt.Duration(BotArt.Anim.Death); // the break-apart animation plays in UpdateFighters
        f.beam.go.SetActive(false);
        f.flashA.go.SetActive(false); f.flashB.go.SetActive(false);
        f.respawn = Mathf.Lerp(28f, 13f, Mathf.Clamp01((level - 16) / 34f)) + Random.Range(0f, 5f);
        BotExplosion(f.pos, 1.3f);
        int pts = f.twin ? 40 : 25;
        score += pts;
        ui.UpdateHud(level, score, lives, combo);
        RefreshLiveGold();
        sfx.Play(sfx.blast, 0.6f);
        Haptics.Pulse(40);
        shake = Mathf.Max(shake, 0.15f);
        ui.Popup("+" + pts, new Vector3(f.pos.x, f.pos.y, GunZ), new Color(1f, 0.6f, 0.5f));
    }

    int WorkerAt(Vector2 screen)
    {
        if (!shapeActive) return -1;
        Vector2 w = ScreenToPlane(screen, PieceZ);
        for (int i = 0; i < workers.Count; i++)
        {
            var wk = workers[i];
            if (!wk.m.go.activeSelf || wk.gone) continue;
            if (((Vector2)piece.tr.TransformPoint(wk.local) - w).magnitude < 0.55f) return i;
        }
        return -1;
    }

    /// <summary>Tap a worker bot: the gun turns on it; 0.5 s of beam blows it off the piece.</summary>
    void ShootWorker(float dt, int wi)
    {
        var w = workers[wi];
        Vector2 wp = piece.tr.TransformPoint(w.local);
        aim = wp;
        wasFiring = true;
        power = 1;
        sfx.Beam(1);
        Vector2 toAim = aim - gunPos;
        gunAngle = Mathf.LerpAngle(gunAngle, Mathf.Atan2(toAim.y, toAim.x) * Mathf.Rad2Deg, Mathf.Clamp01(dt * 25f));
        PlaceGun(dt);
        Vector2 tip = GunTip();
        SetBeam2Visible(false);
        DrawBeam(beamGlow, beamCore, impact, tip, wp, (wp - tip).normalized, 0.2f, BeamColor(false), true, 1f);
        w.hp -= dt / 0.5f * upDmg;
        w.stun = Mathf.Max(w.stun, 0.3f);
        w.hitFlash = 0.12f;
        w.hasTarget = false;
        BotHitFx(wp, new Color(1f, 0.85f, 0.3f));
        if (w.hp > 0f) return;
        KillWorker(w, wp);
        StopBeam();
    }

    void KillWorker(Worker w, Vector2 wp)
    {
        w.gone = true;
        w.m.go.SetActive(false);
        if (w.shadow.go.activeSelf) w.shadow.go.SetActive(false);
        BotExplosion(wp, 0.9f);
        score += 10;
        ui.UpdateHud(level, score, lives, combo);
        RefreshLiveGold();
        ui.Popup("+10", new Vector3(wp.x, wp.y, PieceZ), new Color(1f, 0.9f, 0.5f));
    }

    /// <summary>While a bot is under the beam: sparks flying off, a white-hot core and a ring.</summary>
    void BotHitFx(Vector2 pos, Color col)
    {
        // Kenney's burst sprite flickers on the impact point while the beam is on the bot
        if (hitBurst == null) hitBurst = SpriteObj("HitBurst", BotArt.BurstBlue, 36);
        hitBurstT = 0.07f;
        hitBurst.go.SetActive(true);
        hitBurst.tr.position = new Vector3(pos.x, pos.y, GunZ - 0.65f);
        hitBurst.tr.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 90f));
        float s = Random.Range(0.5f, 0.75f);
        hitBurst.tr.localScale = new Vector3(s, s, 1f);
        BotArt.Tint(hitBurst.mesh, Color.Lerp(BeamColor(false), Color.white, 0.45f));
        for (int q = 0; q < 2; q++)
            Emit(pos + Random.insideUnitCircle * 0.15f, Random.insideUnitCircle.normalized * Random.Range(2f, 4f), Color.Lerp(col, Color.white, Random.value * 0.6f), Random.Range(0.03f, 0.07f), 0.25f);
        if (Random.value < 0.25f) Emit(pos, Vector2.zero, new Color(1f, 1f, 1f, 0.9f), 0.45f, 0.08f);
        if (Random.value < 0.12f) AddRing(pos, col, 0.7f, 0.2f);
        if (Random.value < 0.3f) Haptics.Pulse(6);
    }

    /// <summary>A bot blows up: flash, fireball, flying debris, smoke and a shockwave ring.</summary>
    void BotExplosion(Vector2 pos, float size)
    {
        sfx.Play(sfx.blast, 0.6f);
        Haptics.Pulse(40);
        shake = Mathf.Max(shake, 0.15f * size);
        Emit(pos, Vector2.zero, new Color(1f, 1f, 0.9f, 1f), 1.2f * size, 0.12f);
        for (int q = 0; q < 30; q++)
            Emit(pos, Random.insideUnitCircle * 5f * size, Color.Lerp(new Color(1f, 0.3f, 0.1f), new Color(1f, 0.9f, 0.4f), Random.value), Random.Range(0.08f, 0.2f) * size, Random.Range(0.4f, 0.8f));
        for (int q = 0; q < 12; q++)
            Emit(pos, Random.insideUnitCircle.normalized * Random.Range(3f, 6f) + Vector2.up * 2f, new Color(0.35f, 0.37f, 0.45f), Random.Range(0.1f, 0.18f), 1.2f);
        for (int q = 0; q < 10; q++)
            Emit(pos + Random.insideUnitCircle * 0.3f, Vector2.up * Random.Range(0.5f, 1.2f), new Color(0.2f, 0.2f, 0.25f, 0.7f), Random.Range(0.2f, 0.35f) * size, 1.4f);
        AddRing(pos, new Color(1f, 0.75f, 0.4f), 2.2f * size, 0.45f);
    }

    // expanding shockwave rings (updated every frame, pooled)
    class FxRing { public MeshObj m; public Vector2 pos; public float t, dur, maxR; public Color col; }
    readonly List<FxRing> rings = new List<FxRing>();
    Mesh ringMesh;

    void AddRing(Vector2 pos, Color col, float maxR, float dur)
    {
        FxRing r = null;
        foreach (var x in rings) if (!x.m.go.activeSelf) { r = x; break; }
        if (r == null)
        {
            r = new FxRing { m = new MeshObj("FxRing", mat, 36) };
            if (ringMesh == null)
            {
                var mb = new MeshBuilder();
                mb.Ring(MeshBuilder.CirclePts(Vector2.zero, 0.8f, 36), MeshBuilder.CirclePts(Vector2.zero, 1f, 36), new Color(1, 1, 1, 0f), Color.white);
                ringMesh = new Mesh { name = "RingMesh" };
                mb.Apply(ringMesh);
            }
            r.m.go.GetComponent<MeshFilter>().sharedMesh = ringMesh;
            r.m.mesh = new Mesh();
            r.m.go.GetComponent<MeshFilter>().sharedMesh = Object.Instantiate(ringMesh);
            rings.Add(r);
        }
        r.pos = pos; r.t = 0f; r.dur = dur; r.maxR = maxR; r.col = col;
        r.m.go.SetActive(true);
    }

    MeshObj hitBurst, charHitFx, charShield;
    float hitBurstT, charHitT;

    void UpdateRings(float dt)
    {
        if (hitBurst != null && hitBurst.go.activeSelf && (hitBurstT -= dt) <= 0f) hitBurst.go.SetActive(false);
        if (charHitFx != null && charHitFx.go.activeSelf)
        {
            // the red impact star on the pilot grows and fades
            charHitT += dt;
            float k = Mathf.Clamp01(charHitT / 0.3f);
            if (k >= 1f) charHitFx.go.SetActive(false);
            else
            {
                float s = Mathf.Lerp(0.6f, 1.8f, Ease.OutCubic(k));
                charHitFx.tr.position = new Vector3(charPos.x, charPos.y, GunZ - 0.7f);
                charHitFx.tr.localScale = new Vector3(s, s, 1f);
                BotArt.Tint(charHitFx.mesh, new Color(1f, 1f, 1f, 1f - k));
            }
        }
        foreach (var r in rings)
        {
            if (!r.m.go.activeSelf) continue;
            r.t += dt;
            float k = Mathf.Clamp01(r.t / r.dur);
            if (k >= 1f) { r.m.go.SetActive(false); continue; }
            r.m.tr.position = new Vector3(r.pos.x, r.pos.y, GunZ - 0.6f);
            r.m.tr.localScale = Vector3.one * Mathf.Lerp(0.2f, r.maxR, Ease.OutCubic(k));
            var mesh = r.m.go.GetComponent<MeshFilter>().sharedMesh;
            var c = mesh.colors;
            for (int i = 0; i < c.Length; i++) c[i] = new Color(r.col.r, r.col.g, r.col.b, (i % 2 == 1 ? 1f : 0f) * (1f - k) * 0.85f);
            mesh.colors = c;
        }
    }

    /// <summary>A small health bar (dark frame, green→yellow→red fill) into a mesh.</summary>
    static void HpBar(MeshBuilder mb, Vector2 center, float width, float frac, float z)
    {
        float old = mb.z;
        mb.z = z;
        float h = width * 0.11f;
        Vector2 min = center - new Vector2(width * 0.5f, h * 0.5f), max = center + new Vector2(width * 0.5f, h * 0.5f);
        Color frame = new Color(0.06f, 0.05f, 0.1f, 0.85f);
        mb.Quad(min - new Vector2(0.03f, 0.03f), max + new Vector2(0.03f, 0.03f), frame, frame);
        frac = Mathf.Clamp01(frac);
        Color fill = frac > 0.5f ? Color.Lerp(new Color(1f, 0.85f, 0.2f), new Color(0.35f, 0.95f, 0.45f), (frac - 0.5f) * 2f) : Color.Lerp(new Color(1f, 0.25f, 0.25f), new Color(1f, 0.85f, 0.2f), frac * 2f);
        if (frac > 0.001f) mb.Quad(min, new Vector2(Mathf.Lerp(min.x, max.x, frac), max.y), fill * 0.8f, fill);
        mb.z = old;
    }

    void HideEnemyBots()
    {
        foreach (var w in workers) { if (w.m.go.activeSelf) w.m.go.SetActive(false); if (w.shadow.go.activeSelf) w.shadow.go.SetActive(false); }
        foreach (var f in fighters) { HideFighter(f); f.locked = false; f.fireT = 0f; f.dieT = 0f; }
        foreach (var r in rings) r.m.go.SetActive(false);
        if (hitBurst != null) hitBurst.go.SetActive(false);
        if (charHitFx != null) charHitFx.go.SetActive(false);
        if (charShield != null) charShield.go.SetActive(false);
        if (weldBeam != null) weldBeam.go.SetActive(false);
    }

    void CharacterHit(Vector2 from, float damage)
    {
        if (state != GameState.Playing || charInvuln > 0f) return;
        if (balanceRun) { balanceHits++; balanceDamage += damage; if (balanceGod) damage = 0f; }
        charHp = Mathf.Max(0f, charHp - damage);
        ui.Popup("-" + Mathf.RoundToInt(damage), new Vector3(charPos.x, charPos.y + 1.2f, GunZ), new Color(1f, 0.45f, 0.45f));
        AddRing(charPos, new Color(1f, 0.4f, 0.4f), 1.4f, 0.35f);
        if (charHitFx == null) charHitFx = SpriteObj("PilotHit", BotArt.HitRed, 37);
        charHitFx.go.SetActive(true);
        charHitFx.tr.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 90f));
        charHitFx.tr.position = new Vector3(charPos.x, charPos.y, GunZ - 0.7f);
        charHitFx.tr.localScale = new Vector3(0.6f, 0.6f, 1f);
        charHitT = 0f;
        charFlash = 1.2f;
        charInvuln = 1.2f; // a short safety window after every hit
        charKnock = from.normalized * 0.35f;
        shake = 0.3f;
        Haptics.Pulse(120);
        sfx.Play(sfx.blast, 0.7f);
        for (int q = 0; q < 24; q++) Emit(charPos, Random.insideUnitCircle * 3f, new Color(0.5f, 1f, 0.5f), 0.08f, 0.6f);
        foreach (var f in fighters) { f.locked = false; f.fireT = 0f; if (f.cooldown < 1.5f) f.cooldown = 1.5f; }
        ui.SetCharHp(charHp, charMaxHp, true, Cosmetics.CharEquipped);
        if (charHp > 0) return;
        // the pilot is down: the level is lost
        StopAllCoroutines();
        shapeActive = false;
        piece.SetVisible(false);
        guide.go.SetActive(false);
        ui.SetFit(false, 0, 0, 0);
        state = GameState.GameOver;
        StopBeam();
        SaveBest();
        sfx.Play(sfx.lose);
        var rw = GiveRewards(sumIoU / Mathf.Max(1, shapesDone), false);
        ui.ShowOver(score, best, Loc.T("char_down"), rw);
    }

    // ------------------------------------------------------------------ abilities

    int gunIndex;
    float rapidT, warpT, slowT, shieldT, megaT, precT;
    bool botActive, slowMo;
    readonly List<int> levelAbilities = new List<int>();
    float BaseTimeScale => warpT > 0f ? 2f : slowT > 0f ? 0.5f : 1f;

    /// <summary>The abilities attached to the gun in use become buttons for this level.</summary>
    void SetupAbilitiesForLevel()
    {
        rapidT = warpT = slowT = shieldT = megaT = precT = 0f;
        botActive = false;
        slowMo = false;
        if (bot != null) bot.go.SetActive(false);
        levelAbilities.Clear();
        for (int i = 0; i < Abilities.All.Length; i++)
            if (Abilities.OnGun(gunIndex, i) && Abilities.Count(i) > 0 && !(Craft && Abilities.Get(i).blastOnly)) levelAbilities.Add(i);
        ui.SetupAbilities(levelAbilities);
        foreach (int i in levelAbilities) ui.UpdateAbility(i, Abilities.Count(i), 0f);
    }

    public void OnUseAbility(int i)
    {
        if (state != GameState.Playing) return;
        var a = Abilities.Get(i);
        bool ok;
        switch (a.kind)
        {
            case AbilityKind.Rapid: ok = rapidT <= 0f; break;
            case AbilityKind.TimeWarp: ok = warpT <= 0f && slowT <= 0f; break;
            case AbilityKind.SlowTime: ok = slowT <= 0f && warpT <= 0f; break;
            case AbilityKind.Joker: ok = shapeActive && !jokerPiece; break;
            case AbilityKind.Shield: ok = shieldT <= 0f && !Craft; break;
            case AbilityKind.MegaBeam: ok = megaT <= 0f; break;
            case AbilityKind.Precision: ok = precT <= 0f && !Craft; break;
            case AbilityKind.Emp:
                ok = !Craft && EnemyBotsOnScreen() > 0;
                if (!ok) ui.Feedback(Loc.T("emp_none"), new Color(1f, 1f, 1f, 0.9f));
                break;
            default: ok = !botActive; break;
        }
        if (!ok || !Abilities.Use(i)) { sfx.Play(sfx.click, 0.5f); return; }
        sfx.Play(sfx.perfect, 0.8f);
        Haptics.Pulse(30);
        switch (a.kind)
        {
            case AbilityKind.Rapid:
                rapidT = a.duration;
                ui.Feedback(Loc.T("rapid_on"), a.color);
                break;
            case AbilityKind.TimeWarp:
                warpT = a.duration;
                if (!slowMo) Time.timeScale = BaseTimeScale;
                ui.Feedback(Loc.T("warp_on"), a.color);
                break;
            case AbilityKind.SlowTime:
                slowT = a.duration;
                if (!slowMo) Time.timeScale = BaseTimeScale;
                ui.Feedback(Loc.T("slow_on"), a.color);
                break;
            case AbilityKind.Joker:
                UseJoker();
                ui.Feedback(Loc.T("joker_fb"), a.color);
                break;
            case AbilityKind.Shield:
                shieldT = a.duration;
                charInvuln = Mathf.Max(charInvuln, shieldT);
                AddRing(charPos, a.color, 2.4f, 0.5f);
                ui.Feedback(Loc.T("shield_on"), a.color);
                break;
            case AbilityKind.MegaBeam:
                megaT = a.duration;
                AddRing(GunTip(), a.color, 1.8f, 0.4f);
                ui.Feedback(Loc.T("mega_on"), a.color);
                break;
            case AbilityKind.Precision:
                precT = a.duration;
                ui.Feedback(Loc.T("prec_on"), a.color);
                break;
            case AbilityKind.Emp:
                UseEmp(a.color);
                ui.Feedback(Loc.T("emp_on"), a.color);
                break;
            default:
                botActive = true;
                botPos = gunPos + new Vector2(gunPos.x > 0 ? -2f : 2f, 0.5f);
                ui.Feedback(Loc.T("bot_on"), a.color);
                break;
        }
        ui.UpdateAbility(i, Abilities.Count(i), a.kind == AbilityKind.Bot ? 1f : a.kind == AbilityKind.Joker || a.kind == AbilityKind.Emp ? 0f : 1f);
    }

    /// <summary>Worker and fighter bots that are on screen right now.</summary>
    int EnemyBotsOnScreen()
    {
        int n = 0;
        foreach (var w in workers) if (w.m.go.activeSelf && !w.gone) n++;
        foreach (var f in fighters) if (f.alive && f.m.go.activeSelf) n++;
        return n;
    }

    /// <summary>Şok Dalgası: a shockwave rolls out from the pilot and knocks every bot on the
    /// screen out at once (each still counts as a kill).</summary>
    void UseEmp(Color col)
    {
        Vector2 from = charPos;
        AddRing(from, col, 9f, 0.7f);
        AddRing(from, Color.white, 6f, 0.45f);
        shake = Mathf.Max(shake, 0.3f);
        Haptics.Pulse(60);
        for (int q = 0; q < 40; q++)
            Emit(from, Random.insideUnitCircle.normalized * Random.Range(4f, 9f), Color.Lerp(col, Color.white, Random.value * 0.6f), Random.Range(0.06f, 0.14f), Random.Range(0.4f, 0.8f));
        foreach (var w in workers)
            if (w.m.go.activeSelf && !w.gone) KillWorker(w, piece.tr.TransformPoint(w.local));
        foreach (var f in fighters)
            if (f.alive && f.m.go.activeSelf) KillFighter(f);
    }

    bool jokerPiece;

    /// <summary>Joker: the current piece becomes exactly the target shape and drops straight in.</summary>
    void UseJoker()
    {
        jokerPiece = true;
        piece.FillTarget();
        piece.Refresh();
        for (int k = 0; k < 40; k++)
            Emit((Vector2)shapePos + Random.insideUnitCircle * piece.half * 0.8f, Random.insideUnitCircle * 3f, new Color(1f, 0.5f, 0.75f), Random.Range(0.06f, 0.14f), 0.8f);
        curSpeed = Mathf.Max(curSpeed, (shapePos.y - moldY) / 0.7f);
    }

    /// <summary>Real seconds this frame (the balance test runs on a fixed game step).</summary>
    float RealDt => balanceRun ? Time.captureDeltaTime : Time.unscaledDeltaTime;

    void UpdateAbilities()
    {
        float udt = RealDt;
        if (rapidT > 0f)
        {
            rapidT = Mathf.Max(0f, rapidT - udt);
            UpdateAbilityRing(AbilityKind.Rapid, rapidT);
        }
        if (warpT > 0f)
        {
            warpT = Mathf.Max(0f, warpT - udt);
            if (!slowMo) Time.timeScale = BaseTimeScale;
            UpdateAbilityRing(AbilityKind.TimeWarp, warpT);
        }
        if (slowT > 0f)
        {
            slowT = Mathf.Max(0f, slowT - udt);
            if (!slowMo) Time.timeScale = BaseTimeScale;
            UpdateAbilityRing(AbilityKind.SlowTime, slowT);
        }
        if (shieldT > 0f)
        {
            shieldT = Mathf.Max(0f, shieldT - udt);
            charInvuln = Mathf.Max(charInvuln, shieldT);
            UpdateAbilityRing(AbilityKind.Shield, shieldT);
        }
        if (megaT > 0f)
        {
            megaT = Mathf.Max(0f, megaT - udt);
            UpdateAbilityRing(AbilityKind.MegaBeam, megaT);
        }
        if (precT > 0f)
        {
            precT = Mathf.Max(0f, precT - udt);
            UpdateAbilityRing(AbilityKind.Precision, precT);
        }
    }

    void UpdateAbilityRing(AbilityKind kind, float left)
    {
        for (int i = 0; i < Abilities.All.Length; i++)
            if (Abilities.All[i].kind == kind) ui.UpdateAbility(i, Abilities.Count(i), left / Mathf.Max(0.01f, Abilities.All[i].duration));
    }

    // ---- helper bot: a small drone gun that trims the excess the player is not working on

    MeshObj bot, botBeam;
    Vector2 botPos, botTarget, botAim;
    float botRetarget;
    bool botHasTarget;
    readonly MeshBuilder botMb = new MeshBuilder();

    void UpdateBot(float dt)
    {
        if (!botActive) { if (bot != null && bot.go.activeSelf) bot.go.SetActive(false); return; }
        if (bot == null)
        {
            // the helper: Kenney's green fighter ship, nose towards what it trims
            bot = SpriteObj("Bot", BotArt.AllyShip, 32);
            botBeam = new MeshObj("BotBeam", mat, 26);
        }
        bot.go.SetActive(true);
        if (!shapeActive) { botBeam.go.SetActive(false); botHasTarget = false; PlaceBot(dt, (Vector2)gunPos + new Vector2(gunPos.x > 0 ? -1.6f : 1.6f, 0.4f)); return; }

        // the "AI": every few frames pick the edge cell that matters most: material beyond the
        // tolerance first, far from where the player is cutting, close to the last target
        botRetarget -= dt;
        if (botRetarget <= 0f || !botHasTarget)
        {
            botRetarget = 0.15f;
            Vector2 user = wasFiring ? (Vector2)piece.tr.InverseTransformPoint(new Vector3(aim.x, aim.y, PieceZ)) : new Vector2(9999, 9999);
            Vector2 last = botHasTarget ? botTarget : Vector2.zero;
            float best = float.MinValue; botHasTarget = false;
            for (int y = 0; y < Carvable.N; y += 2)
            for (int x = 0; x < Carvable.N; x += 2)
            {
                if (!piece.Get(x, y)) continue;
                int z = piece.ZoneOf(x, y);
                if (z < 3) continue;
                if (piece.Get(x - 1, y) && piece.Get(x + 1, y) && piece.Get(x, y - 1) && piece.Get(x, y + 1)) continue; // not an edge
                Vector2 c = piece.CellCenter(x, y);
                float score = (z == 4 ? 1.2f : 0f) + Mathf.Min(2.5f, (c - user).magnitude) * 0.8f - (botHasTarget || last != Vector2.zero ? (c - last).magnitude * 0.6f : 0f);
                if (score > best) { best = score; botTarget = c; botHasTarget = true; }
            }
        }
        if (!botHasTarget) { botBeam.go.SetActive(false); PlaceBot(dt, botPos); return; }

        Vector2 tw = piece.tr.TransformPoint(botTarget);
        // hover on the far side of the piece from the player's gun
        Vector2 side = ((Vector2)shapePos - gunPos).sqrMagnitude > 0.01f ? ((Vector2)shapePos - gunPos).normalized : Vector2.right;
        Vector2 home = (Vector2)shapePos + side * (piece.half + 0.95f) + new Vector2(0, 0.4f);
        home.x = Mathf.Clamp(home.x, gunMin.x, gunMax.x);
        home.y = Mathf.Clamp(home.y, gunMin.y, gunMax.y + 1.5f);
        PlaceBot(dt, home);
        botAim = Vector2.MoveTowards(botAim == Vector2.zero ? tw : botAim, tw, 8f * dt);
        Vector2 local = piece.tr.InverseTransformPoint(new Vector3(botAim.x, botAim.y, PieceZ));
        removedCells.Clear();
        float dps = Craft ? CraftDps * 1.1f : BeamDpsBase(1) * BeamBoostDps * 1.0f;
        float r = Craft ? 0.2f : 0.3f;
        bool hit = piece.DamageZone(local, r, dps * dt, removedCells, 3);
        for (int i = 0; i < Mathf.Min(removedCells.Count, 2); i++)
            Emit(piece.tr.TransformPoint(removedCells[i]), Random.insideUnitCircle * 2f, new Color(0.5f, 1f, 0.8f), 0.05f, 0.5f);
        if (Craft && removedCells.Count > 0 && Random.value < 0.1f)
        {
            removedCells.Clear();
            if (piece.RemoveDetached(null, removedCells) > 0)
                for (int i = 0; i < Mathf.Min(removedCells.Count, 60); i++)
                    Emit(piece.tr.TransformPoint(removedCells[Random.Range(0, removedCells.Count)]), new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(-1f, 1.5f)), Color.Lerp(shapeColor, Color.white, 0.15f), Random.Range(0.1f, 0.2f), 1.2f);
        }
        // beam
        Vector2 tip = botPos + (botAim - botPos).normalized * 0.4f; // from the ship's nose
        Vector2 d = botAim - tip;
        float len = d.magnitude;
        if (len < 0.01f) { botBeam.go.SetActive(false); return; }
        d /= len;
        botBeam.go.SetActive(true);
        botMb.Clear();
        Vector2 perp = new Vector2(-d.y, d.x);
        Ribbon(botMb, tip, d, perp, len, 12, s => Mathf.Sin(s * 18f - Time.time * 20f) * 0.03f, s => 0.17f, s => new Color(0.4f, 1f, 0.75f, 0.5f));
        Ribbon(botMb, tip, d, perp, len, 12, s => 0f, s => 0.05f, s => new Color(0.9f, 1f, 0.95f));
        botMb.Apply(botBeam.mesh);
        botBeam.tr.position = new Vector3(0, 0, PieceZ - 0.1f);
        float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f;
        bot.tr.rotation = Quaternion.Euler(0, 0, ang);
        if (hit && Random.value < 0.3f) Emit(botAim, Random.insideUnitCircle * 1.5f, Color.white, 0.03f, 0.15f);
    }

    void PlaceBot(float dt, Vector2 target)
    {
        botPos = Vector2.Lerp(botPos, target, Mathf.Clamp01(dt * 3f));
        float bob = Mathf.Sin(Time.time * 3f) * 0.06f;
        bot.tr.position = new Vector3(botPos.x, botPos.y + bob, GunZ + 0.1f);
        bot.tr.localScale = new Vector3(1.15f, 1.15f * 80f / 104f, 1f);
        BotArt.Tint(bot.mesh, BotTint());
    }

    public void OnBuyAbility(int i)
    {
        bool ok = Abilities.Buy(i);
        if (!ok && AdminBuild) { Abilities.Grant(i); ok = true; } // admin: free pack on tap
        sfx.Play(ok ? sfx.perfect : sfx.click);
        if (ok) Haptics.Pulse(30);
        ui.RefreshShop();
    }

    public void OnCharAction(int i)
    {
        bool ok = true;
        if (!Cosmetics.CharOwned(i)) ok = Cosmetics.BuyChar(i, false) || (AdminBuild && Cosmetics.BuyChar(i, true));
        if (ok) { Cosmetics.EquipChar(i); sfx.Play(sfx.perfect); RefreshPilotArt(); }
        else sfx.Play(sfx.click);
        ui.RefreshShop();
    }

    public void OnOutfitAction(int i)
    {
        bool ok = true;
        if (!Cosmetics.OutfitOwned(i)) ok = Cosmetics.BuyOutfit(i, false) || (AdminBuild && Cosmetics.BuyOutfit(i, true));
        if (ok)
        {
            Cosmetics.EquipOutfit(i);
            sfx.Play(sfx.perfect);
            RefreshPilotArt();
        }
        else sfx.Play(sfx.click);
        ui.RefreshShop();
    }

    public void OnBuySkin(int i)
    {
        bool ok = Cosmetics.BuySkin(i, false) || (AdminBuild && Cosmetics.BuySkin(i, true));
        sfx.Play(ok ? sfx.perfect : sfx.click);
        ui.RefreshShop();
    }

    public void OnToggleSkin(int i, bool craft)
    {
        sfx.Play(sfx.click);
        int g = Progress.Equipped(craft);
        Cosmetics.SetSkinOn(g, Cosmetics.SkinOn(g) == i ? -1 : i);
        ui.RefreshShop();
    }

    public void OnBuyUpgrade(int gi, UpgradeKind u)
    {
        bool ok = Cosmetics.BuyUp(gi, u, false) || (AdminBuild && Cosmetics.BuyUp(gi, u, true));
        sfx.Play(ok ? sfx.perfect : sfx.click);
        ui.RefreshShop();
    }

    public void OnToggleUpgrade(int gi, UpgradeKind u)
    {
        sfx.Play(sfx.click);
        Cosmetics.SetUpEnabled(gi, u, !Cosmetics.UpEnabled(gi, u));
        ui.RefreshShop();
    }

    public void OnToggleAbility(int i, bool craft)
    {
        sfx.Play(sfx.click);
        int g = Progress.Equipped(craft);
        Abilities.SetOnGun(g, i, !Abilities.OnGun(g, i));
        ui.RefreshShop();
    }

    // ------------------------------------------------------------------ gold, XP, player level

    /// <summary>Pays out the level: gold by difficulty, result and points; XP = points scored.</summary>
    UIManager.Rewards GiveRewards(float result, bool passed)
    {
        int levelScore = Mathf.Max(0, score - levelStartScore);
        int gold = Progress.GoldFor(level, result, levelScore, Craft, passed) + bonusGold;
        if (gun.fx == GunFx.Galaxy) gold = Mathf.RoundToInt(gold * 1.2f);
        int before = Progress.Level;
        Progress.Gold += gold;
        int ups = Progress.AddXp(levelScore);
        return new UIManager.Rewards
        {
            gold = gold, xp = levelScore, levelsGained = ups, levelBefore = before,
            level = Progress.Level, xpNow = Progress.Xp, xpNeed = Progress.XpNeed(Progress.Level), totalGold = Progress.Gold
        };
    }

    /// <summary>Live estimate of the gold this level is worth so far (shown in the HUD).</summary>
    void RefreshLiveGold()
    {
        int levelScore = Mathf.Max(0, score - levelStartScore);
        float acc = shapesDone > 0 ? sumIoU / shapesDone : 0f;
        float progress = cfg.timed ? Mathf.Clamp01(1f - timeLeft / Mathf.Max(1f, cfg.timeLimit)) : Mathf.Clamp01((float)shapesDone / Mathf.Max(1, shapesTotal));
        float baseGold = (15f + 3f * level) * (Craft ? 1.1f : 1f) * (0.5f + 0.5f * acc) * progress;
        ui.SetLiveGold(Mathf.RoundToInt(baseGold + levelScore * 0.04f) + bonusGold, levelScore);
    }

    // ------------------------------------------------------------------ market and inventory

    public void OnMarket()
    {
        sfx.Play(sfx.click);
        ui.ShowShop(false);
    }

    public void OnInventory()
    {
        sfx.Play(sfx.click);
        ui.ShowShop(true);
    }

    public void OnBuy(int i)
    {
        // admin build: a locked gun (level or gold missing) is unlocked for free on tap
        bool ok = Progress.Buy(i) || (AdminBuild && Progress.Grant(i));
        if (ok) { sfx.Play(sfx.perfect); Haptics.Pulse(30); Achievements.CheckAll(); }
        else sfx.Play(sfx.click);
        ui.RefreshShop();
    }

    public void OnEquip(int i, bool craft)
    {
        sfx.Play(sfx.click);
        Progress.Equip(craft, i);
        ui.RefreshShop();
    }

    public void OnMusicVolume(float v) { Sfx.MusicVolume = v; sfx.ApplyVolumes(); }
    public void OnFxVolume(float v) { Sfx.FxVolume = v; sfx.ApplyVolumes(); }

    public void OnAdminGold()
    {
        Progress.Gold += 5000;
        ShowMenuUi();
    }

    public void OnAdminXp()
    {
        Progress.AddXp(Progress.XpNeed(Progress.Level) - Progress.Xp);
        ShowMenuUi();
    }

    // ------------------------------------------------------------------ tutorial

    bool tutorialOn;
    float tutT;

    /// <summary>Level 1 hint: a finger icon first shows dragging the gun, then tapping the
    /// piece. It disappears for good once the player has fired at a piece.</summary>
    void UpdateTutorial(float dt)
    {
        if (!tutorialOn || !shapeActive || autoFingers > 0) { ui.SetTutorial(false, Vector2.zero, false, ""); return; }
        if (wasFiring)
        {
            tutorialOn = false;
            PlayerPrefs.SetInt("tutorial_done", 1);
            ui.SetTutorial(false, Vector2.zero, false, "");
            return;
        }
        tutT += Time.unscaledDeltaTime;
        float cycle = tutT % 4.6f;
        Vector2 gunS = cam.WorldToScreenPoint(new Vector3(gunPos.x, gunPos.y, GunZ));
        Vector2 side = gunPos + new Vector2(gunPos.x > 0 ? -1.8f : 1.8f, -0.4f);
        Vector2 sideS = cam.WorldToScreenPoint(new Vector3(side.x, side.y, GunZ));
        Vector2 pieceS = cam.WorldToScreenPoint(shapePos);
        if (cycle < 2.4f)
        {
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((cycle - 0.4f) / 1.6f));
            ui.SetTutorial(true, Vector2.Lerp(gunS, sideS, k), cycle > 0.3f && cycle < 2.1f, Loc.T("tut_drag"));
        }
        else ui.SetTutorial(true, pieceS, Mathf.Repeat(cycle, 0.6f) < 0.35f, Loc.T("tut_fire"));
    }

    /// <summary>Very short slow motion when a piece drops into the hole (unscaled time).</summary>
    IEnumerator SlowMo(float scale, float duration)
    {
        if (state != GameState.Playing) yield break;
        slowMo = true;
        Time.timeScale = scale * BaseTimeScale;
        if (balanceRun) yield return new WaitForSeconds(duration * scale * BaseTimeScale);
        else yield return new WaitForSecondsRealtime(duration);
        slowMo = false;
        if (state != GameState.Paused) Time.timeScale = BaseTimeScale;
    }

    void SaveBest()
    {
        if (score > best) best = score;
        PlayerPrefs.SetInt("best", best);
        PlayerPrefs.Save();
        if (PlayServices.I != null) PlayServices.I.SubmitBestNow(); // global leaderboard
        Achievements.CheckAll();
    }

    void BlastCells(List<Vector2> cells, int max)
    {
        if (cells.Count == 0) return;
        int count = Mathf.Min(max, cells.Count);
        Vector2 c0 = piece.tr.position;
        for (int i = 0; i < count; i++)
        {
            Vector2 c = cells[Random.Range(0, cells.Count)];
            Vector2 wp = piece.tr.TransformPoint(c);
            Vector2 dir = (wp - c0).normalized;
            Vector2 vel = dir * Random.Range(2f, 6f) + Vector2.up * Random.Range(1f, 5f);
            Color col = Color.Lerp(shapeColor, Color.white, Random.Range(0f, 0.3f));
            Emit(wp, vel, col, Random.Range(0.1f, 0.24f));
        }
    }

    IEnumerator SinkPiece()
    {
        float e = 0, dur = 0.6f;
        Vector3 start = shapePos;
        Vector3 end = new Vector3(moldX, moldY, HoleDepth - Carvable.Depth - 0.1f);
        while (e < dur)
        {
            e += Time.deltaTime;
            float k = Mathf.Clamp01(e / dur);
            shapePos = Vector3.Lerp(start, end, Ease.InCubic(k));
            ApplyShapeTransform();
            yield return null;
        }
        yield return new WaitForSeconds(0.15f);
        piece.SetVisible(false);
    }

    IEnumerator Burst(Color color)
    {
        burst.go.SetActive(true);
        var outer = PolyUtil.Offset(moldLocal, 0.25f);
        float e = 0, dur = 0.55f;
        var mb = new MeshBuilder();
        while (e < dur)
        {
            e += Time.deltaTime;
            float k = Mathf.Clamp01(e / dur);
            Color c = color; c.a = (1f - k) * 0.85f;
            mb.Clear();
            mb.Ring(moldLocal, outer, c, new Color(c.r, c.g, c.b, 0));
            mb.Apply(burst.mesh);
            burst.tr.position = new Vector3(moldX, moldY, -0.05f);
            burst.tr.rotation = Quaternion.Euler(0, 0, moldRot);
            burst.tr.localScale = Vector3.one * moldScale * (1f + Ease.OutCubic(k) * 0.9f);
            yield return null;
        }
        burst.go.SetActive(false);
    }

    // ------------------------------------------------------------------ automated screenshots

    int autoFingers;
    Vector2 autoAim;

    /// <summary>Saves what is on screen. In a headless (batch mode) run the UI is moved onto
    /// the camera and rendered into a texture, so no window is needed.</summary>
    void Capture(string path)
    {
        if (!Application.isBatchMode) { ScreenCapture.CaptureScreenshot(path); return; }
        int w = Screen.width, h = Screen.height;
        var rt = new RenderTexture(w, h, 24);
        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (!canvas.isRootCanvas) continue;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam;
            canvas.planeDistance = canvas.sortingOrder >= 500 ? 1.1f : 1.2f; // the intro above the rest
        }
        Canvas.ForceUpdateCanvases();
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new UnityEngine.Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        Destroy(rt);
        Destroy(tex);
    }

    /// <summary>Screenshots of the opening intro at fixed moments (it runs on a fixed step).</summary>
    IEnumerator IntroTour(string p)
    {
        float[] at = { 0.45f, 0.75f, 1.05f, 1.6f, 2.25f, 3.1f, 4.2f, 5.0f };
        int k = 0;
        float guard = 0f;
        while (k < at.Length && guard < 30f)
        {
            guard += Time.unscaledDeltaTime;
            float c = ui.IntroClock;
            if (c < 0f && k > 0) break;
            if (c >= at[k]) { Capture(p + "_intro" + k + ".png"); k++; }
            yield return null;
        }
        Application.Quit();
    }

    /// <summary>Automated tour for testing: menu, market, inventory, settings, a Blast and a
    /// Craft level with different guns, and the end-of-level window.</summary>
    IEnumerator AutoTour(string p)
    {
        Random.InitState(7);
        PlayerPrefs.DeleteAll();
        Progress.Gold = 3000;
        Progress.AddXp(40000);
        PlayerPrefs.SetInt("gun_own_" + Guns.All[19].key, 1);
        PlayerPrefs.SetInt("gun_own_" + Guns.All[20].key, 1);
        Progress.Equip(false, 19);
        Progress.Equip(true, 20);
        for (int i = 0; i < Abilities.All.Length; i++) { Abilities.Grant(i); Abilities.SetOnGun(19, i, true); }
        Abilities.SetOnGun(20, 0, true);
        Abilities.SetOnGun(20, 3, true);
        int skA = System.Array.FindIndex(Cosmetics.Skins, k => k.key == "lav"), skB = System.Array.FindIndex(Cosmetics.Skins, k => k.key == "ejder");
        Cosmetics.BuySkin(skA, true); Cosmetics.SetSkinOn(19, skA);
        Cosmetics.BuySkin(skB, true); Cosmetics.SetSkinOn(20, skB);
        Cosmetics.BuyUp(19, UpgradeKind.DoubleShot, true); Cosmetics.BuyUp(19, UpgradeKind.Power, true);
        Cosmetics.BuyOutfit(8, true); Cosmetics.EquipOutfit(8);
        RefreshPilotArt();
        PlayerPrefs.SetInt("level", 21);
        PlayerPrefs.SetInt("craft_level", 17);
        ShowMenuUi();
        yield return new WaitForSecondsRealtime(1.5f);
        Capture(p + "_1menu.png");
        yield return null;
        ui.ShowProfile();
        yield return new WaitForSecondsRealtime(0.6f);
        Capture(p + "_1profile.png");
        ui.ShowGoldShop();
        yield return new WaitForSecondsRealtime(0.6f);
        Capture(p + "_1gold.png");
        ui.TourCloseOverlays();
        ui.TourLeaderboard();
        yield return new WaitForSecondsRealtime(0.6f);
        Capture(p + "_1leaderboard.png");
        ui.TourCloseOverlays();
        yield return null;
        if (AdminBuild) Progress.Gold = 100; // show a locked gun with the admin hint
        OnMarket();
        yield return new WaitForSecondsRealtime(0.8f);
        Capture(p + "_2market.png");
        ui.TourOpenItem(1);
        yield return new WaitForSecondsRealtime(0.6f);
        Capture(p + "_2market_card.png");
        if (AdminBuild)
        {
            OnLevels(PlayMode.Blast);
            yield return new WaitForSecondsRealtime(0.8f);
            OnLevelButton(23); // locked: unlocks levels up to 23
            yield return new WaitForSecondsRealtime(0.5f);
            Capture(p + "_2levels.png");
            Progress.Gold = 3000;
        }
        OnInventory();
        yield return new WaitForSecondsRealtime(0.8f);
        Capture(p + "_3inventory.png");
        ui.ShowShop(false, true);
        yield return new WaitForSecondsRealtime(0.8f);
        Capture(p + "_3market_ab.png");
        ui.ShowShop(true, true);
        yield return new WaitForSecondsRealtime(0.8f);
        Capture(p + "_3inventory_ab.png");
        ui.ShowShopTab(false, 3);
        yield return new WaitForSecondsRealtime(0.8f);
        Capture(p + "_3market_outfit.png");
        ui.ShowShopTab(false, 4);
        yield return new WaitForSecondsRealtime(0.8f);
        Capture(p + "_3market_skin.png");
        ui.ShowShopTab(false, 5);
        yield return new WaitForSecondsRealtime(0.8f);
        Capture(p + "_3market_up.png");
        OnSettings();
        yield return new WaitForSecondsRealtime(0.8f);
        Capture(p + "_4settings.png");
        foreach (var run in new[] { (PlayMode.Blast, 20, "_5blast"), (PlayMode.Craft, 17, "_6craft") })
        {
            mode = run.Item1;
            score = 0;
            level = run.Item2;
            StartLevel();
            yield return new WaitForSecondsRealtime(3.5f);
            OnUseAbility(Abilities.IndexOf("bot"));
            OnUseAbility(Abilities.IndexOf("rapid"));
            OnUseAbility(Abilities.IndexOf("mega"));
            // walk: send the pilot off to the side and catch it mid-stride
            gunGoal = new Vector2(Mathf.Clamp(gunPos.x + (gunPos.x > 0f ? -3f : 3f), gunMin.x, gunMax.x), Mathf.Clamp(gunPos.y - 0.5f, gunMin.y, gunMax.y));
            gunWalking = true;
            yield return new WaitForSecondsRealtime(0.2f);
            Capture(p + run.Item3 + "_walk.png");
            yield return new WaitForSecondsRealtime(0.08f);
            Capture(p + run.Item3 + "_walk2.png");
            yield return new WaitForSecondsRealtime(0.6f);
            if (!Craft) OnUseAbility(Abilities.IndexOf("precision"));
            float t = 0;
            Vector2 cur = shapePos;
            while (t < 3f && shapeActive)
            {
                t += Time.deltaTime;
                autoFingers = 1;
                gunGrabbed = true;
                var moldP = MoldInPieceSpace(moldY);
                for (int tries = 0; tries < 60; tries++)
                {
                    int x = Random.Range(0, Carvable.N), y = Random.Range(0, Carvable.N);
                    if (!piece.Get(x, y)) continue;
                    Vector2 c = piece.CellCenter(x, y);
                    if (Geo.Inside(moldP, c)) continue;
                    Vector2 wpos = piece.tr.TransformPoint(c);
                    if (Vector2.Distance(wpos, cur) < 0.6f || tries > 50) { cur = Vector2.MoveTowards(cur, wpos, 0.08f); break; }
                }
                autoAim = Craft ? (Vector2)shapePos : cur;
                yield return null;
            }
            Capture(p + run.Item3 + ".png");
            autoFingers = 0;
            // let the piece drop into its hole to exercise scoring, sinking and the burst
            curSpeed = 12f;
            yield return new WaitForSecondsRealtime(1.1f);
            Capture(p + run.Item3 + "_land.png");
            yield return new WaitForSecondsRealtime(1.2f);
            score += 900;
            shapesDone = shapesTotal; sumIoU = shapesTotal * 0.8f; craftSum = shapesTotal * 0.8f; fitsCount = cfg.target;
            CompleteLevel();
            yield return new WaitForSecondsRealtime(2.2f);
            Capture(p + run.Item3 + "_end.png");
        }
        // bots up close: a later level with twin-beam drones and worker UFOs on the piece
        mode = PlayMode.Blast; score = 0; level = 32;
        StartLevel();
        yield return new WaitForSecondsRealtime(0.6f);
        foreach (var f in fighters) f.respawn = 0f;
        foreach (var w in workers) { w.gone = false; w.delay = 0f; }
        yield return new WaitForSecondsRealtime(2.6f);
        Capture(p + "_7bots.png");
        OnUseAbility(Abilities.IndexOf("shield"));
        foreach (var f in fighters) if (f.alive && !f.locked && f.fireT <= 0f) { f.cooldown = LockTime; f.shotsLeft = Mathf.Max(1, f.shotsLeft); }
        yield return new WaitForSecondsRealtime(0.45f);
        Capture(p + "_7bots_lock.png");
        yield return new WaitForSecondsRealtime(0.4f);
        Capture(p + "_7bots_fire.png");
        if (fighters.Count > 0 && fighters[0].alive) { fighters[0].hp = 0.001f; ShootFighter(0.02f, 0); }
        yield return new WaitForSecondsRealtime(0.3f);
        Capture(p + "_7bots_die.png");
        foreach (var w in workers) { w.gone = false; w.delay = 0f; }
        foreach (var f in fighters) f.respawn = 0f;
        yield return new WaitForSecondsRealtime(1.2f);
        OnUseAbility(Abilities.IndexOf("emp"));
        yield return new WaitForSecondsRealtime(0.15f);
        Capture(p + "_7bots_emp.png");
        // a late level: the most fighters and a long line of workers at once
        mode = PlayMode.Blast; score = 0; level = 50;
        StartLevel();
        yield return new WaitForSecondsRealtime(1.6f);
        foreach (var f in fighters) f.respawn = 0f;
        for (int i = 0; i < workers.Count; i++) { workers[i].gone = false; workers[i].delay = i * 0.15f; }
        // cut away at the excess so the workers come to rebuild it
        float ht = 0f;
        while (ht < 3.2f && shapeActive)
        {
            ht += Time.deltaTime;
            autoFingers = 1;
            gunGrabbed = true;
            var moldH = MoldInPieceSpace(moldY);
            for (int tries = 0; tries < 60; tries++)
            {
                int x = Random.Range(0, Carvable.N), y = Random.Range(0, Carvable.N);
                if (!piece.Get(x, y)) continue;
                Vector2 c = piece.CellCenter(x, y);
                if (Geo.Inside(moldH, c)) continue;
                autoAim = piece.tr.TransformPoint(c);
                break;
            }
            yield return null;
        }
        autoFingers = 0;
        Capture(p + "_8horde.png");
        yield return new WaitForSecondsRealtime(0.3f);
        Application.Quit();
    }

    IEnumerator AutoShot(string basePath)
    {
        Random.InitState(42);
        yield return new WaitForSecondsRealtime(2f);
        ScreenCapture.CaptureScreenshot(basePath + "_menu.png");
        yield return new WaitForSecondsRealtime(0.5f);
        int shotLevel = 1;
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a.StartsWith("-level=")) int.TryParse(a.Substring(7), out shotLevel);
        OnSelectLevel(shotLevel);
        yield return new WaitForSecondsRealtime(7.5f);
        // carve material lying outside the hole's guide outline
        float t = 0;
        Vector2 cur = shapePos;
        while (t < 3.2f && shapeActive)
        {
            t += Time.deltaTime;
            autoFingers = t > 2.0f ? 2 : 1;
            // show the gun dragged off to the side of the piece
            Vector2 side = new Vector2(shapePos.x > 0 ? shapePos.x - 2.6f : shapePos.x + 2.6f, shapePos.y - 1.6f);
            gunPos = Vector2.Lerp(gunPos, new Vector2(Mathf.Clamp(side.x, gunMin.x, gunMax.x), Mathf.Clamp(side.y, gunMin.y, gunMax.y)), Time.deltaTime * 4f);
            gunGrabbed = true;
            var moldP = MoldInPieceSpace(moldY);
            for (int tries = 0; tries < 60; tries++)
            {
                int x = Random.Range(0, Carvable.N), y = Random.Range(0, Carvable.N);
                if (!piece.Get(x, y)) continue;
                Vector2 c = piece.CellCenter(x, y);
                if (Geo.Inside(moldP, c)) continue;
                Vector2 wpos = piece.tr.TransformPoint(c);
                if (Vector2.Distance(wpos, cur) < 0.6f || tries > 50) { cur = Vector2.MoveTowards(cur, wpos, 0.08f); break; }
            }
            autoAim = cur;
            yield return null;
        }
        ScreenCapture.CaptureScreenshot(basePath + "_game.png");
        yield return null;
        yield return new WaitForSecondsRealtime(0.3f);
        autoFingers = 0;
        yield return new WaitForSecondsRealtime(1f);
        Application.Quit();
    }

    // ------------------------------------------------------------------ balance test
    // -balancetest <out.csv> [-levels a-b] [-dodge 0..1] [-zap 0..1] [-god] [-seed n]
    // Plays Blast levels with an autoplayer on a fixed 60 fps step, as fast as the machine
    // runs. The autoplayer is an average player with the starting gun and no abilities: it
    // carves the excess nearest its hand first at a human hand speed, zaps a share of the
    // worker bots after a moment, and dodges a share of the fighters' locked shots by walking
    // the pilot off the aiming line after a human reaction time. Per level it logs the pieces
    // passed and lost, how much of its fall time each piece needed, the shots fired at the
    // pilot, the hits and the damage taken, and whether the pilot went down. -god keeps the
    // pilot alive to measure the damage of a whole level.
    bool balanceRun, balanceGod;
    float balanceDamage;
    int balanceHits, balanceShots, balanceRestores;

    static float ArgF(string name, float def)
    {
        var a = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++)
            if (a[i] == name && float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v)) return v;
        return def;
    }

    readonly List<int> excessIdx = new List<int>();

    /// <summary>Balance test: the beam from the gun tip toward a spot first meets material
    /// outside the shape (it would not have to burn through the shape to get there).</summary>
    bool ReachFromGun(Vector2 tipW, Vector2 cellW)
    {
        Vector2 d = cellW - tipW;
        float len = d.magnitude;
        if (len < 0.01f) return true;
        d /= len;
        float step = piece.CellSize * 0.6f;
        for (float t = 0f; t <= len + step; t += step)
        {
            Vector2 p = tipW + d * t;
            Vector2 local = piece.tr.InverseTransformPoint(new Vector3(p.x, p.y, PieceZ));
            if (piece.SolidAt(local)) return piece.ZoneAt(local) >= 2;
        }
        return true;
    }

    static bool ArgB(string name) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), name) >= 0;

    IEnumerator BalanceTest(string outPath)
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        int L0 = 1, L1 = UIManager.LevelCount;
        var av = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < av.Length - 1; i++)
            if (av[i] == "-levels")
            {
                var parts = av[i + 1].Split('-');
                int.TryParse(parts[0], out L0);
                if (parts.Length > 1) int.TryParse(parts[1], out L1);
            }
        float dodge = ArgF("-dodge", 0.5f), zap = ArgF("-zap", 0.6f), hand = ArgF("-hand", 7f);
        int seed = Mathf.RoundToInt(ArgF("-seed", 1f));
        balanceGod = ArgB("-god");
        balanceRun = true;
        PlayerPrefs.DeleteAll();
        PlayerPrefs.SetInt("tutorial_done", 1);
        PlayerPrefs.SetInt("hint_workers", 1);
        PlayerPrefs.SetInt("hint_fighters", 1);
        Progress.Equip(false, 0);
        // fixed 60 fps game step, run as fast as possible, no rendering needed
        Application.targetFrameRate = -1;
        QualitySettings.vSyncCount = 0;
        Time.captureDeltaTime = 1f / 60f;
        cam.cullingMask = 0; // draws nothing, but stays the main camera for the UI maths
        yield return null;
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("level,fighters,workers,timed,pieces,passed,lost,result,levelTime,maxNeed,avgNeed,shots,hits,damage,maxHp,hpLeft,zaps,dodges,walks,uRatio");
        var pieces = new System.Text.StringBuilder("level,piece,fall,clearAt,pass,overStrict,solid,restores,excessStart\n");
        var dodgeDecided = new Dictionary<Fighter, bool>();
        for (int L = L0; L <= L1; L++)
        {
            Random.InitState(seed * 1000 + L);
            mode = PlayMode.Blast;
            score = 0;
            level = L;
            StartLevel();
            balanceDamage = 0f; balanceHits = 0; balanceShots = 0;
            int zaps = 0, dodges = 0, walks = 0, passed = 0, lost = 0, seenDone = 0, livesBefore = lives;
            float walkWait = 0f, dodgeHold = 0f; bool haveTarget = false; int targetCell = 0;
            float tLevel = 0f, maxNeed = 0f, sumNeed = 0f; int needN = 0;
            float pieceT = 0f, pieceFall = 0f, clearAt = -1f; bool counting = false; int lastOs = 0, restores0 = 0, excess0 = 0;
            Vector2 hand2 = new Vector2(0f, 2f);
            float dodgeAt = -1f; Fighter dodgeFrom = null;
            int zapTarget = -1; var zapSeen = new float[workers.Count + 16]; var zapPlan = new int[workers.Count + 16];
            dodgeDecided.Clear();
            float u0 = Time.unscaledTime;
            while (state == GameState.Playing && tLevel < 900f)
            {
                float dt = Time.deltaTime;
                tLevel += dt;
                // a new piece: start its clock
                if (shapeActive && !counting) { counting = true; pieceT = 0f; pieceFall = curFallTime; clearAt = -1f; restores0 = balanceRestores; excess0 = piece.CountOutsideTarget(); }
                if (counting) pieceT += dt;
                if (shapesDone != seenDone)
                {
                    seenDone = shapesDone;
                    bool okP = lives >= livesBefore;
                    if (!okP) lost++; else passed++;
                    pieces.Append(L).Append(',').Append(seenDone).Append(',').Append(pieceFall.ToString("0.0", inv)).Append(',').Append(clearAt.ToString("0.0", inv)).Append(',').Append(okP ? 1 : 0).Append(',').Append(lastOs).Append(',').Append(piece.solid).Append(',').Append(balanceRestores - restores0).Append(',').Append(excess0).Append('\n');
                    livesBefore = lives;
                    float need = clearAt >= 0f ? clearAt / Mathf.Max(0.1f, pieceFall) : 1.5f;
                    maxNeed = Mathf.Max(maxNeed, need); sumNeed += need; needN++;
                    counting = false;
                }
                // dodge: a share of the locked shots, after a reaction time, sideways off the line
                foreach (var f in fighters)
                {
                    if (!f.alive || !f.locked) { dodgeDecided.Remove(f); continue; }
                    if (dodgeDecided.ContainsKey(f)) continue;
                    bool d = Random.value < dodge;
                    dodgeDecided[f] = d;
                    if (d && dodgeAt < 0f) { dodgeAt = Random.Range(0.18f, 0.42f); dodgeFrom = f; }
                }
                if (dodgeAt >= 0f)
                {
                    dodgeAt -= dt;
                    if (dodgeAt < 0f)
                    {
                        dodgeAt = -1f;
                        if (dodgeFrom != null && dodgeFrom.locked)
                        {
                            Vector2 perp = new Vector2(-dodgeFrom.lockDir.y, dodgeFrom.lockDir.x);
                            Vector2 g1 = gunPos + perp * 1.9f, g2 = gunPos - perp * 1.9f;
                            Vector2 c1 = new Vector2(Mathf.Clamp(g1.x, gunMin.x, gunMax.x), Mathf.Clamp(g1.y, gunMin.y, gunMax.y));
                            Vector2 c2 = new Vector2(Mathf.Clamp(g2.x, gunMin.x, gunMax.x), Mathf.Clamp(g2.y, gunMin.y, gunMax.y));
                            gunGoal = (c1 - gunPos).magnitude >= (c2 - gunPos).magnitude ? c1 : c2;
                            gunWalking = true;
                            dodges++;
                            dodgeHold = 0.9f;
                        }
                        dodgeFrom = null;
                    }
                }
                // workers: notice one after a moment, then zap it (0.5 s of beam) instead of carving
                bool zapping = false;
                if (shapeActive)
                {
                    if (zapTarget >= 0 && (zapTarget >= workers.Count || workers[zapTarget].gone || !workers[zapTarget].m.go.activeSelf)) zapTarget = -1;
                    for (int i = 0; i < workers.Count && i < zapSeen.Length; i++)
                    {
                        var w = workers[i];
                        if (w.gone || !w.m.go.activeSelf || w.stun > 0.35f) { if (w.gone) { zapSeen[i] = 0f; zapPlan[i] = 0; } continue; }
                        if (zapPlan[i] == 0) zapPlan[i] = Random.value < zap ? 1 : 2;
                        zapSeen[i] += dt;
                        if (zapTarget < 0 && zapPlan[i] == 1 && zapSeen[i] > 1.0f) zapTarget = i;
                    }
                    if (zapTarget >= 0)
                    {
                        zapping = true;
                        autoFingers = 0;
                        ShootWorker(dt, zapTarget);
                        if (workers[zapTarget].gone) { zaps++; zapTarget = -1; }
                    }
                }
                // carve like a player: aim at excess the beam can reach from where the gun
                // stands (never through the shape), the nearest to the hand first; lift the
                // finger to move to a far spot; walk around the piece when none is in reach
                if (!zapping)
                {
                    walkWait -= dt; dodgeHold -= dt;
                    if (shapeActive && (Time.frameCount % 5) == 0) piece.CollectExcess(3, excessIdx);
                    bool aimed = false;
                    if (shapeActive && excessIdx.Count > 0)
                    {
                        Vector2 tip = GunTip();
                        if (!haveTarget || !piece.Get(targetCell % Carvable.N, targetCell / Carvable.N) || !ReachFromGun(tip, piece.tr.TransformPoint(piece.CellCenterOf(targetCell))))
                        {
                            haveTarget = false;
                            float best = float.MaxValue;
                            for (int q = 0; q < 40; q++)
                            {
                                int ci = excessIdx[Random.Range(0, excessIdx.Count)];
                                Vector2 cw = piece.tr.TransformPoint(piece.CellCenterOf(ci));
                                float dd = (cw - hand2).sqrMagnitude;
                                if (dd >= best || !ReachFromGun(tip, cw)) continue;
                                best = dd; targetCell = ci; haveTarget = true;
                            }
                        }
                        if (haveTarget)
                        {
                            // then follow the nearest reachable excess around it (sweeping)
                            if (piece.NearestExcess(piece.tr.InverseTransformPoint(hand2), 3, out Vector2 nl))
                            {
                                Vector2 nw = piece.tr.TransformPoint(nl);
                                if ((nw - hand2).magnitude < 0.6f && ReachFromGun(tip, nw)) targetCell = piece.CellIndexAt(nl);
                            }
                            Vector2 tw = piece.tr.TransformPoint(piece.CellCenterOf(targetCell));
                            bool far = (tw - hand2).magnitude > 0.7f;
                            hand2 = Vector2.MoveTowards(hand2, tw, (far ? hand * 2f : hand) * dt);
                            autoAim = hand2;
                            autoFingers = far ? 0 : 1;
                            aimed = true;
                        }
                        else if (walkWait <= 0f && dodgeHold <= 0f)
                        {
                            // nothing in reach: walk to the side where the excess is left
                            Vector2 cen = Vector2.zero;
                            for (int q = 0; q < excessIdx.Count; q++) cen += piece.CellCenterOf(excessIdx[q]);
                            cen /= excessIdx.Count;
                            Vector2 cw = piece.tr.TransformPoint(cen);
                            Vector2 outDir = cw - (Vector2)shapePos;
                            outDir = outDir.sqrMagnitude > 0.01f ? outDir.normalized : Vector2.up;
                            Vector2 goal = cw + outDir * 2.6f;
                            gunGoal = new Vector2(Mathf.Clamp(goal.x, gunMin.x, gunMax.x), Mathf.Clamp(goal.y, gunMin.y, gunMax.y));
                            gunWalking = true;
                            walkWait = 0.9f;
                            walks++;
                        }
                    }
                    if (!aimed) autoFingers = 0;
                }
                if (shapeActive && (Time.frameCount % 6) == 0)
                {
                    piece.EvaluateZones(MoldArea, false, out lastOs, out _);
                    EvaluateFit(false, out FitState fs);
                    if (fs != FitState.Overflow && clearAt < 0f) clearAt = pieceT;
                }
                yield return null;
            }
            autoFingers = 0;
            string result = state == GameState.LevelComplete ? "complete" : state == GameState.GameOver ? (charHp <= 0f ? "pilot_down" : "lives_out") : "timeout";
            sb.AppendLine(string.Join(",", new[] {
                L.ToString(), FightersFor(L).ToString(), WorkersFor(L).ToString(), cfg.timed ? "1" : "0",
                (passed + lost).ToString(), passed.ToString(), lost.ToString(), result,
                tLevel.ToString("0.0", inv), maxNeed.ToString("0.00", inv), (sumNeed / Mathf.Max(1, needN)).ToString("0.00", inv),
                balanceShots.ToString(), balanceHits.ToString(), balanceDamage.ToString("0", inv),
                charMaxHp.ToString("0", inv), charHp.ToString("0", inv), zaps.ToString(), dodges.ToString(), walks.ToString(), ((Time.unscaledTime - u0) / Mathf.Max(0.01f, tLevel)).ToString("0.00", inv) }));
            System.IO.File.WriteAllText(outPath, sb.ToString());
            System.IO.File.WriteAllText(outPath + ".pieces.csv", pieces.ToString());
            yield return null;
        }
        Application.Quit();
    }
}
