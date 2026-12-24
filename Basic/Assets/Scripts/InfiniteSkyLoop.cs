using System.Collections.Generic;
using UnityEngine;

public class InfiniteSkyLoop : MonoBehaviour
{
    private class LayerLoopData
    {
        public Transform layerRoot;
        public float speedFactor;
        public readonly List<Transform> tiles = new List<Transform>();
    }

    [Header("무한 반복 타일 설정")]
    [SerializeField] private float tileWidth = 20f;
    [SerializeField] private float baseSpeed = 2.2f;
    [SerializeField] private bool scrollLeft = true;

    [Header("플레이어 속도·부스트 연동")]
    [SerializeField] private SkyPlayerInput playerInput;
    [SerializeField] private float moveSpeedBonus = 1.9f;
    [SerializeField] private float reverseSlowdown = 0.75f;
    [SerializeField] private float boostSpeedMultiplier = 1.9f;
    [SerializeField] private float minSpeedMultiplier = 0.45f;
    [SerializeField] private float speedSmoothRate = 8f;

    [Header("5단계 거리별 시차 배율")]
    [SerializeField] private float farBackgroundFactor = 0.08f;
    [SerializeField] private float backgroundFactor = 0.25f;
    [SerializeField] private float midgroundFactor = 0.55f;
    [SerializeField] private float playfieldFactor = 0.0f;
    [SerializeField] private float foregroundFactor = 1.2f;

    public float CurrentScrollSpeed { get; private set; }
    public float CurrentSpeedRatio => baseSpeed > 0.001f ? CurrentScrollSpeed / baseSpeed : 1f;

    private readonly List<LayerLoopData> loopingLayers = new List<LayerLoopData>();
    private bool initialized;

    private void Start()
    {
        InitializeLoop();
    }

    public void BindPlayerInput(SkyPlayerInput input)
    {
        playerInput = input;
    }

    public void SetBaseSpeed(float speed)
    {
        baseSpeed = Mathf.Max(0f, speed);
    }

    public void InitializeLoop()
    {
        if (initialized)
            return;

        if (playerInput == null)
        {
            playerInput = FindFirstObjectByType<SkyPlayerInput>();
        }

        loopingLayers.Clear();
        RegisterLayer("01_FarBackground", farBackgroundFactor);
        RegisterLayer("02_Background", backgroundFactor);
        RegisterLayer("03_Midground", midgroundFactor);
        RegisterLayer("04_Playfield", playfieldFactor);
        RegisterLayer("05_Foreground", foregroundFactor);

        CurrentScrollSpeed = baseSpeed;
        initialized = true;
    }

    private void RegisterLayer(string childName, float factor)
    {
        if (Mathf.Approximately(factor, 0f))
            return;

        Transform layer = transform.Find(childName);
        if (layer == null || layer.childCount == 0)
            return;

        List<Transform> originals = new List<Transform>();
        for (int i = 0; i < layer.childCount; i++)
        {
            originals.Add(layer.GetChild(i));
        }

        LayerLoopData data = new LayerLoopData
        {
            layerRoot = layer,
            speedFactor = factor
        };

        GameObject centerTile = new GameObject("LoopTile_C");
        centerTile.transform.SetParent(layer, false);
        centerTile.transform.localPosition = Vector3.zero;

        foreach (Transform item in originals)
        {
            item.SetParent(centerTile.transform, true);
        }

        GameObject leftTile = Instantiate(centerTile, layer);
        leftTile.name = "LoopTile_A";
        leftTile.transform.localPosition = new Vector3(-tileWidth, 0f, 0f);

        GameObject rightTile = Instantiate(centerTile, layer);
        rightTile.name = "LoopTile_B";
        rightTile.transform.localPosition = new Vector3(tileWidth, 0f, 0f);

        data.tiles.Add(leftTile.transform);
        data.tiles.Add(centerTile.transform);
        data.tiles.Add(rightTile.transform);
        loopingLayers.Add(data);
    }

    private void Update()
    {
        if (!initialized)
            return;

        float targetSpeed = ComputeTargetSpeed();
        float blend = 1f - Mathf.Exp(-speedSmoothRate * Time.deltaTime);
        CurrentScrollSpeed = Mathf.Lerp(CurrentScrollSpeed, targetSpeed, blend);

        float dir = scrollLeft ? -1f : 1f;
        float span = tileWidth * 3f;
        float wrapLimit = tileWidth * 1.5f;

        for (int i = 0; i < loopingLayers.Count; i++)
        {
            LayerLoopData layer = loopingLayers[i];
            float deltaX = dir * CurrentScrollSpeed * layer.speedFactor * Time.deltaTime;

            for (int t = 0; t < layer.tiles.Count; t++)
            {
                Transform tile = layer.tiles[t];
                Vector3 pos = tile.localPosition;
                pos.x += deltaX;

                if (dir < 0f && pos.x <= -wrapLimit)
                {
                    pos.x += span;
                }
                else if (dir > 0f && pos.x >= wrapLimit)
                {
                    pos.x -= span;
                }

                tile.localPosition = pos;
            }
        }
    }

    private float ComputeTargetSpeed()
    {
        float speed = baseSpeed;
        if (playerInput != null)
        {
            float moveX = playerInput.MoveInput.x;
            if (moveX >= 0f)
            {
                speed += moveX * moveSpeedBonus;
            }
            else
            {
                speed += moveX * reverseSlowdown;
            }

            if (playerInput.BoostHeld)
            {
                speed *= boostSpeedMultiplier;
            }
        }

        return Mathf.Max(baseSpeed * minSpeedMultiplier, speed);
    }
}
