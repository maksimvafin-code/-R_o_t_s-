using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Procedurally draws a fixed-camera metallic tile tunnel for ROTS.
/// The system is isolated from the existing UI lanes, notes and scoring.
/// </summary>
[DisallowMultipleComponent]
public sealed class ReactiveTileField : MonoBehaviour
{
    [Header("Scene references")]
    [Tooltip("Assign the existing GameCamera. The script never moves this camera.")]
    public Camera targetCamera;
    [Tooltip("Assign the AudioSource already used by GameplayManager/MainMenu.")]
    public AudioSource audioSource;

    [Header("Tunnel shape")]
    [Range(6, 28)] public int columns = 18;
    [Range(12, 64)] public int rows = 38;
    [Min(0.25f)] public float tileSize = 0.9f;
    [Min(0.01f)] public float tileGap = 0.07f;
    [Min(0.04f)] public float tileThickness = 0.16f;
    [Range(0.01f, 0.12f)] public float bevelSize = 0.055f;
    [Min(0f)] public float startDistance = 1.35f;
    [Min(0.3f)] public float rowSpacing = 1.02f;
    [Min(0.3f)] public float floorOffset = -1.45f;
    [Min(0.3f)] public float ceilingOffset = 1.45f;

    [Header("Tile animation")]
    [Min(0f)] public float baseWaveHeight = 0.16f;
    [Min(0f)] public float musicResponseHeight = 0.65f;
    [Min(0f)] public float beatResponseHeight = 0.3f;
    [Range(0f, 12f)] public float waveSpeed = 2.2f;
    [Range(0f, 1f)] public float staggerHeight = 0.1f;
    [Range(0f, 12f)] public float maxWaveTilt = 2.2f;

    [Header("Audio sensitivity")]
    [Range(1f, 300f)] public float bassSensitivity = 90f;
    [Range(1f, 300f)] public float midSensitivity = 65f;
    [Range(1f, 300f)] public float highSensitivity = 48f;
    [Range(1f, 30f)] public float audioAttack = 14f;
    [Range(1f, 20f)] public float audioRelease = 5f;

    [Header("Reference look - environment")]
    public bool applyCinematicEnvironment = true;
    [Range(0f, 1f)] public float environmentBrightness = 0.32f;
    [Range(0.001f, 0.08f)] public float fogDensity = 0.028f;
    [Range(0f, 2f)] public float bloomIntensity = 1.15f;
    [Range(0f, 1f)] public float vignetteIntensity = 0.28f;
    [Range(0f, 0.3f)] public float chromaticAberration = 0.08f;
    [Tooltip("Width from the camera centre to each red side panel.")]
    [Min(4f)] public float sideWallOffset = 8.7f;

    [Header("Optional tile materials")]
    public Material metalMaterial;
    public Material cyanMetalMaterial;
    public Material redMetalMaterial;
    public Material cyanEdgeMaterial;
    public Material redEdgeMaterial;

    private const int SpectrumSize = 1024;
    private const int MaxInstancesPerBatch = 500;
    private const int PaletteCount = 3;

    private struct TileData
    {
        public Vector3 basePosition;
        public int row;
        public int column;
        public int palette;
        public float seed;
        public float baseHeight;
        public float scaleX;
        public float scaleZ;
        public float yaw;
        public float tiltX;
        public float tiltZ;
        public float verticalSign;
    }

    private TileData[] tiles;
    private Mesh tileMesh;
    private Mesh edgeMesh;
    private Material[] baseMaterials;
    private Material[] edgeMaterials;
    private readonly List<Material> generatedMaterials = new List<Material>();
    private Matrix4x4[][] baseMatrices;
    private Matrix4x4[][] edgeMatrices;
    private readonly int[] baseCounts = new int[PaletteCount];
    private readonly int[] edgeCounts = new int[PaletteCount];
    private readonly float[] spectrum = new float[SpectrumSize];
    private Bounds fieldBounds;

    private Vector3 tunnelForward;
    private Vector3 tunnelRight;
    private Vector3 tunnelUp;
    private Quaternion tunnelRotation;
    private float elapsed;
    private float bassLevel;
    private float midLevel;
    private float highLevel;
    private float previousBass;
    private float beatPulse;
    private bool initialized;

