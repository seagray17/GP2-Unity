using UnityEngine; // 처음봄, MonoBehaviour 사용하려면 이 한줄을 써야 한다.

public class PlayerController : MonoBehaviour // 처음봄
{
    public float moveSpeed = 5f;
    public float attackRange = 1.5f;
    public float attackCooldown = 0.85f;

    private Vector2 targetPosition;
    private GameObject targetEnemy;
    private GameObject targetChest;
    private float lastAttackTime;
    private PlayerStats stats;

    void Start()
    {
        stats = GetComponent<PlayerStats>();
        targetPosition = transform.position;
    }

    void Update()
    {
        if (GameManager.Instance.IsGameOver) return;

        HandleMouseInput();
        HandleMovementAndAction();
        HandleSkillInput();
    }

    void HandleMouseInput()
    {
        if (Input.GetMouseButtonDown(0))
        {
            // UI Ŭ�� �� ���� �̵� ����
            if (UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()) return;

            Vector2 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            RaycastHit2D hit = Physics2D.Raycast(mousePos, Vector2.zero);

            if (hit.collider != null)
            {
                if (hit.collider.CompareTag("Enemy"))
                {
                    targetEnemy = hit.collider.gameObject;
                    targetChest = null;
                    return;
                }
                else if (hit.collider.CompareTag("Chest"))
                {
                    targetChest = hit.collider.gameObject;
                    targetEnemy = null;
                    return;
                }
            }

            // �Ϲ� �ٴ� Ŭ��
            targetEnemy = null;
            targetChest = null;
            targetPosition = mousePos;
        }
    }

    void HandleMovementAndAction()
    {
        if (targetChest != null)
        {
            targetPosition = targetChest.transform.position;
            if (Vector2.Distance(transform.position, targetPosition) <= 1.2f)
            {
                targetChest.GetComponent<Chest>().Open();
                targetChest = null;
                targetPosition = transform.position;
            }
        }
        else if (targetEnemy != null)
        {
            targetPosition = targetEnemy.transform.position;
            if (Vector2.Distance(transform.position, targetPosition) <= attackRange)
            {
                targetPosition = transform.position; // ��Ÿ� �� ����
                if (Time.time >= lastAttackTime + attackCooldown)
                {
                    lastAttackTime = Time.time;
                    targetEnemy.GetComponent<EnemyAI>().TakeDamage(stats.TotalAtk);
                }
            }
        }

        transform.position = Vector2.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);
    }

    void HandleSkillInput()
    {
        if (Input.GetKeyDown(KeyCode.Q)) UseSkillQ();
        if (Input.GetKeyDown(KeyCode.W)) UseSkillW();
        if (Input.GetKeyDown(KeyCode.E)) UseSkillE();
    }

    void UseSkillQ() // ��Ÿ (����)
    {
        if (targetEnemy != null && Vector2.Distance(transform.position, targetEnemy.transform.position) <= 2.5f)
        {
            if (stats.UseMana(12))
                targetEnemy.GetComponent<EnemyAI>().TakeDamage(Mathf.RoundToInt(stats.TotalAtk * 2.0f));
        }
    }

    void UseSkillW() // ȸ������ (�ֺ� ����)
    {
        if (!stats.UseMana(20)) return;
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, 2.8f);
        foreach (var hit in hits)
        {
            if (hit.CompareTag("Enemy"))
                hit.GetComponent<EnemyAI>().TakeDamage(Mathf.RoundToInt(stats.TotalAtk * 1.5f));
        }
    }

    void UseSkillE() // ����ġ��
    {
        if (stats.UseMana(18))
            stats.Heal(50);
    }
}

// 해석 - 이름으로 해석한다. ':' MonoBehaviour
// ':' MonoBehaviour를 상속했다.
// 한줄 요약 : MonoBehaviour 기능을 물려받은 플레이어를 조작하는 기능(Script)이다.