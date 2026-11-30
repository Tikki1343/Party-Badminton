using UnityEngine;
using Fusion;
using System.Collections.Generic;

public class BadmintonGame : MonoBehaviour
{
    // Court lines: x -4.5..4.5, z -7..7, net at z=0. Ground extends to z -15..15.
    private class StickFigure
    {
        public GameObject root;
        public Transform legL;
        public Transform legR;
        public Transform armL;
        public Transform armR;
        public float phase = 0f;
        public Vector3 lastPos;
        public Material headMat;
        public Vector3 vel = Vector3.zero;
        public float swingT = 1f;
        public int swingType = 0;
        public bool swingBackhand = false;
        public float jumpT = 1f;
        public float lungeT = 1f;
        public float splitT = 1f;
        public float crouchT = 1f;
    }

    private StickFigure playerFig;
    private StickFigure cpuFig;
    private GameObject shuttle;
    private GameObject shadow;
    private GameObject landingMarker;
    private GameObject chargeRing1;
    private GameObject chargeRing2;
    private Material featherMat;
    private Vector3 prevShuttlePos;

    private float baseSpeed = 8.5f;
    private float cpuSpeed = 4.2f;

    private Vector3 flyStart;
    private Vector3 flyTarget;
    private float flyTime = 0f;
    private float flyDuration = 1.2f;
    private float flyArc = 3f;
    private bool flying = false;
    private bool toPlayerSide = true;
    private bool cpuWillMiss = false;
    private float serveTimer = 1f;
    private bool gameOver = false;

    private int playerScore = 0;
    private int cpuScore = 0;
    private string message = "";

    private bool twoPlayer = false;

    // Stamina and dash
    private float stamina1 = 100f;
    private float stamina2 = 100f;
    private bool dashLock1 = false;
    private bool dashLock2 = false;

    // Charge (focus): hold a shot key, release to hit. 0..1
    private float charge1 = 0f;
    private int chargeType1 = -1;
    private float charge2 = 0f;
    private int chargeType2 = -1;

    // Special move gauges: +25 per successful hit, fire at 100
    private float special1 = 0f;
    private float special2 = 0f;

    // PHASE 2 feint: shownType = the motion the opponent sees, chargeType = actual shot
    private int shownType1 = -1;
    private int shownType2 = -1;
    private bool pendingFeint = false;
    private int feintStreak = 0;
    private float cpuReactDelay = 0f;

    // PHASE 3 specials: phantom drop (fake deep flight, then sudden drop) and mirage shot (fake landing marker)
    private bool phantomActive = false;
    private bool phantomSwitched = false;
    private Vector3 phantomRealTarget;
    private bool mirageActive = false;
    private Vector3 mirageFakeTarget;

    // PHASE 4 rally combo: shot sequences per player within one rally
    private int seqStage1 = 0;
    private int seqStage2 = 0;
    private int prevCorner1 = 0;
    private int prevCorner2 = 0;
    private int combo1 = 0;
    private int combo2 = 0;

    // PHASE 5 analysis: per-shooter shot counts and rally wins by type (idx: 0=clear, 1=smash, 2=drop, 3=special)
    private int[,] shotStats = new int[2, 4];
    private int[,] winStats = new int[2, 4];
    private int[] lastTypeIdx = new int[2] { -1, -1 };
    private int cpuAdaptType = -1;
    private int aimLeftCount = 0;
    private int aimRightCount = 0;
    private int cpuRetLeft = 0;
    private int cpuRetRight = 0;

    // PHASE 6 awakening
    private float awakenTime1 = 0f;
    private float awakenTime2 = 0f;
    private float awakenCool1 = 0f;
    private float awakenCool2 = 0f;
    private int pointStreak1 = 0;
    private int pointStreak2 = 0;
    private int rallyHits = 0;
    private int specialThreat = -1;
    private GameObject auraRing1;
    private GameObject auraRing2;

    // PHASE 7 character types: 0 POWER, 1 SPEED, 2 TACTICAL, 3 DEFENSE, 4 TRICKSTER, 5 ALL ROUNDER
    private int charType1 = 5;
    private int charType2 = 5;
    private string[] charNames = new string[6] { "POWER", "SPEED", "TACTICAL", "DEFENSE", "TRICKSTER", "ALL ROUNDER" };
    private bool showHelp = false;

    // Simple start screen (temporary UI; full design comes later)
    private bool inStartScreen = true;

    // PHASE 8 online: connection test only (Shared Mode, fixed room name)
    private NetworkRunner runner;
    private string onlineStatus = "";

    // PHASE 8 online match: position sync (shuttle sync comes later)
    public NetworkObject netSyncPrefab;
    private NetSync netSync;
    private bool onlineMatch = false;
    private bool iAmP1 = false;
    private string syncStatus = "未開始";
    private int lastShotSeq = -1;
    private int lastPointSeq = -1;
    private int lastResetSeq = -1;
    private bool myServe = false;

    // ---------- Touch controls (phone browsers / WebGL) ----------
    private Vector2 stickVec = Vector2.zero;
    private Vector2 stickOrigin;
    private Vector2 stickKnob;
    private bool stickActive = false;
    private int stickFinger = -999;
    private bool touchDash = false;
    private bool[] touchHeld = new bool[6];
    private bool[] touchDown = new bool[6];

    float P1AimX() { return stickActive ? stickVec.x : Input.GetAxis("Horizontal"); }
    float P1AimZ() { return stickActive ? stickVec.y : Input.GetAxis("Vertical"); }

    Rect TouchBtnRect(int idx)
    {
        float W = Screen.width, H = Screen.height;
        float s = Mathf.Min(W, H) * 0.21f;
        float sm = s * 0.72f;
        if (idx == 0) return new Rect(W - s * 1.18f, H - s * 2.28f, s, s);                 // clear
        if (idx == 1) return new Rect(W - s * 2.42f, H - s * 2.28f, s, s);                 // smash
        if (idx == 3) return new Rect(W - s * 1.18f, H - s * 1.12f, s, s);                 // drop
        if (idx == 6) return new Rect(W - s * 2.42f, H - s * 1.12f, s, s);                 // dash
        if (idx == 2) return new Rect(W - sm * 1.15f, H - s * 2.28f - sm * 1.25f, sm, sm); // thunder
        if (idx == 4) return new Rect(W - sm * 2.35f, H - s * 2.28f - sm * 1.25f, sm, sm); // phantom
        if (idx == 5) return new Rect(W - sm * 3.55f, H - s * 2.28f - sm * 1.25f, sm, sm); // mirage
        return new Rect(0, 0, 0, 0);
    }

