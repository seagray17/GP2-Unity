using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CombatStats))]
public class SansBossAI : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private float arenaRadius = 11f;

    [Header("샌즈 모티프 VFX 프리팹")]
    [SerializeField] private GameObject whiteBonePrefab;
    [SerializeField] private GameObject blueBonePrefab;
    [SerializeField] private GameObject gasterBlasterPrefab;
    [SerializeField] private GameObject eyeFlashVfxPrefab;

    private ProceduralCharacterAnim charAnim;

    private void Start()
    {
        if (player == null)
        {
            PlayerController pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) player = pc.transform;
        }
        charAnim = GetComponent<ProceduralCharacterAnim>();
        StartCoroutine(BossLoop());
    }

    private IEnumerator BossLoop()
    {
        yield return new WaitForSeconds(1.2f);
        int patternIndex = 0;

        while (player != null)
        {
            if (charAnim == null) charAnim = GetComponent<ProceduralCharacterAnim>();

            switch (patternIndex % 3)
            {
                case 0:
                    yield return StartCoroutine(FireBoneFan());
                    break;
                case 1:
                    yield return StartCoroutine(FireBlueBoneWave());
                    break;
                case 2:
                    yield return StartCoroutine(SummonGasterBlasters());
                    break;
            }

            TeleportWithFlash();
            patternIndex++;
            yield return new WaitForSeconds(1.5f);
        }
    }

    private IEnumerator FireBoneFan()
    {
        Vector3 baseDir = player.position - transform.position;
        baseDir.y = 0f;
        baseDir.Normalize();

        if (charAnim != null) charAnim.TriggerCast(0, 0.35f);
        GameJuice.Ensure().PunchScale(transform, new Vector3(0.24f, -0.18f, 0.24f), 0.14f);

        for (int i = -2; i <= 2; i++)
        {
            Vector3 dir = Quaternion.Euler(0f, i * 13f, 0f) * baseDir;
            GameObject bone = Instantiate(whiteBonePrefab, transform.position + Vector3.up * 0.6f, Quaternion.LookRotation(dir));
            if (bone.TryGetComponent(out VfxProjectile proj))
            {
                proj.Init(dir, "Player");
            }
        }
        yield return new WaitForSeconds(0.9f);
    }

    private IEnumerator FireBlueBoneWave()
    {
        Vector3 dir = player.position - transform.position;
        dir.y = 0f;
        dir.Normalize();

        if (charAnim != null) charAnim.TriggerCast(1, 0.45f);
        GameJuice.Ensure().FlashRenderer(gameObject, new Color(0f, 0.92f, 1f), 0.14f);

        for (int i = 0; i < 3; i++)
        {
            GameObject bone = Instantiate(blueBonePrefab, transform.position + Vector3.up * 0.6f, Quaternion.LookRotation(dir));
            if (bone.TryGetComponent(out VfxProjectile proj))
            {
                proj.Init(dir, "Player");
            }
            yield return new WaitForSeconds(0.32f);
        }
    }

    private IEnumerator SummonGasterBlasters()
    {
        if (charAnim != null) charAnim.TriggerCast(1, 0.55f);

        float[] angles = { 0f, 120f, 240f };
        foreach (float angle in angles)
        {
            Vector3 offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * 7.5f;
            Vector3 spawnPos = player.position + offset;
            spawnPos.y = 0.8f;

            Vector3 aimDir = player.position - spawnPos;
            aimDir.y = 0f;
            StartCoroutine(FireSingleBlaster(spawnPos, aimDir.normalized));
        }
        yield return new WaitForSeconds(1.6f);
    }

    private IEnumerator FireSingleBlaster(Vector3 pos, Vector3 dir)
    {
        GameObject blaster = Instantiate(gasterBlasterPrefab, pos, Quaternion.LookRotation(dir));
        GameJuice juice = GameJuice.Ensure();
        juice.PunchScale(blaster.transform, new Vector3(0.35f, 0.35f, 0.35f), 0.16f);

        yield return new WaitForSeconds(0.7f);

        juice.Shake(0.34f, 0.22f);
        juice.SpawnBurst(pos + dir * 1.2f, new Color(0f, 0.9f, 1f), 14, 7.5f);

        if (player != null)
        {
            Vector2 toPlayer = new Vector2(player.position.x - pos.x, player.position.z - pos.z);
            Vector2 beamDir = new Vector2(dir.x, dir.z).normalized;
            float proj = Vector2.Dot(toPlayer, beamDir);
            if (proj >= -0.5f && proj <= 18.5f)
            {
                float perpDist = (toPlayer - beamDir * proj).magnitude;
                if (perpDist <= 1.25f && player.TryGetComponent(out CombatStats playerStats))
                {
                    playerStats.TakeDamage(20f);
                }
            }
        }

        yield return new WaitForSeconds(0.55f);
        Destroy(blaster);
    }

    private void TeleportWithFlash()
    {
        GameJuice juice = GameJuice.Ensure();
        juice.SpawnBurst(transform.position + Vector3.up * 0.6f, new Color(0f, 0.95f, 1f), 14, 6f);

        if (eyeFlashVfxPrefab != null)
        {
            Destroy(Instantiate(eyeFlashVfxPrefab, transform.position + Vector3.up, Quaternion.identity), 0.7f);
        }

        Vector2 randomCircle = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(5.5f, arenaRadius);
        transform.position = new Vector3(randomCircle.x, transform.position.y, randomCircle.y);

        if (charAnim != null) charAnim.TriggerTeleport();
        juice.PunchScale(transform, new Vector3(-0.26f, 0.32f, -0.26f), 0.16f);
        juice.SpawnBurst(transform.position + Vector3.up * 0.6f, new Color(1f, 0.9f, 0.25f), 12, 5.5f);
    }
}
