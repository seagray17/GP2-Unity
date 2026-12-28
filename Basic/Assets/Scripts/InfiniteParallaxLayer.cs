using UnityEngine;

public class InfiniteParallaxLayer : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float parallaxFactor = 0.5f;
    [SerializeField] private float tileWidth = 24f;

    private Vector3 startLayerPos;
    private Vector3 startTargetPos;
    private Transform[] tiles;

    private void Awake()
    {
        ResolveTarget();
        startLayerPos = transform.position;
        startTargetPos = target != null ? target.position : Vector3.zero;

        tiles = new Transform[transform.childCount];
        for (int i = 0; i < transform.childCount; i++)
        {
            tiles[i] = transform.GetChild(i);
        }
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            ResolveTarget();
            if (target == null)
            {
                return;
            }
            startTargetPos = target.position;
        }

        float deltaX = target.position.x - startTargetPos.x;
        float scrollOffset = deltaX * (1f - parallaxFactor);
        transform.position = new Vector3(startLayerPos.x + scrollOffset, startLayerPos.y, startLayerPos.z);

        if (tiles == null || tiles.Length == 0 || tileWidth <= 0.01f)
        {
            return;
        }

        float totalSpan = tileWidth * tiles.Length;
        float halfSpan = totalSpan * 0.5f;

        for (int i = 0; i < tiles.Length; i++)
        {
            Transform tile = tiles[i];
            if (tile == null)
            {
                continue;
            }

            float diff = tile.position.x - target.position.x;
            if (diff < -halfSpan)
            {
                tile.position += Vector3.right * totalSpan;
            }
            else if (diff > halfSpan)
            {
                tile.position -= Vector3.right * totalSpan;
            }
        }
    }

    private void ResolveTarget()
    {
        PlayerAnimationController player = FindFirstObjectByType<PlayerAnimationController>();
        if (player != null)
        {
            target = player.transform;
            return;
        }

        if (Camera.main != null)
        {
            target = Camera.main.transform;
        }
    }
}