    // Original render state is restored when the gameplay camera is disabled.
    private bool environmentApplied;
    private Material runtimeSkybox;
    private Volume runtimeVolume;
    private VolumeProfile runtimeProfile;
    private GameObject environmentRoot;
    private UniversalAdditionalCameraData cameraData;
    private bool addedCameraData;
    private bool previousPostProcessing;
    private LayerMask previousVolumeLayerMask;
    private CameraClearFlags previousClearFlags;
    private Color previousBackgroundColor;
    private bool previousAllowHDR;
    private Material previousSkybox;
    private Light previousSun;
    private Light keyLight;
    private AmbientMode previousAmbientMode;
    private Color previousAmbientLight;
    private float previousAmbientIntensity;
    private bool previousFog;
    private FogMode previousFogMode;
    private Color previousFogColor;
    private float previousFogDensity;
    private DefaultReflectionMode previousReflectionMode;
    private float previousReflectionIntensity;

    private void Start()
    {
        FindSceneReferences();
        if (targetCamera == null)
        {
            Debug.LogError("[ROTS] ReactiveTileField: GameCamera was not found. Assign Target Camera in the Inspector.", this);
            enabled = false;
            return;
        }

        if (!SystemInfo.supportsInstancing)
        {
            Debug.LogError("[ROTS] This graphics device does not support GPU instancing.", this);
            enabled = false;
            return;
        }

        CreateMaterials();
        CreateMeshes();
        BuildTunnel();
        if (applyCinematicEnvironment)
            CreateEnvironment();
        initialized = true;
    }

    private void Update()
    {
        if (!initialized)
            return;

        if (!applyCinematicEnvironment)
        {
            if (environmentApplied) RestoreEnvironment();
            return;
        }

        bool gameplayCameraActive = targetCamera != null && targetCamera.isActiveAndEnabled && targetCamera.gameObject.activeInHierarchy;
        if (gameplayCameraActive && !environmentApplied)
            ApplyEnvironment();
        else if (!gameplayCameraActive && environmentApplied)
            RestoreEnvironment();
    }

    private void LateUpdate()
    {
        if (!initialized || targetCamera == null || !targetCamera.isActiveAndEnabled || !targetCamera.gameObject.activeInHierarchy)
            return;

        float deltaTime = Time.deltaTime;
        elapsed += deltaTime;
        AnalyzeMusic(deltaTime);
        UpdateAndDrawTiles();
    }

    private void FindSceneReferences()
    {
        if (targetCamera == null)
        {
            Camera[] cameras = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < cameras.Length; i++)
            {
                if (cameras[i] != null && cameras[i].gameObject.name == "GameCamera")
                {
                    targetCamera = cameras[i];
                    break;
                }
            }
        }

        if (audioSource != null)
            return;

        GameplayManager gameplayManager = FindFirstObjectByType<GameplayManager>(FindObjectsInactive.Include);
        if (gameplayManager != null && gameplayManager.musicSource != null)
        {
            audioSource = gameplayManager.musicSource;
            return;
        }

