#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class PixelVfxPrefabBuilder
{
    private const string OutputRoot   = "Assets/Resources/VFX/Pixel";
    private const string PrefabRoot   = OutputRoot + "/Prefabs";
    private const string TexturePath  = OutputRoot + "/PixelParticle_8x8.png";
    private const string MaterialPath = OutputRoot + "/PixelParticle_Mat.mat";
    private const string DataSetPath  = "Assets/Resources/DataSet/AllGameUseDataSet.asset";

    [MenuItem("Tools/CardGame/VFX/Build Pixel VFX Prefabs And Bind Dataset")]
    public static void BuildAndBindMenu()
    {
        BuildAndBindInternal();
    }

    public static void BuildAndBindBatch()
    {
        BuildAndBindInternal();
    }

    private static void BuildAndBindInternal()
    {
        EnsureOutputFolders();
        var texture  = CreateOrUpdateTexture();
        var material = CreateOrUpdateMaterial(texture);
        var prefabs  = BuildPrefabs(material);
        BindToDataSet(prefabs);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[PixelVfxPrefabBuilder] Built {prefabs.Count} prefabs and bound AllGameUseDataSet.");
    }

    private static void EnsureOutputFolders()
    {
        Directory.CreateDirectory(ToAbsolutePath(OutputRoot));
        Directory.CreateDirectory(ToAbsolutePath(PrefabRoot));
        AssetDatabase.Refresh();
    }

    private static string ToAbsolutePath(string assetPath)
    {
        var projectRoot = Directory.GetCurrentDirectory();
        var normalized  = assetPath.Replace('/', Path.DirectorySeparatorChar);
        return Path.Combine(projectRoot, normalized);
    }

    private static Texture2D CreateOrUpdateTexture()
    {
        if (!File.Exists(ToAbsolutePath(TexturePath)))
        {
            var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode   = TextureWrapMode.Clamp;

            var clear                                         = new Color32(255, 255, 255, 0);
            var solid                                         = new Color32(255, 255, 255, 255);
            var pixels                                        = new Color32[64];
            for (var i = 0; i < pixels.Length; i++) pixels[i] = clear;

            for (var y = 1; y <= 6; y++)
            for (var x = 1; x <= 6; x++)
                pixels[y * 8 + x] = solid;

            // Cross center to keep a crisp "pixel burst" silhouette.
            pixels[3 * 8 + 0] = solid;
            pixels[4 * 8 + 0] = solid;
            pixels[3 * 8 + 7] = solid;
            pixels[4 * 8 + 7] = solid;
            pixels[0 * 8 + 3] = solid;
            pixels[0 * 8 + 4] = solid;
            pixels[7 * 8 + 3] = solid;
            pixels[7 * 8 + 4] = solid;

            tex.SetPixels32(pixels);
            tex.Apply(false, false);

            File.WriteAllBytes(ToAbsolutePath(TexturePath), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        AssetDatabase.ImportAsset(TexturePath, ImportAssetOptions.ForceSynchronousImport);
        var importer = AssetImporter.GetAtPath(TexturePath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType         = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.filterMode          = FilterMode.Point;
            importer.mipmapEnabled       = false;
            importer.wrapMode            = TextureWrapMode.Clamp;
            importer.textureCompression  = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
        if (texture == null)
            throw new InvalidOperationException($"Failed to create texture: {TexturePath}");
        return texture;
    }

    private static Material CreateOrUpdateMaterial(Texture2D texture)
    {
        var shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended")
                     ?? Shader.Find("Particles/Standard Unlit")
                     ?? Shader.Find("Sprites/Default");
        if (shader == null)
            throw new InvalidOperationException("No supported particle shader found.");

        Material material;
        if (File.Exists(ToAbsolutePath(MaterialPath)))
        {
            material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
                throw new InvalidOperationException($"Failed to load material: {MaterialPath}");
        }
        else
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, MaterialPath);
        }

        if (material.shader != shader)
            material.shader = shader;
        if (material.HasProperty("_MainTex"))
            material.SetTexture("_MainTex", texture);
        if (material.HasProperty("_BaseMap"))
            material.SetTexture("_BaseMap", texture);
        if (material.HasProperty("_Color"))
            material.SetColor("_Color", Color.white);
        if (material.HasProperty("_TintColor"))
            material.SetColor("_TintColor", Color.white);
        material.enableInstancing = true;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Dictionary<string, GameObject> BuildPrefabs(Material material)
    {
        var result  = new Dictionary<string, GameObject>(StringComparer.Ordinal);
        var presets = BuildPresetMap();
        foreach (var kv in presets)
        {
            var prefabPath = $"{PrefabRoot}/{kv.Key}.prefab";
            var prefab     = CreateOrUpdatePrefab(prefabPath, kv.Key, kv.Value, material);
            result[kv.Key] = prefab;
        }

        return result;
    }

    private static GameObject CreateOrUpdatePrefab(string   prefabPath, string prefabName, FxPreset preset,
                                                   Material material)
    {
        var root     = new GameObject(prefabName);
        var ps       = root.AddComponent<ParticleSystem>();
        var renderer = root.GetComponent<ParticleSystemRenderer>();

        ConfigureParticleSystem(ps, renderer, preset, material);

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);

        if (prefab == null)
            throw new InvalidOperationException($"Failed to save prefab: {prefabPath}");
        return prefab;
    }

    private static void ConfigureParticleSystem(ParticleSystem ps, ParticleSystemRenderer renderer, FxPreset preset,
                                                Material       material)
    {
        var main = ps.main;
        main.loop            = false;
        main.playOnAwake     = false;
        main.duration        = preset.Duration;
        main.startLifetime   = new ParticleSystem.MinMaxCurve(preset.LifetimeMin, preset.LifetimeMax);
        main.startSpeed      = new ParticleSystem.MinMaxCurve(preset.SpeedMin,    preset.SpeedMax);
        main.startSize       = new ParticleSystem.MinMaxCurve(preset.SizeMin,     preset.SizeMax);
        main.startColor      = preset.Color;
        main.maxParticles    = Mathf.Max(16, preset.MaxParticles);
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.gravityModifier = 0f;

        var emission = ps.emission;
        emission.enabled      = true;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, preset.BurstMin, preset.BurstMax) });

        var shape = ps.shape;
        shape.enabled   = true;
        shape.shapeType = preset.ShapeType;
        shape.radius    = preset.Radius;
        shape.arc       = 360f;

        var velocity = ps.velocityOverLifetime;
        velocity.enabled = false;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        var sizeCurve = new AnimationCurve(
                                           new Keyframe(0f,   0.25f),
                                           new Keyframe(0.2f, 1f),
                                           new Keyframe(1f,   0f)
                                          );
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
                         new[]
                         {
                             new GradientColorKey(preset.Color,        0f),
                             new GradientColorKey(preset.Color * 0.9f, 0.55f),
                             new GradientColorKey(preset.Color * 0.8f, 1f)
                         },
                         new[]
                         {
                             new GradientAlphaKey(1f,                             0f),
                             new GradientAlphaKey(Mathf.Clamp01(preset.AlphaMid), 0.56f),
                             new GradientAlphaKey(0f,                             1f)
                         }
                        );
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        var trails = ps.trails;
        trails.enabled = false;

        renderer.sharedMaterial = material;
        renderer.renderMode     = ParticleSystemRenderMode.Billboard;
        renderer.sortMode       = ParticleSystemSortMode.Distance;
        renderer.sortingOrder   = preset.SortingOrder;
        if (SortingLayerExists("UI"))
            renderer.sortingLayerName = "UI";
    }

    private static bool SortingLayerExists(string layerName)
    {
        var layers = SortingLayer.layers;
        for (var i = 0; i < layers.Length; i++)
            if (layers[i].name == layerName)
                return true;

        return false;
    }

    private static Dictionary<string, FxPreset> BuildPresetMap()
    {
        return new Dictionary<string, FxPreset>(StringComparer.Ordinal)
        {
            ["PFX_CardPlayed"] = new(new Color(0.90f, 0.95f, 1.00f, 1f), 6, 10, 0.10f, 0.18f, 0.08f, 0.32f, 0.04f,
                                     0.08f, 0.08f, 0.26f, ParticleSystemShapeType.Circle, maxParticles: 56),
            ["PFX_MagicCardPlayed"] = new(new Color(0.46f, 0.96f, 1.00f, 1f), 10, 14, 0.12f, 0.22f, 0.18f, 0.52f, 0.05f,
                                          0.09f, 0.11f, 0.30f, ParticleSystemShapeType.Circle, maxParticles: 72),
            ["PFX_JokerCardPlayed"] = new(new Color(1.00f, 0.74f, 0.28f, 1f), 11, 16, 0.12f, 0.24f, 0.18f, 0.58f, 0.05f,
                                          0.10f, 0.12f, 0.30f, ParticleSystemShapeType.Circle, maxParticles: 76),
            ["PFX_DiceSkill"] = new(new Color(0.80f, 1.00f, 0.86f, 1f), 8, 12, 0.10f, 0.20f, 0.10f, 0.42f, 0.05f, 0.09f,
                                    0.09f, 0.28f, ParticleSystemShapeType.Circle, maxParticles: 64),
            ["PFX_BettingAction"] = new(new Color(1.00f, 0.88f, 0.56f, 1f), 6, 9, 0.08f, 0.14f, 0.10f, 0.22f, 0.045f,
                                        0.07f, 0.06f, 0.20f, ParticleSystemShapeType.Hemisphere, maxParticles: 44,
                                        alphaMid: 0.78f),
            ["PFX_BettingAllIn"] = new(new Color(1.00f, 0.34f, 0.30f, 1f), 24, 34, 0.14f, 0.30f, 0.30f, 1.20f, 0.07f,
                                       0.14f, 0.18f, 0.38f, ParticleSystemShapeType.Circle, maxParticles: 96,
                                       alphaMid: 0.95f),
            ["PFX_BettingFold"] = new(new Color(0.56f, 0.66f, 0.80f, 1f), 3, 5, 0.06f, 0.12f, 0.02f, 0.10f, 0.03f,
                                      0.06f, 0.05f, 0.18f, ParticleSystemShapeType.Circle, maxParticles: 28,
                                      alphaMid: 0.58f),
            ["PFX_BurnCard"] = new(new Color(1.00f, 0.56f, 0.28f, 1f), 7, 10, 0.16f, 0.32f, 0.05f, 0.22f, 0.04f, 0.08f,
                                   0.05f, 0.36f, ParticleSystemShapeType.Circle, maxParticles: 56, alphaMid: 0.82f),
            ["PFX_TurnPhaseChange"] = new(new Color(0.58f, 0.86f, 1.00f, 1f), 5, 7, 0.06f, 0.12f, 0.06f, 0.20f, 0.032f,
                                          0.065f, 0.045f, 0.16f, ParticleSystemShapeType.Circle, maxParticles: 32,
                                          alphaMid: 0.74f),
            ["PFX_TurnTimeoutWarning"] = new(new Color(1.00f, 0.46f, 0.34f, 1f), 8, 12, 0.09f, 0.20f, 0.10f, 0.36f,
                                             0.05f, 0.09f, 0.09f, 0.26f, ParticleSystemShapeType.Circle,
                                             maxParticles: 56),
            ["PFX_RoundVictory"] = new(new Color(0.70f, 1.00f, 0.68f, 1f), 12, 16, 0.12f, 0.28f, 0.12f, 0.42f, 0.05f,
                                       0.10f, 0.13f, 0.32f, ParticleSystemShapeType.Circle, maxParticles: 64,
                                       alphaMid: 0.86f),
            ["PFX_RoundDefeat"] = new(new Color(1.00f, 0.54f, 0.50f, 1f), 9, 13, 0.11f, 0.24f, 0.09f, 0.34f, 0.045f,
                                      0.095f, 0.11f, 0.30f, ParticleSystemShapeType.Circle, maxParticles: 56,
                                      alphaMid: 0.78f),
            ["PFX_RoundDraw"] = new(new Color(0.88f, 0.92f, 1.00f, 1f), 8, 12, 0.10f, 0.20f, 0.08f, 0.28f, 0.044f,
                                    0.088f, 0.10f, 0.28f, ParticleSystemShapeType.Circle, maxParticles: 48,
                                    alphaMid: 0.74f),
            ["PFX_CardDealTrail"] = new(new Color(0.72f, 0.88f, 1.00f, 1f), 4, 7, 0.08f, 0.15f, 0.08f, 0.22f, 0.03f,
                                        0.06f, 0.04f, 0.18f, ParticleSystemShapeType.Circle, maxParticles: 40),
            ["PFX_CardFlipFlash"] = new(new Color(1.00f, 0.98f, 0.80f, 1f), 7, 11, 0.08f, 0.14f, 0.08f, 0.24f, 0.04f,
                                        0.08f, 0.05f, 0.18f, ParticleSystemShapeType.Circle, maxParticles: 52),
            ["PFX_DiceSettle"] = new(new Color(0.88f, 0.98f, 1.00f, 1f), 4, 6, 0.05f, 0.10f, 0.04f, 0.12f, 0.028f,
                                     0.055f, 0.045f, 0.14f, ParticleSystemShapeType.Circle, maxParticles: 32,
                                     alphaMid: 0.68f),
            ["PFX_StreetStamp"] = new(new Color(1.00f, 0.92f, 0.60f, 1f), 5, 8, 0.07f, 0.14f, 0.06f, 0.20f, 0.034f,
                                      0.072f, 0.05f, 0.18f, ParticleSystemShapeType.Circle, maxParticles: 36,
                                      alphaMid: 0.76f),
            ["PFX_WorldHudGain"] = new(new Color(0.76f, 0.96f, 1.00f, 1f), 5, 8, 0.08f, 0.16f, 0.08f, 0.24f, 0.04f,
                                       0.08f, 0.05f, 0.20f, ParticleSystemShapeType.Circle, maxParticles: 40),
            ["PFX_WorldRewardPopup"] = new(new Color(1.00f, 0.92f, 0.62f, 1f), 10, 16, 0.12f, 0.26f, 0.12f, 0.42f,
                                           0.05f, 0.10f, 0.09f, 0.28f, ParticleSystemShapeType.Circle,
                                           maxParticles: 68),
            ["PFX_WorldBankruptcyPopup"] = new(new Color(1.00f, 0.62f, 0.50f, 1f), 8, 13, 0.12f, 0.24f, 0.07f, 0.26f,
                                               0.05f, 0.10f, 0.08f, 0.28f, ParticleSystemShapeType.Circle,
                                               maxParticles: 60, alphaMid: 0.80f),
            ["PFX_CharacterTableHover"] = new(new Color(0.70f, 0.90f, 1.00f, 1f), 6, 10, 0.10f, 0.20f, 0.08f, 0.26f,
                                              0.04f, 0.08f, 0.10f, 0.22f, ParticleSystemShapeType.Circle,
                                              maxParticles: 52, alphaMid: 0.82f),
            ["PFX_CharacterTableBossAmbient"] = new(new Color(1.00f, 0.84f, 0.54f, 1f), 3, 6, 0.22f, 0.48f, 0.03f,
                                                    0.12f, 0.04f, 0.08f, 0.11f, 0.52f, ParticleSystemShapeType.Circle,
                                                    maxParticles: 36, alphaMid: 0.72f)
        };
    }

    private static void BindToDataSet(IReadOnlyDictionary<string, GameObject> prefabs)
    {
        var dataSet = AssetDatabase.LoadAssetAtPath<AllGameUseDataSet>(DataSetPath);
        if (dataSet == null)
            throw new InvalidOperationException($"Missing AllGameUseDataSet asset: {DataSetPath}");

        dataSet.FxCardPlayed                = prefabs["PFX_CardPlayed"];
        dataSet.FxMagicCardPlayed           = prefabs["PFX_MagicCardPlayed"];
        dataSet.FxJokerCardPlayed           = prefabs["PFX_JokerCardPlayed"];
        dataSet.FxDiceSkill                 = prefabs["PFX_DiceSkill"];
        dataSet.FxBettingAction             = prefabs["PFX_BettingAction"];
        dataSet.FxBettingAllIn              = prefabs["PFX_BettingAllIn"];
        dataSet.FxBettingFold               = prefabs["PFX_BettingFold"];
        dataSet.FxBurnCard                  = prefabs["PFX_BurnCard"];
        dataSet.FxTurnPhaseChange           = prefabs["PFX_TurnPhaseChange"];
        dataSet.FxTurnTimeoutWarning        = prefabs["PFX_TurnTimeoutWarning"];
        dataSet.FxRoundVictory              = prefabs["PFX_RoundVictory"];
        dataSet.FxRoundDefeat               = prefabs["PFX_RoundDefeat"];
        dataSet.FxRoundDraw                 = prefabs["PFX_RoundDraw"];
        dataSet.FxCardDealTrail             = prefabs["PFX_CardDealTrail"];
        dataSet.FxCardFlipFlash             = prefabs["PFX_CardFlipFlash"];
        dataSet.FxDiceSettle                = prefabs["PFX_DiceSettle"];
        dataSet.FxStreetStamp               = prefabs["PFX_StreetStamp"];
        dataSet.FxWorldHudGain              = prefabs["PFX_WorldHudGain"];
        dataSet.FxWorldRewardPopup          = prefabs["PFX_WorldRewardPopup"];
        dataSet.FxWorldBankruptcyPopup      = prefabs["PFX_WorldBankruptcyPopup"];
        dataSet.FxCharacterTableHover       = prefabs["PFX_CharacterTableHover"];
        dataSet.FxCharacterTableBossAmbient = prefabs["PFX_CharacterTableBossAmbient"];

        EditorUtility.SetDirty(dataSet);
    }

    private readonly struct FxPreset
    {
        public readonly Color                   Color;
        public readonly short                   BurstMin;
        public readonly short                   BurstMax;
        public readonly float                   LifetimeMin;
        public readonly float                   LifetimeMax;
        public readonly float                   SpeedMin;
        public readonly float                   SpeedMax;
        public readonly float                   SizeMin;
        public readonly float                   SizeMax;
        public readonly float                   Radius;
        public readonly float                   Duration;
        public readonly ParticleSystemShapeType ShapeType;
        public readonly int                     SortingOrder;
        public readonly int                     MaxParticles;
        public readonly float                   AlphaMid;

        public FxPreset(Color color,             short burstMin, short burstMax, float lifetimeMin, float lifetimeMax,
                        float speedMin,          float speedMax, float sizeMin, float sizeMax, float radius,
                        float duration,          ParticleSystemShapeType shapeType, int sortingOrder = 60,
                        int   maxParticles = 64, float alphaMid = 0.86f)
        {
            Color        = color;
            BurstMin     = burstMin;
            BurstMax     = burstMax;
            LifetimeMin  = lifetimeMin;
            LifetimeMax  = lifetimeMax;
            SpeedMin     = speedMin;
            SpeedMax     = speedMax;
            SizeMin      = sizeMin;
            SizeMax      = sizeMax;
            Radius       = radius;
            Duration     = duration;
            ShapeType    = shapeType;
            SortingOrder = sortingOrder;
            MaxParticles = maxParticles;
            AlphaMid     = alphaMid;
        }
    }
}
#endif
