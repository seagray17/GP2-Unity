using UnityEngine;

public class BattleHud : MonoBehaviour
{
    private PlayerController player;
    private CombatStats playerStats;
    private CombatStats bossStats;

    private float playerTrailRatio = 1f;
    private float bossTrailRatio = 1f;

    private Texture2D whiteTex;
    private GUIStyle labelStyle;
    private GUIStyle keyStyle;
    private GUIStyle nameStyle;
    private GUIStyle cdStyle;
    private GUIStyle bannerStyle;
    private float lastScale = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        if (FindFirstObjectByType<BattleHud>() != null) return;
        GameObject hudObj = new GameObject("BattleHud");
        DontDestroyOnLoad(hudObj);
        hudObj.AddComponent<BattleHud>();
    }

    private void Awake()
    {
        whiteTex = Texture2D.whiteTexture;
    }

    private void Update()
    {
        BindTargets();

        if (playerStats != null && playerStats.MaxHp > 0f)
        {
            float target = Mathf.Clamp01(playerStats.CurrentHp / playerStats.MaxHp);
            playerTrailRatio = Mathf.MoveTowards(playerTrailRatio, target, Time.unscaledDeltaTime * 0.45f);
        }

        if (bossStats != null && bossStats.MaxHp > 0f)
        {
            float target = Mathf.Clamp01(bossStats.CurrentHp / bossStats.MaxHp);
            bossTrailRatio = Mathf.MoveTowards(bossTrailRatio, target, Time.unscaledDeltaTime * 0.45f);
        }
    }

    private void BindTargets()
    {
        if (player == null)
        {
            player = FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                playerStats = player.GetComponent<CombatStats>();
            }
        }

        if (bossStats == null)
        {
            SansBossAI boss = FindFirstObjectByType<SansBossAI>();
            if (boss != null)
            {
                bossStats = boss.GetComponent<CombatStats>();
            }
        }
    }

    private float GetUiScale()
    {
        float byHeight = Screen.height / 720f;
        float byWidth = Screen.width / 1280f;
        return Mathf.Clamp(Mathf.Min(byHeight, byWidth), 1.0f, 2.0f);
    }

    private void EnsureStyles(float s)
    {
        if (labelStyle != null && Mathf.Abs(lastScale - s) < 0.01f) return;
        lastScale = s;

        labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(16f * s),
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.95f, 0.98f, 1f) }
        };

        keyStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(12f * s),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperCenter,
            normal = { textColor = new Color(0.65f, 0.94f, 1f) }
        };

        nameStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(13f * s),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.LowerCenter,
            normal = { textColor = Color.white }
        };

        cdStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(20f * s),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white }
        };

        bannerStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(46f * s),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white }
        };
    }

    private void OnGUI()
    {
        float s = GetUiScale();
        EnsureStyles(s);

        if (bossStats != null)
        {
            float w = Mathf.Min(560f * s, Screen.width * 0.56f);
            float h = 22f * s;
            float x = (Screen.width - w) * 0.5f;
            float y = 28f * s;
            float ratio = bossStats.MaxHp > 0f ? Mathf.Clamp01(bossStats.CurrentHp / bossStats.MaxHp) : 0f;
            DrawBar(
                new Rect(x, y, w, h),
                ratio,
                bossTrailRatio,
                new Color(0f, 0.85f, 1f),
                $"SANS   {Mathf.CeilToInt(bossStats.CurrentHp)} / {Mathf.CeilToInt(bossStats.MaxHp)}",
                s
            );
        }

        // 플레이어 UI를 좌측 하단 모서리로 배치해 중앙 전장 시야 확보
        float marginX = 22f * s;
        float marginY = 18f * s;
        float slotW = 86f * s;
        float slotH = 64f * s;
        float gap = 8f * s;
        float totalW = slotW * 4f + gap * 3f;
        float slotsY = Screen.height - slotH - marginY;

        if (playerStats != null)
        {
            float h = 18f * s;
            float y = slotsY - h - 10f * s;
            float ratio = playerStats.MaxHp > 0f ? Mathf.Clamp01(playerStats.CurrentHp / playerStats.MaxHp) : 0f;
            string shieldTag = playerStats.IsShieldActive ? "  [방어]" : string.Empty;
            DrawBar(
                new Rect(marginX, y, totalW, h),
                ratio,
                playerTrailRatio,
                new Color(0.48f, 0.9f, 1f),
                $"FRIEREN   {Mathf.CeilToInt(playerStats.CurrentHp)} / {Mathf.CeilToInt(playerStats.MaxHp)}{shieldTag}",
                s
            );
        }

        if (player != null)
        {
            DrawSkillSlot(new Rect(marginX + (slotW + gap) * 0f, slotsY, slotW, slotH), "J / LMB", "졸트라크", player.ZoltraakRemaining, player.ZoltraakCooldown, new Color(0.45f, 0.92f, 1f), s);
            DrawSkillSlot(new Rect(marginX + (slotW + gap) * 1f, slotsY, slotW, slotH), "K / RMB", "방어 마법", player.DefenseRemaining, player.DefenseCooldown, new Color(0.35f, 0.85f, 1f), s);
            DrawSkillSlot(new Rect(marginX + (slotW + gap) * 2f, slotsY, slotW, slotH), "L / E", "주드라질름", player.JudradjimRemaining, player.JudradjimCooldown, new Color(0.62f, 0.45f, 1f), s);
            DrawSkillSlot(new Rect(marginX + (slotW + gap) * 3f, slotsY, slotW, slotH), "SPACE", "비행 회피", player.DashRemaining, player.DashCooldown, new Color(0.75f, 0.96f, 1f), s);
        }

        if (bossStats != null && bossStats.CurrentHp <= 0f)
        {
            DrawCenterBanner("VICTORY", new Color(0.45f, 0.95f, 1f), s);
        }
        else if (playerStats != null && playerStats.CurrentHp <= 0f)
        {
            DrawCenterBanner("DEFEATED", new Color(1f, 0.35f, 0.4f), s);
        }
    }

    private void DrawBar(Rect rect, float ratio, float trailRatio, Color fillColor, string title, float s)
    {
        float labelH = 20f * s;
        Rect labelRect = new Rect(rect.x, rect.y - labelH - 3f * s, rect.width, labelH);
        GUI.Label(labelRect, title, labelStyle);

        float border = 2f * s;
        DrawRect(new Rect(rect.x - border, rect.y - border, rect.width + border * 2f, rect.height + border * 2f), new Color(0.03f, 0.04f, 0.07f, 0.85f));
        DrawRect(rect, new Color(0.14f, 0.16f, 0.22f, 0.82f));

        if (trailRatio > ratio)
        {
            DrawRect(new Rect(rect.x, rect.y, rect.width * trailRatio, rect.height), new Color(1f, 0.92f, 0.55f, 0.85f));
        }

        DrawRect(new Rect(rect.x, rect.y, rect.width * ratio, rect.height), fillColor);
    }

    private void DrawSkillSlot(Rect rect, string keyLabel, string skillName, float remaining, float duration, Color accent, float s)
    {
        bool ready = remaining <= 0.001f;
        float border = 2f * s;
        DrawRect(new Rect(rect.x - border, rect.y - border, rect.width + border * 2f, rect.height + border * 2f), ready ? accent : new Color(0.28f, 0.32f, 0.4f, 0.85f));
        DrawRect(rect, new Color(0.06f, 0.08f, 0.13f, 0.82f));

        if (!ready && duration > 0f)
        {
            float frac = Mathf.Clamp01(remaining / duration);
            float h = rect.height * frac;
            DrawRect(new Rect(rect.x, rect.y + (rect.height - h), rect.width, h), new Color(0f, 0f, 0f, 0.65f));
        }

        GUI.Label(new Rect(rect.x, rect.y + 5f * s, rect.width, 18f * s), keyLabel, keyStyle);

        nameStyle.normal.textColor = ready ? Color.white : new Color(0.65f, 0.7f, 0.78f);
        GUI.Label(new Rect(rect.x, rect.y + rect.height - 20f * s, rect.width, 18f * s), skillName, nameStyle);

        if (!ready)
        {
            GUI.Label(rect, remaining.ToString("0.0"), cdStyle);
        }
    }

    private void DrawCenterBanner(string text, Color color, float s)
    {
        float h = 120f * s;
        DrawRect(new Rect(0f, Screen.height * 0.5f - h * 0.5f, Screen.width, h), new Color(0.02f, 0.03f, 0.06f, 0.78f));
        bannerStyle.normal.textColor = color;
        GUI.Label(new Rect(0f, Screen.height * 0.5f - h * 0.4f, Screen.width, h * 0.8f), text, bannerStyle);
    }

    private void DrawRect(Rect rect, Color color)
    {
        Color prev = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, whiteTex);
        GUI.color = prev;
    }
}
