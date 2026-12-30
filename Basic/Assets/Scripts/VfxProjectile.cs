using UnityEngine;

public class VfxProjectile : MonoBehaviour
{
    [SerializeField] private float speed = 22f;
    [SerializeField] private float damage = 12f;
    [SerializeField] private float lifeTime = 3f;
    [SerializeField] private float hitRadius = 0.85f;
    [SerializeField] private bool isBlueAttack;
    [SerializeField] private string targetTag = "Enemy";
    [SerializeField] private GameObject hitVfxPrefab;

    private Vector3 moveDir;
    private bool hasHit;
    private Transform cachedTarget;

    public void Init(Vector3 direction, string target)
    {
        moveDir = new Vector3(direction.x, 0f, direction.z).normalized;
        targetTag = target;
        if (moveDir.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(moveDir, Vector3.up);
        }
        CacheTarget();
        Destroy(gameObject, lifeTime);
    }

    private void CacheTarget()
    {
        if (targetTag == "Player")
        {
            PlayerController pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) cachedTarget = pc.transform;
        }
        else if (targetTag == "Enemy")
        {
            SansBossAI boss = FindFirstObjectByType<SansBossAI>();
            if (boss != null) cachedTarget = boss.transform;
        }
    }

    private void Update()
    {
        transform.position += moveDir * (speed * Time.deltaTime);

        if (hasHit) return;
        if (cachedTarget == null) CacheTarget();

        if (cachedTarget != null)
        {
            float dx = transform.position.x - cachedTarget.position.x;
            float dz = transform.position.z - cachedTarget.position.z;
            if (dx * dx + dz * dz <= hitRadius * hitRadius)
            {
                ApplyHit(cachedTarget.gameObject);
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasHit) return;
        if (!other.CompareTag(targetTag)) return;
        ApplyHit(other.gameObject);
    }

    private void ApplyHit(GameObject targetObj)
    {
        CombatStats stats = targetObj.GetComponentInParent<CombatStats>();
        if (stats == null) return;

        if (isBlueAttack && !stats.IsMoving)
        {
            return;
        }

        hasHit = true;
        stats.TakeDamage(damage, isBlueAttack);

        if (hitVfxPrefab != null)
        {
            Instantiate(hitVfxPrefab, transform.position, Quaternion.identity);
        }

        Destroy(gameObject);
    }
}
