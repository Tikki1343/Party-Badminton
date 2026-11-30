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
    private bool serveWait = false;
    private bool serverIsP1 = true;
    private int serveSwingOverride = -1;
    private bool serveTargetActive = false;
    private float serveTargetX = 0f;
    private float serveTargetZ = 5f;
    private bool lastServeWasServe = false;
    private float lastServeServerX = 0f;
    private bool expectServe = false;
    private bool lastPointWasFault = false;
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
    private GameObject guardRing1;
    private GameObject guardRing2;
    private float guardTime1 = 0f;
    private float guardTime2 = 0f;
    private bool guardMax1 = false;
    private bool guardMax2 = false;
    // Character-specific specials: [character, slot] -> move id (Z = slot 0, V = slot 1)
    private readonly int[,] charMoves = new int[6, 2]
    {
        { 10, 11 }, { 18, 12 }, { 15, 16 }, { 13, 14 }, { 5, 17 }, { 19, 20 }
    };
    private float ironWallTime1 = 0f, ironWallTime2 = 0f;
    private float syncTime1 = 0f, syncTime2 = 0f;
    private int comboLeft1 = 0, comboLeft2 = 0, comboTotal1 = 3, comboTotal2 = 3;
    private bool stepArmed1 = false, stepArmed2 = false, stepMax1 = false, stepMax2 = false;
    private bool stepUsedFlight = false;
    private int incomingType = -1;
    private float curveBend = 0f;
    private float shakeTime = 0f;
    private GameObject syncRing1, syncRing2, ironRing1, ironRing2, burstRing;
    private float burstT = 0f;
    private Vector3 burstPos;
    private GameObject[] ghosts = new GameObject[6];
    private float[] ghostT = new float[6];
    private float oppGuardDisplay = 0f;
    private int lastGuardSeq = 0;
    private AudioClip clipGuard;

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
        playerFig = MakePlayer("Player", new Vector3(0f, 0f, -5f), charType1, true);
        cpuFig = MakePlayer("CPU", new Vector3(0f, 0f, 5f), charType2, false);

        // Charge rings under each player
        chargeRing1 = MakeRing(new Color(0f, 0.9f, 1f));
        chargeRing2 = MakeRing(new Color(1f, 0.6f, 0f));

        // Awakening aura rings (gold)
        auraRing1 = MakeRing(new Color(1f, 0.85f, 0.1f));
        auraRing2 = MakeRing(new Color(1f, 0.85f, 0.1f));
        guardRing1 = MakeRing(new Color(0.3f, 1f, 0.45f));
        guardRing2 = MakeRing(new Color(0.3f, 1f, 0.45f));
        syncRing1 = MakeRing(new Color(1f, 0.95f, 0.8f));
        syncRing2 = MakeRing(new Color(1f, 0.95f, 0.8f));
        ironRing1 = MakeRing(new Color(0.2f, 0.9f, 0.8f));
        ironRing2 = MakeRing(new Color(0.2f, 0.9f, 0.8f));
        burstRing = MakeRing(new Color(1f, 0.5f, 0.15f));
        burstRing.SetActive(false);
        for (int i = 0; i < ghosts.Length; i++)
        {
            GameObject g = new GameObject("Ghost" + i);
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.transform.SetParent(g.transform);
            body.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            body.transform.localScale = new Vector3(0.55f, 0.75f, 0.55f);
            SetMat(body, new Color(0.65f, 0.9f, 1f));
            Collider bc = body.GetComponent<Collider>();
            if (bc != null) Destroy(bc);
            g.SetActive(false);
            ghosts[i] = g;
        }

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
            cam.backgroundColor = new Color(0.03f, 0.04f, 0.09f);
        }

        InitAudio();
        BuildStadium();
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

    // ---------- Character visuals (per type; gameplay stats unchanged) ----------
    struct CharSpec
    {
        public Color main, accent, skin, hair;
        public float width;
        public bool longSleeve, asym;
    }

    CharSpec SpecFor(int type)
    {
        CharSpec sp = new CharSpec();
        sp.skin = new Color(1f, 0.85f, 0.7f);
        sp.hair = new Color(0.16f, 0.1f, 0.06f);
        sp.width = 1f;
        if (type == 0) { // POWER: big, red/black, short hair
            sp.main = new Color(0.82f, 0.12f, 0.15f); sp.accent = new Color(0.07f, 0.07f, 0.09f);
            sp.skin = new Color(0.96f, 0.72f, 0.55f); sp.width = 1.38f;
        } else if (type == 1) { // SPEED: slim, blue/white
            sp.main = new Color(0.15f, 0.45f, 0.95f); sp.accent = new Color(0.95f, 0.97f, 1f);
            sp.hair = new Color(0.5f, 0.34f, 0.16f); sp.width = 0.84f;
        } else if (type == 2) { // TACTICAL: purple/silver, long hair
            sp.main = new Color(0.45f, 0.2f, 0.75f); sp.accent = new Color(0.78f, 0.8f, 0.88f);
            sp.hair = new Color(0.25f, 0.16f, 0.3f); sp.width = 0.92f;
        } else if (type == 3) { // DEFENSE: sturdy, green/black, long sleeves + headband
            sp.main = new Color(0.1f, 0.52f, 0.3f); sp.accent = new Color(0.07f, 0.09f, 0.08f);
            sp.skin = new Color(0.93f, 0.7f, 0.52f); sp.width = 1.16f; sp.longSleeve = true;
        } else if (type == 4) { // TRICKSTER: orange/black, spiky hair, asymmetric kit
            sp.main = new Color(1f, 0.5f, 0.1f); sp.accent = new Color(0.08f, 0.08f, 0.1f);
            sp.hair = new Color(1f, 0.45f, 0.08f); sp.width = 0.96f; sp.asym = true;
        } else { // ALL ROUNDER: white/navy
            sp.main = new Color(0.94f, 0.95f, 0.98f); sp.accent = new Color(0.1f, 0.16f, 0.42f);
            sp.hair = new Color(0.35f, 0.22f, 0.12f); sp.width = 1f;
        }
        return sp;
    }

    GameObject Part(PrimitiveType pt, Transform parent, Vector3 lp, Vector3 ls, Color c, bool shadow = true)
    {
        GameObject go = GameObject.CreatePrimitive(pt);
        go.transform.SetParent(parent);
        go.transform.localPosition = lp;
        go.transform.localScale = ls;
        SetMat(go, c);
        if (!shadow)
        {
            Renderer r = go.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return go;
    }

    Transform MakeArm(GameObject root, Vector3 shoulderPos, CharSpec sp, Color sleeveColor, Color team)
    {
        Transform pivot = MakeLimb(root, shoulderPos, 0.65f, 0.095f, sp.longSleeve ? sp.main : sp.skin);
        GameObject sleeve = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        sleeve.transform.SetParent(pivot);
        sleeve.transform.localPosition = new Vector3(0f, -0.16f, 0f);
        sleeve.transform.localScale = new Vector3(0.15f, 0.17f, 0.15f);
        SetMat(sleeve, sleeveColor);
        Part(PrimitiveType.Cylinder, pivot, new Vector3(0f, -0.55f, 0f), new Vector3(0.115f, 0.05f, 0.115f), team, false);
        Part(PrimitiveType.Sphere, pivot, new Vector3(0f, -0.68f, 0f), new Vector3(0.11f, 0.11f, 0.11f), sp.skin, false);
        return pivot;
    }

    Transform MakeLeg(GameObject root, Vector3 hipPos, CharSpec sp, Color team)
    {
        Transform pivot = MakeLimb(root, hipPos, 0.75f, 0.11f, sp.skin);
        Part(PrimitiveType.Cube, pivot, new Vector3(0f, -0.76f, 0.05f), new Vector3(0.15f, 0.09f, 0.3f), team, false);
        return pivot;
    }

    StickFigure MakePlayer(string objName, Vector3 pos, int type, bool isP1)
    {
        CharSpec sp = SpecFor(type);
        Color team = isP1 ? new Color(0f, 0.9f, 1f) : new Color(1f, 0.55f, 0.1f);
        StickFigure fig = new StickFigure();
        GameObject root = new GameObject(objName);
        root.transform.position = pos;
        fig.root = root;
        fig.lastPos = pos;
        float w = sp.width;

        // Uniform: shorts + shirt + chest stripe
        Part(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.86f, 0f), new Vector3(0.36f * w, 0.34f, 0.26f), sp.accent);
        Part(PrimitiveType.Cube, root.transform, new Vector3(0f, 1.24f, 0f), new Vector3(0.42f * w, 0.58f, 0.27f), sp.main);
        Part(PrimitiveType.Cube, root.transform, new Vector3(0f, 1.38f, 0.001f), new Vector3(0.43f * w, 0.1f, 0.272f), sp.accent);

        // Head, eyes, hair
        GameObject head = Part(PrimitiveType.Sphere, root.transform, new Vector3(0f, 1.85f, 0f), new Vector3(0.42f, 0.42f, 0.42f), sp.skin);
        fig.headMat = head.GetComponent<Renderer>().material;
        Color eyeC = new Color(0.05f, 0.05f, 0.08f);
        Part(PrimitiveType.Sphere, root.transform, new Vector3(-0.08f, 1.88f, 0.185f), new Vector3(0.05f, 0.07f, 0.03f), eyeC, false);
        Part(PrimitiveType.Sphere, root.transform, new Vector3(0.08f, 1.88f, 0.185f), new Vector3(0.05f, 0.07f, 0.03f), eyeC, false);
        Part(PrimitiveType.Sphere, root.transform, new Vector3(0f, 1.95f, -0.03f), new Vector3(0.45f, 0.3f, 0.45f), sp.hair);
        if (type == 2) Part(PrimitiveType.Cube, root.transform, new Vector3(0f, 1.64f, -0.2f), new Vector3(0.34f, 0.55f, 0.1f), sp.hair);
        if (type == 3) Part(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 1.9f, 0f), new Vector3(0.44f, 0.045f, 0.44f), sp.accent, false);
        if (type == 4)
        {
            for (int i = -1; i <= 1; i++)
            {
                GameObject spike = Part(PrimitiveType.Cube, root.transform, new Vector3(i * 0.11f, 2.13f, -0.02f), new Vector3(0.09f, 0.22f, 0.12f), sp.hair);
                spike.transform.localRotation = Quaternion.Euler(0f, 0f, i * -18f);
            }
        }

        // Arms and legs (TRICKSTER wears an asymmetric left sleeve)
        fig.armL = MakeArm(root, new Vector3(-0.26f * w, 1.5f, 0f), sp, sp.asym ? sp.accent : sp.main, team);
        fig.armR = MakeArm(root, new Vector3(0.26f * w, 1.5f, 0f), sp, sp.main, team);
        fig.legL = MakeLeg(root, new Vector3(-0.13f * w, 0.75f, 0f), sp, team);
        fig.legR = MakeLeg(root, new Vector3(0.13f * w, 0.75f, 0f), sp, team);

        // Racket in the right hand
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

    void RebuildFigure(ref StickFigure fig, string objName, int type, bool isP1)
    {
        Vector3 pos = isP1 ? new Vector3(0f, 0f, -5f) : new Vector3(0f, 0f, 5f);
        float phase = 0f;
        if (fig != null && fig.root != null)
        {
            pos = fig.root.transform.position;
            phase = fig.phase;
            Destroy(fig.root);
        }
        fig = MakePlayer(objName, pos, type, isP1);
        fig.phase = phase;
        fig.lastPos = pos;
    }

    float SwingDur(int t)
    {
        if (t == 6) return 0.42f;
        if (t == 7) return 0.50f;
        if (t == 10) return 0.36f;
        if (t == 11) return 0.55f;
        if (t == 12) return 0.30f;
        if (t == 13) return 0.28f;
        if (t == 15) return 0.40f;
        if (t == 16) return 0.44f;
        if (t == 17) return 0.42f;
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
        if (type == 1 || type == 2 || type == 10) fig.jumpT = 0f;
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
            if (t == 6) { sx = Key4(p, 0.20f, 0.50f, -18f, -48f, -66f, 0f); tw = 6f; }
            else if (t == 7) { sx = Key4(p, 0.18f, 0.50f, -30f, -88f, -125f, 0f); tw = 10f; }
            else if (t == 10) { sx = Key4(p, 0.16f, 0.42f, -195f, -115f, 40f, 0f); tw = 34f; }
            else if (t == 11) { sx = Key4(p, 0.22f, 0.55f, -160f, -60f, -120f, 0f); tw = 14f; }
            else if (t == 12) { sx = Key4(p, 0.15f, 0.45f, -95f, -70f, -35f, 0f); tw = 12f; }
            else if (t == 13) { sx = Key4(p, 0.12f, 0.40f, -120f, -40f, 25f, 0f); tw = 16f; }
            else if (t == 15) { sx = Key4(p, 0.20f, 0.50f, -55f, -38f, -30f, 0f); tw = 4f; }
            else if (t == 16) { sx = Key4(p, 0.18f, 0.50f, -165f, -80f, 15f, 0f); tw = 38f; }
            else if (t == 17) { sx = Key4(p, 0.18f, 0.50f, -140f, -30f, -90f, 0f); tw = -32f; }
            else if (t == 1) { sx = Key4(p, 0.14f, 0.45f, -175f, -105f, 30f, 0f); tw = 24f; }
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
        PlayClick();
        if (playerIdx == 0)
        {
            charType1 = type;
            RebuildFigure(ref playerFig, "Player", type, true);
            message = "1P キャラ: " + charNames[type];
        }
        else
        {
            charType2 = type;
            RebuildFigure(ref cpuFig, "CPU", type, false);
            message = (twoPlayer ? "2P" : "CPU") + " キャラ: " + charNames[type];
        }
    }

    void Awaken(int playerIdx, string reason)
    {
        if (playerIdx == 0)
        {
            if (awakenTime1 > 0f || awakenCool1 > 0f) return;
            awakenTime1 = 12f;
            PlayClip(clipSpecial, 0.45f);
            message = reason + " 1P覚醒！";
        }
        else
        {
            if (awakenTime2 > 0f || awakenCool2 > 0f) return;
            awakenTime2 = 12f;
            PlayClip(clipSpecial, 0.45f);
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

        if (guardTime1 > 0f) guardTime1 -= Time.deltaTime;
        if (guardTime2 > 0f) guardTime2 -= Time.deltaTime;
        if (oppGuardDisplay > 0f) oppGuardDisplay -= Time.deltaTime;
        ShowAura(guardRing1, playerFig.root.transform.position, guardTime1 > 0f);
        ShowAura(guardRing2, cpuFig.root.transform.position, onlineMatch ? oppGuardDisplay > 0f : guardTime2 > 0f);

        if (ironWallTime1 > 0f) ironWallTime1 -= Time.deltaTime;
        if (ironWallTime2 > 0f) ironWallTime2 -= Time.deltaTime;
        if (syncTime1 > 0f) syncTime1 -= Time.deltaTime;
        if (syncTime2 > 0f) syncTime2 -= Time.deltaTime;
        ShowAura(ironRing1, playerFig.root.transform.position, ironWallTime1 > 0f);
        ShowAura(ironRing2, cpuFig.root.transform.position, ironWallTime2 > 0f);
        ShowAura(syncRing1, playerFig.root.transform.position, syncTime1 > 0f || comboLeft1 > 0);
        ShowAura(syncRing2, cpuFig.root.transform.position, syncTime2 > 0f || comboLeft2 > 0);
        for (int i = 0; i < ghosts.Length; i++)
        {
            if (ghostT[i] > 0f)
            {
                ghostT[i] -= Time.deltaTime;
                if (ghostT[i] <= 0f) ghosts[i].SetActive(false);
            }
        }
        if (burstT > 0f)
        {
            burstT -= Time.deltaTime;
            float bs = 1f + (0.45f - burstT) * 7f;
            burstRing.transform.localScale = new Vector3(bs, 0.05f, bs);
            burstRing.transform.position = new Vector3(burstPos.x, 0.05f, burstPos.z);
            if (burstT <= 0f) burstRing.SetActive(false);
        }
    }

    void SpawnGhosts(Vector3 from, Vector3 to)
    {
        int idx = 0;
        for (int i = 0; i < ghosts.Length && idx < 3; i++)
        {
            if (ghostT[i] > 0f) continue;
            ghosts[i].transform.position = Vector3.Lerp(from, to, (idx + 1) * 0.25f);
            ghosts[i].SetActive(true);
            ghostT[i] = 0.35f;
            idx++;
        }
    }

    void StartBurst(Vector3 pos)
    {
        burstPos = pos;
        burstT = 0.45f;
        burstRing.SetActive(true);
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
        // Camera shake (overdrive smash, meteor landing)
        if (shakeTime > 0f)
        {
            shakeTime -= Time.deltaTime;
            Camera cam0 = Camera.main;
            if (cam0 != null)
            {
                Vector3 off = Random.insideUnitSphere * 0.14f * Mathf.Clamp01(shakeTime / 0.3f);
                off.z = 0f;
                cam0.transform.position = new Vector3(off.x, 8f + off.y, -14.5f);
                if (shakeTime <= 0f) cam0.transform.position = new Vector3(0f, 8f, -14.5f);
            }
        }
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
        if (Input.GetKeyDown(KeyCode.Alpha2) && false)
        {
            twoPlayer = true;
            inStartScreen = false;
            ResetMatch();
        }

        // Esc returns to the start screen
        if (Input.GetKeyDown(KeyCode.Escape) && !inStartScreen)
        {
            GoToTitle();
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
        if (!flying) ApplyServePose(myServe ? playerFig : cpuFig);
        ApplyChargePose(cpuFig, chargeType2 >= 0, shownType2);
        if (serveWait) ApplyServePose(serverIsP1 ? playerFig : cpuFig);
        UpdateCharge();
        MoveShuttle();
    }

    void GoToTitle()
    {
        PlayClick();
        inStartScreen = true;
        flying = false;
        message = "";
        onlineMatch = false;
        if (shuttle != null) shuttle.SetActive(true);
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
        guardTime1 = 0f;
        guardTime2 = 0f;
        oppGuardDisplay = 0f;
        ironWallTime1 = 0f;
        ironWallTime2 = 0f;
        syncTime1 = 0f;
        syncTime2 = 0f;
        comboLeft1 = 0;
        comboLeft2 = 0;
        stepArmed1 = false;
        stepArmed2 = false;
        curveBend = 0f;
        awakenCool1 = 0f;
        awakenCool2 = 0f;
        pointStreak1 = 0;
        pointStreak2 = 0;
        rallyHits = 0;
        specialThreat = -1;
        gameOver = false;
        message = "";
        PlayClip(clipWhistle, 0.7f);
        serveTimer = 1f;
        serverIsP1 = true;
        serveWait = true;
        flying = false;
        PlaceServePositions(true);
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
        if (syncTime1 > 0f) speed *= 1.15f;
        if (ironWallTime1 > 0f) speed *= 1.1f;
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
            if (flyTime < cpuReactDelay + CpuLevelReactAdd())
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
        float spd = (awakenTime2 > 0f ? cpuSpeed * 1.2f : cpuSpeed) * MoveMul(charType2) * CpuLevelSpeedMul() * (syncTime2 > 0f ? 1.15f : 1f) * (ironWallTime2 > 0f ? 1.1f : 1f);
        pos = Vector3.MoveTowards(pos, target, spd * Time.deltaTime);
        pos.x = Mathf.Clamp(pos.x, -4.3f, 4.3f);
        pos.z = Mathf.Clamp(pos.z, 0.4f, 14f);
        cpuFig.root.transform.position = pos;
    }

    void TryGuard(int idx)
    {
        if (inStartScreen || gameOver) return;
        if (idx == 0)
        {
            if (special1 < 50f || guardTime1 > 0f) return;
            bool maxVer = special1 >= 100f;
            special1 = maxVer ? 0f : special1 - 50f;
            guardTime1 = maxVer ? 10f : 8f;
            guardMax1 = maxVer;
            message = maxVer ? "絶対ガード MAX！" : "絶対ガード！";
            PlayClip(clipGuard, 0.8f);
            if (onlineMatch && netSync != null) netSync.PublishGuard(iAmP1 ? 1 : 2, guardTime1);
        }
        else
        {
            if (special2 < 50f || guardTime2 > 0f) return;
            bool maxVer = special2 >= 100f;
            special2 = maxVer ? 0f : special2 - 50f;
            guardTime2 = maxVer ? 10f : 8f;
            guardMax2 = maxVer;
            message = "CPUが絶対ガード！";
            PlayClip(clipGuard, 0.8f);
        }
    }

    void DoGuardReturn(int idx)
    {
        Vector3 sp = shuttle.transform.position;
        if (idx == 0)
        {
            guardTime1 = 0f;
            Vector3 from = playerFig.root.transform.position;
            Vector3 dest = new Vector3(Mathf.Clamp(sp.x, -4.3f, 4.3f), 0f, Mathf.Clamp(sp.z, -6.9f, -0.5f));
            playerFig.root.transform.position = dest;
            SpawnGhosts(from, dest);
            rallyHits++;
            special1 = Mathf.Min(100f, special1 + 25f);
            message = "ガード返球！";
            SendTo(false, guardMax1 ? 12 : 0, 0.4f, P1AimX(), 0.3f, stamina1);
        }
        else
        {
            guardTime2 = 0f;
            Vector3 from = cpuFig.root.transform.position;
            Vector3 dest = new Vector3(Mathf.Clamp(sp.x, -4.3f, 4.3f), 0f, Mathf.Clamp(sp.z, 0.5f, 6.9f));
            cpuFig.root.transform.position = dest;
            SpawnGhosts(from, dest);
            rallyHits++;
            special2 = Mathf.Min(100f, special2 + 25f);
            SendTo(true, guardMax2 ? 12 : 0, 0.4f, 0f, 0f, stamina2);
        }
    }

    bool ActivateMove(int idx, int moveId)
    {
        float g = idx == 0 ? special1 : special2;
        if (g < 50f) return false;
        bool maxVer = g >= 100f;
        StickFigure fig = idx == 0 ? playerFig : cpuFig;
        if (moveId == 14)
        {
            if ((idx == 0 ? ironWallTime1 : ironWallTime2) > 0f) return false;
            if (idx == 0) { special1 = maxVer ? 0f : special1 - 50f; ironWallTime1 = maxVer ? 12f : 8f; }
            else { special2 = maxVer ? 0f : special2 - 50f; ironWallTime2 = maxVer ? 12f : 8f; }
            message = "IRON WALL!" + (idx == 0 ? "" : "（CPU）");
            PlayClip(clipGuard, 0.8f);
            return true;
        }
        if (moveId == 20)
        {
            if ((idx == 0 ? syncTime1 : syncTime2) > 0f) return false;
            if (idx == 0) { special1 = maxVer ? 0f : special1 - 50f; syncTime1 = maxVer ? 12f : 8f; }
            else { special2 = maxVer ? 0f : special2 - 50f; syncTime2 = maxVer ? 12f : 8f; }
            message = "PERFECT SYNC!" + (idx == 0 ? "" : "（CPU）");
            PlayClip(clipSpecial, 0.6f);
            return true;
        }
        if (moveId == 19)
        {
            if ((idx == 0 ? comboLeft1 : comboLeft2) > 0) return false;
            if (idx == 0) { special1 = maxVer ? 0f : special1 - 50f; comboTotal1 = maxVer ? 4 : 3; comboLeft1 = comboTotal1; }
            else { special2 = maxVer ? 0f : special2 - 50f; comboTotal2 = maxVer ? 4 : 3; comboLeft2 = comboTotal2; }
            message = "INFINITY COMBO!" + (idx == 0 ? "" : "（CPU）");
            PlayClip(clipSpecial, 0.6f);
            return true;
        }
        if (moveId == 18)
        {
            bool incoming = idx == 0 ? toPlayerSide : !toPlayerSide;
            if (!flying || !incoming) return false;
            if (idx == 0 ? stepArmed1 : stepArmed2) return false;
            if (idx == 0) { special1 = maxVer ? 0f : special1 - 50f; stepArmed1 = true; stepMax1 = maxVer; }
            else { special2 = maxVer ? 0f : special2 - 50f; stepArmed2 = true; stepMax2 = maxVer; }
            Vector3 from = fig.root.transform.position;
            Vector3 dest = new Vector3(Mathf.Clamp(flyTarget.x, -4.3f, 4.3f), 0f,
                idx == 0 ? Mathf.Clamp(flyTarget.z, -6.9f, -0.5f) : Mathf.Clamp(flyTarget.z, 0.5f, 6.9f));
            fig.root.transform.position = dest;
            SpawnGhosts(from, dest);
            message = "PHANTOM STEP!" + (idx == 0 ? "" : "（CPU）");
            PlayClip(clipSpecial, 0.6f);
            return true;
        }
        return false;
    }

    void UpdateCharge()
    {
        // Guard (defensive special): B key or the guard touch button, usable any time
        if (Input.GetKeyDown(KeyCode.B) || touchDown[5]) TryGuard(0);
        // Character specials of the activation type fire from here; shot types fire in the flight code
        if (Input.GetKeyDown(KeyCode.Z) || touchDown[2]) { int mv = charMoves[charType1, 0]; if (IsActivationMove(mv)) ActivateMove(0, mv); }
        if (Input.GetKeyDown(KeyCode.V) || touchDown[4]) { int mv = charMoves[charType1, 1]; if (IsActivationMove(mv)) ActivateMove(0, mv); }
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
        if (isP1 && ironWallTime1 > 0f) r += 0.9f;
        if (!isP1 && ironWallTime2 > 0f) r += 0.9f;
        if (isP1 && syncTime1 > 0f) r += 0.3f;
        if (!isP1 && syncTime2 > 0f) r += 0.3f;
        return r;
    }

    void TryHit(bool isPlayer1, int shotType, float power)
    {
        if (!flying)
        {
            if (serveWait) TryServe(isPlayer1, shotType);
            return;
        }
        Vector3 pos = shuttle.transform.position;
        // Smash needs height: a low shuttle turns the smash into a clear
        if (shotType == 1 && pos.y < 1.5f)
        {
            shotType = 0;
            if (isPlayer1) message = "低い球はスマッシュできない！";
        }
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

    void TryServe(bool isPlayer1, int shotType)
    {
        if (isPlayer1 != serverIsP1) return;
        serveSwingOverride = shotType == 3 ? 6 : 7;
        float aim = 0f;
        if (isPlayer1) aim = P1AimX();
        else
        {
            if (Input.GetKey(KeyCode.LeftArrow)) aim = -1f;
            if (Input.GetKey(KeyCode.RightArrow)) aim = 1f;
        }
        serveWait = false;
        SetServeTarget(shotType, aim, isPlayer1);
        SendTo(!isPlayer1, shotType, 0.3f, aim, shotType == 3 ? -0.5f : 0.6f, 100f);
    }

    void DoServe(int shotType)
    {
        serveSwingOverride = shotType == 3 ? 6 : 7;
        serveWait = false;
        SetServeTarget(shotType, 0f, serverIsP1);
        SendTo(!serverIsP1, shotType, 0.3f, 0f, shotType == 3 ? -0.5f : 0.6f, 100f);
    }

    void DoOnlineServe(int shotType)
    {
        myServe = false;
        serveSwingOverride = shotType == 3 ? 6 : 7;
        SetServeTarget(shotType, P1AimX(), true);
        SendTo(false, shotType, 0.3f, P1AimX(), shotType == 3 ? -0.5f : 0.6f, 100f);
    }

    void PlaceServePositions(bool p1Serves)
    {
        int serverScore = p1Serves ? playerScore : cpuScore;
        float sx = ((serverScore % 2 == 0) ? 1f : -1f) * 0.9f * (p1Serves ? 1f : -1f);
        StickFigure sf = p1Serves ? playerFig : cpuFig;
        sf.root.transform.position = new Vector3(sx, 0f, p1Serves ? -6.5f : 6.5f);
        StickFigure rf = p1Serves ? cpuFig : playerFig;
        rf.root.transform.position = new Vector3(-sx, 0f, p1Serves ? 3.4f : -3.4f);
    }

    void PlaceOnlineServePositions()
    {
        if (myServe)
        {
            float sx = (playerScore % 2 == 0) ? 0.9f : -0.9f;
            playerFig.root.transform.position = new Vector3(sx, 0f, -6.5f);
        }
        else
        {
            float oppSx = (cpuScore % 2 == 0) ? -0.9f : 0.9f;
            playerFig.root.transform.position = new Vector3(-oppSx, 0f, -3.4f);
        }
    }

    void SetServeTarget(int shotType, float aim, bool serverP1)
    {
        float serverX = (serverP1 ? playerFig : cpuFig).root.transform.position.x;
        float diag = serverX > 0.05f ? -1f : 1f;
        float tx;
        if (Mathf.Abs(aim) > 0.3f) tx = Mathf.Sign(aim) * Random.Range(2.6f, 3.9f);
        else tx = diag * Random.Range(0.5f, 3.0f);
        float tz = shotType == 3 ? Random.Range(2.15f, 2.8f) : Random.Range(6.0f, 6.8f);
        serveTargetX = tx + Random.Range(-0.25f, 0.25f);
        serveTargetZ = tz + Random.Range(-0.2f, 0.2f);
        serveTargetActive = true;
    }

    bool ServeLandingValid()
    {
        float az = Mathf.Abs(flyTarget.z);
        bool zOk = az >= 1.9f && az <= 7.05f;
        bool xOk = flyTarget.x * lastServeServerX <= 0.3f;
        return zOk && xOk;
    }

    float CpuLevelSpeedMul()
    {
        return cpuLevel == 0 ? 0.82f : (cpuLevel == 2 ? 1.18f : 1f);
    }

    float CpuLevelReactAdd()
    {
        return cpuLevel == 0 ? 0.14f : (cpuLevel == 2 ? -0.05f : 0f);
    }

    void ApplyServePose(StickFigure fig)
    {
        fig.armR.rotation = Quaternion.Euler(-38f, 0f, 0f);
    }

    void MoveShuttle()
    {
        if (!flying)
        {
            landingMarker.SetActive(false);
            if (serveWait)
            {
                StickFigure serverFig = serverIsP1 ? playerFig : cpuFig;
                Vector3 hand = serverFig.root.transform.position + new Vector3(0f, 1.05f, serverIsP1 ? 0.5f : -0.5f);
                shuttle.transform.position = hand;
                shadow.transform.position = new Vector3(hand.x, 0.06f, hand.z);
                if (!serverIsP1 && !twoPlayer)
                {
                    serveTimer -= Time.deltaTime;
                    if (serveTimer <= 0f) DoServe(Random.value < 0.35f ? 3 : 0);
                }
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
            flyDuration = 0.46f;
            flyArc = 0.25f;
            t = 0f;
        }

        Vector3 pos = Vector3.Lerp(flyStart, flyTarget, t);
        pos.y = Mathf.Lerp(1.2f, 0.2f, t) + Mathf.Sin(t * Mathf.PI) * flyArc;
        if (curveBend != 0f) pos.x += Mathf.Sin(t * Mathf.PI) * curveBend;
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

        // CPU phantom step (SPEED): warp to a landing point it cannot reach in time
        if (!toPlayerSide && !twoPlayer && charType2 == 1 && special2 >= 50f && !stepUsedFlight && !stepArmed2
            && t > 0.3f && DistanceXZ(cpuFig.root.transform.position, flyTarget) > 2.6f)
        {
            if (ActivateMove(1, 18)) stepUsedFlight = true;
        }

        // Character shot specials: Z = slot 1, V = slot 2 (different moves per character)
        if (toPlayerSide)
        {
            int spSlot = -1;
            if (Input.GetKeyDown(KeyCode.Z) || touchDown[2]) spSlot = 0;
            if (Input.GetKeyDown(KeyCode.V) || touchDown[4]) spSlot = 1;
            if (spSlot >= 0 && special1 >= 50f
                && DistanceXZ(playerFig.root.transform.position, pos) < 2.1f)
            {
                int moveId = charMoves[charType1, spSlot];
                bool reflectFail = moveId == 13 && !(incomingType == 1 || incomingType == 2 || incomingType == 10);
                if (IsShotMove(moveId) && !reflectFail)
                {
                    bool maxVer = special1 >= 100f;
                    special1 = maxVer ? 0f : special1 - 50f;
                    message = SpecialName(moveId) + (maxVer ? " MAX!" : "") + "（1P）";
                    SendSpecial(false, moveId, maxVer, P1AimX(), P1AimZ(), stamina1);
                    return;
                }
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
                    // CPU sometimes uses one of its character specials
                    if (special2 >= 50f && Random.value < 0.35f)
                    {
                        int moveId = charMoves[charType2, Random.Range(0, 2)];
                        bool reflectFail = moveId == 13 && !(incomingType == 1 || incomingType == 2 || incomingType == 10);
                        if (IsShotMove(moveId) && !reflectFail)
                        {
                            bool maxVer = special2 >= 100f;
                            special2 = maxVer ? 0f : special2 - 50f;
                            message = SpecialName(moveId) + (maxVer ? " MAX!" : "") + "（CPU）";
                            rallyHits++;
                            SendSpecial(true, moveId, maxVer, aim, 0f, stamina2);
                            return;
                        }
                        if (IsActivationMove(moveId) && moveId != 18) ActivateMove(1, moveId);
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

        // Absolute guard and phantom step resolve just before the shuttle lands
        if (t >= 0.9f)
        {
            if (toPlayerSide && guardTime1 > 0f) { DoGuardReturn(0); return; }
            if (!toPlayerSide && guardTime2 > 0f) { DoGuardReturn(1); return; }
        }
        if (stepArmed1 && toPlayerSide && DistanceXZ(playerFig.root.transform.position, pos) < 1.4f)
        {
            stepArmed1 = false;
            rallyHits++;
            special1 = Mathf.Min(100f, special1 + 25f);
            SendTo(false, stepMax1 ? 2 : 12, 0.5f, P1AimX(), P1AimZ(), stamina1);
            return;
        }
        if (stepArmed2 && !toPlayerSide && DistanceXZ(cpuFig.root.transform.position, pos) < 1.4f)
        {
            stepArmed2 = false;
            rallyHits++;
            special2 = Mathf.Min(100f, special2 + 25f);
            SendTo(true, stepMax2 ? 2 : 12, 0.5f, 0f, 0f, stamina2);
            return;
        }

        if (t >= 1f)
        {
            flying = false;
            phantomActive = false;
            mirageActive = false;
            if (incomingType == 11) { StartBurst(flyTarget); shakeTime = 0.18f; }
            int scorer = toPlayerSide ? 1 : 0;
            if (lastTypeIdx[scorer] >= 0) winStats[scorer, lastTypeIdx[scorer]]++;
            if (scorer == 0) { pointStreak1++; pointStreak2 = 0; }
            else { pointStreak2++; pointStreak1 = 0; }
            int streakNow = scorer == 0 ? pointStreak1 : pointStreak2;
            if (streakNow >= 3) Awaken(scorer, "3連続得点！");
            if (rallyHits >= 10) Awaken(scorer, "ロングラリー制覇！");
            lastRallyHits = rallyHits;
            rallyHits = 0;
            specialThreat = -1;
            ResetRallyCombos();
            bool p1Scores = !toPlayerSide;
            bool fault = false;
            if (lastServeWasServe)
            {
                lastServeWasServe = false;
                if (!ServeLandingValid()) { p1Scores = !p1Scores; fault = true; }
            }
            if (p1Scores)
            {
                playerScore++;
                message = (fault ? "サーブミス！ " : "") + (twoPlayer ? "1Pの点！" : "あなたの点！");
            }
            else
            {
                cpuScore++;
                message = (fault ? "サーブミス！ " : "") + (twoPlayer ? "2Pの点！" : "CPUの点！");
            }
            if (playerScore >= winScore || cpuScore >= winScore)
            {
                gameOver = true;
                RecordResult(playerScore >= winScore);
                if (twoPlayer)
                {
                    message = playerScore >= winScore ? "1Pの勝ち！ Rで再戦" : "2Pの勝ち！ Rで再戦";
                }
                else
                {
                    message = playerScore >= winScore ? "勝ち！ Rで再戦" : "負け… Rで再戦";
                }
            }
            serveTimer = 1.2f;
            serverIsP1 = p1Scores;
            serveWait = !gameOver;
            PlayPointSound(gameOver);
            if (!gameOver) PlaceServePositions(serverIsP1);
        }
    }

    private bool pendingSpecialMax = false;

    string SpecialName(int shotType)
    {
        if (shotType == 2) return "POWER SMASH!";
        if (shotType == 4) return "PHANTOM DROP!";
        if (shotType == 5) return "MIRAGE SHOT!";
        if (shotType == 10) return "OVERDRIVE SMASH!";
        if (shotType == 11) return "METEOR BREAK!";
        if (shotType == 12) return "LIGHTNING DRIVE!";
        if (shotType == 13) return "REFLECT COUNTER!";
        if (shotType == 15) return "ZERO DISTANCE!";
        if (shotType == 16) return "CURVE PHANTOM!";
        if (shotType == 17) return "CHAOS BOUNCE!";
        return "SPECIAL!";
    }

    string MoveShortName(int moveId)
    {
        if (moveId == 10) return "オーバー";
        if (moveId == 11) return "メテオ";
        if (moveId == 12) return "ライトニング";
        if (moveId == 13) return "リフレクト";
        if (moveId == 14) return "ウォール";
        if (moveId == 15) return "ゼロ";
        if (moveId == 16) return "カーブ";
        if (moveId == 17) return "カオス";
        if (moveId == 18) return "ステップ";
        if (moveId == 19) return "コンボ";
        if (moveId == 20) return "シンクロ";
        if (moveId == 5) return "ミラージュ";
        if (moveId == 4) return "ファントム";
        if (moveId == 2) return "パワー";
        return "必殺";
    }

    bool IsShotMove(int moveId)
    {
        return moveId == 2 || moveId == 4 || moveId == 5 || moveId == 10 || moveId == 11
            || moveId == 12 || moveId == 13 || moveId == 15 || moveId == 16 || moveId == 17;
    }

    bool IsActivationMove(int moveId)
    {
        return moveId == 14 || moveId == 18 || moveId == 19 || moveId == 20;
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
        // Serves cannot be smashes: a smash serve becomes a long serve
        if (serveTargetActive && shotType == 1) shotType = 0;
        lastServeWasServe = false;
        stepUsedFlight = false;
        curveBend = 0f;
        phantomActive = false;
        phantomSwitched = false;
        mirageActive = false;
        if (toPlayer) stepArmed2 = false; else stepArmed1 = false;
        // INFINITY COMBO: the hitter's next normal shots are upgraded in sequence
        bool hitterCombo = toPlayer ? (comboLeft2 > 0) : (comboLeft1 > 0);
        if (hitterCombo && !serveTargetActive && (shotType == 0 || shotType == 1 || shotType == 3))
        {
            int total = toPlayer ? comboTotal2 : comboTotal1;
            int left = toPlayer ? comboLeft2 : comboLeft1;
            int stage = total - left;
            if (stage >= total - 1) shotType = 2;
            else if (stage % 2 == 0) shotType = 12;
            else shotType = 0;
            if (toPlayer) comboLeft2--; else comboLeft1--;
            if (!toPlayer) message = "コンボ " + (stage + 1) + "段目！";
        }
        incomingType = shotType;
        flyStart = shuttle.transform.position;
        StickFigure hitterFig = toPlayer ? cpuFig : playerFig;
        StickFigure receiverFig = toPlayer ? playerFig : cpuFig;
        bool backhandHit = flyStart.x < hitterFig.root.transform.position.x - 0.45f;
        int swingType = serveSwingOverride >= 0 ? serveSwingOverride : shotType;
        StartSwing(hitterFig, swingType, backhandHit);
        if (serveSwingOverride < 0 && (DistanceXZ(flyStart, hitterFig.root.transform.position) > 1.6f || shotType == 3)) hitterFig.lungeT = 0f;
        serveSwingOverride = -1;
        receiverFig.splitT = 0f;
        PlayHitSound(shotType, swingType);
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
        bool hitterSync = toPlayer ? (syncTime2 > 0f) : (syncTime1 > 0f);
        if (hitterSync) scatter *= 0.5f;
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
        if (serveTargetActive)
        {
            serveTargetActive = false;
            flyTarget = new Vector3(serveTargetX, 0.2f, dirSign * serveTargetZ);
            lastServeWasServe = true;
            lastServeServerX = hitterFig.root.transform.position.x;
        }
        expectServe = false;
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
        else if (shotType == 10)
        {
            flyDuration = 0.29f;
            flyArc = 0.6f;
            cpuWillMiss = Random.value < (spMax ? 0.95f : 0.88f);
            featherMat.color = new Color(1f, 0.25f, 0.1f);
            shakeTime = 0.3f;
        }
        else if (shotType == 11)
        {
            flyDuration = 1.0f;
            flyArc = 6.5f;
            cpuWillMiss = Random.value < 0.5f;
            featherMat.color = new Color(1f, 0.5f, 0.15f);
        }
        else if (shotType == 12)
        {
            flyDuration = 0.38f;
            flyArc = 0.35f;
            cpuWillMiss = Random.value < 0.6f;
            featherMat.color = new Color(0.6f, 0.85f, 1f);
            flyTarget = new Vector3(flyTarget.x, 0.2f, dirSign * Mathf.Clamp(Mathf.Abs(flyTarget.z), 3.0f, 4.6f));
        }
        else if (shotType == 13)
        {
            flyDuration = 0.34f;
            flyArc = 0.5f;
            cpuWillMiss = Random.value < 0.62f;
            featherMat.color = new Color(0.6f, 1f, 0.7f);
        }
        else if (shotType == 15)
        {
            flyDuration = 0.72f;
            flyArc = 1.05f;
            flyTarget = new Vector3(Mathf.Clamp(flyTarget.x * 0.4f, -1.6f, 1.6f), 0.2f, dirSign * Random.Range(0.95f, 1.35f));
            Vector3 oppPosZ = toPlayer ? playerFig.root.transform.position : cpuFig.root.transform.position;
            cpuWillMiss = Random.value < (Mathf.Abs(oppPosZ.z) > 4f ? 0.5f : 0.18f);
            featherMat.color = new Color(0.8f, 0.5f, 1f);
        }
        else if (shotType == 16)
        {
            flyDuration = 0.85f;
            flyArc = 2.6f;
            cpuWillMiss = Random.value < 0.3f;
            featherMat.color = new Color(0.8f, 0.5f, 1f);
            curveBend = (flyTarget.x >= 0f ? 1f : -1f) * 2.0f;
            mirageFakeTarget = new Vector3(curveBend, 0.2f, 0f);
        }
        else if (shotType == 17)
        {
            flyDuration = 0.75f;
            flyArc = 2.2f;
            cpuWillMiss = Random.value < 0.3f;
            featherMat.color = new Color(1f, 0.6f, 0.2f);
            phantomActive = true;
            phantomSwitched = false;
            phantomRealTarget = new Vector3(
                Mathf.Clamp(flyTarget.x + Random.Range(-1.3f, 1.3f), -4.2f, 4.2f), 0.2f,
                dirSign * Mathf.Clamp(Mathf.Abs(flyTarget.z) + Random.Range(-0.9f, 0.9f), 0.8f, 6.8f));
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

        // Game pace: slow every shot down; smashes and thunder get the biggest slow-down
        flyDuration *= (shotType == 1 || shotType == 2) ? 1.7f : 1.45f;

        // IRON WALL: the defender's wall slows incoming power shots down
        bool defenderIron = toPlayer ? (ironWallTime1 > 0f) : (ironWallTime2 > 0f);
        if (defenderIron && (shotType == 1 || shotType == 2 || shotType == 10)) flyDuration *= 1.25f;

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

        // CPU difficulty: a weak CPU misses more, a strong CPU recovers would-be misses
        if (!toPlayer && !twoPlayer)
        {
            if (cpuLevel == 0 && !cpuWillMiss && Random.value < 0.22f) cpuWillMiss = true;
            else if (cpuLevel == 2 && cpuWillMiss && Random.value < 0.5f) cpuWillMiss = false;
        }

        // CPU guard: defend against incoming smashes with the guard special
        if (!toPlayer && !twoPlayer && (shotType == 1 || shotType == 2) && guardTime2 <= 0f && special2 >= 50f && Random.value < 0.6f)
        {
            TryGuard(1);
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

    string RoomSessionName()
    {
        string s = (roomCode == null ? "" : roomCode).Trim().ToLower();
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        foreach (char c in s)
        {
            if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')) sb.Append(c);
        }
        string cleaned = sb.ToString();
        return cleaned.Length > 0 ? cleaned : "room1";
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
            SessionName = RoomSessionName(),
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
            expectServe = !iAmP1;
            PlaceOnlineServePositions();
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
            if (playerScore >= winScore || cpuScore >= winScore)
            {
                gameOver = true;
                RecordResult(playerScore >= winScore);
                message = playerScore >= winScore ? "あなたの勝ち！ Rで再戦" : "相手の勝ち… Rで再戦";
                return;
            }
            message = lastPointWasFault ? "サーブミス！ " + (iScored ? "あなたの点！" : "相手の点！") : (iScored ? "あなたの点！" : "相手の点！");
            lastPointWasFault = false;
            myServe = iScored;
            serveTimer = 1.5f;
            expectServe = !iScored;
            PlayPointSound(playerScore >= winScore || cpuScore >= winScore);
            PlaceOnlineServePositions();
        }

        // Opponent guard event: show their shield
        if (netSync.GuardSeq != lastGuardSeq)
        {
            lastGuardSeq = netSync.GuardSeq;
            if (netSync.GuardFrom != myAbs) oppGuardDisplay = netSync.GuardDur;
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

        // I serve the next rally (the point winner serves): a shot input serves
        if (myServe && !flying)
        {
            if (Input.GetKeyDown(KeyCode.Space) || touchDown[0]) DoOnlineServe(0);
            else if (Input.GetKeyDown(KeyCode.X) || touchDown[1]) DoOnlineServe(1);
            else if (Input.GetKeyDown(KeyCode.C) || touchDown[3]) DoOnlineServe(3);
        }

        if (!flying)
        {
            StickFigure sFig = myServe ? playerFig : cpuFig;
            Vector3 hand = sFig.root.transform.position + new Vector3(0f, 1.05f, myServe ? 0.5f : -0.5f);
            shuttle.transform.position = hand;
            shadow.transform.position = new Vector3(hand.x, 0.06f, hand.z);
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
            flyDuration = 0.46f;
            flyArc = 0.25f;
            t = 0f;
        }
        Vector3 pos = Vector3.Lerp(flyStart, flyTarget, t);
        pos.y = Mathf.Lerp(1.2f, 0.2f, t) + Mathf.Sin(t * Mathf.PI) * flyArc;
        if (curveBend != 0f) pos.x += Mathf.Sin(t * Mathf.PI) * curveBend;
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
            int spSlot = -1;
            if (Input.GetKeyDown(KeyCode.Z) || touchDown[2]) spSlot = 0;
            if (Input.GetKeyDown(KeyCode.V) || touchDown[4]) spSlot = 1;
            if (spSlot >= 0 && special1 >= 50f
                && DistanceXZ(playerFig.root.transform.position, pos) < 2.1f)
            {
                int moveId = charMoves[charType1, spSlot];
                bool reflectFail = moveId == 13 && !(incomingType == 1 || incomingType == 2 || incomingType == 10);
                if (IsShotMove(moveId) && !reflectFail)
                {
                    bool maxVer = special1 >= 100f;
                    special1 = maxVer ? 0f : special1 - 50f;
                    message = SpecialName(moveId) + (maxVer ? " MAX!" : "") + "（あなた）";
                    SendSpecial(false, moveId, maxVer, P1AimX(), P1AimZ(), stamina1);
                    return;
                }
            }
        }

        if (t >= 0.9f && toPlayerSide && guardTime1 > 0f) { DoGuardReturn(0); return; }
        if (stepArmed1 && toPlayerSide && DistanceXZ(playerFig.root.transform.position, pos) < 1.4f)
        {
            stepArmed1 = false;
            rallyHits++;
            special1 = Mathf.Min(100f, special1 + 25f);
            SendTo(false, stepMax1 ? 2 : 12, 0.5f, P1AimX(), P1AimZ(), stamina1);
            return;
        }

        if (t >= 1f)
        {
            flying = false;
            phantomActive = false;
            mirageActive = false;
            if (incomingType == 11) { StartBurst(flyTarget); shakeTime = 0.18f; }
            landingMarker.SetActive(false);
            if (toPlayerSide)
            {
                // The receiver judges the point (a serve fault gives it to me instead)
                int s1 = netSync.ScoreP1;
                int s2 = netSync.ScoreP2;
                bool fault = false;
                if (lastServeWasServe)
                {
                    lastServeWasServe = false;
                    fault = !ServeLandingValid();
                }
                if (fault)
                {
                    lastPointWasFault = true;
                    if (myAbs == 1) s1++; else s2++;
                    netSync.PublishPoint(s1, s2, myAbs);
                }
                else
                {
                    if (myAbs == 1) s2++; else s1++;
                    netSync.PublishPoint(s1, s2, myAbs == 1 ? 2 : 1);
                }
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
        incomingType = type;
        curveBend = type == 16 ? -netSync.ShotMirage.x : 0f;
        if (ironWallTime1 > 0f && (type == 1 || type == 2 || type == 10)) flyDuration *= 1.25f;
        if (type == 10) shakeTime = 0.3f;
        flyArc = netSync.ShotArc;
        flyTime = 0f;
        toPlayerSide = true;
        if (expectServe)
        {
            expectServe = false;
            lastServeWasServe = true;
            lastServeServerX = oppPos.x;
        }
        phantomActive = type == 4 || type == 17;
        phantomSwitched = false;
        mirageActive = type == 5;
        if (type == 2) featherMat.color = new Color(1f, 0.4f, 0f);
        else if (type == 4) featherMat.color = new Color(0.7f, 0.3f, 1f);
        else if (type == 5) featherMat.color = new Color(0.3f, 1f, 0.6f);
        else if (type == 10) featherMat.color = new Color(1f, 0.25f, 0.1f);
        else if (type == 11) featherMat.color = new Color(1f, 0.5f, 0.15f);
        else if (type == 12) featherMat.color = new Color(0.6f, 0.85f, 1f);
        else if (type == 13) featherMat.color = new Color(0.6f, 1f, 0.7f);
        else if (type == 15 || type == 16) featherMat.color = new Color(0.8f, 0.5f, 1f);
        else if (type == 17) featherMat.color = new Color(1f, 0.6f, 0.2f);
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

    // ---------- Stadium (visual only; court, camera and gameplay untouched) ----------
    Material MatUnlit(Color c)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null) sh = Shader.Find("Unlit/Color");
        Material m = sh != null ? new Material(sh) : Mat(c);
        m.color = c;
        return m;
    }

    GameObject Deco(PrimitiveType pt, Vector3 pos, Vector3 scale, Color c, bool unlit = false, bool shadow = false)
    {
        GameObject go = GameObject.CreatePrimitive(pt);
        go.transform.position = pos;
        go.transform.localScale = scale;
        Renderer rend = go.GetComponent<Renderer>();
        rend.material = unlit ? MatUnlit(c) : Mat(c);
        if (!shadow)
        {
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        go.isStatic = true;
        return go;
    }

    void BuildStadium()
    {
        Random.InitState(20261130);
        Color wallC = new Color(0.07f, 0.09f, 0.18f);
        Color standC = new Color(0.10f, 0.12f, 0.26f);
        Color silver = new Color(0.55f, 0.6f, 0.7f);
        Color led = new Color(0.2f, 0.8f, 1f);
        Color[] seatPalette = new Color[]
        {
            new Color(0.7f, 0.18f, 0.22f), new Color(0.18f, 0.4f, 0.85f), new Color(0.12f, 0.62f, 0.58f),
            new Color(0.8f, 0.55f, 0.18f), new Color(0.55f, 0.6f, 0.7f), new Color(0.45f, 0.28f, 0.75f)
        };
        Color[] crowdPalette = new Color[]
        {
            new Color(0.9f, 0.3f, 0.3f), new Color(0.3f, 0.5f, 0.95f), new Color(0.95f, 0.8f, 0.3f),
            new Color(0.35f, 0.85f, 0.5f), new Color(0.9f, 0.9f, 0.92f), new Color(0.6f, 0.4f, 0.9f),
            new Color(0.95f, 0.55f, 0.25f), new Color(0.4f, 0.75f, 0.9f)
        };

        // Apron floor + enclosing walls
        Deco(PrimitiveType.Cube, new Vector3(0f, -0.06f, 0f), new Vector3(48f, 0.1f, 42f), new Color(0.13f, 0.15f, 0.23f), false, true);
        Deco(PrimitiveType.Cube, new Vector3(0f, 6f, 20f), new Vector3(48f, 12f, 0.6f), wallC);
        Deco(PrimitiveType.Cube, new Vector3(-17f, 6f, 0f), new Vector3(0.6f, 12f, 42f), wallC);
        Deco(PrimitiveType.Cube, new Vector3(17f, 6f, 0f), new Vector3(0.6f, 12f, 42f), wallC);

        // Stands: 4 tiers on the far side and both sides, with seat strips and a crowd
        for (int i = 0; i < 4; i++)
        {
            float h = 0.9f * (i + 1);
            float z = 14.6f + 1.15f * i;
            Deco(PrimitiveType.Cube, new Vector3(0f, h / 2f, z), new Vector3(30f, h, 1.15f), standC, false, true);
            Deco(PrimitiveType.Cube, new Vector3(0f, h + 0.05f, z - 0.3f), new Vector3(30f, 0.1f, 0.5f), seatPalette[i % seatPalette.Length]);
            for (float x = -14.2f; x <= 14.2f; x += 1.05f)
            {
                if (Random.value < 0.35f) continue;
                Color cc = crowdPalette[Random.Range(0, crowdPalette.Length)];
                Deco(PrimitiveType.Cube, new Vector3(x + Random.Range(-0.15f, 0.15f), h + 0.3f, z + 0.12f), new Vector3(0.34f, 0.55f, 0.3f), cc);
            }
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                float sx = sgn * (11.4f + 1.15f * i);
                Deco(PrimitiveType.Cube, new Vector3(sx, h / 2f, 0f), new Vector3(1.15f, h, 24f), standC, false, true);
                Deco(PrimitiveType.Cube, new Vector3(sx - sgn * 0.3f, h + 0.05f, 0f), new Vector3(0.5f, 0.1f, 24f), seatPalette[(i + 2) % seatPalette.Length]);
                for (float zz = -11.2f; zz <= 11.2f; zz += 1.05f)
                {
                    if (Random.value < 0.35f) continue;
                    Color cc = crowdPalette[Random.Range(0, crowdPalette.Length)];
                    Deco(PrimitiveType.Cube, new Vector3(sx + sgn * 0.12f, h + 0.3f, zz + Random.Range(-0.15f, 0.15f)), new Vector3(0.3f, 0.55f, 0.34f), cc);
                }
            }
        }
        // Railings + LED strips on the stands
        Deco(PrimitiveType.Cube, new Vector3(0f, 1.15f, 13.95f), new Vector3(30f, 0.08f, 0.08f), silver);
        Deco(PrimitiveType.Cube, new Vector3(0f, 4.85f, 18.9f), new Vector3(31f, 0.14f, 0.14f), led, true);
        Deco(PrimitiveType.Cube, new Vector3(-15.6f, 4.85f, 0f), new Vector3(0.14f, 0.14f, 25f), led, true);
        Deco(PrimitiveType.Cube, new Vector3(15.6f, 4.85f, 0f), new Vector3(0.14f, 0.14f, 25f), led, true);

        // Big LED screen on the far wall
        Deco(PrimitiveType.Cube, new Vector3(0f, 8.2f, 19.6f), new Vector3(11f, 5f, 0.4f), new Color(0.02f, 0.02f, 0.03f));
        Deco(PrimitiveType.Cube, new Vector3(0f, 8.2f, 19.35f), new Vector3(10.2f, 4.2f, 0.1f), new Color(0.25f, 0.75f, 1f), true);
        Deco(PrimitiveType.Cube, new Vector3(0f, 8.2f, 19.28f), new Vector3(6.5f, 2.4f, 0.05f), new Color(0.85f, 0.95f, 1f), true);

        // Courtside ad boards
        Color[] adPalette = new Color[]
        {
            new Color(0.1f, 0.75f, 0.95f), new Color(0.95f, 0.95f, 0.97f),
            new Color(1f, 0.55f, 0.15f), new Color(0.55f, 0.3f, 0.95f)
        };
        int adIdx = 0;
        for (float z = -10f; z <= 10f; z += 5f)
        {
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                Deco(PrimitiveType.Cube, new Vector3(sgn * 6.4f, 0.48f, z), new Vector3(0.25f, 0.95f, 4f), adPalette[adIdx % adPalette.Length], true);
                adIdx++;
            }
        }

        // Umpire chair beside the net
        Deco(PrimitiveType.Cube, new Vector3(5.8f, 1.4f, 0f), new Vector3(0.35f, 2.8f, 0.35f), new Color(0.3f, 0.33f, 0.4f), false, true);
        Deco(PrimitiveType.Cube, new Vector3(5.8f, 2.9f, 0f), new Vector3(1f, 0.16f, 1f), new Color(0.1f, 0.14f, 0.3f));
        Deco(PrimitiveType.Cube, new Vector3(6.25f, 3.5f, 0f), new Vector3(0.14f, 1.1f, 1f), new Color(0.1f, 0.14f, 0.3f));
        Deco(PrimitiveType.Cube, new Vector3(5.35f, 0.8f, 0f), new Vector3(0.5f, 0.08f, 0.7f), silver);
        Deco(PrimitiveType.Cube, new Vector3(5.35f, 1.6f, 0f), new Vector3(0.5f, 0.08f, 0.7f), silver);

        // Player benches
        for (int sgn = -1; sgn <= 1; sgn += 2)
        {
            Deco(PrimitiveType.Cube, new Vector3(sgn * 6.3f, 0.5f, -4.5f), new Vector3(0.55f, 0.14f, 2.6f), new Color(0.12f, 0.16f, 0.32f));
            Deco(PrimitiveType.Cube, new Vector3(sgn * 6.3f, 0.22f, -5.5f), new Vector3(0.45f, 0.45f, 0.18f), new Color(0.2f, 0.22f, 0.3f));
            Deco(PrimitiveType.Cube, new Vector3(sgn * 6.3f, 0.22f, -3.5f), new Vector3(0.45f, 0.45f, 0.18f), new Color(0.2f, 0.22f, 0.3f));
        }

        // Ceiling, beams and light panels
        Deco(PrimitiveType.Cube, new Vector3(0f, 13f, 0f), new Vector3(48f, 0.3f, 42f), new Color(0.04f, 0.05f, 0.09f));
        for (float z = -12f; z <= 12f; z += 8f)
            Deco(PrimitiveType.Cube, new Vector3(0f, 12.6f, z), new Vector3(48f, 0.5f, 0.8f), new Color(0.16f, 0.18f, 0.24f));
        for (float x = -6f; x <= 6f; x += 6f)
            for (float z = -8f; z <= 8f; z += 8f)
                Deco(PrimitiveType.Cube, new Vector3(x, 12.75f, z), new Vector3(3.2f, 0.12f, 1.4f), new Color(0.95f, 0.98f, 1f), true);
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
        if (inStartScreen || gameOver) return;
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
        DrawTouchButton(2, MoveShortName(charMoves[charType1, 0]), spReady ? new Color(1f, 0.8f, 0.2f) : dim, touchHeld[2]);
        DrawTouchButton(4, MoveShortName(charMoves[charType1, 1]), spReady ? new Color(0.7f, 0.35f, 1f) : dim, touchHeld[4]);
        DrawTouchButton(5, "ガード", spReady ? new Color(0.35f, 1f, 0.5f) : dim, touchHeld[5]);
    }

    // ---------- Sound (synthesized in code, no audio files) ----------
    private AudioSource audioSrc;
    private AudioClip clipHit, clipSmash, clipSoft, clipSpecial, clipScore, clipWin, clipClick;
    private AudioSource bgmSrc;
    private AudioClip clipBgm, clipWhistle;
    private float bgmVol = 0.6f;
    private float sfxVol = 0.9f;
    private int cpuLevel = 1; // 0=weak, 1=normal, 2=strong
    private int winScore = 5;
    private string roomCode = "room1";
    private int cpuWins = 0, cpuLosses = 0, onlineWins = 0, onlineLosses = 0;
    private int lastRallyHits = 0;
    private AudioClip clipCheer;
    private GUIStyle textFieldStyle;

    AudioClip Synth(string clipName, float dur, System.Func<float, System.Random, float> fn)
    {
        int sr = 22050;
        int n = Mathf.Max(1, (int)(sr * dur));
        AudioClip clip = AudioClip.Create(clipName, n, 1, sr, false);
        float[] data = new float[n];
        System.Random rng = new System.Random(12345);
        for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(fn(i / (float)sr, rng), -1f, 1f);
        clip.SetData(data, 0);
        return clip;
    }

    void InitAudio()
    {
        bgmVol = PlayerPrefs.GetFloat("bgmVol", 0.6f);
        sfxVol = PlayerPrefs.GetFloat("sfxVol", 0.9f);
        cpuLevel = PlayerPrefs.GetInt("cpuLevel", 1);
        winScore = PlayerPrefs.GetInt("winScore", 5);
        roomCode = PlayerPrefs.GetString("roomCode", "room1");
        cpuWins = PlayerPrefs.GetInt("recCpuW", 0);
        cpuLosses = PlayerPrefs.GetInt("recCpuL", 0);
        onlineWins = PlayerPrefs.GetInt("recOnW", 0);
        onlineLosses = PlayerPrefs.GetInt("recOnL", 0);
        audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.playOnAwake = false;
        clipHit = Synth("hit", 0.10f, (t, r) => (float)((r.NextDouble() * 2.0 - 1.0) * 0.5 + System.Math.Sin(2.0 * System.Math.PI * 170.0 * t) * 0.7) * (float)System.Math.Exp(-t * 40f));
        clipSmash = Synth("smash", 0.16f, (t, r) => (float)((r.NextDouble() * 2.0 - 1.0) * 0.8 + System.Math.Sin(2.0 * System.Math.PI * 110.0 * t) * 0.9) * (float)System.Math.Exp(-t * 26f));
        clipSoft = Synth("soft", 0.07f, (t, r) => (float)(System.Math.Sin(2.0 * System.Math.PI * 320.0 * t) * 0.55 + (r.NextDouble() * 2.0 - 1.0) * 0.12) * (float)System.Math.Exp(-t * 50f));
        clipSpecial = Synth("special", 0.30f, (t, r) => (float)System.Math.Sin(2.0 * System.Math.PI * (280.0 + 1500.0 * t) * t) * (1f - t / 0.30f) * 0.5f);
        clipScore = Synth("score", 0.24f, (t, r) => (float)System.Math.Sin(2.0 * System.Math.PI * (t < 0.11f ? 660.0 : 990.0) * t) * 0.45f * (float)System.Math.Exp(-t * 6f));
        clipWin = Synth("win", 0.55f, (t, r) =>
        {
            double[] notes = new double[4] { 523.0, 659.0, 784.0, 1047.0 };
            int idx = Mathf.Min(3, (int)(t / 0.13f));
            float lt = t - idx * 0.13f;
            return (float)System.Math.Sin(2.0 * System.Math.PI * notes[idx] * lt) * 0.45f * (float)System.Math.Exp(-lt * 9f);
        });
        clipClick = Synth("click", 0.05f, (t, r) => (float)System.Math.Sin(2.0 * System.Math.PI * 880.0 * t) * 0.35f * (float)System.Math.Exp(-t * 60f));
        clipWhistle = Synth("whistle", 0.4f, (t, r) =>
        {
            double env = System.Math.Min(1.0, t * 18.0) * System.Math.Min(1.0, (0.4 - t) * 9.0);
            double wob = 1.0 + 0.25 * System.Math.Sin(2.0 * System.Math.PI * 28.0 * t);
            return (float)((System.Math.Sin(2.0 * System.Math.PI * 2350.0 * t) * 0.55 + (r.NextDouble() * 2.0 - 1.0) * 0.3) * env * wob);
        });
        clipBgm = Synth("bgm", 8f, (t, r) =>
        {
            double[] roots = new double[4] { 110.0, 87.31, 130.81, 98.0 };
            double[][] chords = new double[4][]
            {
                new double[3] { 220.0, 261.63, 329.63 },
                new double[3] { 174.61, 220.0, 261.63 },
                new double[3] { 164.81, 196.0, 261.63 },
                new double[3] { 196.0, 246.94, 293.66 }
            };
            int bar = Mathf.Min(3, (int)(t / 2.0));
            double lt = t - bar * 2.0;
            double beat = lt % 0.5;
            double val = 0.0;
            val += System.Math.Sin(2.0 * System.Math.PI * roots[bar] * t) * 0.40 * System.Math.Exp(-beat * 5.0);
            double padEnv = System.Math.Sin(System.Math.PI * lt / 2.0);
            for (int i = 0; i < 3; i++) val += System.Math.Sin(2.0 * System.Math.PI * chords[bar][i] * t) * 0.07 * padEnv;
            int step = (int)(lt / 0.25);
            double st = lt % 0.25;
            val += System.Math.Sin(2.0 * System.Math.PI * chords[bar][step % 3] * 2.0 * t) * 0.13 * System.Math.Exp(-st * 12.0);
            if (step % 2 == 1) val += (r.NextDouble() * 2.0 - 1.0) * 0.05 * System.Math.Exp(-st * 30.0);
            return (float)val;
        });
        bgmSrc = gameObject.AddComponent<AudioSource>();
        bgmSrc.playOnAwake = false;
        bgmSrc.loop = true;
        bgmSrc.clip = clipBgm;
        bgmSrc.volume = bgmVol * 0.5f;
        bgmSrc.Play();
        clipCheer = MakeCheer();
        clipGuard = Synth("guard", 0.35f, (t, r) => (float)(System.Math.Sin(2.0 * System.Math.PI * 523.0 * t) + System.Math.Sin(2.0 * System.Math.PI * 784.0 * t) * 0.6) * 0.30f * (float)System.Math.Exp(-t * 7f));
    }

    AudioClip MakeCheer()
    {
        int sr = 22050;
        float dur = 1.1f;
        int n = (int)(sr * dur);
        AudioClip clip = AudioClip.Create("cheer", n, 1, sr, false);
        float[] data = new float[n];
        System.Random rng = new System.Random(777);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float env = Mathf.Min(1f, t * 6f) * Mathf.Min(1f, (dur - t) * 2.2f);
            float wob = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 2.3f * t) * Mathf.Sin(2f * Mathf.PI * 0.7f * t);
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += 0.18f * (noise - lp);
            data[i] = Mathf.Clamp(lp * 2.4f * env * wob, -1f, 1f);
        }
        clip.SetData(data, 0);
        return clip;
    }

    void ApplyVolumes()
    {
        if (bgmSrc != null) bgmSrc.volume = bgmVol * 0.5f;
    }

    void PlayClip(AudioClip c, float vol)
    {
        if (audioSrc != null && c != null) audioSrc.PlayOneShot(c, vol * sfxVol);
    }

    void PlayHitSound(int shotType, int swingType)
    {
        if (swingType == 6 || swingType == 7) { PlayClip(clipSoft, 0.8f); return; }
        if (shotType == 1) PlayClip(clipSmash, 0.9f);
        else if (shotType == 2) { PlayClip(clipSmash, 1f); PlayClip(clipSpecial, 0.5f); }
        else if (shotType == 3) PlayClip(clipSoft, 0.7f);
        else if (shotType == 4 || shotType == 5) PlayClip(clipSpecial, 0.6f);
        else PlayClip(clipHit, 0.8f);
    }

    void PlayPointSound(bool matchEnd)
    {
        PlayClip(matchEnd ? clipWin : clipScore, 0.8f);
        PlayClip(clipCheer, matchEnd ? 0.5f : (lastRallyHits >= 8 ? 0.42f : 0.2f));
    }

    void RecordResult(bool won)
    {
        if (onlineMatch)
        {
            if (won) onlineWins++; else onlineLosses++;
            PlayerPrefs.SetInt("recOnW", onlineWins);
            PlayerPrefs.SetInt("recOnL", onlineLosses);
        }
        else
        {
            if (won) cpuWins++; else cpuLosses++;
            PlayerPrefs.SetInt("recCpuW", cpuWins);
            PlayerPrefs.SetInt("recCpuL", cpuLosses);
        }
        PlayerPrefs.Save();
    }

    void PlayClick()
    {
        PlayClip(clipClick, 0.7f);
    }

    // ---------- Character select ----------
    private int charSelectFor = -1;
    private readonly string[] charDesc = new string[6]
    {
        "スマッシュが強力。必殺: オーバードライブ／メテオ",
        "足がとても速い。必殺: ファントムステップ／ライトニング",
        "狙いが正確でブレが少ない。必殺: ゼロ／カーブファントム",
        "守って粘るタイプ。必殺: リフレクト／アイアンウォール",
        "相手を惑わすトリッキーなタイプ。必殺: ミラージュ／カオス",
        "バランス型。必殺: インフィニティコンボ／パーフェクトシンク"
    };
    private readonly float[,] charStats = new float[6, 4]
    {
        { 0.95f, 0.45f, 0.40f, 0.50f },
        { 0.50f, 0.95f, 0.55f, 0.50f },
        { 0.55f, 0.60f, 0.95f, 0.50f },
        { 0.60f, 0.50f, 0.60f, 0.55f },
        { 0.50f, 0.65f, 0.50f, 0.60f },
        { 0.70f, 0.70f, 0.70f, 0.95f }
    };
    private readonly string[] statNames = new string[4] { "パワー", "スピード", "正確さ", "ゲージ" };

    void DrawStatBar(float x, float y, string label, float v)
    {
        GUI.Label(new Rect(x, y, 46, 14), label, smallStyle);
        GUI.DrawTexture(new Rect(x + 48, y + 3, 72, 8), texBarBg);
        GUI.DrawTexture(new Rect(x + 48, y + 3, 72f * v, 8), texCyan);
    }

    void DrawCharSelect()
    {
        float W = Screen.width, H = Screen.height;
        GUI.DrawTexture(new Rect(0, 0, W, H), texPanelDark);
        float pw = Mathf.Min(700f, W - 16), ph = Mathf.Min(606f, H - 16);
        float px = W / 2 - pw / 2, py = H / 2 - ph / 2;
        GUI.DrawTexture(new Rect(px, py, pw, ph), texPanel);
        GUI.DrawTexture(new Rect(px, py, pw, 6), texCyan);
        GUI.Label(new Rect(px, py + 14, pw, 34), (charSelectFor == 0 ? "1P" : "相手") + "のキャラ選択", centerLabelStyle);

        int current = charSelectFor == 0 ? charType1 : charType2;
        float ry = py + 58;
        for (int i = 0; i < 6; i++)
        {
            Rect row = new Rect(px + 16, ry, pw - 32, 62);
            if (i == current) GUI.DrawTexture(new Rect(row.x - 3, row.y - 3, row.width + 6, row.height + 6), texGold);
            if (GUI.Button(row, "", btnStyle))
            {
                SetCharType(charSelectFor, i);
                charSelectFor = -1;
                return;
            }
            GUI.Label(new Rect(row.x + 14, row.y + 6, 300, 24), charNames[i], gaugeLabelStyle);
            GUI.Label(new Rect(row.x + 14, row.y + 32, row.width - 300, 20), charDesc[i], smallStyle);
            float sx = row.x + row.width - 268;
            DrawStatBar(sx, row.y + 8, statNames[0], charStats[i, 0]);
            DrawStatBar(sx + 134, row.y + 8, statNames[1], charStats[i, 1]);
            DrawStatBar(sx, row.y + 32, statNames[2], charStats[i, 2]);
            DrawStatBar(sx + 134, row.y + 32, statNames[3], charStats[i, 3]);
            ry += 70;
        }
        if (GUI.Button(new Rect(W / 2 - 110, py + ph - 52, 220, 40), "もどる", btnStyle))
        {
            PlayClick();
            charSelectFor = -1;
        }
    }

    void OnGUI()
    {
        InitUI();
        float W = Screen.width;
        float H = Screen.height;

        // ---------- Start screen ----------
        if (inStartScreen)
        {
            float pw = 560f, ph = Mathf.Min(790f, H - 8);
            float px = W / 2 - pw / 2, py = Mathf.Max(6f, H / 2 - ph / 2);
            GUI.DrawTexture(new Rect(px, py, pw, ph), texPanel);
            GUI.DrawTexture(new Rect(px, py, pw, 6), texCyan);

            GUI.Label(new Rect(px, py + 22, pw, 80), "PARTY", titleStyle);
            GUI.Label(new Rect(px, py + 94, pw, 80), "BADMINTON", titleStyle);
            GUI.Label(new Rect(px, py + 176, pw, 30), "オンライン対戦バドミントン", subTitleStyle);

            float bw = 320f, bh = 54f, bx = W / 2 - bw / 2;
            float cy = py + 222;
            if (GUI.Button(new Rect(bx, cy, bw, bh), "CPU戦", btnStyle))
            {
                PlayClick();
                twoPlayer = false;
                inStartScreen = false;
                ResetMatch();
            }
            cy += 66;
            GUI.Label(new Rect(px, cy, pw, 22), "ルームコード（友達と同じコードにする）", centerLabelStyle);
            cy += 24;
            if (textFieldStyle == null)
            {
                textFieldStyle = new GUIStyle(GUI.skin.textField);
                textFieldStyle.fontSize = 20;
                textFieldStyle.alignment = TextAnchor.MiddleCenter;
                Font roomFont = Resources.Load<Font>("NotoSansJP");
                if (roomFont != null) textFieldStyle.font = roomFont;
            }
            string newRoom = GUI.TextField(new Rect(bx, cy, bw, 36), roomCode, 12, textFieldStyle);
            if (newRoom != roomCode)
            {
                roomCode = newRoom;
                PlayerPrefs.SetString("roomCode", roomCode);
                PlayerPrefs.Save();
            }
            cy += 46;
            if (GUI.Button(new Rect(bx, cy, bw, bh), "オンライン接続", btnStyle))
            {
                PlayClick();
                StartOnline();
            }
            cy += 64;

            string status = onlineStatus;
            if (runner != null && runner.IsConnectedToServer && runner.SessionInfo != null)
            {
                status = "ルーム参加中: " + runner.SessionInfo.PlayerCount + "人（ルーム: " + RoomSessionName() + "）";
            }
            if (status != "")
            {
                GUI.Label(new Rect(px, cy, pw, 26), status, centerLabelStyle);
                cy += 32;
            }
            if (runner != null && runner.IsConnectedToServer && runner.SessionInfo != null && runner.SessionInfo.PlayerCount >= 2)
            {
                if (GUI.Button(new Rect(bx, cy, bw, bh), "オンライン対戦スタート", btnStyle))
                {
                    PlayClick();
                    StartOnlineMatch();
                }
                cy += 66;
            }

            // Settings: CPU difficulty (left) + match points (right)
            GUI.Label(new Rect(px + 15, cy, 250, 24), "CPUの強さ", centerLabelStyle);
            GUI.Label(new Rect(px + 295, cy, 250, 24), "試合ポイント", centerLabelStyle);
            cy += 28;
            string[] lvNames = new string[3] { "弱い", "普通", "強い" };
            float lvW = 74f, lvGap = 8f;
            float lvX = px + 30;
            for (int i = 0; i < 3; i++)
            {
                GUI.backgroundColor = (cpuLevel == i) ? new Color(1f, 0.85f, 0.3f) : Color.white;
                if (GUI.Button(new Rect(lvX + i * (lvW + lvGap), cy, lvW, 38), lvNames[i], btnStyle))
                {
                    PlayClick();
                    cpuLevel = i;
                    PlayerPrefs.SetInt("cpuLevel", cpuLevel);
                    PlayerPrefs.Save();
                }
            }
            int[] wsVals = new int[3] { 5, 11, 21 };
            string[] wsNames = new string[3] { "5点", "11点", "21点" };
            float wsX = px + 310;
            for (int i = 0; i < 3; i++)
            {
                GUI.backgroundColor = (winScore == wsVals[i]) ? new Color(1f, 0.85f, 0.3f) : Color.white;
                if (GUI.Button(new Rect(wsX + i * (lvW + lvGap), cy, lvW, 38), wsNames[i], btnStyle))
                {
                    PlayClick();
                    winScore = wsVals[i];
                    PlayerPrefs.SetInt("winScore", winScore);
                    PlayerPrefs.Save();
                }
            }
            GUI.backgroundColor = Color.white;
            cy += 50;

            // Volume sliders
            float slX = W / 2 - 110f;
            GUI.Label(new Rect(slX - 76, cy, 70, 24), "BGM", centerLabelStyle);
            float newBgm = GUI.HorizontalSlider(new Rect(slX, cy + 4, 220, 16), bgmVol, 0f, 1f);
            if (Mathf.Abs(newBgm - bgmVol) > 0.001f)
            {
                bgmVol = newBgm;
                ApplyVolumes();
                PlayerPrefs.SetFloat("bgmVol", bgmVol);
                PlayerPrefs.Save();
            }
            cy += 28;
            GUI.Label(new Rect(slX - 76, cy, 70, 24), "効果音", centerLabelStyle);
            float newSfx = GUI.HorizontalSlider(new Rect(slX, cy + 4, 220, 16), sfxVol, 0f, 1f);
            if (Mathf.Abs(newSfx - sfxVol) > 0.001f)
            {
                sfxVol = newSfx;
                ApplyVolumes();
                PlayerPrefs.SetFloat("sfxVol", sfxVol);
                PlayerPrefs.Save();
            }
            cy += 28;

            if (GUI.Button(new Rect(px + 30, py + ph - 122, 230, 40), "1Pキャラ変更", btnStyle)) charSelectFor = 0;
            if (GUI.Button(new Rect(px + pw - 260, py + ph - 122, 230, 40), "相手キャラ変更", btnStyle)) charSelectFor = 1;
            GUI.Label(new Rect(px, py + ph - 70, pw, 24), "1P: " + charNames[charType1] + "　/　相手: " + charNames[charType2], centerLabelStyle);
            GUI.Label(new Rect(px, py + ph - 42, pw, 24), "CPU戦: " + cpuWins + "勝" + cpuLosses + "敗　　オンライン: " + onlineWins + "勝" + onlineLosses + "敗", centerLabelStyle);

            if (charSelectFor >= 0) DrawCharSelect();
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

        // ---------- Match point banner ----------
        if (!gameOver && winScore > 1)
        {
            string mp = "";
            if (playerScore == winScore - 1 && cpuScore == winScore - 1) mp = "マッチポイント！";
            else if (playerScore == winScore - 1 && playerScore > cpuScore) mp = "マッチポイント！";
            else if (cpuScore == winScore - 1 && cpuScore > playerScore) mp = (onlineMatch ? "相手" : "CPU") + "のマッチポイント！";
            if (mp != "")
            {
                GUI.DrawTexture(new Rect(W / 2 - 150, 152, 300, 30), texPanelDark);
                GUI.Label(new Rect(W / 2 - 150, 154, 300, 26), mp, centerLabelStyle);
            }
        }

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

        // ---------- Game over panel ----------
        if (gameOver && charSelectFor < 0)
        {
            int btnCount = onlineMatch ? 3 : 4;
            float gw2 = 400f, gh2 = 30f + btnCount * 54f + (btnCount - 1) * 14f + 22f;
            float gpx = W / 2 - gw2 / 2, gpy = H / 2 - 20;
            GUI.DrawTexture(new Rect(gpx, gpy, gw2, gh2), texPanel);
            GUI.DrawTexture(new Rect(gpx, gpy, gw2, 6), texCyan);
            float gby = gpy + 30;
            if (GUI.Button(new Rect(gpx + 50, gby, gw2 - 100, 54), "再戦する", btnStyle))
            {
                if (onlineMatch) { if (netSync != null) netSync.PublishReset(); }
                else ResetMatch();
            }
            gby += 68;
            if (GUI.Button(new Rect(gpx + 50, gby, gw2 - 100, 54), "1Pキャラ変更", btnStyle)) charSelectFor = 0;
            gby += 68;
            if (!onlineMatch)
            {
                if (GUI.Button(new Rect(gpx + 50, gby, gw2 - 100, 54), "CPUキャラ変更", btnStyle)) charSelectFor = 1;
                gby += 68;
            }
            if (GUI.Button(new Rect(gpx + 50, gby, gw2 - 100, 54), "タイトルに戻る", btnStyle)) GoToTitle();
        }
        if (charSelectFor >= 0) DrawCharSelect();

        // ---------- Help ----------
        if (showHelp)
        {
            float hw = 820f, hh = 170f;
            GUI.DrawTexture(new Rect(W / 2 - hw / 2, H / 2 - hh / 2, hw, hh), texPanel);
            GUI.Label(new Rect(W / 2 - hw / 2 + 24, H / 2 - hh / 2 + 18, hw - 48, 26), "1P: WASD移動, Shift=ダッシュ, スペース=クリア, X=スマッシュ, C=ドロップ, Z/V=キャラ必殺, B=絶対ガード, T=キャラ変更", centerLabelStyle);
            GUI.Label(new Rect(W / 2 - hw / 2 + 24, H / 2 - hh / 2 + 52, hw - 48, 26), "サーブ: 打つキーでロング/ショート/フリック, 一番後ろの線から打つ", centerLabelStyle);
            GUI.Label(new Rect(W / 2 - hw / 2 + 24, H / 2 - hh / 2 + 86, hw - 48, 26), "打ち方: キーを押して離すと打つ。長押しでチャージ（強いショット＋ブレ減少）", centerLabelStyle);
            GUI.Label(new Rect(W / 2 - hw / 2 + 24, H / 2 - hh / 2 + 120, hw - 48, 26), "R=再戦, Esc=タイトル, H=ヘルプ表示/非表示", centerLabelStyle);
        }
    }
}
