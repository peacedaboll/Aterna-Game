using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Camera-relative, pooled woodland layers. No changes to gameplay or camera movement.</summary>
[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Camera))]
[DefaultExecutionOrder(100)]
public sealed class AramaParallax : MonoBehaviour
{
    [Serializable]
    public sealed class ForestLayer
    {
        public string name = "Forest";
        public Sprite sprite;
        [Range(0f, 1f)] public float followX = 0.7f;
        [Range(0f, 1f)] public float followY = 0.92f;
        [Min(0.1f)] public float heightInViewports = 1.3f;
        public float verticalOffset = 0.05f;
        public float horizontalOffset;
        public float driftSpeed;
        [Min(1f)] public float spacing = 1f;
        public int sortingOrder = -80;
        public Color tint = Color.white;
        public bool groundRoots;
        public Bounds paintedBounds;
        [NonSerialized] internal readonly List<SpriteRenderer> tiles = new List<SpriteRenderer>();
    }

    [Header("Single distant sky (never repeated)")]
    [SerializeField] private Sprite sky;
    [SerializeField, Min(1.01f)] private float skyOverscan = 1.35f;
    [SerializeField, Range(0f, 1f)] private float skyFollow = 0.98f;
    [SerializeField] private Color skyTint = Color.white;
    [SerializeField] private Vector2 skyCompositionOffset = new Vector2(0.12f, -0.04f);
    [Header("Mirrored forest sections; follow 1 = camera-locked, 0 = world-locked")]
    [SerializeField] private ForestLayer[] layers = Array.Empty<ForestLayer>();
    [SerializeField] private Vector2 referenceCameraPosition = new Vector2(-7.65f, -1.44f);

    [NonSerialized] private Camera view;
    [NonSerialized] private Transform generatedRoot;
    [NonSerialized] private SpriteRenderer skyRenderer;
    [NonSerialized] private float elapsed;
    public Sprite AreaSkyOverride {get;set;}

    private void OnEnable()
    {
        view = GetComponent<Camera>();
        RefreshLayers();
    }

    private void LateUpdate()
    {
        if (Application.IsPlaying(gameObject)) elapsed += Time.deltaTime;
        RefreshLayers();
    }

    /// <summary>Also used by the editor preview, without simulating or moving the player.</summary>
    public void RefreshLayers()
    {
        if (!view) view = GetComponent<Camera>();
        if (!view || !view.orthographic || !sky) return;

        if (!generatedRoot)
        {
            var root = new GameObject("Arama Parallax (generated)");
            root.hideFlags = HideFlags.HideAndDontSave;
            // Parent immediately: preview scenes and additive loads retain ownership correctly.
            root.transform.SetParent(transform, false);
            generatedRoot = root.transform;
            skyRenderer = CreateRenderer("Distant sky");
            foreach (var layer in layers) layer.tiles.Clear();
        }

        float height = view.orthographicSize * 2f;
        float width = height * view.aspect;
        Vector3 cameraPosition = view.transform.position;
        Vector2 delta = (Vector2)cameraPosition - referenceCameraPosition;
        float depth = Mathf.Clamp(20f, view.nearClipPlane + 1f, view.farClipPlane - 1f);
        float z = cameraPosition.z + depth;

        var activeSky=AreaSkyOverride?AreaSkyOverride:sky;
        skyRenderer.sprite = activeSky;
        skyRenderer.sortingOrder = -100;
        skyRenderer.color = skyTint;
        float skyScale = Mathf.Max(width / activeSky.bounds.size.x, height / activeSky.bounds.size.y)
            * Mathf.Max(1.01f, skyOverscan);
        Vector2 skySize = (Vector2)activeSky.bounds.size * skyScale;
        Vector2 skyMargin = (skySize - new Vector2(width, height)) * 0.5f;
        Vector2 skyShift = skyCompositionOffset * height - delta * (1f - skyFollow);
        skyShift.x = Mathf.Clamp(skyShift.x, -skyMargin.x, skyMargin.x);
        skyShift.y = Mathf.Clamp(skyShift.y, -skyMargin.y, skyMargin.y);
        skyRenderer.transform.position = new Vector3(cameraPosition.x + skyShift.x,
            cameraPosition.y + skyShift.y, z);
        skyRenderer.transform.localScale = Vector3.one * skyScale;

        foreach (var layer in layers)
        {
            if (!layer.sprite || AreaSkyOverride)
            {
                foreach (var tile in layer.tiles) if (tile) tile.enabled = false;
                continue;
            }

            float scale = height * Mathf.Max(0.1f, layer.heightInViewports) / layer.sprite.bounds.size.y;
            float tileWidth = layer.sprite.bounds.size.x * scale;
            // A subpixel overlap hides rasterization cracks without visible double trunks.
            float step = tileWidth * Mathf.Max(1f, layer.spacing)
                - Mathf.Min(tileWidth * 0.001f, 0.01f);
            int radius = Mathf.CeilToInt(width * 0.5f / step) + 1;
            int count = radius * 2 + 1;
            while (layer.tiles.Count < count) layer.tiles.Add(CreateRenderer(layer.name));

            // Recompute logical indices from absolute position. Large teleports cannot outrun a pool.
            float originX = referenceCameraPosition.x + delta.x * layer.followX
                + layer.horizontalOffset * height + elapsed * layer.driftSpeed;
            int center = Mathf.FloorToInt((cameraPosition.x - originX) / step + 0.5f);
            float yShift = Mathf.Clamp(-delta.y * (1f - layer.followY), -height * 0.12f, height * 0.12f);
            float y = cameraPosition.y + layer.verticalOffset * height + yShift;
            for (int i = 0; i < layer.tiles.Count; i++)
            {
                var tile = layer.tiles[i];
                tile.enabled = i < count;
                if (i >= count) continue;
                int index = center + i - radius;
                tile.sprite = layer.sprite;
                tile.sortingOrder = layer.sortingOrder;
                tile.color = layer.tint;
                // Mirror alternately: both sides of each joint sample the SAME image edge.
                tile.flipX = (index & 1) != 0;
                tile.transform.position = new Vector3(originX + index * step, y, z);
                tile.transform.localScale = Vector3.one * scale;

            }
        }
    }

    private SpriteRenderer CreateRenderer(string label)
    {
        var child = new GameObject(label);
        child.hideFlags = HideFlags.HideAndDontSave;
        child.transform.SetParent(generatedRoot, false);
        var renderer = child.AddComponent<SpriteRenderer>();
        renderer.sortingLayerID = 0;
        return renderer;
    }

    private void OnDisable()
    {
        if (generatedRoot)
        {
            generatedRoot.gameObject.SetActive(false);
            if (Application.IsPlaying(gameObject)) Destroy(generatedRoot.gameObject);
            else DestroyImmediate(generatedRoot.gameObject);
        }
        generatedRoot = null;
        skyRenderer = null;
        foreach (var layer in layers) layer.tiles.Clear();
    }
}