    void ProcessTouch()
    {
        for (int i = 0; i < 6; i++) touchDown[i] = false;
        bool[] nowHeld = new bool[6];
        bool dashNow = false;

        // Gather pointers (touches + mouse for editor testing), in GUI coords (y down)
        System.Collections.Generic.List<Vector3> ptrs = new System.Collections.Generic.List<Vector3>();
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);
            if (t.phase == TouchPhase.Canceled || t.phase == TouchPhase.Ended) continue;
            ptrs.Add(new Vector3(t.position.x, Screen.height - t.position.y, t.fingerId));
        }
        if (Input.GetMouseButton(0))
        {
            Vector3 mp = Input.mousePosition;
            ptrs.Add(new Vector3(mp.x, Screen.height - mp.y, -99));
        }

        bool stickFound = false;
        int[] btnIdx = new int[7] { 0, 1, 3, 6, 2, 4, 5 };
        foreach (Vector3 pv in ptrs)
        {
            Vector2 p = new Vector2(pv.x, pv.y);
            int id = (int)pv.z;
            bool onButton = false;
            foreach (int bi in btnIdx)
            {
                if (TouchBtnRect(bi).Contains(p))
                {
                    onButton = true;
                    if (bi == 6) dashNow = true;
                    else nowHeld[bi] = true;
                }
            }
            if (onButton) continue;
            if (p.x < Screen.width * 0.45f)
            {
                if (!stickActive)
                {
                    stickActive = true;
                    stickFinger = id;
                    stickOrigin = p;
                }
                if (id == stickFinger)
                {
                    stickFound = true;
                    stickKnob = p;
                    Vector2 d = (p - stickOrigin) / (Mathf.Min(Screen.width, Screen.height) * 0.13f);
                    if (d.magnitude > 1f) d = d.normalized;
                    stickVec = new Vector2(d.x, -d.y);
                }
            }
        }
        if (stickActive && !stickFound)
        {
            stickActive = false;
            stickVec = Vector2.zero;
        }
        for (int i = 0; i < 6; i++)
        {
            if (nowHeld[i] && !touchHeld[i]) touchDown[i] = true;
            touchHeld[i] = nowHeld[i];
        }
        touchDash = dashNow;
    }

    void Start()
    {
        // Ground (navy), wide and long
        GameObject court = GameObject.CreatePrimitive(PrimitiveType.Plane);
        court.name = "Court";
        court.transform.position = Vector3.zero;
        court.transform.localScale = new Vector3(1.05f, 1f, 3f);
        SetMat(court, new Color(0.1f, 0.16f, 0.3f));

        // Court lines (white)
        MakeLine("LineLeft", new Vector3(-4.5f, 0.02f, 0f), new Vector3(0.08f, 0.02f, 14f));
        MakeLine("LineRight", new Vector3(4.5f, 0.02f, 0f), new Vector3(0.08f, 0.02f, 14f));
        MakeLine("LineBackNear", new Vector3(0f, 0.02f, -7f), new Vector3(9f, 0.02f, 0.08f));
        MakeLine("LineBackFar", new Vector3(0f, 0.02f, 7f), new Vector3(9f, 0.02f, 0.08f));
        MakeLine("LineCenter", new Vector3(0f, 0.02f, 0f), new Vector3(0.08f, 0.02f, 14f));

        // Net posts and net (widened together with the court)
        MakePost(new Vector3(-4.6f, 0.75f, 0f));
        MakePost(new Vector3(4.6f, 0.75f, 0f));
        GameObject net = GameObject.CreatePrimitive(PrimitiveType.Cube);
        net.name = "Net";
        net.transform.position = new Vector3(0f, 1f, 0f);
        net.transform.localScale = new Vector3(9.2f, 1f, 0.06f);
        SetMat(net, new Color(0.9f, 0.9f, 0.9f));

        // Stick-figure players with rackets
        playerFig = MakePlayer("Player", new Vector3(0f, 0f, -5f), new Color(0f, 0.9f, 1f));
        cpuFig = MakePlayer("CPU", new Vector3(0f, 0f, 5f), new Color(1f, 0.6f, 0f));

        // Charge rings under each player
        chargeRing1 = MakeRing(new Color(0f, 0.9f, 1f));
        chargeRing2 = MakeRing(new Color(1f, 0.6f, 0f));

        // Awakening aura rings (gold)
        auraRing1 = MakeRing(new Color(1f, 0.85f, 0.1f));
        auraRing2 = MakeRing(new Color(1f, 0.85f, 0.1f));

        // Shuttle: cork + feather, built as a small group
        shuttle = new GameObject("Shuttle");
        GameObject cork = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        cork.transform.SetParent(shuttle.transform);
        cork.transform.localPosition = new Vector3(0f, 0f, 0.18f);
        cork.transform.localScale = new Vector3(0.22f, 0.22f, 0.22f);
        SetMat(cork, new Color(0.85f, 0.6f, 0.35f));
        GameObject feather = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        feather.transform.SetParent(shuttle.transform);
        feather.transform.localPosition = new Vector3(0f, 0f, -0.12f);
        feather.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        feather.transform.localScale = new Vector3(0.34f, 0.2f, 0.34f);
        featherMat = Mat(Color.white);
        feather.GetComponent<Renderer>().material = featherMat;
        shuttle.transform.position = new Vector3(0f, 1.2f, 5f);
        prevShuttlePos = shuttle.transform.position;

        // Shadow under the shuttle
        shadow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        shadow.name = "ShuttleShadow";
        shadow.transform.localScale = new Vector3(0.5f, 0.05f, 0.5f);
        SetMat(shadow, Color.black);
        shadow.transform.position = new Vector3(0f, 0.06f, 5f);

        // Landing marker (orange circle where the shuttle will land)
        landingMarker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        landingMarker.name = "LandingMarker";
        landingMarker.transform.localScale = new Vector3(1f, 0.04f, 1f);
        SetMat(landingMarker, new Color(1f, 0.35f, 0f));
        landingMarker.SetActive(false);

        // Fixed camera behind the player
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.transform.position = new Vector3(0f, 8f, -14.5f);
            cam.transform.LookAt(new Vector3(0f, 0f, 1f));
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.65f, 0.75f);
        }
    }

    // Explicit materials: builds can strip the primitives' default material, so create our own.
    private static Material protoMat;
    static Material Mat(Color c)
    {
        if (protoMat == null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            if (sh == null) sh = Shader.Find("Legacy Shaders/Diffuse");
            protoMat = new Material(sh);
        }
        Material m = new Material(protoMat);
        m.color = c;
        return m;
    }
    static void SetMat(GameObject go, Color c)
    {
        go.GetComponent<Renderer>().material = Mat(c);
    }

    GameObject MakeRing(Color color)
    {
        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "ChargeRing";
        ring.transform.localScale = new Vector3(0.2f, 0.03f, 0.2f);
        SetMat(ring, color);
        ring.SetActive(false);
        return ring;
    }

    void MakeLine(string objName, Vector3 pos, Vector3 scale)
    {
        GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube);
        line.name = objName;
        line.transform.position = pos;
        line.transform.localScale = scale;
        SetMat(line, Color.white);
    }

    void MakePost(Vector3 pos)
    {
        GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        post.name = "NetPost";
        post.transform.position = pos;
        post.transform.localScale = new Vector3(0.12f, 0.75f, 0.12f);
        SetMat(post, Color.gray);
    }

    Transform MakeLimb(GameObject parent, Vector3 shoulderPos, float length, float thickness, Color color)
    {
        GameObject pivot = new GameObject("Limb");
        pivot.transform.SetParent(parent.transform);
        pivot.transform.localPosition = shoulderPos;
        GameObject limb = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        limb.transform.SetParent(pivot.transform);
        limb.transform.localPosition = new Vector3(0f, -length / 2f, 0f);
        limb.transform.localScale = new Vector3(thickness, length / 2f, thickness);
        SetMat(limb, color);
        return pivot.transform;
    }

    StickFigure MakePlayer(string objName, Vector3 pos, Color color)
    {
        StickFigure fig = new StickFigure();
        GameObject root = new GameObject(objName);
        root.transform.position = pos;
        fig.root = root;
        fig.lastPos = pos;

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        body.transform.SetParent(root.transform);
        body.transform.localPosition = new Vector3(0f, 1.15f, 0f);
        body.transform.localScale = new Vector3(0.16f, 0.45f, 0.16f);
        SetMat(body, color);

        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.transform.SetParent(root.transform);
        head.transform.localPosition = new Vector3(0f, 1.85f, 0f);
        head.transform.localScale = new Vector3(0.42f, 0.42f, 0.42f);
        fig.headMat = Mat(new Color(1f, 0.85f, 0.7f));
        head.GetComponent<Renderer>().material = fig.headMat;

        fig.armL = MakeLimb(root, new Vector3(-0.22f, 1.5f, 0f), 0.65f, 0.09f, color);
        fig.armR = MakeLimb(root, new Vector3(0.22f, 1.5f, 0f), 0.65f, 0.09f, color);
        fig.legL = MakeLimb(root, new Vector3(-0.13f, 0.75f, 0f), 0.75f, 0.11f, new Color(0.2f, 0.2f, 0.25f));
        fig.legR = MakeLimb(root, new Vector3(0.13f, 0.75f, 0f), 0.75f, 0.11f, new Color(0.2f, 0.2f, 0.25f));

        GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        handle.transform.SetParent(fig.armR);
        handle.transform.localPosition = new Vector3(0f, -0.8f, 0.05f);
        handle.transform.localScale = new Vector3(0.05f, 0.2f, 0.05f);
        SetMat(handle, Color.gray);

        GameObject racketHead = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        racketHead.transform.SetParent(fig.armR);
        racketHead.transform.localPosition = new Vector3(0f, -1.15f, 0.05f);
        racketHead.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        racketHead.transform.localScale = new Vector3(0.6f, 0.03f, 0.6f);
        SetMat(racketHead, new Color(0.8f, 0.8f, 0.8f));

        return fig;
    }

    float SwingDur(int t)
    {
        if (t == 1) return 0.34f;
        if (t == 2) return 0.40f;
        if (t == 3) return 0.45f;
        if (t == 5) return 0.45f;
        return 0.50f;
    }

    void StartSwing(StickFigure fig, int type, bool backhand)
    {
        fig.swingT = 0f;
        fig.swingType = type;
        fig.swingBackhand = backhand;
        if (type == 1 || type == 2) fig.jumpT = 0f;
    }

    // Piecewise keyframe sampling: values at p=0, impact, follow, 1
    float Key4(float p, float impactP, float followP, float v0, float v1, float v2, float v3)
    {
        if (p < impactP) return Mathf.Lerp(v0, v1, p / impactP);
        if (p < followP) return Mathf.Lerp(v1, v2, (p - impactP) / (followP - impactP));
        return Mathf.Lerp(v2, v3, (p - followP) / (1f - followP));
    }

    void AnimateFigure(StickFigure fig, float facing)
    {
        float dt = Time.deltaTime;
        Vector3 now = fig.root.transform.position;
        Vector3 rawVel = dt > 0.0001f ? (now - fig.lastPos) / dt : Vector3.zero;
        rawVel.y = 0f;
        fig.lastPos = now;
        fig.vel = Vector3.Lerp(fig.vel, rawVel, 1f - Mathf.Exp(-14f * dt));
        float speed = fig.vel.magnitude;
        float fwd = fig.vel.z * facing;
        float side = fig.vel.x;
        float amp = Mathf.Clamp01(speed / 5f);
        float fwdW = Mathf.Clamp01(Mathf.Abs(fwd) / 4f);
        float sideW = Mathf.Clamp01(Mathf.Abs(side) / 4f);

        if (speed > 0.4f) fig.phase += dt * (5f + speed * 1.6f);
        float s = Mathf.Sin(fig.phase);

        // --- Timed actions ---
        float jumpCurve = 0f;
        if (fig.jumpT < 1f)
        {
            fig.jumpT += dt / 0.55f;
            jumpCurve = Mathf.Sin(Mathf.Clamp01(fig.jumpT) * Mathf.PI);
            if (fig.jumpT >= 1f) fig.crouchT = 0f;
        }
        float crouchCurve = 0f;
        if (fig.crouchT < 1f)
        {
            fig.crouchT += dt / 0.30f;
            crouchCurve = Mathf.Sin(Mathf.Clamp01(fig.crouchT) * Mathf.PI);
        }
        float splitCurve = 0f;
        if (fig.splitT < 1f)
        {
            fig.splitT += dt / 0.38f;
            splitCurve = Mathf.Sin(Mathf.Clamp01(fig.splitT) * Mathf.PI);
        }
        float lungeCurve = 0f;
        if (fig.lungeT < 1f)
        {
            fig.lungeT += dt / 0.50f;
            lungeCurve = Mathf.Sin(Mathf.Clamp01(fig.lungeT) * Mathf.PI);
        }
        if (fig.swingT < 1f) fig.swingT += dt / SwingDur(fig.swingType);

        // --- Legs: forward/back swing + sideways scissor for side steps ---
        float legXL = s * 36f * fwdW * amp;
        float legXR = -s * 36f * fwdW * amp;
        float legZL = s * 24f * sideW * amp + splitCurve * 10f;
        float legZR = -s * 24f * sideW * amp - splitCurve * 10f;
        legXL += -30f * jumpCurve + (-42f * facing) * lungeCurve;
        legXR += 20f * jumpCurve + (26f * facing) * lungeCurve;
        fig.legL.rotation = Quaternion.Euler(legXL, 0f, legZL);
        fig.legR.rotation = Quaternion.Euler(legXR, 0f, legZR);

        // --- Left arm: natural counter-swing / balance ---
        float armLX = -s * 26f * fwdW * amp;
        float armLZ = 8f * sideW * amp + splitCurve * 14f;
        fig.armL.rotation = Quaternion.Euler(armLX, 0f, armLZ);

        // --- Right (racket) arm: walk sway, or the shot swing ---
        float armRX = s * 18f * fwdW * amp;
        float armRZ = -6f * sideW * amp - splitCurve * 10f;
        float twist = 0f;
        if (fig.swingT < 1f)
        {
            float p = Mathf.Clamp01(fig.swingT);
            float w = p < 0.6f ? 1f : 1f - (p - 0.6f) / 0.4f;
            float sx, sz = 0f, tw = 0f;
            int t = fig.swingType;
            if (t == 1) { sx = Key4(p, 0.14f, 0.45f, -175f, -105f, 30f, 0f); tw = 24f; }
            else if (t == 2) { sx = Key4(p, 0.14f, 0.45f, -178f, -108f, 40f, 0f); tw = 28f; }
            else if (t == 3) { sx = Key4(p, 0.20f, 0.55f, -55f, -32f, -8f, 0f); tw = 8f; }
            else if (t == 4) { sx = Key4(p, 0.22f, 0.55f, -150f, -30f, -5f, 0f); tw = 14f; }
            else if (t == 5) { sx = Key4(p, 0.18f, 0.50f, -120f, -55f, 10f, 0f); tw = 34f; }
            else { sx = Key4(p, 0.18f, 0.50f, -165f, -100f, -25f, 0f); tw = 18f; }
            if (fig.swingBackhand)
            {
                sx = Mathf.Lerp(sx, -48f, 0.55f);
                sz = 52f;
                tw = -26f;
            }
            armRX = Mathf.Lerp(armRX, sx, w);
            armRZ = Mathf.Lerp(armRZ, sz, w);
            twist = tw * w;
            fig.armL.rotation = Quaternion.Euler(Mathf.Lerp(armLX, sx * 0.25f, w), 0f, Mathf.Lerp(armLZ, -18f, w));
        }
        fig.armR.rotation = Quaternion.Euler(armRX, 0f, armRZ);

        // --- Body: lean into movement, twist on swings, height offsets ---
        float leanX = Mathf.Clamp(fwd * 2.0f, -14f, 14f) * facing + lungeCurve * 13f * facing - crouchCurve * 5f * facing;
        float leanZ = Mathf.Clamp(-side * 1.6f, -12f, 12f);
        fig.root.transform.rotation = Quaternion.Euler(leanX, twist * facing, leanZ);
        Vector3 pos = fig.root.transform.position;
        pos.y = jumpCurve * 0.55f + splitCurve * 0.13f - crouchCurve * 0.12f - lungeCurve * 0.10f;
        fig.root.transform.position = pos;
    }

    // While charging, the racket arm shows the SHOWN shot type (the tell)
    void ApplyChargePose(StickFigure fig, bool charging, int shownType)
    {
        if (!charging) return;
        if (shownType == 1) fig.armR.rotation = Quaternion.Euler(-140f, 0f, 0f);
        else if (shownType == 3) fig.armR.rotation = Quaternion.Euler(-15f, 0f, 0f);
        else if (shownType == 0) fig.armR.rotation = Quaternion.Euler(-70f, 0f, 0f);
    }

    float MoveMul(int type)
    {
        if (type == 1) return 1.15f;
        if (type == 0 || type == 3) return 0.95f;
        return 1f;
    }

    float ScatterMul(int type)
    {
        if (type == 2) return 0.7f;
        if (type == 1) return 1.15f;
        if (type == 0) return 1.1f;
        return 1f;
    }

    void SetCharType(int playerIdx, int type)
    {
        Color[] headColors = new Color[6]
        {
            new Color(1f, 0.3f, 0.3f), new Color(0.3f, 1f, 0.5f), new Color(0.4f, 0.6f, 1f),
            new Color(0.5f, 0.9f, 0.9f), new Color(0.9f, 0.4f, 1f), new Color(1f, 0.85f, 0.7f)
        };
        if (playerIdx == 0)
        {
            charType1 = type;
            playerFig.headMat.color = headColors[type];
            message = "1P キャラ: " + charNames[type];
        }
        else
        {
            charType2 = type;
            cpuFig.headMat.color = headColors[type];
            message = (twoPlayer ? "2P" : "CPU") + " キャラ: " + charNames[type];
        }
    }

    void Awaken(int playerIdx, string reason)
    {
        if (playerIdx == 0)
        {
            if (awakenTime1 > 0f || awakenCool1 > 0f) return;
            awakenTime1 = 12f;
            message = reason + " 1P覚醒！";
        }
        else
        {
            if (awakenTime2 > 0f || awakenCool2 > 0f) return;
            awakenTime2 = 12f;
            message = reason + (twoPlayer ? " 2P覚醒！" : " CPU覚醒！");
        }
    }

    void UpdateAwakening()
    {
        if (awakenTime1 > 0f)
        {
            awakenTime1 -= Time.deltaTime;
            if (awakenTime1 <= 0f) awakenCool1 = 20f;
        }
        else if (awakenCool1 > 0f) awakenCool1 -= Time.deltaTime;
        if (awakenTime2 > 0f)
        {
            awakenTime2 -= Time.deltaTime;
            if (awakenTime2 <= 0f) awakenCool2 = 20f;
        }
        else if (awakenCool2 > 0f) awakenCool2 -= Time.deltaTime;

        ShowAura(auraRing1, playerFig.root.transform.position, awakenTime1 > 0f);
        ShowAura(auraRing2, cpuFig.root.transform.position, awakenTime2 > 0f);
    }

    void ShowAura(GameObject ring, Vector3 playerPos, bool active)
    {
        ring.SetActive(active);
        if (active)
        {
            float s = 1.8f + Mathf.Sin(Time.time * 8f) * 0.25f;
            ring.transform.localScale = new Vector3(s, 0.03f, s);
            ring.transform.position = new Vector3(playerPos.x, 0.04f, playerPos.z);
        }
    }

    void Update()
    {
        // Character select: T cycles player 1, Y cycles player 2 / CPU. H toggles help text.
        if (Input.GetKeyDown(KeyCode.T)) SetCharType(0, (charType1 + 1) % 6);
        if (Input.GetKeyDown(KeyCode.Y)) SetCharType(1, (charType2 + 1) % 6);
        if (Input.GetKeyDown(KeyCode.H)) showHelp = !showHelp;

        // Mode switch: 1 = vs CPU, 2 = local 2P
        if (Input.GetKeyDown(KeyCode.Alpha1) && twoPlayer)
        {
            twoPlayer = false;
            inStartScreen = false;
            ResetMatch();
        }
        if (Input.GetKeyDown(KeyCode.Alpha2) && !twoPlayer)
        {
            twoPlayer = true;
            inStartScreen = false;
            ResetMatch();
        }

        // Esc returns to the start screen
        if (Input.GetKeyDown(KeyCode.Escape) && !inStartScreen)
        {
            inStartScreen = true;
            flying = false;
            message = "";
            onlineMatch = false;
            if (shuttle != null) shuttle.SetActive(true);
        }

        // Start screen: freeze the match until a mode is chosen
        if (inStartScreen) return;

        ProcessTouch();

        if (onlineMatch)
        {
            UpdateOnline();
            return;
        }

        if (gameOver)
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                ResetMatch();
            }
            return;
        }

        UpdateAwakening();
        MovePlayer1();
        if (twoPlayer) MovePlayer2(); else MoveCpu();
        AnimateFigure(playerFig, 1f);
        AnimateFigure(cpuFig, -1f);
        ApplyChargePose(playerFig, chargeType1 >= 0, shownType1);
        ApplyChargePose(cpuFig, chargeType2 >= 0, shownType2);
        UpdateCharge();
        MoveShuttle();
    }

    void ResetMatch()
    {
        playerScore = 0;
        cpuScore = 0;
        special1 = 0f;
        special2 = 0f;
        stamina1 = 100f;
        stamina2 = 100f;
        charge1 = 0f;
        charge2 = 0f;
        chargeType1 = -1;
        chargeType2 = -1;
        shownType1 = -1;
        shownType2 = -1;
        feintStreak = 0;
        cpuReactDelay = 0f;
        ResetRallyCombos();
        shotStats = new int[2, 4];
        winStats = new int[2, 4];
        lastTypeIdx = new int[2] { -1, -1 };
        cpuAdaptType = -1;
        aimLeftCount = 0;
        aimRightCount = 0;
        cpuRetLeft = 0;
        cpuRetRight = 0;
        awakenTime1 = 0f;
        awakenTime2 = 0f;
        awakenCool1 = 0f;
        awakenCool2 = 0f;
        pointStreak1 = 0;
        pointStreak2 = 0;
        rallyHits = 0;
        specialThreat = -1;
        gameOver = false;
        message = twoPlayer ? "2人対戦スタート！" : "";
        serveTimer = 1f;
        flying = false;
    }

    float DashSpeed(ref float stamina, ref bool locked, bool dashHeld, float regenMul)
    {
        if (locked && stamina > 25f) locked = false;
        if (dashHeld && !locked && stamina > 0f)
        {
            stamina = Mathf.Max(0f, stamina - 35f * Time.deltaTime);
            if (stamina <= 0f) locked = true;
            return baseSpeed * 1.6f;
        }
        stamina = Mathf.Min(100f, stamina + 20f * regenMul * Time.deltaTime);
        return baseSpeed;
    }

    void MovePlayer1()
    {
        float speed = DashSpeed(ref stamina1, ref dashLock1, Input.GetKey(KeyCode.LeftShift) || touchDash, charType1 == 3 ? 1.5f : 1f);
        if (chargeType1 >= 0) speed *= (1f - 0.4f * charge1);
        if (awakenTime1 > 0f) speed *= 1.2f;
        speed *= MoveMul(charType1);
        float x = P1AimX();
        float z = P1AimZ();
        Vector3 pos = playerFig.root.transform.position;
        pos.x = Mathf.Clamp(pos.x + x * speed * Time.deltaTime, -4.3f, 4.3f);
        pos.z = Mathf.Clamp(pos.z + z * speed * Time.deltaTime, -14f, -0.4f);
        playerFig.root.transform.position = pos;
    }

    void MovePlayer2()
    {
        float speed = DashSpeed(ref stamina2, ref dashLock2, Input.GetKey(KeyCode.RightShift), charType2 == 3 ? 1.5f : 1f);
        if (chargeType2 >= 0) speed *= (1f - 0.4f * charge2);
        if (awakenTime2 > 0f) speed *= 1.2f;
        speed *= MoveMul(charType2);
        float x = 0f;
        float z = 0f;
        if (Input.GetKey(KeyCode.LeftArrow)) x = -1f;
        if (Input.GetKey(KeyCode.RightArrow)) x = 1f;
        if (Input.GetKey(KeyCode.UpArrow)) z = 1f;
        if (Input.GetKey(KeyCode.DownArrow)) z = -1f;
        Vector3 pos = cpuFig.root.transform.position;
        pos.x = Mathf.Clamp(pos.x + x * speed * Time.deltaTime, -4.3f, 4.3f);
        pos.z = Mathf.Clamp(pos.z + z * speed * Time.deltaTime, 0.4f, 14f);
        cpuFig.root.transform.position = pos;
    }

    void MoveCpu()
    {
        Vector3 pos = cpuFig.root.transform.position;
        float homeX = 0f;
        int aimTotal = aimLeftCount + aimRightCount;
        if (!twoPlayer && aimTotal >= 4)
        {
            homeX = Mathf.Clamp((aimRightCount - aimLeftCount) * 0.15f, -1.5f, 1.5f);
        }
        Vector3 target = new Vector3(homeX, 0f, 5f);
        if (flying && !toPlayerSide)
        {
            if (flyTime < cpuReactDelay)
            {
                // Fooled by a feint: CPU reacts late and stays put
                target = pos;
            }
            else
            {
                // Mirage shot: CPU chases the fake landing point
                Vector3 chase = mirageActive ? mirageFakeTarget : flyTarget;
                target = new Vector3(chase.x, 0f, chase.z);
                if (cpuWillMiss) target.x += 1.8f;
            }
        }
        else if (flying && toPlayerSide && chargeType1 >= 0 && shownType1 >= 0 && feintStreak < 3)
        {
            // CPU reads the player's charge motion and moves early (unless it has learned to be careful)
            float guessZ = 5f;
            if (shownType1 == 0) guessZ = 6.2f;
            else if (shownType1 == 3) guessZ = 1.6f;
            else if (shownType1 == 1) guessZ = 4.2f;
            target = new Vector3(playerFig.root.transform.position.x * 0.6f, 0f, guessZ);
        }
        float spd = (awakenTime2 > 0f ? cpuSpeed * 1.2f : cpuSpeed) * MoveMul(charType2);
        pos = Vector3.MoveTowards(pos, target, spd * Time.deltaTime);
        pos.x = Mathf.Clamp(pos.x, -4.3f, 4.3f);
        pos.z = Mathf.Clamp(pos.z, 0.4f, 14f);
        cpuFig.root.transform.position = pos;
    }

    void UpdateCharge()
    {
        // Player 1 shot keys: Space=clear(0), X=smash(1), C=drop(3)
        // First key pressed = shown motion. Pressing a different key mid-charge = feint (actual shot changes, motion stays).
        if (Input.GetKeyDown(KeyCode.Space) || touchDown[0]) StartOrFeint(ref chargeType1, ref shownType1, ref charge1, 0);
        if (Input.GetKeyDown(KeyCode.X) || touchDown[1]) StartOrFeint(ref chargeType1, ref shownType1, ref charge1, 1);
        if (Input.GetKeyDown(KeyCode.C) || touchDown[3]) StartOrFeint(ref chargeType1, ref shownType1, ref charge1, 3);
        if (chargeType1 >= 0)
        {
            bool anyHeld = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.X) || Input.GetKey(KeyCode.C) || touchHeld[0] || touchHeld[1] || touchHeld[3];
            if (anyHeld)
            {
                charge1 = Mathf.Min(1f, charge1 + Time.deltaTime / 0.8f * (charType1 == 4 ? 1.4f : 1f));
            }
            else
            {
                pendingFeint = (shownType1 >= 0 && chargeType1 != shownType1);
                TryHit(true, chargeType1, charge1);
                chargeType1 = -1;
                shownType1 = -1;
                charge1 = 0f;
            }
        }
        ShowRing(chargeRing1, playerFig.root.transform.position, chargeType1 >= 0, charge1);

        if (twoPlayer)
        {
            // Player 2 shot keys: Enter=clear(0), Slash=smash(1), Period=drop(3)
            if (Input.GetKeyDown(KeyCode.Return)) StartOrFeint(ref chargeType2, ref shownType2, ref charge2, 0);
            if (Input.GetKeyDown(KeyCode.Slash)) StartOrFeint(ref chargeType2, ref shownType2, ref charge2, 1);
            if (Input.GetKeyDown(KeyCode.Period)) StartOrFeint(ref chargeType2, ref shownType2, ref charge2, 3);
            if (chargeType2 >= 0)
            {
                bool anyHeld = Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.Slash) || Input.GetKey(KeyCode.Period);
                if (anyHeld)
                {
                    charge2 = Mathf.Min(1f, charge2 + Time.deltaTime / 0.8f * (charType2 == 4 ? 1.4f : 1f));
                }
                else
                {
                    TryHit(false, chargeType2, charge2);
                    chargeType2 = -1;
                    shownType2 = -1;
                    charge2 = 0f;
                }
            }
            ShowRing(chargeRing2, cpuFig.root.transform.position, chargeType2 >= 0, charge2);
        }
        else
        {
            chargeRing2.SetActive(false);
        }
    }

    void StartOrFeint(ref int actualType, ref int shownType, ref float charge, int pressedType)
    {
        if (actualType < 0)
        {
            actualType = pressedType;
            shownType = pressedType;
            charge = 0f;
        }
        else
        {
            // Feint: actual shot changes, shown motion and charge stay
            actualType = pressedType;
        }
    }

    void ShowRing(GameObject ring, Vector3 playerPos, bool active, float charge)
    {
        ring.SetActive(active);
        if (active)
        {
            float s = 0.4f + charge * 1.6f;
            ring.transform.localScale = new Vector3(s, 0.03f, s);
            ring.transform.position = new Vector3(playerPos.x, 0.05f, playerPos.z);
        }
    }

    int TypeIndex(int shotType)
    {
        if (shotType == 0) return 0;
        if (shotType == 1) return 1;
        if (shotType == 3) return 2;
        return 3;
    }

    string TypeName(int shotType)
    {
        if (shotType == 0) return "クリア";
        if (shotType == 1) return "スマッシュ";
        if (shotType == 3) return "ドロップ";
        return "必殺";
    }

    // Analysis text: how shooter (0 or 1) is doing against their opponent
    string WeaknessText(int shooter)
    {
        int bestIdx = -1;
        float bestRate = 0.49f;
        int needSamples = (shooter == 0 && charType1 == 2) || (shooter == 1 && charType2 == 2) ? 2 : 3;
        int[] rawByIdx = new int[4] { 0, 1, 3, 2 };
        for (int i = 0; i < 3; i++)
        {
            int attempts = shotStats[shooter, i];
            if (attempts >= needSamples)
            {
                float rate = (float)winStats[shooter, i] / attempts;
                if (rate > bestRate)
                {
                    bestRate = rate;
                    bestIdx = i;
                }
            }
        }
        if (bestIdx < 0) return "";
        string oppName = twoPlayer ? (shooter == 0 ? "2P" : "1P") : (shooter == 0 ? "CPU" : "あなた");
        return "分析: " + oppName + "は" + TypeName(rawByIdx[bestIdx]) + "に弱い（決着率" + (int)(bestRate * 100) + "%）";
    }

    // PHASE 4: register a normal shot and award combos for good sequences
    void RegisterShot(bool isP1, int shotType, float aim)
    {
        int sIdx = isP1 ? 0 : 1;
        int tIdx = TypeIndex(shotType);
        shotStats[sIdx, tIdx]++;
        lastTypeIdx[sIdx] = tIdx;

        // PHASE 5: CPU adapts when player 1 overuses one shot type
        if (isP1 && !twoPlayer)
        {
            if (aim < -0.3f) aimLeftCount++;
            else if (aim > 0.3f) aimRightCount++;

            int total = shotStats[0, 0] + shotStats[0, 1] + shotStats[0, 2];
            if (total >= 6)
            {
                int[] rawByIdx = new int[3] { 0, 1, 3 };
                for (int i = 0; i < 3; i++)
                {
                    float share = (float)shotStats[0, i] / total;
                    if (share >= 0.55f && cpuAdaptType != rawByIdx[i])
                    {
                        cpuAdaptType = rawByIdx[i];
                        message = "CPUが戦術を変更！" + TypeName(cpuAdaptType) + "を警戒し始めた";
                    }
                }
            }
        }

        int stage = isP1 ? seqStage1 : seqStage2;
        int prevCorner = isP1 ? prevCorner1 : prevCorner2;

        if (shotType == 0)
        {
            stage = 1;
        }
        else if (shotType == 3)
        {
            if (stage == 1)
            {
                stage = 2;
                AwardCombo(isP1, "前後コンボ！", 15);
            }
            else
            {
                stage = 0;
            }
        }
        else if (shotType == 1)
        {
            if (stage == 2)
            {
                stage = 0;
                AwardCombo(isP1, "組み立てスマッシュ！！", 30);
            }
            else
            {
                stage = 0;
            }
        }

        if (Mathf.Abs(aim) > 0.3f)
        {
            int sign = aim > 0f ? 1 : -1;
            if (prevCorner != 0 && sign != prevCorner)
            {
                AwardCombo(isP1, "左右コンボ！", 15);
            }
            prevCorner = sign;
        }

        if (isP1) { seqStage1 = stage; prevCorner1 = prevCorner; }
        else { seqStage2 = stage; prevCorner2 = prevCorner; }
    }

    void AwardCombo(bool isP1, string comboName, int gaugeBonus)
    {
        if (isP1)
        {
            combo1++;
            special1 = Mathf.Min(100f, special1 + gaugeBonus);
            message = "1P " + comboName + " 必殺ゲージ+" + gaugeBonus;
        }
        else
        {
            combo2++;
            special2 = Mathf.Min(100f, special2 + gaugeBonus);
            message = "2P " + comboName + " 必殺ゲージ+" + gaugeBonus;
        }
    }

    void ResetRallyCombos()
    {
        seqStage1 = 0;
        seqStage2 = 0;
        prevCorner1 = 0;
        prevCorner2 = 0;
        combo1 = 0;
        combo2 = 0;
    }

    float HitRange(int shotType, bool isP1)
    {
        float r = 1.9f;
        if (shotType == 1) r = 1.4f;
        else if (shotType == 3) r = 1.7f;
        int type = isP1 ? charType1 : charType2;
        if (type == 3) r *= 1.25f;
        return r;
    }

    void TryHit(bool isPlayer1, int shotType, float power)
    {
        if (!flying) return;
        Vector3 pos = shuttle.transform.position;
        if (isPlayer1)
        {
            if (!toPlayerSide) return;
            float d = DistanceXZ(playerFig.root.transform.position, pos);
            if (d < HitRange(shotType, true))
            {
                rallyHits++;
                if (specialThreat == 0) { Awaken(0, "必殺返球！"); specialThreat = -1; }
                special1 = Mathf.Min(100f, special1 + (charType1 == 5 ? 30f : 25f));
                float aim = P1AimX();
                float aimF = P1AimZ();
                RegisterShot(true, shotType, aim);
                SendTo(false, shotType, power, aim, aimF, stamina1);
            }
        }
        else
        {
            if (toPlayerSide) return;
            float d = DistanceXZ(cpuFig.root.transform.position, pos);
            if (d < HitRange(shotType, false))
            {
                rallyHits++;
                if (specialThreat == 1) { Awaken(1, "必殺返球！"); specialThreat = -1; }
                special2 = Mathf.Min(100f, special2 + (charType2 == 5 ? 30f : 25f));
                float aim = 0f;
                if (Input.GetKey(KeyCode.LeftArrow)) aim = -1f;
                if (Input.GetKey(KeyCode.RightArrow)) aim = 1f;
                float aimF = 0f;
                if (Input.GetKey(KeyCode.DownArrow)) aimF = 1f;
                if (Input.GetKey(KeyCode.UpArrow)) aimF = -1f;
                RegisterShot(false, shotType, aim);
                SendTo(true, shotType, power, aim, aimF, stamina2);
            }
        }
    }

    void MoveShuttle()
    {
        if (!flying)
        {
            landingMarker.SetActive(false);
            serveTimer -= Time.deltaTime;
            if (serveTimer <= 0f)
            {
                SendTo(true, 0, 0f, 0f, 0f, 100f);
            }
            return;
        }

        flyTime += Time.deltaTime;
        float t = Mathf.Clamp01(flyTime / flyDuration);

        // PHANTOM DROP: partway through the flight, the shuttle suddenly drops near the net
        if (phantomActive && !phantomSwitched && t >= 0.55f)
        {
            phantomSwitched = true;
            flyStart = shuttle.transform.position;
            flyTarget = phantomRealTarget;
            flyTime = 0f;
            flyDuration = 0.32f;
            flyArc = 0.25f;
            t = 0f;
        }

        Vector3 pos = Vector3.Lerp(flyStart, flyTarget, t);
        pos.y = Mathf.Lerp(1.2f, 0.2f, t) + Mathf.Sin(t * Mathf.PI) * flyArc;
        shuttle.transform.position = pos;
        shadow.transform.position = new Vector3(pos.x, 0.06f, pos.z);

        landingMarker.SetActive(true);
        float pulse = 1f + Mathf.Sin(Time.time * 10f) * 0.15f;
        landingMarker.transform.localScale = new Vector3(pulse, 0.04f, pulse);
        // Mirage shows a fake marker; phantom shows the fake deep point until it switches
        Vector3 markerPos = mirageActive ? mirageFakeTarget : flyTarget;
        landingMarker.transform.position = new Vector3(markerPos.x, 0.05f, markerPos.z);

        Vector3 dir = pos - prevShuttlePos;
        if (dir.sqrMagnitude > 0.0001f)
        {
            shuttle.transform.rotation = Quaternion.LookRotation(dir);
        }
        prevShuttlePos = pos;

        // Special moves: cost 50 gauge, or all 100 for the MAX version
        if (toPlayerSide)
        {
            int spType = -1;
            if (Input.GetKeyDown(KeyCode.Z) || touchDown[2]) spType = 2;
            if (Input.GetKeyDown(KeyCode.V) || touchDown[4]) spType = 4;
            if (Input.GetKeyDown(KeyCode.B) || touchDown[5]) spType = 5;
            if (spType >= 0 && special1 >= 50f
                && DistanceXZ(playerFig.root.transform.position, pos) < 2.1f)
            {
                bool maxVer = special1 >= 100f;
                special1 = maxVer ? 0f : special1 - 50f;
                message = SpecialName(spType) + (maxVer ? " MAX!" : "") + "（1P）";
                SendSpecial(false, spType, maxVer, P1AimX(), P1AimZ(), stamina1);
                return;
            }
        }
        else
        {
            if (twoPlayer)
            {
                int spType = -1;
                if (Input.GetKeyDown(KeyCode.Comma)) spType = 2;
                if (Input.GetKeyDown(KeyCode.N)) spType = 4;
                if (Input.GetKeyDown(KeyCode.M)) spType = 5;
                if (spType >= 0 && special2 >= 50f
                    && DistanceXZ(cpuFig.root.transform.position, pos) < 2.1f)
                {
                    bool maxVer = special2 >= 100f;
                    special2 = maxVer ? 0f : special2 - 50f;
                    message = SpecialName(spType) + (maxVer ? " MAX!" : "") + "（2P）";
                    float aim = 0f;
                    if (Input.GetKey(KeyCode.LeftArrow)) aim = -1f;
                    if (Input.GetKey(KeyCode.RightArrow)) aim = 1f;
                    float aimF = 0f;
                    if (Input.GetKey(KeyCode.DownArrow)) aimF = 1f;
                    if (Input.GetKey(KeyCode.UpArrow)) aimF = -1f;
                    SendSpecial(true, spType, maxVer, aim, aimF, stamina2);
                    return;
                }
            }
            else
            {
                float d = DistanceXZ(cpuFig.root.transform.position, pos);
                if (d < 1.6f && !cpuWillMiss)
                {
                    // CPU aims away from the player half the time
                    float aim = 0f;
                    if (Random.value < 0.5f)
                    {
                        aim = playerFig.root.transform.position.x > 0f ? -1f : 1f;
                    }
                    SendTo(true, 0, Random.Range(0f, 0.5f), aim, 0f, 60f);
                    rallyHits++;
                    shotStats[1, 0]++;
                    lastTypeIdx[1] = 0;
                    if (flyTarget.x < -0.5f) cpuRetLeft++;
                    else if (flyTarget.x > 0.5f) cpuRetRight++;
                    return;
                }
            }
        }

        if (t >= 1f)
        {
            flying = false;
            phantomActive = false;
            mirageActive = false;
            int scorer = toPlayerSide ? 1 : 0;
            if (lastTypeIdx[scorer] >= 0) winStats[scorer, lastTypeIdx[scorer]]++;
            if (scorer == 0) { pointStreak1++; pointStreak2 = 0; }
            else { pointStreak2++; pointStreak1 = 0; }
            int streakNow = scorer == 0 ? pointStreak1 : pointStreak2;
            if (streakNow >= 3) Awaken(scorer, "3連続得点！");
            if (rallyHits >= 10) Awaken(scorer, "ロングラリー制覇！");
            rallyHits = 0;
            specialThreat = -1;
            ResetRallyCombos();
            if (toPlayerSide)
            {
                cpuScore++;
                message = twoPlayer ? "2Pの点！" : "CPUの点！";
            }
            else
            {
                playerScore++;
                message = twoPlayer ? "1Pの点！" : "あなたの点！";
            }
            if (playerScore >= 5 || cpuScore >= 5)
            {
                gameOver = true;
                if (twoPlayer)
                {
                    message = playerScore >= 5 ? "1Pの勝ち！ Rで再戦" : "2Pの勝ち！ Rで再戦";
                }
                else
                {
                    message = playerScore >= 5 ? "勝ち！ Rで再戦" : "負け… Rで再戦";
                }
            }
            serveTimer = 1.5f;
        }
    }

    private bool pendingSpecialMax = false;

    string SpecialName(int shotType)
    {
        if (shotType == 2) return "THUNDER SMASH!";
        if (shotType == 4) return "PHANTOM DROP!";
        return "MIRAGE SHOT!";
    }

    void SendSpecial(bool toPlayer, int shotType, bool maxVer, float aim, float aimF, float stamina)
    {
        pendingSpecialMax = maxVer;
        int sIdx = toPlayer ? 1 : 0;
        shotStats[sIdx, 3]++;
        lastTypeIdx[sIdx] = 3;
        SendTo(toPlayer, shotType, maxVer ? 1f : 0.5f, aim, aimF, stamina);
        specialThreat = toPlayer ? 0 : 1;
    }

    // shotType: 0 = clear, 1 = smash, 2 = thunder, 3 = drop, 4 = phantom, 5 = mirage
    // aim: -1..1 left/right, aimF: -1..1 (positive = deep, negative = short)
    // shooterStamina affects accuracy (PHASE 1: stamina-based scatter)
    void SendTo(bool toPlayer, int shotType, float power, float aim, float aimF, float shooterStamina)
    {
        flyStart = shuttle.transform.position;
        StickFigure hitterFig = toPlayer ? cpuFig : playerFig;
        StickFigure receiverFig = toPlayer ? playerFig : cpuFig;
        bool backhandHit = flyStart.x < hitterFig.root.transform.position.x - 0.45f;
        StartSwing(hitterFig, shotType, backhandHit);
        if (DistanceXZ(flyStart, hitterFig.root.transform.position) > 1.6f || shotType == 3) hitterFig.lungeT = 0f;
        receiverFig.splitT = 0f;
        toPlayerSide = toPlayer;
        float dirSign = toPlayer ? -1f : 1f;
        bool spMax = pendingSpecialMax;
        pendingSpecialMax = false;
        specialThreat = -1;
        phantomActive = false;
        phantomSwitched = false;
        mirageActive = false;

        float targetX;
        if (Mathf.Abs(aim) > 0.3f)
        {
            targetX = Mathf.Sign(aim) * Random.Range(2.8f, 3.8f);
        }
        else
        {
            targetX = Random.Range(-3.6f, 3.6f);
        }

        float targetZ;
        if (shotType == 3)
        {
            if (aimF > 0.3f) targetZ = dirSign * Random.Range(1.9f, 2.6f);
            else if (aimF < -0.3f) targetZ = dirSign * Random.Range(0.7f, 1.2f);
            else targetZ = dirSign * Random.Range(1.0f, 1.9f);
        }
        else
        {
            if (aimF > 0.3f) targetZ = dirSign * Random.Range(5.8f, 6.5f);
            else if (aimF < -0.3f) targetZ = dirSign * Random.Range(3.0f, 4.0f);
            else targetZ = dirSign * Random.Range(4.2f, 6.2f);
        }

        // Accuracy: low stamina = more scatter, high charge = less scatter
        float scatter = 0.3f;
        if (shooterStamina < 25f) scatter = 1.2f;
        else if (shooterStamina < 50f) scatter = 0.7f;
        scatter *= (1f - 0.5f * power);
        bool shooterAwake = toPlayer ? (awakenTime2 > 0f) : (awakenTime1 > 0f);
        if (shooterAwake) scatter *= 0.4f;
        scatter *= ScatterMul(toPlayer ? charType2 : charType1);
        // POWER type: smashes and thunder fly faster
        if ((shotType == 1 || shotType == 2) && (toPlayer ? charType2 : charType1) == 0)
        {
            // applied after flyDuration is set below via powerFactor
            power = Mathf.Min(1.3f, power + 0.3f);
        }
        targetX = Mathf.Clamp(targetX + Random.Range(-scatter, scatter), -4.2f, 4.2f);
        float scatteredZ = Mathf.Abs(targetZ) + Random.Range(-scatter, scatter);
        targetZ = dirSign * Mathf.Clamp(scatteredZ, 0.6f, 6.8f);

        flyTarget = new Vector3(targetX, 0.2f, targetZ);
        flyTime = 0f;
        featherMat.color = Color.white;

        // Phantom: the visible flight aims deep, the real target is a sudden drop at the net
        if (shotType == 4)
        {
            float realX = Mathf.Abs(aim) > 0.3f ? Mathf.Sign(aim) * Random.Range(1.6f, 2.6f) : Random.Range(-2.2f, 2.2f);
            phantomRealTarget = new Vector3(realX, 0.2f, dirSign * Random.Range(1.0f, 1.7f));
            phantomActive = true;
        }
        // Mirage: the landing marker and the CPU chase a fake point on the opposite side
        if (shotType == 5)
        {
            float fakeX = (targetX >= 0f ? -1f : 1f) * Random.Range(2.6f, 3.8f);
            mirageFakeTarget = new Vector3(fakeX, 0.2f, dirSign * Random.Range(4.2f, 6.2f));
            mirageActive = true;
        }

        if (shotType == 2)
        {
            flyDuration = (spMax ? 0.22f : 0.28f) * ((toPlayer ? charType2 : charType1) == 0 ? 0.85f : 1f);
            flyArc = 0.5f;
            cpuWillMiss = Random.value < (spMax ? 0.95f : 0.85f);
            featherMat.color = new Color(1f, 0.4f, 0f);
        }
        else if (shotType == 4)
        {
            flyDuration = 1.0f;
            flyArc = 3f;
            cpuWillMiss = Random.value < (spMax ? 0.35f : 0.2f);
            featherMat.color = new Color(0.7f, 0.3f, 1f);
        }
        else if (shotType == 5)
        {
            flyDuration = 1.05f;
            flyArc = 2.6f;
            cpuWillMiss = Random.value < (spMax ? 0.3f : 0.15f);
            featherMat.color = new Color(0.3f, 1f, 0.6f);
        }
        else if (shotType == 1)
        {
            flyDuration = 0.45f * (1f - 0.25f * power);
            flyArc = 0.8f;
            cpuWillMiss = Random.value < 0.55f + 0.3f * power;
        }
        else if (shotType == 3)
        {
            flyDuration = 0.9f;
            flyArc = 1.6f;
            // Drop works when the opponent is deep in their court
            Vector3 oppPos = toPlayer ? playerFig.root.transform.position : cpuFig.root.transform.position;
            float oppDepth = Mathf.Abs(oppPos.z);
            cpuWillMiss = Random.value < (oppDepth > 4f ? 0.55f : 0.15f);
        }
        else
        {
            flyDuration = 1.15f * (1f - 0.35f * power);
            flyArc = 3f;
            cpuWillMiss = Random.value < 0.25f + 0.3f * power;
        }

        // PHASE 2 feint resolution (player 1 shots against the CPU)
        if (!toPlayer && !twoPlayer)
        {
            if (pendingFeint)
            {
                feintStreak++;
                cpuReactDelay = feintStreak >= 3 ? 0.08f : (feintStreak == 2 ? 0.22f : 0.35f);
                if (charType1 == 4) cpuReactDelay += 0.15f;
                if (Random.value < 0.25f) cpuWillMiss = true;
                message = feintStreak >= 3 ? "フェイント…読まれている！" : "フェイント成功！";
            }
            else
            {
                feintStreak = 0;
                cpuReactDelay = 0f;
            }
        }
        pendingFeint = false;

        // PHASE 5: an adapted CPU sometimes saves shots of the type it is watching for
        if (!toPlayer && !twoPlayer && shotType == cpuAdaptType && cpuWillMiss && Random.value < 0.6f)
        {
            cpuWillMiss = false;
        }
        flying = true;

        // Online: publish this shot so the opponent's client can replay it mirrored
        if (onlineMatch && netSync != null)
        {
            netSync.PublishShot(iAmP1 ? 1 : 2, shotType, flyTarget, phantomRealTarget, mirageFakeTarget, flyDuration, flyArc);
        }
    }

    float DistanceXZ(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    async void StartOnline()
    {
        if (runner != null) return;
        onlineStatus = "接続中...";
        GameObject go = new GameObject("NetworkRunner");
        runner = go.AddComponent<NetworkRunner>();
        NetworkSceneManagerDefault sceneManager = go.AddComponent<NetworkSceneManagerDefault>();
        StartGameResult result = await runner.StartGame(new StartGameArgs
        {
            GameMode = GameMode.Shared,
            SessionName = "room1",
            SceneManager = sceneManager
        });
        if (!result.Ok)
        {
            onlineStatus = "接続失敗: " + result.ShutdownReason;
        }
    }

    void StartOnlineMatch()
    {
        int minId = int.MaxValue;
        foreach (PlayerRef p in runner.ActivePlayers)
        {
            if (p.PlayerId < minId) minId = p.PlayerId;
        }
        iAmP1 = runner.LocalPlayer.PlayerId == minId;
        onlineMatch = true;
        inStartScreen = false;
        ResetMatch();
        flying = false;
        if (shuttle != null) shuttle.SetActive(true);
        message = iAmP1 ? "オンライン対戦！ あなたは1P" : "オンライン対戦！ あなたは2P";
        myServe = iAmP1;
        serveTimer = 1.5f;
        if (netSync != null)
        {
            lastShotSeq = netSync.ShotSeq;
            lastPointSeq = netSync.PointSeq;
            lastResetSeq = netSync.ResetSeq;
        }
        else
        {
            lastShotSeq = -1;
            lastPointSeq = -1;
            lastResetSeq = -1;
        }
        SpawnNetSync();
    }

    async void SpawnNetSync()
    {
        if (!iAmP1) { syncStatus = "2P側はスポーンしない"; return; }
        if (netSync != null)
        {
            // Reuse the existing sync object and reset the match state for both players
            netSync.PublishReset();
            syncStatus = "リセット送信OK";
            return;
        }
        if (netSyncPrefab == null) { syncStatus = "プレハブ未設定"; return; }
        if (runner == null) { syncStatus = "ランナーなし"; return; }
        syncStatus = "スポーン中...";
        try
        {
            NetworkObject obj = await runner.SpawnAsync(netSyncPrefab, Vector3.zero, Quaternion.identity, runner.LocalPlayer);
            if (obj != null)
            {
                netSync = obj.GetComponent<NetSync>();
                syncStatus = "スポーンOK";
                netSync.PublishReset();
            }
            else syncStatus = "スポーン結果なし";
        }
        catch (System.Exception ex)
        {
            syncStatus = "スポーン失敗: " + ex.Message;
        }
    }

    void UpdateOnline()
    {
        MovePlayer1();
        UpdateCharge();
        ApplyChargePose(playerFig, chargeType1 >= 0, shownType1);
        UpdateAwakening();
        AnimateFigure(playerFig, 1f);
        AnimateFigure(cpuFig, -1f);
        if (netSync == null)
        {
            netSync = FindObjectOfType<NetSync>();
            if (netSync == null) return;
            syncStatus = "相手のを発見OK";
            if (lastShotSeq < 0)
            {
                lastShotSeq = netSync.ShotSeq;
                lastPointSeq = netSync.PointSeq;
                lastResetSeq = netSync.ResetSeq;
            }
        }
        netSync.SetPosLocal(iAmP1 ? 1 : 2, playerFig.root.transform.position);
        Vector3 rp = iAmP1 ? netSync.P2Pos : netSync.P1Pos;
        Vector3 oppTarget = new Vector3(-rp.x, 0f, -rp.z);
        Vector3 oppCur = cpuFig.root.transform.position;
        if ((oppCur - oppTarget).sqrMagnitude > 9f)
        {
            cpuFig.root.transform.position = oppTarget;
        }
        else
        {
            float k = 1f - Mathf.Exp(-18f * Time.deltaTime);
            cpuFig.root.transform.position = Vector3.Lerp(oppCur, oppTarget, k);
        }
        UpdateOnlineShuttle();
        syncStatus = "自分 " + (iAmP1 ? "1P" : "2P")
            + " shot受信 " + lastShotSeq + "/" + netSync.ShotSeq
            + " from " + netSync.ShotFrom
            + " 飛行 " + (flying ? "中" : "なし")
            + " 自分宛 " + (toPlayerSide ? "YES" : "NO")
            + " サーブ権 " + (myServe ? "あり" : "なし")
            + " 点数seq " + lastPointSeq + "/" + netSync.PointSeq;
    }

    void UpdateOnlineShuttle()
    {
        if (netSync == null) return;
        int myAbs = iAmP1 ? 1 : 2;

        // Match reset event (either player pressed R after game over)
        if (netSync.ResetSeq != lastResetSeq)
        {
            lastResetSeq = netSync.ResetSeq;
            lastShotSeq = netSync.ShotSeq;
            lastPointSeq = netSync.PointSeq;
            ResetMatch();
            playerScore = 0;
            cpuScore = 0;
            gameOver = false;
            flying = false;
            myServe = iAmP1;
            serveTimer = 1.5f;
            message = "オンライン対戦！ あなたは" + (iAmP1 ? "1P" : "2P");
        }
        if (gameOver)
        {
            if (Input.GetKeyDown(KeyCode.R)) netSync.PublishReset();
            return;
        }

        // Point event: scores are absolute, map them to my screen
        if (netSync.PointSeq != lastPointSeq)
        {
            lastPointSeq = netSync.PointSeq;
            playerScore = iAmP1 ? netSync.ScoreP1 : netSync.ScoreP2;
            cpuScore = iAmP1 ? netSync.ScoreP2 : netSync.ScoreP1;
            bool iScored = netSync.LastScorer == myAbs;
            flying = false;
            phantomActive = false;
            mirageActive = false;
            landingMarker.SetActive(false);
            if (playerScore >= 5 || cpuScore >= 5)
            {
                gameOver = true;
                message = playerScore >= 5 ? "あなたの勝ち！ Rで再戦" : "相手の勝ち… Rで再戦";
                return;
            }
            message = iScored ? "あなたの点！" : "相手の点！";
            myServe = iScored;
            serveTimer = 1.5f;
        }

        // Incoming shot event from the opponent: replay the flight mirrored
        if (netSync.ShotSeq != lastShotSeq)
        {
            lastShotSeq = netSync.ShotSeq;
            if (netSync.ShotFrom != myAbs)
            {
                ReceiveOnlineShot();
            }
        }

        // I serve the next rally (the point winner serves)
        if (myServe && !flying)
        {
            serveTimer -= Time.deltaTime;
            if (serveTimer <= 0f)
            {
                myServe = false;
                SendTo(false, 0, 0f, 0f, 0f, 100f);
            }
        }

        if (!flying)
        {
            landingMarker.SetActive(false);
            return;
        }

        // Advance the flight (same for my outgoing shot and the incoming one)
        flyTime += Time.deltaTime;
        float t = Mathf.Clamp01(flyTime / flyDuration);
        if (phantomActive && !phantomSwitched && t >= 0.55f)
        {
            phantomSwitched = true;
            flyStart = shuttle.transform.position;
            flyTarget = phantomRealTarget;
            flyTime = 0f;
            flyDuration = 0.32f;
            flyArc = 0.25f;
            t = 0f;
        }
        Vector3 pos = Vector3.Lerp(flyStart, flyTarget, t);
        pos.y = Mathf.Lerp(1.2f, 0.2f, t) + Mathf.Sin(t * Mathf.PI) * flyArc;
        shuttle.transform.position = pos;
        shadow.transform.position = new Vector3(pos.x, 0.06f, pos.z);
        landingMarker.SetActive(true);
        float pulse = 1f + Mathf.Sin(Time.time * 10f) * 0.15f;
        landingMarker.transform.localScale = new Vector3(pulse, 0.04f, pulse);
        Vector3 markerPos = mirageActive ? mirageFakeTarget : flyTarget;
        landingMarker.transform.position = new Vector3(markerPos.x, 0.05f, markerPos.z);
        Vector3 dir = pos - prevShuttlePos;
        if (dir.sqrMagnitude > 0.0001f)
        {
            shuttle.transform.rotation = Quaternion.LookRotation(dir);
        }
        prevShuttlePos = pos;

        // My special moves while the shuttle is coming to me
        if (toPlayerSide)
        {
            int spType = -1;
            if (Input.GetKeyDown(KeyCode.Z) || touchDown[2]) spType = 2;
            if (Input.GetKeyDown(KeyCode.V) || touchDown[4]) spType = 4;
            if (Input.GetKeyDown(KeyCode.B) || touchDown[5]) spType = 5;
            if (spType >= 0 && special1 >= 50f
                && DistanceXZ(playerFig.root.transform.position, pos) < 2.1f)
            {
                bool maxVer = special1 >= 100f;
                special1 = maxVer ? 0f : special1 - 50f;
                message = SpecialName(spType) + (maxVer ? " MAX!" : "") + "（あなた）";
                SendSpecial(false, spType, maxVer, P1AimX(), P1AimZ(), stamina1);
                return;
            }
        }

        if (t >= 1f)
        {
            flying = false;
            phantomActive = false;
            mirageActive = false;
            landingMarker.SetActive(false);
            if (toPlayerSide)
            {
                // I could not return it, so the opponent scores. The receiver judges the point.
                int s1 = netSync.ScoreP1;
                int s2 = netSync.ScoreP2;
                if (myAbs == 1) s2++; else s1++;
                netSync.PublishPoint(s1, s2, myAbs == 1 ? 2 : 1);
            }
            // If it was my own shot flying out, the opponent judges on their side.
        }
    }

    void ReceiveOnlineShot()
    {
        int type = netSync.ShotType;
        Vector3 oppPos = cpuFig.root.transform.position;
        flyStart = new Vector3(oppPos.x, 1.2f, oppPos.z);
        flyTarget = new Vector3(-netSync.ShotTarget.x, 0.2f, -netSync.ShotTarget.z);
        phantomRealTarget = new Vector3(-netSync.ShotPhantom.x, 0.2f, -netSync.ShotPhantom.z);
        mirageFakeTarget = new Vector3(-netSync.ShotMirage.x, 0.2f, -netSync.ShotMirage.z);
        flyDuration = netSync.ShotDuration;
        flyArc = netSync.ShotArc;
        flyTime = 0f;
        toPlayerSide = true;
        phantomActive = type == 4;
        phantomSwitched = false;
        mirageActive = type == 5;
        if (type == 2) featherMat.color = new Color(1f, 0.4f, 0f);
        else if (type == 4) featherMat.color = new Color(0.7f, 0.3f, 1f);
        else if (type == 5) featherMat.color = new Color(0.3f, 1f, 0.6f);
        else featherMat.color = Color.white;
        bool bhOnline = flyStart.x < oppPos.x - 0.45f;
        StartSwing(cpuFig, type, bhOnline);
        if (DistanceXZ(flyStart, oppPos) > 1.6f || type == 3) cpuFig.lungeT = 0f;
        playerFig.splitT = 0f;
        shuttle.SetActive(true);
        shuttle.transform.position = flyStart;
        prevShuttlePos = flyStart;
        flying = true;
    }

    // ---------- Dedicated UI (code-built styles, no assets) ----------
    private bool uiInit = false;
    private Texture2D texPanel, texPanelDark, texBarBg, texCyan, texOrange, texGreen, texRed, texGold;
    private GUIStyle titleStyle, subTitleStyle, btnStyle, scoreStyle, nameStyle, msgStyle, bigMsgStyle, smallStyle, gaugeLabelStyle, centerLabelStyle, touchLabelStyle;
    private Texture2D texCircle;

    static Texture2D MakeTex(float r, float g, float b, float a)
    {
        Texture2D t = new Texture2D(1, 1);
        t.SetPixel(0, 0, new Color(r, g, b, a));
        t.Apply();
        return t;
    }

    void InitUI()
    {
        if (uiInit) return;
        uiInit = true;
        texPanel = MakeTex(0.05f, 0.09f, 0.2f, 0.88f);
        texPanelDark = MakeTex(0.02f, 0.04f, 0.1f, 0.75f);
        texBarBg = MakeTex(0.1f, 0.12f, 0.18f, 0.9f);
        texCyan = MakeTex(0f, 0.9f, 1f, 1f);
        texOrange = MakeTex(1f, 0.55f, 0.15f, 1f);
        texGreen = MakeTex(0.3f, 0.95f, 0.45f, 1f);
        texRed = MakeTex(0.95f, 0.3f, 0.3f, 1f);
        texGold = MakeTex(1f, 0.8f, 0.2f, 1f);

        titleStyle = new GUIStyle();
        titleStyle.fontSize = 62;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.normal.textColor = Color.white;

        subTitleStyle = new GUIStyle();
        subTitleStyle.fontSize = 18;
        subTitleStyle.alignment = TextAnchor.MiddleCenter;
        subTitleStyle.normal.textColor = new Color(0.6f, 0.85f, 1f);

        btnStyle = new GUIStyle(GUI.skin.button);
        btnStyle.fontSize = 22;
        btnStyle.fontStyle = FontStyle.Bold;
        btnStyle.normal.background = MakeTex(0.07f, 0.16f, 0.35f, 1f);
        btnStyle.normal.textColor = Color.white;
        btnStyle.hover.background = MakeTex(0f, 0.55f, 0.75f, 1f);
        btnStyle.hover.textColor = Color.white;
        btnStyle.active.background = MakeTex(0f, 0.75f, 0.95f, 1f);
        btnStyle.active.textColor = Color.white;

        scoreStyle = new GUIStyle();
        scoreStyle.fontSize = 46;
        scoreStyle.fontStyle = FontStyle.Bold;
        scoreStyle.alignment = TextAnchor.MiddleCenter;
        scoreStyle.normal.textColor = Color.white;

        nameStyle = new GUIStyle();
        nameStyle.fontSize = 19;
        nameStyle.fontStyle = FontStyle.Bold;
        nameStyle.normal.textColor = Color.white;

        msgStyle = new GUIStyle();
        msgStyle.fontSize = 30;
        msgStyle.fontStyle = FontStyle.Bold;
        msgStyle.alignment = TextAnchor.MiddleCenter;
        msgStyle.normal.textColor = Color.white;

        bigMsgStyle = new GUIStyle();
        bigMsgStyle.fontSize = 46;
        bigMsgStyle.fontStyle = FontStyle.Bold;
        bigMsgStyle.alignment = TextAnchor.MiddleCenter;
        bigMsgStyle.normal.textColor = new Color(1f, 0.9f, 0.4f);

        smallStyle = new GUIStyle();
        smallStyle.fontSize = 14;
        smallStyle.normal.textColor = new Color(0.75f, 0.82f, 0.95f);

        gaugeLabelStyle = new GUIStyle();
        gaugeLabelStyle.fontSize = 15;
        gaugeLabelStyle.fontStyle = FontStyle.Bold;
        gaugeLabelStyle.normal.textColor = Color.white;

        centerLabelStyle = new GUIStyle();
        centerLabelStyle.fontSize = 16;
        centerLabelStyle.alignment = TextAnchor.MiddleCenter;
        centerLabelStyle.normal.textColor = new Color(0.85f, 0.9f, 1f);

        touchLabelStyle = new GUIStyle();
        touchLabelStyle.fontSize = 15;
        touchLabelStyle.fontStyle = FontStyle.Bold;
        touchLabelStyle.alignment = TextAnchor.MiddleCenter;
        touchLabelStyle.normal.textColor = Color.white;

        Font jpFont = Resources.Load<Font>("NotoSansJP");
        if (jpFont != null)
        {
            titleStyle.font = jpFont;
            subTitleStyle.font = jpFont;
            btnStyle.font = jpFont;
            scoreStyle.font = jpFont;
            nameStyle.font = jpFont;
            msgStyle.font = jpFont;
            bigMsgStyle.font = jpFont;
            smallStyle.font = jpFont;
            gaugeLabelStyle.font = jpFont;
            centerLabelStyle.font = jpFont;
            touchLabelStyle.font = jpFont;
            GUI.skin.font = jpFont;
        }

        texCircle = new Texture2D(128, 128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(64, 64));
                float a = Mathf.Clamp01((62f - d) / 6f);
                texCircle.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        texCircle.Apply();
    }

    void DrawBar(float x, float y, float w, float frac, Texture2D fill)
    {
        GUI.DrawTexture(new Rect(x, y, w, 14), texBarBg);
        float fw = Mathf.Clamp01(frac) * (w - 4);
        if (fw > 1f) GUI.DrawTexture(new Rect(x + 2, y + 2, fw, 10), fill);
    }

    void DrawTouchButton(int idx, string label, Color tint, bool held)
    {
        Rect r = TouchBtnRect(idx);
        GUI.color = new Color(tint.r, tint.g, tint.b, held ? 0.95f : 0.55f);
        GUI.DrawTexture(r, texCircle);
        GUI.color = Color.white;
        GUI.Label(r, label, touchLabelStyle);
    }

    void DrawTouchControls()
    {
        if (inStartScreen) return;
        if (!Input.touchSupported && !Application.isEditor) return;

        // Joystick (bottom left)
        float js = Mathf.Min(Screen.width, Screen.height) * 0.21f;
        Vector2 basePos = stickActive ? stickOrigin : new Vector2(js * 0.85f, Screen.height - js * 0.85f);
        GUI.color = new Color(1f, 1f, 1f, stickActive ? 0.35f : 0.18f);
        GUI.DrawTexture(new Rect(basePos.x - js * 0.75f, basePos.y - js * 0.75f, js * 1.5f, js * 1.5f), texCircle);
        Vector2 knobPos = stickActive ? stickKnob : basePos;
        GUI.color = new Color(0f, 0.9f, 1f, stickActive ? 0.8f : 0.3f);
        GUI.DrawTexture(new Rect(knobPos.x - js * 0.32f, knobPos.y - js * 0.32f, js * 0.64f, js * 0.64f), texCircle);
        GUI.color = Color.white;

        // Shot buttons (bottom right)
        DrawTouchButton(0, "クリア", new Color(0f, 0.75f, 0.95f), touchHeld[0]);
        DrawTouchButton(1, "スマッシュ", new Color(1f, 0.5f, 0.15f), touchHeld[1]);
        DrawTouchButton(3, "ドロップ", new Color(0.35f, 0.9f, 0.45f), touchHeld[3]);
        DrawTouchButton(6, "ダッシュ", new Color(0.6f, 0.65f, 0.75f), touchDash);

        // Special buttons (small, above the shot cluster; dim until the gauge is ready)
        bool spReady = special1 >= 50f;
        Color dim = new Color(0.4f, 0.4f, 0.45f);
        DrawTouchButton(2, "サンダー", spReady ? new Color(1f, 0.8f, 0.2f) : dim, touchHeld[2]);
        DrawTouchButton(4, "ファントム", spReady ? new Color(0.7f, 0.35f, 1f) : dim, touchHeld[4]);
        DrawTouchButton(5, "ミラージュ", spReady ? new Color(0.3f, 1f, 0.6f) : dim, touchHeld[5]);
    }

    void OnGUI()
    {
        InitUI();
        float W = Screen.width;
        float H = Screen.height;

        // ---------- Start screen ----------
        if (inStartScreen)
        {
            float pw = 560f, ph = 540f;
            float px = W / 2 - pw / 2, py = H / 2 - ph / 2;
            GUI.DrawTexture(new Rect(px, py, pw, ph), texPanel);
            GUI.DrawTexture(new Rect(px, py, pw, 6), texCyan);

            GUI.Label(new Rect(px, py + 26, pw, 80), "PARTY", titleStyle);
            GUI.Label(new Rect(px, py + 100, pw, 80), "BADMINTON", titleStyle);
            GUI.Label(new Rect(px, py + 186, pw, 30), "オンライン対戦バドミントン", subTitleStyle);

            float bw = 320f, bh = 56f, bx = W / 2 - bw / 2;
            float by = py + 238;
            if (GUI.Button(new Rect(bx, by, bw, bh), "CPU戦", btnStyle))
            {
                twoPlayer = false;
                inStartScreen = false;
                ResetMatch();
            }
            if (GUI.Button(new Rect(bx, by + 72, bw, bh), "2人対戦", btnStyle))
            {
                twoPlayer = true;
                inStartScreen = false;
                ResetMatch();
            }
            if (GUI.Button(new Rect(bx, by + 144, bw, bh), "オンライン接続", btnStyle))
            {
                StartOnline();
            }

            string status = onlineStatus;
            if (runner != null && runner.IsConnectedToServer && runner.SessionInfo != null)
            {
                status = "ルーム参加中: " + runner.SessionInfo.PlayerCount + "人";
            }
            float sy = by + 216;
            if (status != "")
            {
                GUI.Label(new Rect(px, sy, pw, 26), status, centerLabelStyle);
                sy += 30;
            }
            if (runner != null && runner.IsConnectedToServer && runner.SessionInfo != null && runner.SessionInfo.PlayerCount >= 2)
            {
                if (GUI.Button(new Rect(bx, sy, bw, bh), "オンライン対戦スタート", btnStyle))
                {
                    StartOnlineMatch();
                }
                sy += 66;
            }
            if (GUI.Button(new Rect(px + 30, py + ph - 108, 230, 38), "1Pキャラ変更", btnStyle)) SetCharType(0, (charType1 + 1) % 6);
            if (GUI.Button(new Rect(px + pw - 260, py + ph - 108, 230, 38), "相手キャラ変更", btnStyle)) SetCharType(1, (charType2 + 1) % 6);
            GUI.Label(new Rect(px, py + ph - 58, pw, 24), "1P: " + charNames[charType1] + "　/　相手: " + charNames[charType2], centerLabelStyle);
            GUI.Label(new Rect(px, py + ph - 32, pw, 24), "T / Y: キャラ変更", centerLabelStyle);
            return;
        }

        string rightName = onlineMatch ? "相手" : (twoPlayer ? "2P" : "CPU");

        // ---------- Scoreboard (top center) ----------
        float sw = 470f;
        GUI.DrawTexture(new Rect(W / 2 - sw / 2, 10, sw, 66), texPanel);
        GUI.DrawTexture(new Rect(W / 2 - sw / 2, 10, sw, 4), texCyan);
        GUI.Label(new Rect(W / 2 - sw / 2 + 18, 20, 130, 30), "YOU", nameStyle);
        GUI.Label(new Rect(W / 2 - sw / 2 + 18, 46, 130, 22), charNames[charType1], smallStyle);
        GUI.Label(new Rect(W / 2 - 80, 12, 160, 60), playerScore + " - " + cpuScore, scoreStyle);
        nameStyle.alignment = TextAnchor.UpperRight;
        GUI.Label(new Rect(W / 2 + sw / 2 - 148, 20, 130, 30), rightName, nameStyle);
        nameStyle.alignment = TextAnchor.UpperLeft;
        GUI.Label(new Rect(W / 2 + sw / 2 - 148, 46, 130, 22), "", smallStyle);
        smallStyle.alignment = TextAnchor.UpperRight;
        GUI.Label(new Rect(W / 2 + sw / 2 - 148, 46, 130, 22), onlineMatch ? "" : charNames[charType2], smallStyle);
        smallStyle.alignment = TextAnchor.UpperLeft;

        // ---------- Message (center, under the scoreboard) ----------
        if (message != "")
        {
            GUI.DrawTexture(new Rect(W / 2 - 390, 88, 780, 58), texPanelDark);
            GUI.Label(new Rect(W / 2 - 390, 92, 780, 52), message, gameOver ? bigMsgStyle : msgStyle);
        }

        // ---------- Player gauges (top left) ----------
        float gx = 16f, gy = 12f, gw = 252f;
        GUI.DrawTexture(new Rect(gx, gy, gw, 92), texPanelDark);
        GUI.Label(new Rect(gx + 12, gy + 8, gw - 24, 22), "必殺ゲージ " + (int)special1 + "%" + (special1 >= 100f ? " MAX!" : (special1 >= 50f ? " 発動OK!" : "")), gaugeLabelStyle);
        DrawBar(gx + 12, gy + 32, gw - 24, special1 / 100f, special1 >= 100f ? texGold : texCyan);
        GUI.Label(new Rect(gx + 12, gy + 50, gw - 24, 22), "体力 " + (int)stamina1, gaugeLabelStyle);
        DrawBar(gx + 12, gy + 74, gw - 24, stamina1 / 100f, stamina1 < 25f ? texRed : texGreen);
        float ly = gy + 112;
        if (awakenTime1 > 0f)
        {
            GUI.Label(new Rect(gx + 4, ly, 300, 24), "覚醒中！ あと" + (int)awakenTime1 + "秒", gaugeLabelStyle);
            ly += 26;
        }

        // ---------- Opponent gauges (local 2P only, top right) ----------
        if (twoPlayer && !onlineMatch)
        {
            float ox = W - 16f - gw;
            GUI.DrawTexture(new Rect(ox, gy, gw, 92), texPanelDark);
            GUI.Label(new Rect(ox + 12, gy + 8, gw - 24, 22), "必殺ゲージ " + (int)special2 + "%" + (special2 >= 100f ? " MAX!" : (special2 >= 50f ? " 発動OK!" : "")), gaugeLabelStyle);
            DrawBar(ox + 12, gy + 32, gw - 24, special2 / 100f, special2 >= 100f ? texGold : texOrange);
            GUI.Label(new Rect(ox + 12, gy + 50, gw - 24, 22), "体力 " + (int)stamina2, gaugeLabelStyle);
            DrawBar(ox + 12, gy + 74, gw - 24, stamina2 / 100f, stamina2 < 25f ? texRed : texGreen);
            if (awakenTime2 > 0f)
            {
                GUI.Label(new Rect(ox + 4, ly, 300, 24), "2P 覚醒中！ あと" + (int)awakenTime2 + "秒", gaugeLabelStyle);
            }
        }
        else if (awakenTime2 > 0f)
        {
            GUI.Label(new Rect(gx + 4, ly, 320, 24), rightName + " 覚醒中！ あと" + (int)awakenTime2 + "秒", gaugeLabelStyle);
        }

        // ---------- Bottom-left info ----------
        float byy = H - 34;
        if (onlineMatch)
        {
            GUI.Label(new Rect(16, byy - 24, 1100, 22), "同期状態: " + syncStatus, smallStyle);
        }
        string analysis = "";
        if (!twoPlayer && !onlineMatch)
        {
            analysis = WeaknessText(0);
            if (cpuAdaptType >= 0) analysis = "CPU警戒中: " + TypeName(cpuAdaptType);
            if (feintStreak >= 3) analysis = "CPUがフェイントを警戒中…";
        }
        else if (twoPlayer)
        {
            analysis = WeaknessText(0);
            string w1 = WeaknessText(1);
            if (w1 != "") analysis = analysis == "" ? w1 : analysis + " / " + w1;
        }
        if (analysis != "") GUI.Label(new Rect(16, byy, 760, 22), analysis, smallStyle);

        // ---------- Touch controls ----------
        DrawTouchControls();

        // ---------- Help ----------
        if (showHelp)
        {
            float hw = 820f, hh = 170f;
            GUI.DrawTexture(new Rect(W / 2 - hw / 2, H / 2 - hh / 2, hw, hh), texPanel);
            GUI.Label(new Rect(W / 2 - hw / 2 + 24, H / 2 - hh / 2 + 18, hw - 48, 26), "1P: WASD移動, Shift=ダッシュ, スペース=クリア, X=スマッシュ, C=ドロップ, Z/V/B=必殺, T=キャラ変更", centerLabelStyle);
            GUI.Label(new Rect(W / 2 - hw / 2 + 24, H / 2 - hh / 2 + 52, hw - 48, 26), "2P: 矢印移動, 右Shift=ダッシュ, Enter=クリア, /=スマッシュ, .=ドロップ, ,/N/M=必殺, Y=キャラ変更", centerLabelStyle);
            GUI.Label(new Rect(W / 2 - hw / 2 + 24, H / 2 - hh / 2 + 86, hw - 48, 26), "打ち方: キーを押して離すと打つ。長押しでチャージ（強いショット＋ブレ減少）", centerLabelStyle);
            GUI.Label(new Rect(W / 2 - hw / 2 + 24, H / 2 - hh / 2 + 120, hw - 48, 26), "モード: 1=CPU戦, 2=2人対戦, R=再戦, Esc=タイトル, H=ヘルプ表示/非表示", centerLabelStyle);
        }
    }
}