        MainMenu mainMenu = FindFirstObjectByType<MainMenu>(FindObjectsInactive.Include);
        if (mainMenu != null)
            audioSource = mainMenu.audioSource;
    }

    private void CreateMaterials()
    {
        baseMaterials = new Material[PaletteCount];
        edgeMaterials = new Material[PaletteCount];

        if (metalMaterial == null)
        {
            metalMaterial = CreateLitMaterial("ROTS - Graphite Steel", new Color(0.22f, 0.28f, 0.32f), new Color(0.003f, 0.008f, 0.012f), 0.88f, 0.91f);
        }
        if (cyanMetalMaterial == null)
        {
            cyanMetalMaterial = CreateLitMaterial("ROTS - Blue Steel", new Color(0.16f, 0.27f, 0.32f), new Color(0.004f, 0.018f, 0.028f), 0.86f, 0.9f);
        }
        if (redMetalMaterial == null)
        {
            redMetalMaterial = CreateLitMaterial("ROTS - Red-Tinted Steel", new Color(0.25f, 0.105f, 0.12f), new Color(0.012f, 0.001f, 0.003f), 0.82f, 0.88f);
        }
        if (cyanEdgeMaterial == null)
        {
            cyanEdgeMaterial = CreateLitMaterial("ROTS - Cyan Emissive Tile Edges", new Color(0.08f, 0.34f, 0.48f), new Color(0.12f, 1.1f, 2.0f), 0.55f, 0.82f);
        }
        if (redEdgeMaterial == null)
        {
            redEdgeMaterial = CreateLitMaterial("ROTS - Red Emissive Tile Edges", new Color(0.45f, 0.025f, 0.04f), new Color(2.0f, 0.018f, 0.028f), 0.48f, 0.8f);
        }

        baseMaterials[0] = metalMaterial;
        baseMaterials[1] = cyanMetalMaterial;
        baseMaterials[2] = redMetalMaterial;
        edgeMaterials[1] = cyanEdgeMaterial;
        edgeMaterials[2] = redEdgeMaterial;
    }

    private Material CreateLitMaterial(string materialName, Color baseColor, Color emissionColor, float metallic, float smoothness)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        if (shader == null)
        {
            Debug.LogError("[ROTS] Could not find a supported Lit shader. Assign tile materials manually.", this);
            return null;
        }

        Material material = new Material(shader) { name = materialName, enableInstancing = true };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", baseColor);
        if (material.HasProperty("_Color")) material.SetColor("_Color", baseColor);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
        if (material.HasProperty("_SpecColor")) material.SetColor("_SpecColor", Color.white);
        if (material.HasProperty("_EmissionColor") && emissionColor.maxColorComponent > 0.0001f)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emissionColor);
        }
        generatedMaterials.Add(material);
        return material;
    }

    private void CreateMeshes()
    {
        tileMesh = CreateBeveledBoxMesh(bevelSize);
        edgeMesh = CreateEdgeRingMesh();
        baseMatrices = new Matrix4x4[PaletteCount][];
        edgeMatrices = new Matrix4x4[PaletteCount][];
        for (int i = 0; i < PaletteCount; i++)
        {
            baseMatrices[i] = new Matrix4x4[MaxInstancesPerBatch];
            edgeMatrices[i] = new Matrix4x4[MaxInstancesPerBatch];
        }
    }

    private Mesh CreateBeveledBoxMesh(float bevel)
    {
        float inner = 0.5f - Mathf.Clamp(bevel, 0.01f, 0.12f);
        var vertices = new List<Vector3>(144);
        var triangles = new List<int>(216);

        for (int sign = -1; sign <= 1; sign += 2)
        {
            float s = sign;
            AddPolygon(vertices, triangles, new[] {
                new Vector3(s * 0.5f, -inner, -inner), new Vector3(s * 0.5f, inner, -inner),
                new Vector3(s * 0.5f, inner, inner), new Vector3(s * 0.5f, -inner, inner) }, new Vector3(s, 0, 0));
            AddPolygon(vertices, triangles, new[] {
                new Vector3(-inner, s * 0.5f, -inner), new Vector3(inner, s * 0.5f, -inner),
                new Vector3(inner, s * 0.5f, inner), new Vector3(-inner, s * 0.5f, inner) }, new Vector3(0, s, 0));
            AddPolygon(vertices, triangles, new[] {
                new Vector3(-inner, -inner, s * 0.5f), new Vector3(inner, -inner, s * 0.5f),
                new Vector3(inner, inner, s * 0.5f), new Vector3(-inner, inner, s * 0.5f) }, new Vector3(0, 0, s));
        }

        // Twelve chamfered edge faces.
        for (int sy = -1; sy <= 1; sy += 2)
        for (int sz = -1; sz <= 1; sz += 2)
            AddPolygon(vertices, triangles, new[] {
                new Vector3(-inner, sy * 0.5f, sz * inner), new Vector3(inner, sy * 0.5f, sz * inner),
                new Vector3(inner, sy * inner, sz * 0.5f), new Vector3(-inner, sy * inner, sz * 0.5f) }, new Vector3(0, sy, sz));

        for (int sx = -1; sx <= 1; sx += 2)
        for (int sz = -1; sz <= 1; sz += 2)
            AddPolygon(vertices, triangles, new[] {
                new Vector3(sx * 0.5f, -inner, sz * inner), new Vector3(sx * 0.5f, inner, sz * inner),
                new Vector3(sx * inner, inner, sz * 0.5f), new Vector3(sx * inner, -inner, sz * 0.5f) }, new Vector3(sx, 0, sz));

        for (int sx = -1; sx <= 1; sx += 2)
        for (int sy = -1; sy <= 1; sy += 2)
            AddPolygon(vertices, triangles, new[] {
                new Vector3(sx * 0.5f, sy * inner, -inner), new Vector3(sx * 0.5f, sy * inner, inner),
                new Vector3(sx * inner, sy * 0.5f, inner), new Vector3(sx * inner, sy * 0.5f, -inner) }, new Vector3(sx, sy, 0));

        // Eight small corner triangles close the bevelled box.
        for (int sx = -1; sx <= 1; sx += 2)
        for (int sy = -1; sy <= 1; sy += 2)
        for (int sz = -1; sz <= 1; sz += 2)
            AddPolygon(vertices, triangles, new[] {
                new Vector3(sx * 0.5f, sy * inner, sz * inner),
                new Vector3(sx * inner, sy * 0.5f, sz * inner),
                new Vector3(sx * inner, sy * inner, sz * 0.5f) }, new Vector3(sx, sy, sz));

        Mesh mesh = new Mesh { name = "ROTS Beveled Metallic Tile", indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private void AddPolygon(List<Vector3> vertices, List<int> triangles, Vector3[] polygon, Vector3 expectedNormal)
    {
        Vector3 normal = Vector3.Cross(polygon[1] - polygon[0], polygon[2] - polygon[0]);
        if (Vector3.Dot(normal, expectedNormal) < 0f)
            Array.Reverse(polygon);

        int start = vertices.Count;
        for (int i = 0; i < polygon.Length; i++)
            vertices.Add(polygon[i]);
        for (int i = 1; i < polygon.Length - 1; i++)
        {
            triangles.Add(start);
            triangles.Add(start + i);
            triangles.Add(start + i + 1);
        }
    }

    private Mesh CreateEdgeRingMesh()
    {
        const float outer = 0.5f;
        const float inner = 0.435f;
        const float y = 0.505f;
        var vertices = new List<Vector3>(16);
        var triangles = new List<int>(24);

        AddPolygon(vertices, triangles, new[] { new Vector3(-outer, y, -outer), new Vector3(outer, y, -outer), new Vector3(inner, y, -inner), new Vector3(-inner, y, -inner) }, Vector3.up);
        AddPolygon(vertices, triangles, new[] { new Vector3(outer, y, -outer), new Vector3(outer, y, outer), new Vector3(inner, y, inner), new Vector3(inner, y, -inner) }, Vector3.up);
        AddPolygon(vertices, triangles, new[] { new Vector3(outer, y, outer), new Vector3(-outer, y, outer), new Vector3(-inner, y, inner), new Vector3(inner, y, inner) }, Vector3.up);
        AddPolygon(vertices, triangles, new[] { new Vector3(-outer, y, outer), new Vector3(-outer, y, -outer), new Vector3(-inner, y, -inner), new Vector3(-inner, y, inner) }, Vector3.up);

        Mesh mesh = new Mesh { name = "ROTS Emissive Tile Edge Ring" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private void BuildTunnel()
    {
        tiles = new TileData[columns * rows * 2];
        tunnelForward = targetCamera.transform.forward.normalized;
        tunnelRight = targetCamera.transform.right.normalized;
        tunnelUp = targetCamera.transform.up.normalized;
        tunnelRotation = Quaternion.LookRotation(tunnelForward, tunnelUp);

        float spacing = tileSize + tileGap;
        float halfColumns = (columns - 1) * 0.5f;
        System.Random random = new System.Random(81273);
        int index = 0;

        // Two tiled surfaces: floor and ceiling. The main view remains fixed.
        for (int surface = 0; surface < 2; surface++)
        {
            bool ceiling = surface == 1;
            float yOffset = ceiling ? ceilingOffset : floorOffset;
            float verticalSign = ceiling ? -1f : 1f;

            for (int row = 0; row < rows; row++)
            {
                float rowProgress = rows <= 1 ? 0f : row / (float)(rows - 1);
                float redBand = Mathf.Exp(-Mathf.Pow((rowProgress - 0.58f) / 0.17f, 2f));

                for (int column = 0; column < columns; column++)
                {
                    float centeredColumn = (column - halfColumns) / Mathf.Max(1f, halfColumns);
                    double randomValue = random.NextDouble();
                    float redChance = 0.025f + redBand * (0.12f + 0.13f * (1f - Mathf.Abs(centeredColumn)));
                    float cyanChance = 0.12f + (Mathf.Abs(centeredColumn) > 0.72f ? 0.07f : 0f);
                    int palette = randomValue < redChance ? 2 : (randomValue < redChance + cyanChance ? 1 : 0);

                    float seed = (float)random.NextDouble() * 6.28318f;
                    float stagger = ((float)random.NextDouble() * 2f - 1f) * staggerHeight;
                    float scaleX = 0.92f + (float)random.NextDouble() * 0.1f;
                    float scaleZ = 0.92f + (float)random.NextDouble() * 0.1f;

                    Vector3 position = targetCamera.transform.position
                        + tunnelForward * (startDistance + row * rowSpacing)
                        + tunnelRight * ((column - halfColumns) * spacing)
                        + tunnelUp * (yOffset + verticalSign * stagger);

                    tiles[index++] = new TileData
                    {
                        basePosition = position,
                        row = row,
                        column = column,
                        palette = palette,
                        seed = seed,
                        baseHeight = stagger,
                        scaleX = scaleX,
                        scaleZ = scaleZ,
                        yaw = ((float)random.NextDouble() * 2f - 1f) * 1.2f,
                        tiltX = ((float)random.NextDouble() * 2f - 1f) * 1.1f,
                        tiltZ = ((float)random.NextDouble() * 2f - 1f) * 1.1f,
                        verticalSign = verticalSign
                    };
                }
            }
        }

        fieldBounds = new Bounds(tiles[0].basePosition, Vector3.zero);
        for (int i = 1; i < tiles.Length; i++)
            fieldBounds.Encapsulate(tiles[i].basePosition);
        float margin = baseWaveHeight + musicResponseHeight + beatResponseHeight + staggerHeight + 1f;
        fieldBounds.Expand(new Vector3(tileSize * 2f + 2f, margin * 2f, tileSize * 2f + 2f));
    }

    private void AnalyzeMusic(float deltaTime)
    {
        float bassTarget = 0f, midTarget = 0f, highTarget = 0f;
        if (audioSource != null && audioSource.isPlaying)
        {
            audioSource.GetSpectrumData(spectrum, 0, FFTWindow.BlackmanHarris);
            bassTarget = Mathf.Clamp01(SumSpectrum(1, 8) * bassSensitivity);
            midTarget = Mathf.Clamp01(SumSpectrum(8, 72) * midSensitivity);
            highTarget = Mathf.Clamp01(SumSpectrum(72, 240) * highSensitivity);
        }
        bassLevel = SmoothAudioValue(bassLevel, bassTarget, deltaTime);
        midLevel = SmoothAudioValue(midLevel, midTarget, deltaTime);
        highLevel = SmoothAudioValue(highLevel, highTarget, deltaTime);
        float bassRise = Mathf.Max(0f, bassLevel - previousBass);
        beatPulse = Mathf.Max(beatPulse * Mathf.Exp(-deltaTime * 5.5f), Mathf.Clamp01(bassRise * 6f));
        previousBass = bassLevel;
    }

    private float SumSpectrum(int start, int end)
    {
        float sum = 0f;
        int safeEnd = Mathf.Min(end, spectrum.Length);
        for (int i = start; i < safeEnd; i++) sum += spectrum[i];
        return sum;
    }

    private float SmoothAudioValue(float current, float target, float deltaTime)
    {
        float speed = target > current ? audioAttack : audioRelease;
        return Mathf.MoveTowards(current, target, speed * deltaTime);
    }

    private void UpdateAndDrawTiles()
    {
        Array.Clear(baseCounts, 0, baseCounts.Length);
        Array.Clear(edgeCounts, 0, edgeCounts.Length);
        float audioAmount = bassLevel * 0.72f + midLevel * 0.22f + highLevel * 0.1f;
        float time = elapsed * waveSpeed;

        for (int i = 0; i < tiles.Length; i++)
        {
            TileData tile = tiles[i];
            float phaseA = tile.row * 0.39f + tile.column * 0.2f + tile.seed - time;
            float phaseB = tile.row * 0.17f - tile.column * 0.29f + tile.seed * 0.7f + time * 0.62f;
            float wave = Mathf.Sin(phaseA) * 0.62f + Mathf.Sin(phaseB) * 0.38f;
            float waveMask = 0.28f + 0.72f * ((wave + 1f) * 0.5f);
            float displacement = tile.baseHeight + wave * baseWaveHeight
                + (audioAmount * musicResponseHeight + beatPulse * beatResponseHeight) * waveMask;

            Vector3 position = tile.basePosition + tunnelUp * (tile.verticalSign * (displacement - tile.baseHeight));
            Quaternion localRotation = Quaternion.Euler(
                tile.tiltX + wave * maxWaveTilt,
                tile.yaw,
                tile.tiltZ + Mathf.Cos(phaseB) * maxWaveTilt * 0.72f);
            Quaternion rotation = tunnelRotation * localRotation;
            Vector3 scale = new Vector3(tileSize * tile.scaleX, tileThickness, tileSize * tile.scaleZ);
            Matrix4x4 matrix = Matrix4x4.TRS(position, rotation, scale);

            int palette = tile.palette;
            AddMatrixToBatch(tileMesh, baseMaterials[palette], baseMatrices[palette], baseCounts, palette, matrix);
            if (palette > 0)
                AddMatrixToBatch(edgeMesh, edgeMaterials[palette], edgeMatrices[palette], edgeCounts, palette, matrix);
        }

        for (int palette = 0; palette < PaletteCount; palette++)
        {
            int baseRemainder = baseCounts[palette] % MaxInstancesPerBatch;
            if (baseRemainder > 0) DrawBatch(tileMesh, baseMaterials[palette], baseMatrices[palette], baseRemainder);
            int edgeRemainder = edgeCounts[palette] % MaxInstancesPerBatch;
            if (edgeRemainder > 0) DrawBatch(edgeMesh, edgeMaterials[palette], edgeMatrices[palette], edgeRemainder);
        }
    }

    private void AddMatrixToBatch(Mesh mesh, Material material, Matrix4x4[] matrices, int[] counts, int palette, Matrix4x4 matrix)
    {
        if (material == null) return;
        int slot = counts[palette] % MaxInstancesPerBatch;
        matrices[slot] = matrix;
        counts[palette]++;
        if (slot == MaxInstancesPerBatch - 1)
            DrawBatch(mesh, material, matrices, MaxInstancesPerBatch);
    }

    private void DrawBatch(Mesh mesh, Material material, Matrix4x4[] matrices, int count)
    {
        if (mesh == null || material == null || count <= 0) return;
        RenderParams renderParams = new RenderParams(material)
        {
            camera = targetCamera,
            layer = gameObject.layer,
            shadowCastingMode = ShadowCastingMode.Off,
            receiveShadows = false,
            lightProbeUsage = LightProbeUsage.Off,
            worldBounds = fieldBounds
        };
        Graphics.RenderMeshInstanced(renderParams, mesh, 0, matrices, count);
    }

    private void CreateEnvironment()
    {
        environmentRoot = new GameObject("ROTS - Cinematic Tile Tunnel Environment");
        environmentRoot.transform.SetParent(transform, false);

        CreateSideWalls();
        CreateEnvironmentLights();
        CreateSkybox();
        CreatePostProcessingVolume();
        environmentRoot.SetActive(false);
    }

    private void CreateSideWalls()
    {
        float length = rows * rowSpacing + 5f;
        float centreDistance = startDistance + length * 0.5f;
        float wallOffset = Mathf.Max(sideWallOffset, columns * (tileSize + tileGap) * 0.5f + 0.5f);
        Material wallMaterial = CreateLitMaterial("ROTS - Dark Crimson Tunnel Walls", new Color(0.075f, 0.008f, 0.016f), new Color(0.16f, 0.002f, 0.008f), 0.42f, 0.76f);
        Material stripMaterial = CreateLitMaterial("ROTS - Crimson Light Strips", new Color(0.35f, 0.012f, 0.025f), new Color(2.2f, 0.012f, 0.025f), 0.22f, 0.7f);

        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 wallPosition = targetCamera.transform.position + tunnelForward * centreDistance + tunnelRight * (side * wallOffset);
            CreatePanel("ROTS - Side Wall " + side, wallPosition, new Vector3(0.48f, 1.25f, length), wallMaterial);
            Vector3 stripPosition = wallPosition + tunnelUp * 0.02f - tunnelRight * (side * 0.22f);
            CreatePanel("ROTS - Red Horizon Strip " + side, stripPosition, new Vector3(0.06f, 0.08f, length * 0.98f), stripMaterial);
        }
    }

    private void CreatePanel(string objectName, Vector3 position, Vector3 localScale, Material material)
    {
        GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        panel.name = objectName;
        panel.transform.SetParent(environmentRoot.transform, true);
        panel.transform.position = position;
        panel.transform.rotation = tunnelRotation;
        panel.transform.localScale = localScale;
        Collider panelCollider = panel.GetComponent<Collider>();
        if (panelCollider != null) Destroy(panelCollider);
        MeshRenderer renderer = panel.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private void CreateEnvironmentLights()
    {
        GameObject keyObject = new GameObject("ROTS - Cool Metal Key Light");
        keyObject.transform.SetParent(environmentRoot.transform, false);
        keyLight = keyObject.AddComponent<Light>();
        keyLight.type = LightType.Directional;
        keyLight.color = new Color(0.62f, 0.78f, 1f);
        keyLight.intensity = 1.15f;
        keyLight.shadows = LightShadows.Soft;
        keyObject.transform.rotation = Quaternion.LookRotation((-tunnelUp * 0.72f + tunnelRight * 0.35f + tunnelForward * 0.24f).normalized, tunnelUp);

        float wallOffset = Mathf.Max(sideWallOffset, columns * (tileSize + tileGap) * 0.5f + 0.5f);
        CreatePointLight("ROTS - Red Depth Light Left", targetCamera.transform.position - tunnelRight * (wallOffset * 0.72f) + tunnelUp * 0.15f + tunnelForward * 22f,
            new Color(1f, 0.015f, 0.03f), 9f, 15f);
        CreatePointLight("ROTS - Red Depth Light Right", targetCamera.transform.position + tunnelRight * (wallOffset * 0.72f) + tunnelUp * 0.15f + tunnelForward * 27f,
            new Color(1f, 0.018f, 0.035f), 7f, 13f);
        CreatePointLight("ROTS - Cyan Foreground Reflection", targetCamera.transform.position - tunnelRight * (wallOffset * 0.45f) - tunnelUp * 0.6f + tunnelForward * 5f,
            new Color(0.08f, 0.55f, 1f), 4f, 9f);
    }

    private void CreatePointLight(string lightName, Vector3 position, Color color, float intensity, float range)
    {
        GameObject lightObject = new GameObject(lightName);
        lightObject.transform.SetParent(environmentRoot.transform, true);
        lightObject.transform.position = position;
        Light point = lightObject.AddComponent<Light>();
        point.type = LightType.Point;
        point.color = color;
        point.intensity = intensity;
        point.range = range;
        point.shadows = LightShadows.None;
    }

    private void CreateSkybox()
    {
        Shader shader = Shader.Find("Skybox/Procedural");
        if (shader == null) return;
        runtimeSkybox = new Material(shader) { name = "ROTS - Dark Blue Atmospheric Skybox", hideFlags = HideFlags.DontSave };
        if (runtimeSkybox.HasProperty("_SunSize")) runtimeSkybox.SetFloat("_SunSize", 0.008f);
        if (runtimeSkybox.HasProperty("_SunSizeConvergence")) runtimeSkybox.SetFloat("_SunSizeConvergence", 8f);
        if (runtimeSkybox.HasProperty("_AtmosphereThickness")) runtimeSkybox.SetFloat("_AtmosphereThickness", 0.65f);
        if (runtimeSkybox.HasProperty("_SkyTint")) runtimeSkybox.SetColor("_SkyTint", new Color(0.13f, 0.19f, 0.27f));
        if (runtimeSkybox.HasProperty("_GroundColor")) runtimeSkybox.SetColor("_GroundColor", new Color(0.008f, 0.012f, 0.022f));
        if (runtimeSkybox.HasProperty("_Exposure")) runtimeSkybox.SetFloat("_Exposure", 0.22f);
    }

    private void CreatePostProcessingVolume()
    {
        GameObject volumeObject = new GameObject("ROTS - Bloom and Lens Volume");
        volumeObject.transform.SetParent(environmentRoot.transform, false);
        runtimeVolume = volumeObject.AddComponent<Volume>();
        runtimeVolume.isGlobal = true;
        runtimeVolume.priority = 10f;
        runtimeVolume.weight = 1f;

        runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        runtimeProfile.name = "ROTS - Cinematic Tunnel Profile";
        runtimeProfile.hideFlags = HideFlags.DontSave;

        Bloom bloom = runtimeProfile.Add<Bloom>(true);
        bloom.active = true;
        bloom.intensity.Override(bloomIntensity);
        bloom.threshold.Override(0.78f);
        bloom.scatter.Override(0.72f);
        bloom.tint.Override(new Color(0.72f, 0.84f, 1f));

        Vignette vignette = runtimeProfile.Add<Vignette>(true);
        vignette.active = true;
        vignette.intensity.Override(vignetteIntensity);
        vignette.smoothness.Override(0.62f);
        vignette.color.Override(new Color(0.003f, 0.006f, 0.014f));

        ChromaticAberration aberration = runtimeProfile.Add<ChromaticAberration>(true);
        aberration.active = true;
        aberration.intensity.Override(chromaticAberration);

        ColorAdjustments color = runtimeProfile.Add<ColorAdjustments>(true);
        color.active = true;
        color.postExposure.Override(-0.15f);
        color.contrast.Override(17f);
        color.saturation.Override(-12f);

        runtimeVolume.sharedProfile = runtimeProfile;
    }

    private void ApplyEnvironment()
    {
        previousSkybox = RenderSettings.skybox;
        previousSun = RenderSettings.sun;
        previousAmbientMode = RenderSettings.ambientMode;
        previousAmbientLight = RenderSettings.ambientLight;
        previousAmbientIntensity = RenderSettings.ambientIntensity;
        previousFog = RenderSettings.fog;
        previousFogMode = RenderSettings.fogMode;
        previousFogColor = RenderSettings.fogColor;
        previousFogDensity = RenderSettings.fogDensity;
        previousReflectionMode = RenderSettings.defaultReflectionMode;
        previousReflectionIntensity = RenderSettings.reflectionIntensity;
        previousClearFlags = targetCamera.clearFlags;
        previousBackgroundColor = targetCamera.backgroundColor;
        previousAllowHDR = targetCamera.allowHDR;

        cameraData = targetCamera.GetComponent<UniversalAdditionalCameraData>();
        if (cameraData == null)
        {
            cameraData = targetCamera.gameObject.AddComponent<UniversalAdditionalCameraData>();
            addedCameraData = true;
        }
        previousPostProcessing = cameraData.renderPostProcessing;
        previousVolumeLayerMask = cameraData.volumeLayerMask;
        cameraData.renderPostProcessing = true;
        if (environmentRoot != null)
            cameraData.volumeLayerMask |= (1 << environmentRoot.layer);

        if (runtimeSkybox != null)
        {
            RenderSettings.skybox = runtimeSkybox;
            RenderSettings.sun = keyLight;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = environmentBrightness;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.42f;
        }

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.012f, 0.019f, 0.032f);
        RenderSettings.fogDensity = fogDensity;

        targetCamera.clearFlags = CameraClearFlags.Skybox;
        targetCamera.backgroundColor = new Color(0.004f, 0.008f, 0.018f);
        targetCamera.allowHDR = true;

        if (environmentRoot != null) environmentRoot.SetActive(true);
        DynamicGI.UpdateEnvironment();
        environmentApplied = true;
    }

    private void RestoreEnvironment()
    {
        if (!environmentApplied) return;
        if (environmentRoot != null) environmentRoot.SetActive(false);

        RenderSettings.skybox = previousSkybox;
        RenderSettings.sun = previousSun;
        RenderSettings.ambientMode = previousAmbientMode;
        RenderSettings.ambientLight = previousAmbientLight;
        RenderSettings.ambientIntensity = previousAmbientIntensity;
        RenderSettings.fog = previousFog;
        RenderSettings.fogMode = previousFogMode;
        RenderSettings.fogColor = previousFogColor;
        RenderSettings.fogDensity = previousFogDensity;
        RenderSettings.defaultReflectionMode = previousReflectionMode;
        RenderSettings.reflectionIntensity = previousReflectionIntensity;

        if (targetCamera != null)
        {
            targetCamera.clearFlags = previousClearFlags;
            targetCamera.backgroundColor = previousBackgroundColor;
            targetCamera.allowHDR = previousAllowHDR;
        }
        if (cameraData != null)
        {
            cameraData.renderPostProcessing = previousPostProcessing;
            cameraData.volumeLayerMask = previousVolumeLayerMask;
        }

        DynamicGI.UpdateEnvironment();
        environmentApplied = false;
    }

    private void OnDestroy()
    {
        RestoreEnvironment();
        if (addedCameraData && cameraData != null)
            Destroy(cameraData);
        if (tileMesh != null) Destroy(tileMesh);
        if (edgeMesh != null) Destroy(edgeMesh);
        if (runtimeSkybox != null) Destroy(runtimeSkybox);
        if (runtimeProfile != null) Destroy(runtimeProfile);

        for (int i = 0; i < generatedMaterials.Count; i++)
            if (generatedMaterials[i] != null) Destroy(generatedMaterials[i]);
        generatedMaterials.Clear();
    }

    private void OnValidate()
    {
        columns = Mathf.Clamp(columns, 6, 28);
        rows = Mathf.Clamp(rows, 12, 64);
        tileSize = Mathf.Max(0.25f, tileSize);
        tileGap = Mathf.Max(0.01f, tileGap);
        tileThickness = Mathf.Max(0.04f, tileThickness);
        rowSpacing = Mathf.Max(0.3f, rowSpacing);
    }
}
