using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense
{
    public sealed class BoardVisualGuide : MonoBehaviour
    {
        [Header("Board & Path References")]
        [SerializeField] private Transform[] waypoints;

        [Header("Grid Layout Values")]
        [SerializeField] private float gridCellSize = 1.0f;
        [SerializeField] private float minDistanceFromPath = 0.85f;
        [SerializeField] private float buildBoundsHalfWidth = 8.0f;
        [SerializeField] private float buildBoundsHalfHeight = 4.5f;

        [Header("Tile & Path Colors")]
        [SerializeField] private Color buildableTileColor = new Color(0.18f, 0.45f, 0.28f, 1.0f);
        [SerializeField] private Color occupiedTileColor = new Color(0.24f, 0.30f, 0.36f, 1.0f);
        [SerializeField] private Color blockedPathTileColor = new Color(0.36f, 0.24f, 0.18f, 1.0f);
        [SerializeField] private Color pathRibbonColor = new Color(0.88f, 0.68f, 0.32f, 1.0f);
        [SerializeField] private Color spawnMarkerColor = new Color(0.95f, 0.25f, 0.25f, 1.0f);
        [SerializeField] private Color goalMarkerColor = new Color(0.25f, 0.80f, 1.0f, 1.0f);

        private readonly Dictionary<Vector2Int, Renderer> tileRenderers = new Dictionary<Vector2Int, Renderer>();
        private Transform visualRoot;

        private void Start()
        {
            RebuildVisuals();
        }

        public void RebuildVisuals()
        {
            if (visualRoot != null)
            {
                Destroy(visualRoot.gameObject);
            }

            tileRenderers.Clear();
            GameObject rootObj = new GameObject("BoardVisuals_Runtime");
            rootObj.transform.SetParent(transform, false);
            visualRoot = rootObj.transform;

            BuildGridTiles();
            BuildPathRibbon();
            BuildEndpointMarkers();
        }

        public void MarkCellOccupied(Vector2Int cell)
        {
            if (tileRenderers.TryGetValue(cell, out Renderer renderer) && renderer != null)
            {
                renderer.material.color = occupiedTileColor;
            }
        }

        private void BuildGridTiles()
        {
            int maxX = Mathf.FloorToInt(buildBoundsHalfWidth / gridCellSize);
            int maxY = Mathf.FloorToInt(buildBoundsHalfHeight / gridCellSize);
            float tileScale = gridCellSize * 0.90f;

            for (int x = -maxX; x <= maxX; x++)
            {
                for (int y = -maxY; y <= maxY; y++)
                {
                    Vector2Int cell = new Vector2Int(x, y);
                    Vector3 center = new Vector3(x * gridCellSize, y * gridCellSize, 0.35f);
                    bool nearPath = IsTooCloseToPath(new Vector3(center.x, center.y, 0f));

                    GameObject tile = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    tile.name = nearPath ? $"BlockedTile_{x}_{y}" : $"BuildableTile_{x}_{y}";
                    tile.transform.SetParent(visualRoot, false);
                    tile.transform.position = center;
                    tile.transform.localScale = new Vector3(tileScale, tileScale, 1f);

                    Collider col = tile.GetComponent<Collider>();
                    if (col != null)
                    {
                        Destroy(col);
                    }

                    Renderer renderer = tile.GetComponent<Renderer>();
                    if (renderer != null)
                    {
                        renderer.material = CreateUnlitMaterial(nearPath ? blockedPathTileColor : buildableTileColor);
                        if (!nearPath)
                        {
                            tileRenderers[cell] = renderer;
                        }
                    }
                }
            }
        }

        private void BuildPathRibbon()
        {
            if (waypoints == null || waypoints.Length < 2)
            {
                return;
            }

            for (int i = 0; i < waypoints.Length - 1; i++)
            {
                if (waypoints[i] == null || waypoints[i + 1] == null)
                {
                    continue;
                }

                Vector3 a = new Vector3(waypoints[i].position.x, waypoints[i].position.y, 0.22f);
                Vector3 b = new Vector3(waypoints[i + 1].position.x, waypoints[i + 1].position.y, 0.22f);
                Vector3 delta = b - a;
                float length = delta.magnitude;
                if (length < 0.01f)
                {
                    continue;
                }

                GameObject seg = GameObject.CreatePrimitive(PrimitiveType.Quad);
                seg.name = $"PathSegment_{i}";
                seg.transform.SetParent(visualRoot, false);
                seg.transform.position = (a + b) * 0.5f;
                float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                seg.transform.rotation = Quaternion.Euler(0f, 0f, angle);
                seg.transform.localScale = new Vector3(length + 0.55f, 0.55f, 1f);

                Collider col = seg.GetComponent<Collider>();
                if (col != null)
                {
                    Destroy(col);
                }

                Renderer renderer = seg.GetComponent<Renderer>();
                if (renderer != null)
                {
                    renderer.material = CreateUnlitMaterial(pathRibbonColor);
                }
            }
        }

        private void BuildEndpointMarkers()
        {
            if (waypoints == null || waypoints.Length < 2)
            {
                return;
            }

            CreateMarker("EnemySpawnMarker", waypoints[0].position, spawnMarkerColor, 0.8f);
            CreateMarker("EnemyGoalMarker", waypoints[waypoints.Length - 1].position, goalMarkerColor, 0.8f);
        }

        private void CreateMarker(string name, Vector3 pos, Color color, float size)
        {
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = name;
            marker.transform.SetParent(visualRoot, false);
            marker.transform.position = new Vector3(pos.x, pos.y, 0.12f);
            marker.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            marker.transform.localScale = new Vector3(size, 0.08f, size);

            Collider col = marker.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }

            Renderer renderer = marker.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material = CreateUnlitMaterial(color);
            }
        }

        private bool IsTooCloseToPath(Vector3 point)
        {
            if (waypoints == null || waypoints.Length < 2)
            {
                return false;
            }

            for (int i = 0; i < waypoints.Length - 1; i++)
            {
                if (waypoints[i] == null || waypoints[i + 1] == null)
                {
                    continue;
                }

                Vector3 a = waypoints[i].position;
                Vector3 b = waypoints[i + 1].position;
                Vector3 ab = b - a;
                float sqrLen = ab.sqrMagnitude;
                float t = sqrLen > 0.0001f ? Mathf.Clamp01(Vector3.Dot(point - a, ab) / sqrLen) : 0f;
                Vector3 closest = a + ab * t;
                if (Vector3.Distance(point, closest) < minDistanceFromPath)
                {
                    return true;
                }
            }

            return false;
        }

        private static Material CreateUnlitMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            Material mat = new Material(shader);
            mat.color = color;
            return mat;
        }
    }
}
