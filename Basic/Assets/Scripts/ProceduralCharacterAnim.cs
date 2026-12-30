using UnityEngine;

public class ProceduralCharacterAnim : MonoBehaviour
{
    public enum CharacterRole
    {
        Frieren,
        Sans
    }

    [SerializeField] private CharacterRole role = CharacterRole.Frieren;

    private Transform visualRoot;
    private Transform staffPivot;
    private Transform rightHandPivot;
    private Transform leftEyeObj;
    private Transform rightEyeObj;

    private CombatStats stats;
    private Vector3 lastPos;
    private float bobTime;
    private float castAnimTimer;
    private float castAnimDuration = 0.25f;
    private float castType;
    private float teleportScaleTimer;
    private bool initialized;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoAttach()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null && player.GetComponent<ProceduralCharacterAnim>() == null)
        {
            var anim = player.gameObject.AddComponent<ProceduralCharacterAnim>();
            anim.Setup(CharacterRole.Frieren);
        }

        SansBossAI boss = FindFirstObjectByType<SansBossAI>();
        if (boss != null && boss.GetComponent<ProceduralCharacterAnim>() == null)
        {
            var anim = boss.gameObject.AddComponent<ProceduralCharacterAnim>();
            anim.Setup(CharacterRole.Sans);
        }
    }

    public void Setup(CharacterRole targetRole)
    {
        role = targetRole;
        InitializeRig();
    }

    private void Awake()
    {
        stats = GetComponent<CombatStats>();
        lastPos = transform.position;
    }

    private void Start()
    {
        InitializeRig();
    }

    private void InitializeRig()
    {
        if (initialized) return;
        initialized = true;

        MeshRenderer rootRenderer = GetComponent<MeshRenderer>();
        MeshFilter rootFilter = GetComponent<MeshFilter>();
        Material baseMat = rootRenderer != null ? rootRenderer.sharedMaterial : null;
        Mesh baseMesh = rootFilter != null ? rootFilter.sharedMesh : null;
        if (rootRenderer != null) rootRenderer.enabled = false;

        GameObject rig = new GameObject("AnimRig");
        rig.transform.SetParent(transform, false);
        visualRoot = rig.transform;

        GameObject body = new GameObject("Body");
        body.transform.SetParent(visualRoot, false);
        if (baseMesh != null && baseMat != null)
        {
            body.AddComponent<MeshFilter>().sharedMesh = baseMesh;
            body.AddComponent<MeshRenderer>().sharedMaterial = baseMat;
        }

        if (role == CharacterRole.Frieren)
        {
            BuildFrierenParts(visualRoot);
        }
        else
        {
            BuildSansParts(visualRoot);
        }
    }

    private void BuildFrierenParts(Transform parent)
    {
        Material hairMat = MakeMat(new Color(0.95f, 0.96f, 1f), new Color(0.55f, 0.78f, 1f) * 0.45f);
        Material goldMat = MakeMat(new Color(0.98f, 0.82f, 0.32f), new Color(1f, 0.78f, 0.25f) * 1.1f);
        Material gemMat = MakeMat(new Color(0.95f, 0.2f, 0.35f), new Color(1f, 0.25f, 0.45f) * 2.4f);
        Material staffMat = MakeMat(new Color(0.86f, 0.76f, 0.58f), new Color(0.4f, 0.35f, 0.2f) * 0.3f);

        CreatePart(parent, "TwinTail_L", PrimitiveType.Capsule, new Vector3(-0.48f, 0.42f, -0.22f), new Vector3(0.24f, 0.42f, 0.24f), new Vector3(18f, 0f, 16f), hairMat);
        CreatePart(parent, "TwinTail_R", PrimitiveType.Capsule, new Vector3(0.48f, 0.42f, -0.22f), new Vector3(0.24f, 0.42f, 0.24f), new Vector3(18f, 0f, -16f), hairMat);

        GameObject pivot = new GameObject("StaffPivot");
        pivot.transform.SetParent(parent, false);
        pivot.transform.localPosition = new Vector3(0.58f, 0.1f, 0.25f);
        staffPivot = pivot.transform;

        CreatePart(staffPivot, "StaffShaft", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.45f), new Vector3(0.08f, 0.95f, 0.08f), new Vector3(90f, 0f, 0f), staffMat);
        CreatePart(staffPivot, "StaffRing", PrimitiveType.Cylinder, new Vector3(0f, 0f, 1.42f), new Vector3(0.36f, 0.05f, 0.36f), Vector3.zero, goldMat);
        CreatePart(staffPivot, "StaffGem", PrimitiveType.Sphere, new Vector3(0f, 0f, 1.42f), new Vector3(0.2f, 0.2f, 0.2f), Vector3.zero, gemMat);
    }

    private void BuildSansParts(Transform parent)
    {
        Material hoodieMat = MakeMat(new Color(0.14f, 0.45f, 0.92f), new Color(0.1f, 0.45f, 1f) * 0.5f);
        Material cyanEyeMat = MakeMat(new Color(0f, 0.95f, 1f), new Color(0f, 0.95f, 1f) * 3.0f);
        Material whiteEyeMat = MakeMat(Color.white, Color.white * 1.4f);

        CreatePart(parent, "HoodieTorso", PrimitiveType.Cube, new Vector3(0f, -0.18f, 0f), new Vector3(1.12f, 0.92f, 0.85f), Vector3.zero, hoodieMat);
        leftEyeObj = CreatePart(parent, "Eye_L", PrimitiveType.Sphere, new Vector3(-0.2f, 0.56f, 0.46f), new Vector3(0.18f, 0.18f, 0.12f), Vector3.zero, cyanEyeMat).transform;
        rightEyeObj = CreatePart(parent, "Eye_R", PrimitiveType.Sphere, new Vector3(0.2f, 0.56f, 0.46f), new Vector3(0.18f, 0.18f, 0.12f), Vector3.zero, whiteEyeMat).transform;

        GameObject hand = new GameObject("HandPivot");
        hand.transform.SetParent(parent, false);
        hand.transform.localPosition = new Vector3(0.72f, 0.05f, 0.35f);
        rightHandPivot = hand.transform;
        CreatePart(rightHandPivot, "SkeletonHand", PrimitiveType.Sphere, new Vector3(0f, 0f, 0.25f), new Vector3(0.28f, 0.24f, 0.34f), Vector3.zero, whiteEyeMat);
    }

    public void TriggerCast(int style = 0, float duration = 0.26f)
    {
        castType = style;
        castAnimDuration = Mathf.Max(0.08f, duration);
        castAnimTimer = castAnimDuration;
    }

    public void TriggerTeleport()
    {
        teleportScaleTimer = 0.24f;
    }

    private void Update()
    {
        if (visualRoot == null) return;

        float dt = Time.unscaledDeltaTime;
        Vector3 delta = transform.position - lastPos;
        lastPos = transform.position;
        delta.y = 0f;

        float speed = dt > 0.0001f ? delta.magnitude / dt : 0f;
        bool moving = speed > 0.35f || (stats != null && stats.IsMoving);

        bobTime += dt * (moving ? 11f : 3.2f);
        float bobY = Mathf.Sin(bobTime) * (moving ? 0.14f : 0.06f);
        visualRoot.localPosition = new Vector3(0f, bobY, 0f);

        Vector3 localVel = transform.InverseTransformDirection(delta.normalized);
        float targetPitch = moving ? localVel.z * 14f : 0f;
        float targetRoll = moving ? -localVel.x * 16f : Mathf.Sin(bobTime * 0.5f) * 2.5f;

        if (castAnimTimer > 0f)
        {
            castAnimTimer = Mathf.Max(0f, castAnimTimer - dt);
        }
        float castProgress = castAnimTimer > 0f ? Mathf.Sin((castAnimTimer / castAnimDuration) * Mathf.PI) : 0f;

        if (role == CharacterRole.Frieren)
        {
            UpdateFrierenAnim(targetPitch, targetRoll, castProgress);
        }
        else
        {
            UpdateSansAnim(dt, targetPitch, targetRoll, castProgress);
        }
    }

    private void UpdateFrierenAnim(float pitch, float roll, float castProgress)
    {
        visualRoot.localRotation = Quaternion.Lerp(
            visualRoot.localRotation,
            Quaternion.Euler(pitch + castProgress * 8f, 0f, roll),
            Time.unscaledDeltaTime * 14f
        );

        if (staffPivot != null)
        {
            float swingX = castType == 1 ? -castProgress * 55f : -castProgress * 28f;
            float thrustZ = 0.25f + castProgress * 0.42f;
            staffPivot.localPosition = new Vector3(0.58f, 0.1f + Mathf.Sin(bobTime) * 0.05f, thrustZ);
            staffPivot.localRotation = Quaternion.Euler(swingX, 0f, castType == 1 ? castProgress * 35f : 0f);
        }
    }

    private void UpdateSansAnim(float dt, float pitch, float roll, float castProgress)
    {
        float shrug = Mathf.Sin(bobTime * 1.4f) * 3.5f;
        visualRoot.localRotation = Quaternion.Euler(pitch - castProgress * 10f, shrug, roll);

        if (teleportScaleTimer > 0f)
        {
            teleportScaleTimer = Mathf.Max(0f, teleportScaleTimer - dt);
            float t = 1f - (teleportScaleTimer / 0.24f);
            float sx = Mathf.Lerp(0.15f, 1f, t);
            float sy = Mathf.Lerp(1.75f, 1f, t);
            visualRoot.localScale = new Vector3(sx, sy, sx);
        }
        else
        {
            visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, Vector3.one, dt * 14f);
        }

        if (rightHandPivot != null)
        {
            float raise = castProgress * 0.65f;
            rightHandPivot.localPosition = new Vector3(0.72f, 0.05f + raise, 0.35f + castProgress * 0.35f);
        }

        if (leftEyeObj != null)
        {
            float eyePulse = 1f + Mathf.Sin(Time.unscaledTime * 12f) * 0.22f + castProgress * 0.4f;
            leftEyeObj.localScale = new Vector3(0.18f * eyePulse, 0.18f * eyePulse, 0.12f);
        }
    }

    private static GameObject CreatePart(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        Collider col = obj.GetComponent<Collider>();
        if (col != null) Destroy(col);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = scale;
        obj.transform.localEulerAngles = euler;
        if (mat != null) obj.GetComponent<Renderer>().sharedMaterial = mat;
        return obj;
    }

    private static Material MakeMat(Color baseColor, Color emission)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
        mat.EnableKeyword("_EMISSION");
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission);
        return mat;
    }
}
