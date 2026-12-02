using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TirtaBorneo.Input;
using TirtaBorneo.Managers;
using TirtaBorneo.Obstacles;
using TirtaBorneo.Player;
using TirtaBorneo.Track;
using TirtaBorneo.UI;

namespace TirtaBorneo.Editor
{
    /// <summary>
    /// Generates 2x-supersampled, stylized cel-shaded vector sprites (PPU=64), prefabs,
    /// and a clean SampleScene with a minimal Health + Score in-game HUD.
    /// </summary>
    public static class TirtaBorneoPlaceholderSetup
    {
        private const string ArtsDir = "Assets/3. Arts";
        private const string UiDir = "Assets/4. UI";
        private const string AudioDir = "Assets/5. Audio";
        private const string PrefabsDir = "Assets/6. Prefabs";
        private const string ScenePath = "Assets/1. Scenes/SampleScene.unity";
        private const float PixelsPerUnit = 64f;
        private const int AudioSampleRate = 44100;

        private static readonly Color InkColor = new Color(0.09f, 0.05f, 0.05f, 1f);

        private struct SpriteImportSpec
        {
            public string AssetPath;
            public Vector2 Pivot;
            public Vector4 Border;
        }

        [MenuItem("Tirta Borneo/Build Gameplay Placeholder Scene")]
        public static void BuildAll()
        {
            EnsureFolder(ArtsDir);
            EnsureFolder(UiDir);
            EnsureFolder(AudioDir);
            EnsureFolder(PrefabsDir);

            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>($"{ArtsDir}/spr_raka_slide.png") != null)
            {
                AssetDatabase.DeleteAsset($"{ArtsDir}/spr_raka_slide.png");
            }

            List<SpriteImportSpec> specs = GenerateAllTextures();
            List<string> audioPaths = GenerateAllAudioAssets();
            AssetDatabase.Refresh();
            ConfigureSpriteImporters(specs);

            Dictionary<string, Sprite> sprites = LoadGeneratedSprites(specs);
            Dictionary<string, AudioClip> clips = LoadGeneratedAudioClips(audioPaths);
            GameObject[] prefabs = CreateAllPrefabs(sprites);
            BuildSampleScene(sprites, clips, prefabs);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TirtaBorneoPlaceholderSetup] Stylized vector art, prefabs, and minimal HUD scene built successfully.");
        }

        private static void EnsureFolder(string assetFolder)
        {
            if (AssetDatabase.IsValidFolder(assetFolder))
            {
                return;
            }

            string parent = Path.GetDirectoryName(assetFolder)?.Replace('\\', '/');
            string folderName = Path.GetFileName(assetFolder);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }

            AssetDatabase.CreateFolder(parent, folderName);
        }

        private static List<SpriteImportSpec> GenerateAllTextures()
        {
            List<SpriteImportSpec> specs = new List<SpriteImportSpec>();
            Vector2 bottomCenter = new Vector2(0.5f, 0f);
            Vector2 center = new Vector2(0.5f, 0.5f);

            // Raka (4-frame run cycle + action poses)
            specs.Add(WriteSprite($"{ArtsDir}/spr_raka_run_0.png", DrawRaka(0, RakaPose.Run), bottomCenter));
            specs.Add(WriteSprite($"{ArtsDir}/spr_raka_run_1.png", DrawRaka(1, RakaPose.Run), bottomCenter));
            specs.Add(WriteSprite($"{ArtsDir}/spr_raka_run_2.png", DrawRaka(2, RakaPose.Run), bottomCenter));
            specs.Add(WriteSprite($"{ArtsDir}/spr_raka_run_3.png", DrawRaka(3, RakaPose.Run), bottomCenter));
            specs.Add(WriteSprite($"{ArtsDir}/spr_raka_lean_left.png", DrawRaka(0, RakaPose.LeanLeft), bottomCenter));
            specs.Add(WriteSprite($"{ArtsDir}/spr_raka_lean_right.png", DrawRaka(2, RakaPose.LeanRight), bottomCenter));
            specs.Add(WriteSprite($"{ArtsDir}/spr_raka_jump.png", DrawRaka(0, RakaPose.Jump), bottomCenter));
            specs.Add(WriteSprite($"{ArtsDir}/spr_raka_slide_0.png", DrawRakaSlide(0), bottomCenter));
            specs.Add(WriteSprite($"{ArtsDir}/spr_raka_slide_1.png", DrawRakaSlide(1), bottomCenter));
            specs.Add(WriteSprite($"{ArtsDir}/spr_raka_hurt.png", DrawRaka(0, RakaPose.Hurt), bottomCenter));
            specs.Add(WriteSprite($"{ArtsDir}/spr_shadow.png", DrawShadow(), center));

            // Obstacles & Pickups
            specs.Add(WriteSprite($"{ArtsDir}/spr_burning_trunk.png", DrawTrunk(false), bottomCenter));
            specs.Add(WriteSprite($"{ArtsDir}/spr_trunk_flame.png", DrawFlameCrown(), bottomCenter));
            specs.Add(WriteSprite($"{ArtsDir}/spr_trunk_steamed.png", DrawTrunk(true), bottomCenter));
            specs.Add(WriteSprite($"{ArtsDir}/spr_burning_bush.png", DrawBurningBush(), bottomCenter));
            specs.Add(WriteSprite($"{ArtsDir}/spr_low_log.png", DrawLowLog(), bottomCenter));
            specs.Add(WriteSprite($"{ArtsDir}/spr_low_log_embers.png", DrawLowLogEmbers(), bottomCenter));
            specs.Add(WriteSprite($"{ArtsDir}/spr_high_branch.png", DrawHighBranch(), bottomCenter));
            specs.Add(WriteSprite($"{ArtsDir}/spr_water_pickup.png", DrawWaterPickup(), center));

            // Projectiles, VFX & Environment
            specs.Add(WriteSprite($"{ArtsDir}/spr_water_projectile.png", DrawWaterProjectile(), center));
            specs.Add(WriteSprite($"{ArtsDir}/spr_steam_puff.png", DrawSteamPuff(), center));
            specs.Add(WriteSprite($"{ArtsDir}/spr_side_tree.png", DrawSideTree(), bottomCenter));
            specs.Add(WriteSprite($"{ArtsDir}/spr_horizon_sky.png", DrawHorizonSky(), bottomCenter));
            specs.Add(WriteSprite($"{ArtsDir}/spr_track_ground.png", DrawTrackGround(), bottomCenter));
            specs.Add(WriteSprite($"{ArtsDir}/spr_lane_dash.png", DrawLaneDash(), bottomCenter));
            specs.Add(WriteSprite($"{ArtsDir}/spr_bar_pixel.png", DrawSolidPixel(Color.white), center));

            // UI Sprites
            specs.Add(WriteSprite($"{UiDir}/spr_hp_drop_full.png", DrawHpDrop(true), center));
            specs.Add(WriteSprite($"{UiDir}/spr_hp_drop_empty.png", DrawHpDrop(false), center));
            specs.Add(WriteSprite($"{UiDir}/spr_ui_panel.png", DrawUiPanel(), center, new Vector4(16f, 16f, 16f, 16f)));

            return specs;
        }

        private static SpriteImportSpec WriteSprite(string assetPath, Texture2D tex, Vector2 pivot, Vector4 border = default)
        {
            byte[] pngBytes = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);

            string fullPath = Path.GetFullPath(assetPath);
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllBytes(fullPath, pngBytes);
            return new SpriteImportSpec
            {
                AssetPath = assetPath,
                Pivot = pivot,
                Border = border
            };
        }

        private static void ConfigureSpriteImporters(List<SpriteImportSpec> specs)
        {
            foreach (SpriteImportSpec spec in specs)
            {
                TextureImporter importer = AssetImporter.GetAtPath(spec.AssetPath) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = PixelsPerUnit;
                importer.filterMode = FilterMode.Bilinear;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;

                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = spec.Pivot;
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spritePixelsPerUnit = PixelsPerUnit;
                importer.SetTextureSettings(settings);

                if (spec.Border != Vector4.zero)
                {
                    importer.spriteBorder = spec.Border;
                }

                importer.SaveAndReimport();
            }
        }

        private static Dictionary<string, Sprite> LoadGeneratedSprites(List<SpriteImportSpec> specs)
        {
            Dictionary<string, Sprite> result = new Dictionary<string, Sprite>();
            foreach (SpriteImportSpec spec in specs)
            {
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spec.AssetPath);
                if (sprite != null)
                {
                    result[spec.AssetPath] = sprite;
                }
            }

            return result;
        }

        private static GameObject[] CreateAllPrefabs(Dictionary<string, Sprite> sprites)
        {
            return new[]
            {
                CreateBurningTrunkPrefab(sprites),
                CreateBurningBushPrefab(sprites),
                CreateLowLogPrefab(sprites),
                CreateHighBranchPrefab(sprites),
                CreateWaterPickupPrefab(sprites),
                CreateWaterProjectilePrefab(sprites),
                CreateSideTreePrefab(sprites),
                CreateSteamPuffPrefab(sprites)
            };
        }

        private static GameObject CreateBurningTrunkPrefab(Dictionary<string, Sprite> sprites)
        {
            GameObject root = new GameObject("PF_BurningTrunk");
            SpriteRenderer trunkSr = root.AddComponent<SpriteRenderer>();
            trunkSr.sprite = sprites[$"{ArtsDir}/spr_burning_trunk.png"];

            GameObject flameObj = new GameObject("CrownFlame");
            flameObj.transform.SetParent(root.transform, false);
            flameObj.transform.localPosition = new Vector3(0f, 3.60f, 0f);
            SpriteRenderer flameSr = flameObj.AddComponent<SpriteRenderer>();
            flameSr.sprite = sprites[$"{ArtsDir}/spr_trunk_flame.png"];

            GameObject steamedObj = new GameObject("SteamedOverlay");
            steamedObj.transform.SetParent(root.transform, false);
            SpriteRenderer steamedSr = steamedObj.AddComponent<SpriteRenderer>();
            steamedSr.sprite = sprites[$"{ArtsDir}/spr_trunk_steamed.png"];
            steamedSr.enabled = false;

            CreateWorldFireHpBar(root.transform, sprites[$"{ArtsDir}/spr_bar_pixel.png"], 6.65f, out Transform barRoot, out Transform barFillPivot, out SpriteRenderer barBg, out SpriteRenderer barFill);

            BurningTrunkObstacle obs = root.AddComponent<BurningTrunkObstacle>();
            obs.ConfigureRenderers(
                trunkSr,
                new Vector3(0.68f, 0.68f, 1f),
                0,
                new[] { flameSr, steamedSr, barBg, barFill },
                new[] { 2, 1, 4, 5 });
            obs.ConfigureObstacleVisuals(flameSr, steamedSr, barRoot, barFillPivot);

            return SavePrefab(root, $"{PrefabsDir}/PF_BurningTrunk.prefab");
        }

        private static GameObject CreateBurningBushPrefab(Dictionary<string, Sprite> sprites)
        {
            GameObject root = new GameObject("PF_BurningBush");
            SpriteRenderer bushSr = root.AddComponent<SpriteRenderer>();
            bushSr.sprite = sprites[$"{ArtsDir}/spr_burning_bush.png"];

            GameObject flameObj = new GameObject("FlameOverlay");
            flameObj.transform.SetParent(root.transform, false);
            flameObj.transform.localPosition = new Vector3(0f, 0.90f, 0f);
            flameObj.transform.localScale = new Vector3(0.85f, 0.78f, 1f);
            SpriteRenderer flameSr = flameObj.AddComponent<SpriteRenderer>();
            flameSr.sprite = sprites[$"{ArtsDir}/spr_trunk_flame.png"];

            CreateWorldFireHpBar(root.transform, sprites[$"{ArtsDir}/spr_bar_pixel.png"], 4.05f, out Transform barRoot, out Transform barFillPivot, out SpriteRenderer barBg, out SpriteRenderer barFill);

            BurningBushObstacle obs = root.AddComponent<BurningBushObstacle>();
            obs.ConfigureRenderers(
                bushSr,
                new Vector3(0.72f, 0.72f, 1f),
                0,
                new[] { flameSr, barBg, barFill },
                new[] { 1, 4, 5 });
            obs.ConfigureObstacleVisuals(flameSr, null, barRoot, barFillPivot);

            return SavePrefab(root, $"{PrefabsDir}/PF_BurningBush.prefab");
        }

        private static GameObject CreateLowLogPrefab(Dictionary<string, Sprite> sprites)
        {
            GameObject root = new GameObject("PF_LowLog");
            SpriteRenderer logSr = root.AddComponent<SpriteRenderer>();
            logSr.sprite = sprites[$"{ArtsDir}/spr_low_log.png"];

            GameObject embersObj = new GameObject("EmbersOverlay");
            embersObj.transform.SetParent(root.transform, false);
            SpriteRenderer embersSr = embersObj.AddComponent<SpriteRenderer>();
            embersSr.sprite = sprites[$"{ArtsDir}/spr_low_log_embers.png"];

            CreateWorldFireHpBar(root.transform, sprites[$"{ArtsDir}/spr_bar_pixel.png"], 2.75f, out Transform barRoot, out Transform barFillPivot, out SpriteRenderer barBg, out SpriteRenderer barFill);

            LowLogObstacle obs = root.AddComponent<LowLogObstacle>();
            obs.ConfigureRenderers(
                logSr,
                new Vector3(0.72f, 0.72f, 1f),
                0,
                new[] { embersSr, barBg, barFill },
                new[] { 1, 4, 5 });
            obs.ConfigureObstacleVisuals(embersSr, null, barRoot, barFillPivot);

            return SavePrefab(root, $"{PrefabsDir}/PF_LowLog.prefab");
        }

        private static GameObject CreateHighBranchPrefab(Dictionary<string, Sprite> sprites)
        {
            GameObject root = new GameObject("PF_HighBranch");
            SpriteRenderer branchSr = root.AddComponent<SpriteRenderer>();
            branchSr.sprite = sprites[$"{ArtsDir}/spr_high_branch.png"];

            HighBranchObstacle obs = root.AddComponent<HighBranchObstacle>();
            obs.ConfigureRenderers(branchSr, new Vector3(0.70f, 0.70f, 1f), 0);
            obs.ConfigureObstacleVisuals(null, null, null, null);

            return SavePrefab(root, $"{PrefabsDir}/PF_HighBranch.prefab");
        }

        private static GameObject CreateWaterPickupPrefab(Dictionary<string, Sprite> sprites)
        {
            GameObject root = new GameObject("PF_WaterPickup");
            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = sprites[$"{ArtsDir}/spr_water_pickup.png"];

            WaterPickup pickup = root.AddComponent<WaterPickup>();
            pickup.ConfigureRenderers(sr, new Vector3(0.62f, 0.62f, 1f), 1);

            return SavePrefab(root, $"{PrefabsDir}/PF_WaterPickup.prefab");
        }

        private static GameObject CreateWaterProjectilePrefab(Dictionary<string, Sprite> sprites)
        {
            GameObject root = new GameObject("PF_WaterProjectile");
            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = sprites[$"{ArtsDir}/spr_water_projectile.png"];

            WaterProjectile proj = root.AddComponent<WaterProjectile>();
            proj.ConfigureRenderers(sr, new Vector3(0.85f, 0.85f, 1f), 3);

            return SavePrefab(root, $"{PrefabsDir}/PF_WaterProjectile.prefab");
        }

        private static GameObject CreateSideTreePrefab(Dictionary<string, Sprite> sprites)
        {
            GameObject root = new GameObject("PF_SideTree");
            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = sprites[$"{ArtsDir}/spr_side_tree.png"];

            TrackEntity entity = root.AddComponent<TrackEntity>();
            entity.ConfigureRenderers(sr, new Vector3(0.85f, 0.85f, 1f), -10);

            return SavePrefab(root, $"{PrefabsDir}/PF_SideTree.prefab");
        }

        private static GameObject CreateSteamPuffPrefab(Dictionary<string, Sprite> sprites)
        {
            GameObject root = new GameObject("PF_SteamPuff");
            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = sprites[$"{ArtsDir}/spr_steam_puff.png"];

            TrackEntity entity = root.AddComponent<TrackEntity>();
            entity.ConfigureRenderers(sr, Vector3.one, 6, enableHorizonFade: false);

            return SavePrefab(root, $"{PrefabsDir}/PF_SteamPuff.prefab");
        }

        private static void CreateWorldFireHpBar(
            Transform parent,
            Sprite pixelSprite,
            float localY,
            out Transform barRoot,
            out Transform fillPivot,
            out SpriteRenderer bgSr,
            out SpriteRenderer fillSr)
        {
            const float widthUnits = 2.4f;
            const float heightUnits = 0.26f;

            GameObject rootObj = new GameObject("FireHpBar");
            rootObj.transform.SetParent(parent, false);
            rootObj.transform.localPosition = new Vector3(0f, localY, 0f);
            barRoot = rootObj.transform;

            GameObject bgObj = new GameObject("Background");
            bgObj.transform.SetParent(barRoot, false);
            bgObj.transform.localScale = new Vector3(widthUnits * 4f, heightUnits * 4f, 1f);
            bgSr = bgObj.AddComponent<SpriteRenderer>();
            bgSr.sprite = pixelSprite;
            bgSr.color = new Color(0.08f, 0.05f, 0.05f, 0.85f);

            GameObject pivotObj = new GameObject("FillPivot");
            pivotObj.transform.SetParent(barRoot, false);
            pivotObj.transform.localPosition = new Vector3(-widthUnits * 0.5f, 0f, 0f);
            fillPivot = pivotObj.transform;

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(fillPivot, false);
            fillObj.transform.localPosition = new Vector3(widthUnits * 0.5f, 0f, 0f);
            fillObj.transform.localScale = new Vector3((widthUnits - 0.10f) * 4f, (heightUnits - 0.08f) * 4f, 1f);
            fillSr = fillObj.AddComponent<SpriteRenderer>();
            fillSr.sprite = pixelSprite;
            fillSr.color = new Color(1f, 0.42f, 0.10f, 1f);
        }

        private static GameObject SavePrefab(GameObject root, string prefabPath)
        {
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static void BuildSampleScene(
            Dictionary<string, Sprite> sprites,
            Dictionary<string, AudioClip> clips,
            GameObject[] prefabs)
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            DestroyIfExists("TirtaBorneo_Root");
            DestroyIfExists("HudCanvas");
            DestroyIfExists("EventSystem");

            Camera mainCam = ConfigureMainCamera();
            EnsureGlobalLight();

            GameObject root = new GameObject("TirtaBorneo_Root");

            // Environment
            GameObject envRoot = new GameObject("Environment");
            envRoot.transform.SetParent(root.transform, false);

            GameObject horizonObj = new GameObject("HorizonSky");
            horizonObj.transform.SetParent(envRoot.transform, false);
            horizonObj.transform.position = new Vector3(0f, Pseudo3DProjection.HorizonY, 0f);
            horizonObj.transform.localScale = new Vector3(1.5f, 1.2f, 1f);
            SpriteRenderer horizonSr = horizonObj.AddComponent<SpriteRenderer>();
            horizonSr.sprite = sprites[$"{ArtsDir}/spr_horizon_sky.png"];
            horizonSr.sortingOrder = -500;

            GameObject groundObj = new GameObject("TrackGround");
            groundObj.transform.SetParent(envRoot.transform, false);
            groundObj.transform.position = Vector3.zero;
            groundObj.transform.localScale = new Vector3(1.5f, 1.4f, 1f);
            SpriteRenderer groundSr = groundObj.AddComponent<SpriteRenderer>();
            groundSr.sprite = sprites[$"{ArtsDir}/spr_track_ground.png"];
            groundSr.sortingOrder = -450;

            GameObject dashesRoot = new GameObject("LaneDashes");
            dashesRoot.transform.SetParent(envRoot.transform, false);
            TrackEntity[] laneDashes = new TrackEntity[16];
            Sprite dashSprite = sprites[$"{ArtsDir}/spr_lane_dash.png"];
            for (int i = 0; i < laneDashes.Length; i++)
            {
                GameObject dashObj = new GameObject($"LaneDash_{i:00}");
                dashObj.transform.SetParent(dashesRoot.transform, false);
                SpriteRenderer dashSr = dashObj.AddComponent<SpriteRenderer>();
                dashSr.sprite = dashSprite;
                dashSr.color = new Color(0.92f, 0.78f, 0.50f, 0.55f);
                TrackEntity entity = dashObj.AddComponent<TrackEntity>();
                entity.ConfigureRenderers(dashSr, new Vector3(0.55f, 0.65f, 1f), -420);
                laneDashes[i] = entity;
            }

            // Managers
            GameObject managersRoot = new GameObject("Managers");
            managersRoot.transform.SetParent(root.transform, false);

            GameManager gameManager = managersRoot.AddComponent<GameManager>();
            DifficultyManager difficultyManager = managersRoot.AddComponent<DifficultyManager>();
            ScoreComboManager scoreComboManager = managersRoot.AddComponent<ScoreComboManager>();
            ObjectPoolManager poolManager = managersRoot.AddComponent<ObjectPoolManager>();
            TrackSpawner trackSpawner = managersRoot.AddComponent<TrackSpawner>();
            ParallaxHorizonController parallaxController = managersRoot.AddComponent<ParallaxHorizonController>();
            ArduinoADXLReader adxlReader = managersRoot.AddComponent<ArduinoADXLReader>();
            TiltCalibrator tiltCalibrator = managersRoot.AddComponent<TiltCalibrator>();
            PlayerInputRouter inputRouter = managersRoot.AddComponent<PlayerInputRouter>();
            AudioManager audioManager = managersRoot.AddComponent<AudioManager>();

            audioManager.ConfigureClips(
                clips[$"{AudioDir}/sfx_water_shoot.wav"],
                clips[$"{AudioDir}/sfx_fire_hit.wav"],
                clips[$"{AudioDir}/sfx_fire_extinguish.wav"],
                clips[$"{AudioDir}/sfx_lane_switch.wav"],
                clips[$"{AudioDir}/sfx_jump.wav"],
                clips[$"{AudioDir}/sfx_slide.wav"],
                clips[$"{AudioDir}/sfx_pickup_heal.wav"],
                clips[$"{AudioDir}/sfx_overdrive.wav"],
                clips[$"{AudioDir}/sfx_player_hit.wav"],
                clips[$"{AudioDir}/sfx_game_over.wav"],
                clips[$"{AudioDir}/sfx_ui_click.wav"],
                clips[$"{AudioDir}/amb_wildfire_loop.wav"]);

            poolManager.ConfigurePrefabs(
                prefabs[0].GetComponent<BurningTrunkObstacle>(),
                prefabs[1].GetComponent<BurningBushObstacle>(),
                prefabs[2].GetComponent<LowLogObstacle>(),
                prefabs[3].GetComponent<HighBranchObstacle>(),
                prefabs[4].GetComponent<WaterPickup>(),
                prefabs[5].GetComponent<WaterProjectile>(),
                prefabs[6].GetComponent<TrackEntity>(),
                prefabs[7].GetComponent<TrackEntity>());

            parallaxController.ConfigureEnvironment(poolManager, horizonSr, laneDashes);

            // Player
            GameObject playerRoot = new GameObject("Player");
            playerRoot.transform.SetParent(root.transform, false);

            GameObject shadowObj = new GameObject("PlayerShadow");
            shadowObj.transform.SetParent(root.transform, false);
            SpriteRenderer shadowSr = shadowObj.AddComponent<SpriteRenderer>();
            shadowSr.sprite = sprites[$"{ArtsDir}/spr_shadow.png"];
            shadowSr.color = new Color(0f, 0f, 0f, 0.58f);

            SpriteRenderer playerSr = playerRoot.AddComponent<SpriteRenderer>();
            playerSr.sprite = sprites[$"{ArtsDir}/spr_raka_run_0.png"];

            RunnerController runner = playerRoot.AddComponent<RunnerController>();
            runner.SetVisualReferences(
                playerSr,
                shadowSr,
                new[]
                {
                    sprites[$"{ArtsDir}/spr_raka_run_0.png"],
                    sprites[$"{ArtsDir}/spr_raka_run_1.png"],
                    sprites[$"{ArtsDir}/spr_raka_run_2.png"],
                    sprites[$"{ArtsDir}/spr_raka_run_3.png"]
                },
                sprites[$"{ArtsDir}/spr_raka_lean_left.png"],
                sprites[$"{ArtsDir}/spr_raka_lean_right.png"],
                sprites[$"{ArtsDir}/spr_raka_jump.png"],
                new[]
                {
                    sprites[$"{ArtsDir}/spr_raka_slide_0.png"],
                    sprites[$"{ArtsDir}/spr_raka_slide_1.png"]
                },
                sprites[$"{ArtsDir}/spr_raka_hurt.png"]);
            SetVector3Property(runner, "baseScale", new Vector3(0.56f, 0.56f, 1f));

            PlayerHealth playerHealth = playerRoot.AddComponent<PlayerHealth>();
            playerHealth.SetTargetRenderer(playerSr);

            AutoWaterShooter waterShooter = playerRoot.AddComponent<AutoWaterShooter>();

            SetObjectReference(tiltCalibrator, "reader", adxlReader);
            SetObjectReference(inputRouter, "reader", adxlReader);
            SetObjectReference(inputRouter, "calibrator", tiltCalibrator);
            SetObjectReference(waterShooter, "runner", runner);
            SetObjectReference(waterShooter, "poolManager", poolManager);
            SetObjectReference(trackSpawner, "poolManager", poolManager);
            SetObjectReference(trackSpawner, "difficultyManager", difficultyManager);
            SetObjectReference(trackSpawner, "playerHealth", playerHealth);

            gameManager.ConfigureDependencies(
                inputRouter,
                runner,
                playerHealth,
                waterShooter,
                trackSpawner,
                parallaxController,
                difficultyManager,
                scoreComboManager,
                poolManager,
                mainCam,
                audioManager);

            // EventSystem (New Input System)
            GameObject eventSystemObj = new GameObject("EventSystem");
            eventSystemObj.AddComponent<EventSystem>();
            eventSystemObj.AddComponent<InputSystemUIInputModule>();

            // UI Canvas
            BuildHudCanvas(
                sprites,
                gameManager,
                playerHealth,
                difficultyManager,
                scoreComboManager,
                adxlReader,
                tiltCalibrator,
                audioManager);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static Camera ConfigureMainCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                cam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }

            cam.orthographic = true;
            cam.orthographicSize = Pseudo3DProjection.CameraOrthoSize;
            cam.transform.position = Pseudo3DProjection.CameraBasePosition;
            cam.backgroundColor = new Color(0.08f, 0.05f, 0.06f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            return cam;
        }

        private static void EnsureGlobalLight()
        {
            Light2D existing = UnityEngine.Object.FindAnyObjectByType<Light2D>();
            if (existing != null)
            {
                existing.lightType = Light2D.LightType.Global;
                existing.color = Color.white;
                existing.intensity = 1.0f;
                return;
            }

            GameObject lightObj = new GameObject("Global Light 2D");
            Light2D light2d = lightObj.AddComponent<Light2D>();
            light2d.lightType = Light2D.LightType.Global;
            light2d.color = Color.white;
            light2d.intensity = 1.0f;
        }

        private static void BuildHudCanvas(
            Dictionary<string, Sprite> sprites,
            GameManager gameManager,
            PlayerHealth playerHealth,
            DifficultyManager difficultyManager,
            ScoreComboManager scoreComboManager,
            ArduinoADXLReader adxlReader,
            TiltCalibrator tiltCalibrator,
            AudioManager audioManager)
        {
            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Sprite panelSprite = sprites[$"{UiDir}/spr_ui_panel.png"];
            Sprite dropFull = sprites[$"{UiDir}/spr_hp_drop_full.png"];
            Sprite dropEmpty = sprites[$"{UiDir}/spr_hp_drop_empty.png"];

            GameObject canvasObj = new GameObject("HudCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            HudController hudController = canvasObj.AddComponent<HudController>();
            MainMenuController mainMenuController = canvasObj.AddComponent<MainMenuController>();
            GameOverOverlay gameOverOverlay = canvasObj.AddComponent<GameOverOverlay>();

            // 1. Minimal Gameplay HUD Panel: ONLY Health (Top-Left) & Score (Top-Right)
            GameObject hudPanel = CreateStretchPanel("GameplayHudPanel", canvasObj.transform);

            UnityEngine.UI.Image[] hpIcons = new UnityEngine.UI.Image[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject dropObj = CreateUiObject($"HpDrop_{i + 1}", hudPanel.transform);
                RectTransform dropRect = dropObj.GetComponent<RectTransform>();
                dropRect.anchorMin = new Vector2(0f, 1f);
                dropRect.anchorMax = new Vector2(0f, 1f);
                dropRect.pivot = new Vector2(0f, 1f);
                dropRect.anchoredPosition = new Vector2(38f + i * 64f, -32f);
                dropRect.sizeDelta = new Vector2(56f, 56f);

                UnityEngine.UI.Image dropImg = dropObj.AddComponent<UnityEngine.UI.Image>();
                dropImg.sprite = dropFull;
                dropImg.raycastTarget = false;
                AddDropShadow(dropObj, new Vector2(2f, -2f), 0.55f);
                hpIcons[i] = dropImg;
            }

            UnityEngine.UI.Text scoreCaption = CreateText(
                "ScoreLabel",
                hudPanel.transform,
                uiFont,
                "SKOR",
                16,
                TextAnchor.UpperRight,
                new Color(1f, 0.84f, 0.52f, 0.95f),
                FontStyle.Bold);
            SetTopAnchoredRect(scoreCaption.rectTransform, 42f, -28f, 260f, 24f, true);
            AddDropShadow(scoreCaption.gameObject, new Vector2(1.5f, -1.5f), 0.65f);

            UnityEngine.UI.Text scoreText = CreateText(
                "ScoreText",
                hudPanel.transform,
                uiFont,
                "0",
                48,
                TextAnchor.UpperRight,
                Color.white,
                FontStyle.Bold);
            SetTopAnchoredRect(scoreText.rectTransform, 42f, -48f, 360f, 60f, true);
            AddDropShadow(scoreText.gameObject, new Vector2(2f, -2f), 0.72f);

            // Pause Overlay
            GameObject pausePanel = CreateDimmedOverlay("PausePanel", canvasObj.transform, panelSprite, out GameObject pauseCard, new Vector2(480f, 320f));
            UnityEngine.UI.Text pauseTitle = CreateText("PauseTitle", pauseCard.transform, uiFont, "PERMAINAN DIJEDA", 34, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            SetCenteredTopRect(pauseTitle.rectTransform, -38f, 400f, 48f);

            UnityEngine.UI.Button resumeBtn = CreateButton("ResumeButton", pauseCard.transform, panelSprite, uiFont, "LANJUT LARI", new Color(0.11f, 0.62f, 0.34f, 1f), new Vector2(0f, -14f), new Vector2(300f, 62f));
            UnityEngine.UI.Button pauseMenuBtn = CreateButton("PauseMainMenuButton", pauseCard.transform, panelSprite, uiFont, "MENU UTAMA", new Color(0.45f, 0.22f, 0.18f, 1f), new Vector2(0f, -96f), new Vector2(300f, 56f));
            pausePanel.SetActive(false);

            hudController.ConfigureReferences(
                gameManager,
                playerHealth,
                scoreComboManager,
                hudPanel,
                pausePanel,
                resumeBtn,
                pauseMenuBtn,
                hpIcons,
                dropFull,
                dropEmpty,
                scoreText);

            // 2. Main Menu Panel
            GameObject mainMenuPanel = CreateDimmedOverlay("MainMenuPanel", canvasObj.transform, panelSprite, out GameObject menuCard, new Vector2(760f, 580f), 0.56f);

            UnityEngine.UI.Text menuTitle = CreateText("TitleText", menuCard.transform, uiFont, "TIRTA BORNEO", 52, TextAnchor.MiddleCenter, new Color(0.25f, 0.94f, 1f, 1f), FontStyle.Bold);
            SetCenteredTopRect(menuTitle.rectTransform, -40f, 680f, 64f);
            AddDropShadow(menuTitle.gameObject, new Vector2(2f, -2f), 0.65f);

            UnityEngine.UI.Text menuSubtitle = CreateText("SubtitleText", menuCard.transform, uiFont, "Operasi Pemadaman Karhutla Kalimantan  •  2D Pseudo-3D Runner", 20, TextAnchor.MiddleCenter, new Color(1f, 0.78f, 0.45f, 1f));
            SetCenteredTopRect(menuSubtitle.rectTransform, -104f, 680f, 34f);

            UnityEngine.UI.Text menuHighScore = CreateText("HighScoreText", menuCard.transform, uiFont, "REKOR TERTINGGI: 0 PTS   |   JARAK TERJAUH: 0 m", 20, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            SetCenteredTopRect(menuHighScore.rectTransform, -148f, 680f, 34f);

            UnityEngine.UI.Text menuSensorStatus = CreateText("MenuSensorStatus", menuCard.transform, uiFont, "Status Sensor: KEYBOARD MODE", 20, TextAnchor.MiddleCenter, new Color(1f, 0.80f, 0.30f, 1f));
            SetCenteredTopRect(menuSensorStatus.rectTransform, -190f, 680f, 34f);

            UnityEngine.UI.Button startBtn = CreateButton("StartButton", menuCard.transform, panelSprite, uiFont, "MULAI BERLARI", new Color(0.06f, 0.58f, 0.74f, 1f), new Vector2(0f, 20f), new Vector2(360f, 68f));
            UnityEngine.UI.Button calibrateBtn = CreateButton("CalibrateButton", menuCard.transform, panelSprite, uiFont, "KALIBRASI SENSOR (0°)", new Color(0.24f, 0.36f, 0.46f, 1f), new Vector2(0f, -62f), new Vector2(360f, 54f));

            UnityEngine.UI.InputField portInput = CreateInputField("ComPortInput", menuCard.transform, panelSprite, uiFont, "COM17", new Vector2(-105f, -138f), new Vector2(170f, 48f));
            UnityEngine.UI.Button connectBtn = CreateButton("ConnectPortButton", menuCard.transform, panelSprite, uiFont, "HUBUNGKAN", new Color(0.18f, 0.48f, 0.28f, 1f), new Vector2(100f, -138f), new Vector2(210f, 48f), 20);

            UnityEngine.UI.Text calMsgText = CreateText("CalibrationMsg", menuCard.transform, uiFont, string.Empty, 18, TextAnchor.MiddleCenter, new Color(0.45f, 1f, 0.72f, 1f));
            SetCenteredBottomRect(calMsgText.rectTransform, 84f, 680f, 32f);

            UnityEngine.UI.Text controlsHint = CreateText(
                "ControlsHint",
                menuCard.transform,
                uiFont,
                "Kontrol: ADXL Roll (±22°) / Pitch (±20°)  •  Keyboard: [A/D] Jalur  [W/Space] Lompat  [S] Slide  [C] Kalibrasi  [Esc/P] Jeda",
                16,
                TextAnchor.MiddleCenter,
                new Color(0.82f, 0.85f, 0.90f, 1f));
            SetCenteredBottomRect(controlsHint.rectTransform, 26f, 700f, 44f);

            mainMenuController.ConfigureReferences(
                gameManager,
                scoreComboManager,
                adxlReader,
                tiltCalibrator,
                mainMenuPanel,
                startBtn,
                calibrateBtn,
                portInput,
                connectBtn,
                menuSensorStatus,
                menuHighScore,
                calMsgText);

            // 3. Game Over Overlay
            GameObject gameOverPanel = CreateDimmedOverlay("GameOverPanel", canvasObj.transform, panelSprite, out GameObject overCard, new Vector2(620f, 500f), 0.76f);

            UnityEngine.UI.Text overTitle = CreateText("GameOverTitle", overCard.transform, uiFont, "MISI SELESAI", 44, TextAnchor.MiddleCenter, new Color(1f, 0.42f, 0.24f, 1f), FontStyle.Bold);
            SetCenteredTopRect(overTitle.rectTransform, -36f, 540f, 54f);

            GameObject newRecordBadge = CreatePanelBox(
                "NewRecordBadge",
                overCard.transform,
                panelSprite,
                new Color(0.88f, 0.56f, 0.08f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -98f),
                new Vector2(220f, 36f));
            UnityEngine.UI.Text recordBadgeText = CreateText("BadgeText", newRecordBadge.transform, uiFont, "REKOR BARU!", 20, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            StretchFull(recordBadgeText.rectTransform, 4f, 2f);

            UnityEngine.UI.Text overDist = CreateStatRow("DistanceRow", overCard.transform, uiFont, "Total Jarak Tempuh", "0 m", -152f);
            UnityEngine.UI.Text overExtinguished = CreateStatRow("ExtinguishedRow", overCard.transform, uiFont, "Titik Api Dipadamkan", "0 Titik Api", -200f);
            UnityEngine.UI.Text overScore = CreateStatRow("FinalScoreRow", overCard.transform, uiFont, "Skor Akhir", "0", -248f);
            UnityEngine.UI.Text overHigh = CreateStatRow("HighScoreRow", overCard.transform, uiFont, "Rekor Tertinggi", "0", -296f);

            UnityEngine.UI.Button retryBtn = CreateButton("PlayAgainButton", overCard.transform, panelSprite, uiFont, "MAIN LAGI", new Color(0.06f, 0.58f, 0.74f, 1f), new Vector2(-132f, -166f), new Vector2(240f, 62f));
            UnityEngine.UI.Button overMenuBtn = CreateButton("MainMenuButton", overCard.transform, panelSprite, uiFont, "MENU UTAMA", new Color(0.32f, 0.28f, 0.34f, 1f), new Vector2(132f, -166f), new Vector2(240f, 62f));
            gameOverPanel.SetActive(false);

            gameOverOverlay.ConfigureReferences(
                gameManager,
                difficultyManager,
                scoreComboManager,
                gameOverPanel,
                overDist,
                overExtinguished,
                overScore,
                overHigh,
                newRecordBadge,
                retryBtn,
                overMenuBtn);

            SetObjectReference(hudController, "audioManager", audioManager);
            SetObjectReference(mainMenuController, "audioManager", audioManager);
            SetObjectReference(gameOverOverlay, "audioManager", audioManager);
        }

        private static UnityEngine.UI.Text CreateStatRow(string name, Transform parent, Font font, string label, string initialValue, float topY)
        {
            GameObject row = CreateUiObject(name, parent);
            RectTransform rect = row.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, topY);
            rect.sizeDelta = new Vector2(480f, 38f);

            UnityEngine.UI.Text lblText = CreateText("Label", row.transform, font, label, 22, TextAnchor.MiddleLeft, new Color(0.82f, 0.85f, 0.90f, 1f));
            StretchFull(lblText.rectTransform, 0f, 0f);

            UnityEngine.UI.Text valText = CreateText("Value", row.transform, font, initialValue, 24, TextAnchor.MiddleRight, Color.white, FontStyle.Bold);
            StretchFull(valText.rectTransform, 0f, 0f);
            return valText;
        }

        private static GameObject CreateStretchPanel(string name, Transform parent)
        {
            GameObject obj = CreateUiObject(name, parent);
            StretchFull(obj.GetComponent<RectTransform>(), 0f, 0f);
            return obj;
        }

        private static GameObject CreateDimmedOverlay(string name, Transform parent, Sprite panelSprite, out GameObject card, Vector2 cardSize, float dimAlpha = 0.72f)
        {
            GameObject overlay = CreateStretchPanel(name, parent);
            UnityEngine.UI.Image bg = overlay.AddComponent<UnityEngine.UI.Image>();
            bg.color = new Color(0.04f, 0.03f, 0.05f, dimAlpha);

            card = CreatePanelBox(
                $"{name}_Card",
                overlay.transform,
                panelSprite,
                new Color(0.11f, 0.12f, 0.16f, 0.96f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                cardSize);
            return overlay;
        }

        private static GameObject CreatePanelBox(
            string name,
            Transform parent,
            Sprite panelSprite,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 size)
        {
            GameObject obj = CreateUiObject(name, parent);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            UnityEngine.UI.Image img = obj.AddComponent<UnityEngine.UI.Image>();
            img.sprite = panelSprite;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = color;
            return obj;
        }

        private static UnityEngine.UI.Button CreateButton(
            string name,
            Transform parent,
            Sprite panelSprite,
            Font font,
            string label,
            Color bgColor,
            Vector2 anchoredPos,
            Vector2 size,
            int fontSize = 24)
        {
            GameObject obj = CreatePanelBox(
                name,
                parent,
                panelSprite,
                bgColor,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                anchoredPos,
                size);

            UnityEngine.UI.Button button = obj.AddComponent<UnityEngine.UI.Button>();
            UnityEngine.UI.Image img = obj.GetComponent<UnityEngine.UI.Image>();
            button.targetGraphic = img;

            UnityEngine.UI.Text text = CreateText("Label", obj.transform, font, label, fontSize, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            StretchFull(text.rectTransform, 8f, 4f);
            return button;
        }

        private static UnityEngine.UI.InputField CreateInputField(
            string name,
            Transform parent,
            Sprite panelSprite,
            Font font,
            string defaultText,
            Vector2 anchoredPos,
            Vector2 size)
        {
            GameObject obj = CreatePanelBox(
                name,
                parent,
                panelSprite,
                new Color(0.06f, 0.07f, 0.10f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                anchoredPos,
                size);

            UnityEngine.UI.Text placeholder = CreateText("Placeholder", obj.transform, font, "COM17", 20, TextAnchor.MiddleCenter, new Color(0.5f, 0.55f, 0.6f, 0.7f));
            StretchFull(placeholder.rectTransform, 10f, 4f);

            UnityEngine.UI.Text valueText = CreateText("Text", obj.transform, font, defaultText, 22, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            valueText.supportRichText = false;
            StretchFull(valueText.rectTransform, 10f, 4f);

            UnityEngine.UI.InputField inputField = obj.AddComponent<UnityEngine.UI.InputField>();
            inputField.textComponent = valueText;
            inputField.placeholder = placeholder;
            inputField.text = defaultText;
            return inputField;
        }

        private static UnityEngine.UI.Text CreateText(
            string name,
            Transform parent,
            Font font,
            string content,
            int fontSize,
            TextAnchor alignment,
            Color color,
            FontStyle style = FontStyle.Normal)
        {
            GameObject obj = CreateUiObject(name, parent);
            UnityEngine.UI.Text text = obj.AddComponent<UnityEngine.UI.Text>();
            text.font = font;
            text.text = content;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.fontStyle = style;
            text.raycastTarget = false;
            return text;
        }

        private static void AddDropShadow(GameObject target, Vector2 distance, float alpha)
        {
            UnityEngine.UI.Shadow shadow = target.AddComponent<UnityEngine.UI.Shadow>();
            shadow.effectDistance = distance;
            shadow.effectColor = new Color(0f, 0f, 0f, alpha);
        }

        private static GameObject CreateUiObject(string name, Transform parent)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            return obj;
        }

        private static void StretchFull(RectTransform rect, float padX, float padY)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padX, padY);
            rect.offsetMax = new Vector2(-padX, -padY);
        }

        private static void SetTopAnchoredRect(RectTransform rect, float marginX, float topY, float width, float height, bool rightSide)
        {
            float anchorX = rightSide ? 1f : 0f;
            rect.anchorMin = new Vector2(anchorX, 1f);
            rect.anchorMax = new Vector2(anchorX, 1f);
            rect.pivot = new Vector2(anchorX, 1f);
            rect.anchoredPosition = new Vector2(rightSide ? -marginX : marginX, topY);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void SetCenteredTopRect(RectTransform rect, float topY, float width, float height)
        {
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, topY);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void SetCenteredBottomRect(RectTransform rect, float bottomY, float width, float height)
        {
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, bottomY);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void SetObjectReference(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetVector3Property(UnityEngine.Object target, string propertyName, Vector3 value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop != null)
            {
                prop.vector3Value = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void DestroyIfExists(string objectName)
        {
            GameObject existing = GameObject.Find(objectName);
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing);
            }
        }

        // =====================================================================
        // 2x-Supersampled (SSAA) Anti-Aliased Vector Canvas & SDF Primitives
        // =====================================================================

        private sealed class SSCanvas
        {
            public readonly int OutWidth;
            public readonly int OutHeight;
            public readonly int Width;
            public readonly int Height;
            public readonly float[] R;
            public readonly float[] G;
            public readonly float[] B;
            public readonly float[] A;

            public SSCanvas(int outputWidth, int outputHeight, int scale = 2)
            {
                OutWidth = outputWidth;
                OutHeight = outputHeight;
                Width = outputWidth * scale;
                Height = outputHeight * scale;
                int len = Width * Height;
                R = new float[len];
                G = new float[len];
                B = new float[len];
                A = new float[len];
            }

            public void BlendPixel(int x, int y, Color src, float coverage)
            {
                if (x < 0 || x >= Width || y < 0 || y >= Height || coverage <= 0.001f)
                {
                    return;
                }

                float sa = Mathf.Clamp01(src.a * coverage);
                if (sa <= 0.001f)
                {
                    return;
                }

                int idx = y * Width + x;
                float da = A[idx];
                float outA = sa + da * (1f - sa);
                if (outA <= 0.0001f)
                {
                    return;
                }

                R[idx] = (src.r * sa + R[idx] * da * (1f - sa)) / outA;
                G[idx] = (src.g * sa + G[idx] * da * (1f - sa)) / outA;
                B[idx] = (src.b * sa + B[idx] * da * (1f - sa)) / outA;
                A[idx] = outA;
            }

            public void FillCircle(float cx, float cy, float radius, Color color, bool insideExistingAlpha = false)
            {
                float s = Width / (float)OutWidth;
                float scx = cx * s;
                float scy = cy * s;
                float sr = radius * s;

                int minX = Mathf.Max(0, Mathf.FloorToInt(scx - sr - 2f));
                int maxX = Mathf.Min(Width - 1, Mathf.CeilToInt(scx + sr + 2f));
                int minY = Mathf.Max(0, Mathf.FloorToInt(scy - sr - 2f));
                int maxY = Mathf.Min(Height - 1, Mathf.CeilToInt(scy + sr + 2f));

                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        float d = Mathf.Sqrt((x - scx) * (x - scx) + (y - scy) * (y - scy)) - sr;
                        float cov = Mathf.Clamp01(0.5f - d);
                        if (cov > 0f)
                        {
                            if (insideExistingAlpha)
                            {
                                cov *= A[y * Width + x];
                            }

                            BlendPixel(x, y, color, cov);
                        }
                    }
                }
            }

            public void FillEllipse(float cx, float cy, float rx, float ry, Color color, bool insideExistingAlpha = false)
            {
                float s = Width / (float)OutWidth;
                float scx = cx * s;
                float scy = cy * s;
                float srx = Mathf.Max(0.5f, rx * s);
                float sry = Mathf.Max(0.5f, ry * s);

                int minX = Mathf.Max(0, Mathf.FloorToInt(scx - srx - 2f));
                int maxX = Mathf.Min(Width - 1, Mathf.CeilToInt(scx + srx + 2f));
                int minY = Mathf.Max(0, Mathf.FloorToInt(scy - sry - 2f));
                int maxY = Mathf.Min(Height - 1, Mathf.CeilToInt(scy + sry + 2f));

                float minR = Mathf.Min(srx, sry);
                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        float nx = (x - scx) / srx;
                        float ny = (y - scy) / sry;
                        float dist = (Mathf.Sqrt(nx * nx + ny * ny) - 1f) * minR;
                        float cov = Mathf.Clamp01(0.5f - dist);
                        if (cov > 0f)
                        {
                            if (insideExistingAlpha)
                            {
                                cov *= A[y * Width + x];
                            }

                            BlendPixel(x, y, color, cov);
                        }
                    }
                }
            }

            public void FillRoundedRect(float cx, float cy, float w, float h, float radius, Color color, bool insideExistingAlpha = false)
            {
                float s = Width / (float)OutWidth;
                float scx = cx * s;
                float scy = cy * s;
                float halfW = w * 0.5f * s;
                float halfH = h * 0.5f * s;
                float sr = Mathf.Min(radius * s, Mathf.Min(halfW, halfH));

                int minX = Mathf.Max(0, Mathf.FloorToInt(scx - halfW - 2f));
                int maxX = Mathf.Min(Width - 1, Mathf.CeilToInt(scx + halfW + 2f));
                int minY = Mathf.Max(0, Mathf.FloorToInt(scy - halfH - 2f));
                int maxY = Mathf.Min(Height - 1, Mathf.CeilToInt(scy + halfH + 2f));

                float innerX = halfW - sr;
                float innerY = halfH - sr;

                for (int y = minY; y <= maxY; y++)
                {
                    float dy = Mathf.Abs(y - scy) - innerY;
                    for (int x = minX; x <= maxX; x++)
                    {
                        float dx = Mathf.Abs(x - scx) - innerX;
                        float outDist = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f));
                        float inDist = Mathf.Min(Mathf.Max(dx, dy), 0f);
                        float sdf = outDist + inDist - sr;

                        float cov = Mathf.Clamp01(0.5f - sdf);
                        if (cov > 0f)
                        {
                            if (insideExistingAlpha)
                            {
                                cov *= A[y * Width + x];
                            }

                            BlendPixel(x, y, color, cov);
                        }
                    }
                }
            }

            public void FillCapsule(Vector2 a, Vector2 b, float rA, float rB, Color color, bool insideExistingAlpha = false)
            {
                float s = Width / (float)OutWidth;
                Vector2 sa = a * s;
                Vector2 sb = b * s;
                float srA = rA * s;
                float srB = rB * s;
                float maxR = Mathf.Max(srA, srB);

                int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(sa.x, sb.x) - maxR - 2f));
                int maxX = Mathf.Min(Width - 1, Mathf.CeilToInt(Mathf.Max(sa.x, sb.x) + maxR + 2f));
                int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(sa.y, sb.y) - maxR - 2f));
                int maxY = Mathf.Min(Height - 1, Mathf.CeilToInt(Mathf.Max(sa.y, sb.y) + maxR + 2f));

                Vector2 ab = sb - sa;
                float abLenSq = Mathf.Max(0.0001f, Vector2.Dot(ab, ab));

                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        Vector2 p = new Vector2(x, y);
                        float t = Mathf.Clamp01(Vector2.Dot(p - sa, ab) / abLenSq);
                        Vector2 closest = sa + ab * t;
                        float r = Mathf.Lerp(srA, srB, t);
                        float sdf = Vector2.Distance(p, closest) - r;

                        float cov = Mathf.Clamp01(0.5f - sdf);
                        if (cov > 0f)
                        {
                            if (insideExistingAlpha)
                            {
                                cov *= A[y * Width + x];
                            }

                            BlendPixel(x, y, color, cov);
                        }
                    }
                }
            }

            public void FillQuadraticBezierStroke(Vector2 p0, Vector2 p1, Vector2 p2, float rStart, float rEnd, Color color, int steps = 24)
            {
                Vector2 prev = p0;
                for (int i = 1; i <= steps; i++)
                {
                    float t0 = (i - 1) / (float)steps;
                    float t1 = i / (float)steps;
                    Vector2 next = EvaluateQuad(p0, p1, p2, t1);
                    FillCapsule(prev, next, Mathf.Lerp(rStart, rEnd, t0), Mathf.Lerp(rStart, rEnd, t1), color);
                    prev = next;
                }
            }

            public void FillPolygon(Vector2[] pts, Color color, bool insideExistingAlpha = false)
            {
                if (pts == null || pts.Length < 3)
                {
                    return;
                }

                float s = Width / (float)OutWidth;
                Vector2[] spts = new Vector2[pts.Length];
                float minXf = float.MaxValue, maxXf = float.MinValue;
                float minYf = float.MaxValue, maxYf = float.MinValue;

                for (int i = 0; i < pts.Length; i++)
                {
                    spts[i] = pts[i] * s;
                    minXf = Mathf.Min(minXf, spts[i].x);
                    maxXf = Mathf.Max(maxXf, spts[i].x);
                    minYf = Mathf.Min(minYf, spts[i].y);
                    maxYf = Mathf.Max(maxYf, spts[i].y);
                }

                int minX = Mathf.Max(0, Mathf.FloorToInt(minXf - 2f));
                int maxX = Mathf.Min(Width - 1, Mathf.CeilToInt(maxXf + 2f));
                int minY = Mathf.Max(0, Mathf.FloorToInt(minYf - 2f));
                int maxY = Mathf.Min(Height - 1, Mathf.CeilToInt(maxYf + 2f));

                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        float sdf = PolygonSdf(new Vector2(x, y), spts);
                        float cov = Mathf.Clamp01(0.5f - sdf);
                        if (cov > 0f)
                        {
                            if (insideExistingAlpha)
                            {
                                cov *= A[y * Width + x];
                            }

                            BlendPixel(x, y, color, cov);
                        }
                    }
                }
            }

            public void AddInkOutline(Color outlineColor, float thicknessPx)
            {
                float s = Width / (float)OutWidth;
                float rad = thicknessPx * s;
                int rInt = Mathf.CeilToInt(rad + 1f);
                int len = Width * Height;

                float[] srcA = new float[len];
                float[] srcR = new float[len];
                float[] srcG = new float[len];
                float[] srcB = new float[len];
                Array.Copy(A, srcA, len);
                Array.Copy(R, srcR, len);
                Array.Copy(G, srcG, len);
                Array.Copy(B, srcB, len);

                for (int y = 0; y < Height; y++)
                {
                    for (int x = 0; x < Width; x++)
                    {
                        int idx = y * Width + x;
                        float fgA = srcA[idx];
                        if (fgA >= 0.99f)
                        {
                            continue;
                        }

                        float maxNeighborCoverage = 0f;
                        int yMin = Mathf.Max(0, y - rInt);
                        int yMax = Mathf.Min(Height - 1, y + rInt);
                        int xMin = Mathf.Max(0, x - rInt);
                        int xMax = Mathf.Min(Width - 1, x + rInt);

                        for (int ny = yMin; ny <= yMax; ny++)
                        {
                            float dy = ny - y;
                            for (int nx = xMin; nx <= xMax; nx++)
                            {
                                float na = srcA[ny * Width + nx];
                                if (na <= 0.1f)
                                {
                                    continue;
                                }

                                float dx = nx - x;
                                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                                if (dist <= rad + 0.6f)
                                {
                                    float c = na * Mathf.Clamp01(rad + 0.6f - dist);
                                    if (c > maxNeighborCoverage)
                                    {
                                        maxNeighborCoverage = c;
                                    }
                                }
                            }
                        }

                        if (maxNeighborCoverage <= 0.01f)
                        {
                            continue;
                        }

                        float bgA = outlineColor.a * maxNeighborCoverage;
                        float outA = fgA + bgA * (1f - fgA);
                        if (outA <= 0.0001f)
                        {
                            continue;
                        }

                        R[idx] = (srcR[idx] * fgA + outlineColor.r * bgA * (1f - fgA)) / outA;
                        G[idx] = (srcG[idx] * fgA + outlineColor.g * bgA * (1f - fgA)) / outA;
                        B[idx] = (srcB[idx] * fgA + outlineColor.b * bgA * (1f - fgA)) / outA;
                        A[idx] = outA;
                    }
                }
            }

            public Texture2D DownsampleToTexture2D()
            {
                int factor = Width / OutWidth;
                float invSamples = 1f / (factor * factor);
                Texture2D tex = new Texture2D(OutWidth, OutHeight, TextureFormat.RGBA32, false);
                Color[] pixels = new Color[OutWidth * OutHeight];

                for (int oy = 0; oy < OutHeight; oy++)
                {
                    int syBase = oy * factor;
                    for (int ox = 0; ox < OutWidth; ox++)
                    {
                        int sxBase = ox * factor;
                        float sumA = 0f, sumPr = 0f, sumPg = 0f, sumPb = 0f;

                        for (int dy = 0; dy < factor; dy++)
                        {
                            int row = (syBase + dy) * Width + sxBase;
                            for (int dx = 0; dx < factor; dx++)
                            {
                                int idx = row + dx;
                                float a = A[idx];
                                sumA += a;
                                sumPr += R[idx] * a;
                                sumPg += G[idx] * a;
                                sumPb += B[idx] * a;
                            }
                        }

                        float avgA = sumA * invSamples;
                        if (avgA > 0.001f)
                        {
                            pixels[oy * OutWidth + ox] = new Color(
                                Mathf.Clamp01(sumPr / sumA),
                                Mathf.Clamp01(sumPg / sumA),
                                Mathf.Clamp01(sumPb / sumA),
                                Mathf.Clamp01(avgA));
                        }
                    }
                }

                tex.SetPixels(pixels);
                tex.Apply();
                return tex;
            }

            private static Vector2 EvaluateQuad(Vector2 p0, Vector2 p1, Vector2 p2, float t)
            {
                float u = 1f - t;
                return u * u * p0 + 2f * u * t * p1 + t * t * p2;
            }

            private static float PolygonSdf(Vector2 p, Vector2[] v)
            {
                float d = Vector2.Dot(p - v[0], p - v[0]);
                float s = 1f;
                int n = v.Length;

                for (int i = 0, j = n - 1; i < n; j = i, i++)
                {
                    Vector2 e = v[j] - v[i];
                    Vector2 w = p - v[i];
                    float proj = Mathf.Clamp01(Vector2.Dot(w, e) / Mathf.Max(0.0001f, Vector2.Dot(e, e)));
                    Vector2 b = w - e * proj;
                    d = Mathf.Min(d, Vector2.Dot(b, b));

                    bool c0 = p.y >= v[i].y;
                    bool c1 = p.y < v[j].y;
                    bool c2 = e.x * w.y > e.y * w.x;
                    if ((c0 && c1 && c2) || (!c0 && !c1 && !c2))
                    {
                        s *= -1f;
                    }
                }

                return s * Mathf.Sqrt(d);
            }
        }

        // =====================================================================
        // Stylized Cel-Shaded Vector Artwork Generators
        // =====================================================================

        private enum RakaPose
        {
            Run,
            LeanLeft,
            LeanRight,
            Jump,
            Hurt
        }

        private static Texture2D DrawRaka(int frame, RakaPose pose)
        {
            SSCanvas c = new SSCanvas(256, 320, 2);

            Color suitBase = pose == RakaPose.Hurt ? new Color(0.95f, 0.25f, 0.20f) : new Color(0.84f, 0.22f, 0.14f);
            Color suitShadow = pose == RakaPose.Hurt ? new Color(0.60f, 0.10f, 0.12f) : new Color(0.58f, 0.12f, 0.09f);
            Color suitRim = new Color(0.98f, 0.44f, 0.22f);
            Color stripeYellow = new Color(1f, 0.87f, 0.24f);
            Color stripeGlow = new Color(1f, 0.96f, 0.72f);
            Color pantsBase = new Color(0.18f, 0.20f, 0.27f);
            Color pantsLight = new Color(0.27f, 0.30f, 0.39f);
            Color bootColor = new Color(0.11f, 0.11f, 0.15f);
            Color tankShell = new Color(0.08f, 0.25f, 0.39f);
            Color tankCyan = new Color(0.02f, 0.84f, 0.98f);
            Color tankHighlight = new Color(0.64f, 0.96f, 1f);
            Color helmetGold = new Color(0.97f, 0.72f, 0.12f);
            Color helmetRim = new Color(1f, 0.89f, 0.42f);
            Color helmetShade = new Color(0.76f, 0.48f, 0.06f);
            Color gloveDark = new Color(0.16f, 0.16f, 0.20f);

            float lean = pose == RakaPose.LeanLeft ? -16f : (pose == RakaPose.LeanRight ? 16f : 0f);
            float bobY = pose == RakaPose.Jump ? 22f : ((frame == 1 || frame == 3) ? 7f : 0f);
            float cx = 128f + lean * 0.4f;

            // Compute stride offsets across 4-frame run cycle
            float leftFootY = 20f;
            float rightFootY = 20f;
            float leftKneeX = cx - 22f;
            float rightKneeX = cx + 22f;
            float armSwing = 0f;

            if (pose == RakaPose.Jump)
            {
                leftFootY = 48f;
                rightFootY = 38f;
                armSwing = 12f;
            }
            else if (pose == RakaPose.Hurt)
            {
                leftFootY = 22f;
                rightFootY = 30f;
                armSwing = -14f;
            }
            else
            {
                switch (frame % 4)
                {
                    case 0:
                        leftFootY = 22f;
                        rightFootY = 42f;
                        armSwing = 8f;
                        break;
                    case 1:
                        leftFootY = 20f;
                        rightFootY = 26f;
                        armSwing = 0f;
                        break;
                    case 2:
                        leftFootY = 42f;
                        rightFootY = 22f;
                        armSwing = -8f;
                        break;
                    case 3:
                        leftFootY = 26f;
                        rightFootY = 20f;
                        armSwing = 0f;
                        break;
                }
            }

            // Left & Right Legs + Boots
            c.FillCapsule(new Vector2(cx - 22f, 114f + bobY), new Vector2(leftKneeX, leftFootY + 12f), 17f, 14f, pantsBase);
            c.FillCapsule(new Vector2(cx - 20f, 114f + bobY), new Vector2(leftKneeX + 3f, leftFootY + 18f), 8f, 6f, pantsLight);
            c.FillRoundedRect(leftKneeX - 2f, leftFootY, 34f, 22f, 9f, bootColor);

            c.FillCapsule(new Vector2(cx + 22f, 114f + bobY), new Vector2(rightKneeX, rightFootY + 12f), 17f, 14f, pantsBase);
            c.FillCapsule(new Vector2(cx + 24f, 114f + bobY), new Vector2(rightKneeX + 3f, rightFootY + 18f), 8f, 6f, pantsLight);
            c.FillRoundedRect(rightKneeX + 2f, rightFootY, 34f, 22f, 9f, bootColor);

            // Left arm swinging
            Vector2 lShoulder = new Vector2(cx - 42f + lean * 0.35f, 188f + bobY);
            Vector2 lHand = new Vector2(cx - 56f + lean * 0.45f, 134f + bobY + armSwing);
            c.FillCapsule(lShoulder, lHand, 15f, 12f, suitShadow);
            c.FillCircle(lHand.x, lHand.y, 12f, gloveDark);

            // Torso jacket (tapered athletic firefighter coat)
            Vector2[] jacketPoly =
            {
                new Vector2(cx - 46f + lean * 0.2f, 108f + bobY),
                new Vector2(cx + 46f + lean * 0.2f, 108f + bobY),
                new Vector2(cx + 50f + lean * 0.55f, 198f + bobY),
                new Vector2(cx + 26f + lean * 0.65f, 214f + bobY),
                new Vector2(cx - 26f + lean * 0.65f, 214f + bobY),
                new Vector2(cx - 50f + lean * 0.55f, 198f + bobY)
            };
            c.FillPolygon(jacketPoly, suitBase);
            c.FillRoundedRect(cx - 26f + lean * 0.3f, 158f + bobY, 44f, 98f, 16f, suitShadow, insideExistingAlpha: true);
            c.FillRoundedRect(cx + 30f + lean * 0.45f, 162f + bobY, 24f, 88f, 12f, suitRim, insideExistingAlpha: true);

            // Reflective hi-vis stripes across jacket
            c.FillRoundedRect(cx + lean * 0.25f, 126f + bobY, 94f, 13f, 4f, stripeYellow, insideExistingAlpha: true);
            c.FillRoundedRect(cx + lean * 0.45f, 180f + bobY, 94f, 12f, 4f, stripeYellow, insideExistingAlpha: true);
            c.FillRoundedRect(cx + 16f + lean * 0.3f, 127f + bobY, 34f, 6f, 3f, stripeGlow, insideExistingAlpha: true);

            // Right arm holding Tirta-X hydro gun + curved hose
            Vector2 rShoulder = new Vector2(cx + 44f + lean * 0.45f, 188f + bobY);
            Vector2 rHand = new Vector2(cx + 68f + lean * 0.55f, 146f + bobY - armSwing * 0.4f);
            c.FillQuadraticBezierStroke(
                new Vector2(cx + 14f + lean * 0.35f, 126f + bobY),
                new Vector2(cx + 64f + lean * 0.45f, 110f + bobY),
                rHand + new Vector2(12f, -4f),
                6.5f,
                5.5f,
                new Color(0.11f, 0.13f, 0.18f));
            c.FillCapsule(rShoulder, rHand, 15f, 12f, suitBase);
            c.FillCircle(rHand.x, rHand.y, 12f, gloveDark);

            // Hydro nozzle
            c.FillCapsule(rHand + new Vector2(2f, 2f), rHand + new Vector2(24f, 16f), 11f, 9f, new Color(0.20f, 0.25f, 0.32f));
            c.FillCircle(rHand.x + 26f, rHand.y + 18f, 9f, tankCyan);
            c.FillCircle(rHand.x + 26f, rHand.y + 18f, 4.5f, tankHighlight);

            // Tirta-X pressurized water tank on back
            float tx = cx + lean * 0.42f;
            float ty = 160f + bobY;
            c.FillRoundedRect(tx, ty + 38f, 26f, 12f, 5f, new Color(0.86f, 0.65f, 0.18f));
            c.FillRoundedRect(tx, ty, 58f, 76f, 18f, tankShell);
            c.FillRoundedRect(tx, ty - 2f, 42f, 58f, 12f, tankCyan);
            c.FillRoundedRect(tx + 8f, ty + 4f, 14f, 42f, 6f, tankHighlight);
            c.FillRoundedRect(tx, ty + 14f, 62f, 8f, 3f, new Color(0.14f, 0.16f, 0.22f));
            c.FillRoundedRect(tx, ty - 16f, 62f, 8f, 3f, new Color(0.14f, 0.16f, 0.22f));

            // Helmet & protective neck flap
            float hx = cx + lean * 0.68f;
            float hy = 248f + bobY;
            c.FillRoundedRect(hx, hy - 22f, 52f, 22f, 8f, new Color(0.85f, 0.48f, 0.08f));
            c.FillEllipse(hx, hy + 4f, 34f, 30f, helmetGold);
            c.FillEllipse(hx - 10f, hy + 2f, 20f, 24f, helmetShade, insideExistingAlpha: true);
            c.FillEllipse(hx + 8f, hy + 14f, 18f, 14f, helmetRim, insideExistingAlpha: true);
            c.FillRoundedRect(hx, hy + 22f, 12f, 26f, 5f, helmetRim);
            c.FillEllipse(hx, hy - 14f, 40f, 9f, helmetShade);

            c.AddInkOutline(InkColor, 2.5f);
            return c.DownsampleToTexture2D();
        }

        private static Texture2D DrawRakaSlide(int frame)
        {
            // 3/4 back-view tactical knee-slide (matches Raka's run perspective with zero squashing)
            SSCanvas c = new SSCanvas(256, 256, 2);

            Color suitBase = new Color(0.84f, 0.22f, 0.14f);
            Color suitShadow = new Color(0.58f, 0.12f, 0.09f);
            Color suitRim = new Color(0.98f, 0.44f, 0.22f);
            Color stripeYellow = new Color(1f, 0.87f, 0.24f);
            Color pantsBase = new Color(0.18f, 0.20f, 0.27f);
            Color pantsShadow = new Color(0.12f, 0.14f, 0.20f);
            Color bootColor = new Color(0.10f, 0.10f, 0.14f);
            Color tankShell = new Color(0.08f, 0.25f, 0.39f);
            Color tankCyan = new Color(0.02f, 0.84f, 0.98f);
            Color tankHighlight = new Color(0.64f, 0.96f, 1f);
            Color helmetGold = new Color(0.97f, 0.72f, 0.12f);
            Color helmetRim = new Color(1f, 0.89f, 0.42f);
            Color helmetShade = new Color(0.76f, 0.48f, 0.06f);
            Color gloveDark = new Color(0.16f, 0.16f, 0.20f);

            float sway = frame == 0 ? -3f : 3f;

            // Left leg dropped into low knee-slide stance
            c.FillCapsule(new Vector2(106f, 56f), new Vector2(80f + sway, 26f), 17f, 15f, pantsShadow);
            c.FillRoundedRect(74f + sway, 20f, 34f, 20f, 9f, bootColor);

            // Right leg braced forward-low
            c.FillCapsule(new Vector2(142f, 58f), new Vector2(166f + sway, 30f), 17f, 15f, pantsBase);
            c.FillRoundedRect(170f + sway, 24f, 34f, 20f, 9f, bootColor);

            // Left arm tucked out for balance
            c.FillCapsule(new Vector2(88f, 122f), new Vector2(58f, 84f - sway), 14f, 11f, suitShadow);
            c.FillCircle(56f, 82f - sway, 11f, gloveDark);

            // Crouched torso jacket (3/4 back view, compact vertical profile)
            Vector2[] jacketPoly =
            {
                new Vector2(82f, 52f),
                new Vector2(174f, 52f),
                new Vector2(178f, 130f),
                new Vector2(154f, 146f),
                new Vector2(102f, 146f),
                new Vector2(78f, 130f)
            };
            c.FillPolygon(jacketPoly, suitBase);
            c.FillRoundedRect(102f, 98f, 44f, 82f, 16f, suitShadow, insideExistingAlpha: true);
            c.FillRoundedRect(156f, 100f, 24f, 74f, 10f, suitRim, insideExistingAlpha: true);

            // Reflective safety bands on crouched jacket
            c.FillRoundedRect(128f, 68f, 92f, 11f, 4f, stripeYellow, insideExistingAlpha: true);
            c.FillRoundedRect(128f, 118f, 90f, 10f, 4f, stripeYellow, insideExistingAlpha: true);

            // Right arm low + curved hose to nozzle
            Vector2 rHand = new Vector2(194f, 76f);
            c.FillQuadraticBezierStroke(
                new Vector2(142f, 76f),
                new Vector2(180f, 54f),
                rHand + new Vector2(10f, -2f),
                6f,
                5f,
                new Color(0.11f, 0.13f, 0.18f));
            c.FillCapsule(new Vector2(168f, 116f), rHand, 14f, 11f, suitBase);
            c.FillCircle(rHand.x, rHand.y, 11f, gloveDark);

            // Nozzle pointing forward-right low to ground
            c.FillCapsule(rHand + new Vector2(2f, 0f), rHand + new Vector2(24f, 8f), 10f, 8f, new Color(0.20f, 0.25f, 0.32f));
            c.FillCircle(rHand.x + 26f, rHand.y + 9f, 8.5f, tankCyan);
            c.FillCircle(rHand.x + 26f, rHand.y + 9f, 4f, tankHighlight);

            // Tirta-X pressurized tank tilted slightly forward on crouched back
            c.FillRoundedRect(128f, 106f, 56f, 66f, 17f, tankShell);
            c.FillRoundedRect(128f, 104f, 40f, 50f, 11f, tankCyan);
            c.FillRoundedRect(136f, 110f, 13f, 36f, 5f, tankHighlight);
            c.FillRoundedRect(128f, 118f, 60f, 7f, 3f, new Color(0.14f, 0.16f, 0.22f));
            c.FillRoundedRect(128f, 92f, 60f, 7f, 3f, new Color(0.14f, 0.16f, 0.22f));

            // Helmet tucked low over shoulders (~65% standing height, zero stretch/squash)
            float hy = 166f + (frame == 1 ? -2f : 0f);
            c.FillRoundedRect(128f, hy - 20f, 50f, 20f, 7f, new Color(0.85f, 0.48f, 0.08f));
            c.FillEllipse(128f, hy + 4f, 34f, 29f, helmetGold);
            c.FillEllipse(118f, hy + 2f, 20f, 23f, helmetShade, insideExistingAlpha: true);
            c.FillEllipse(136f, hy + 13f, 18f, 13f, helmetRim, insideExistingAlpha: true);
            c.FillRoundedRect(128f, hy + 20f, 11f, 24f, 5f, helmetRim);
            c.FillEllipse(128f, hy - 13f, 39f, 8f, helmetShade);

            c.AddInkOutline(InkColor, 2.5f);
            return c.DownsampleToTexture2D();
        }

        private static Texture2D DrawShadow()
        {
            SSCanvas c = new SSCanvas(160, 80, 2);
            c.FillEllipse(80f, 40f, 64f, 24f, new Color(0.05f, 0.03f, 0.04f, 0.72f));
            c.FillEllipse(80f, 40f, 42f, 14f, new Color(0.02f, 0.01f, 0.02f, 0.55f));
            return c.DownsampleToTexture2D();
        }

        private static Texture2D DrawTrunk(bool steamed)
        {
            SSCanvas c = new SSCanvas(256, 384, 2);

            Color barkBase = steamed ? new Color(0.20f, 0.19f, 0.22f) : new Color(0.32f, 0.18f, 0.11f);
            Color barkDark = steamed ? new Color(0.13f, 0.12f, 0.15f) : new Color(0.20f, 0.11f, 0.07f);
            Color barkRim = steamed ? new Color(0.34f, 0.36f, 0.42f) : new Color(0.62f, 0.34f, 0.16f);

            // Tapered ulin trunk with flared buttress roots
            Vector2[] trunkPoly =
            {
                new Vector2(46f, 10f),
                new Vector2(210f, 10f),
                new Vector2(180f, 52f),
                new Vector2(174f, 336f),
                new Vector2(82f, 336f),
                new Vector2(76f, 52f)
            };
            c.FillPolygon(trunkPoly, barkBase);

            // Cel-shading: left shadow + right warm fire-rim light
            c.FillRoundedRect(96f, 174f, 54f, 310f, 16f, barkDark, insideExistingAlpha: true);
            c.FillRoundedRect(164f, 182f, 24f, 290f, 10f, barkRim, insideExistingAlpha: true);

            // Vertical bark ridges
            c.FillCapsule(new Vector2(106f, 24f), new Vector2(102f, 312f), 6f, 4f, barkDark);
            c.FillCapsule(new Vector2(138f, 30f), new Vector2(136f, 322f), 5f, 4f, barkDark);
            c.FillCapsule(new Vector2(158f, 44f), new Vector2(160f, 300f), 4f, 3f, barkRim);

            // Broken top crown rim
            c.FillEllipse(128f, 332f, 48f, 16f, steamed ? new Color(0.15f, 0.15f, 0.18f) : new Color(0.26f, 0.13f, 0.08f));

            if (steamed)
            {
                // Curling damp steam wisps rising above extinguished trunk
                c.FillCircle(104f, 344f, 24f, new Color(0.88f, 0.95f, 1f, 0.72f));
                c.FillCircle(140f, 356f, 26f, new Color(0.92f, 0.97f, 1f, 0.68f));
                c.FillCircle(122f, 370f, 18f, new Color(1f, 1f, 1f, 0.60f));
            }
            else
            {
                // Glowing ember fissures along bark
                c.FillCapsule(new Vector2(124f, 232f), new Vector2(132f, 276f), 4f, 3f, new Color(1f, 0.45f, 0.10f));
                c.FillCapsule(new Vector2(146f, 162f), new Vector2(150f, 198f), 3.5f, 2.5f, new Color(1f, 0.62f, 0.14f));
            }

            c.AddInkOutline(InkColor, 2.5f);
            return c.DownsampleToTexture2D();
        }

        private static Texture2D DrawFlameCrown()
        {
            SSCanvas c = new SSCanvas(288, 256, 2);

            Color outerRed = new Color(0.92f, 0.20f, 0.06f, 0.95f);
            Color midOrange = new Color(1f, 0.50f, 0.08f, 0.98f);
            Color coreYellow = new Color(1f, 0.90f, 0.26f, 1f);
            Color tipWhite = new Color(1f, 0.98f, 0.78f, 1f);

            // Sweeping cel-shaded multi-tongue flame silhouettes
            c.FillEllipse(144f, 76f, 94f, 64f, outerRed);
            c.FillPolygon(new[]
            {
                new Vector2(62f, 66f),
                new Vector2(46f, 168f),
                new Vector2(104f, 124f)
            }, outerRed);
            c.FillPolygon(new[]
            {
                new Vector2(100f, 74f),
                new Vector2(142f, 236f),
                new Vector2(188f, 74f)
            }, outerRed);
            c.FillPolygon(new[]
            {
                new Vector2(182f, 124f),
                new Vector2(242f, 174f),
                new Vector2(226f, 66f)
            }, outerRed);

            c.FillEllipse(144f, 70f, 68f, 48f, midOrange);
            c.FillPolygon(new[]
            {
                new Vector2(110f, 68f),
                new Vector2(144f, 196f),
                new Vector2(178f, 68f)
            }, midOrange);
            c.FillCapsule(new Vector2(88f, 76f), new Vector2(72f, 134f), 18f, 4f, midOrange);
            c.FillCapsule(new Vector2(200f, 76f), new Vector2(216f, 138f), 18f, 4f, midOrange);

            c.FillEllipse(144f, 62f, 42f, 32f, coreYellow);
            c.FillCapsule(new Vector2(144f, 64f), new Vector2(144f, 138f), 20f, 5f, coreYellow);
            c.FillEllipse(144f, 54f, 20f, 16f, tipWhite);

            // Floating ember sparks
            c.FillCircle(82f, 198f, 6f, coreYellow);
            c.FillCircle(206f, 204f, 5f, midOrange);
            c.FillCircle(156f, 242f, 5f, coreYellow);

            return c.DownsampleToTexture2D();
        }

        private static Texture2D DrawBurningBush()
        {
            SSCanvas c = new SSCanvas(288, 224, 2);

            Color bushShadow = new Color(0.14f, 0.21f, 0.09f);
            Color bushMid = new Color(0.23f, 0.34f, 0.13f);
            Color bushLight = new Color(0.36f, 0.48f, 0.16f);
            Color emberGlow = new Color(0.92f, 0.38f, 0.08f);

            // Jagged tropical fern/shrub fronds (layered organic triangles + lobes)
            c.FillPolygon(new[] { new Vector2(24f, 22f), new Vector2(12f, 98f), new Vector2(84f, 64f) }, bushShadow);
            c.FillPolygon(new[] { new Vector2(264f, 22f), new Vector2(276f, 98f), new Vector2(204f, 64f) }, bushShadow);
            c.FillPolygon(new[] { new Vector2(56f, 44f), new Vector2(46f, 152f), new Vector2(122f, 102f) }, bushMid);
            c.FillPolygon(new[] { new Vector2(232f, 44f), new Vector2(242f, 152f), new Vector2(166f, 102f) }, bushMid);
            c.FillPolygon(new[] { new Vector2(96f, 52f), new Vector2(144f, 178f), new Vector2(192f, 52f) }, bushMid);

            c.FillEllipse(92f, 56f, 64f, 40f, bushShadow);
            c.FillEllipse(196f, 56f, 64f, 40f, bushShadow);
            c.FillEllipse(144f, 72f, 82f, 54f, bushMid);
            c.FillEllipse(144f, 86f, 52f, 34f, bushLight);
            c.FillEllipse(166f, 96f, 28f, 18f, emberGlow, insideExistingAlpha: true);

            c.AddInkOutline(InkColor, 2.5f);
            return c.DownsampleToTexture2D();
        }

        private static Texture2D DrawLowLog()
        {
            SSCanvas c = new SSCanvas(320, 144, 2);

            Color barkBase = new Color(0.38f, 0.22f, 0.12f);
            Color barkDark = new Color(0.23f, 0.13f, 0.08f);
            Color barkLight = new Color(0.55f, 0.34f, 0.18f);
            Color cutWood = new Color(0.76f, 0.54f, 0.30f);
            Color cutRing = new Color(0.54f, 0.35f, 0.17f);

            // Horizontal fallen timber body
            c.FillCapsule(new Vector2(42f, 48f), new Vector2(274f, 48f), 34f, 34f, barkBase);
            c.FillCapsule(new Vector2(42f, 34f), new Vector2(272f, 34f), 20f, 20f, barkDark, insideExistingAlpha: true);
            c.FillCapsule(new Vector2(46f, 64f), new Vector2(268f, 64f), 14f, 14f, barkLight, insideExistingAlpha: true);

            // Bark texture grooves
            c.FillCapsule(new Vector2(68f, 50f), new Vector2(142f, 56f), 4f, 3f, barkDark);
            c.FillCapsule(new Vector2(158f, 42f), new Vector2(236f, 46f), 4f, 3f, barkDark);

            // Visible cut wood-ring cross-section on right end
            c.FillEllipse(276f, 48f, 20f, 34f, cutWood);
            c.FillEllipse(276f, 48f, 12f, 22f, cutRing);
            c.FillEllipse(276f, 48f, 5f, 9f, cutWood);

            c.AddInkOutline(InkColor, 2.5f);
            return c.DownsampleToTexture2D();
        }

        private static Texture2D DrawLowLogEmbers()
        {
            SSCanvas c = new SSCanvas(320, 144, 2);
            Color outer = new Color(0.96f, 0.32f, 0.06f, 0.95f);
            Color mid = new Color(1f, 0.62f, 0.12f, 0.98f);
            Color core = new Color(1f, 0.92f, 0.35f, 1f);

            float[] xs = { 76f, 124f, 174f, 226f };
            for (int i = 0; i < xs.Length; i++)
            {
                float x = xs[i];
                c.FillCapsule(new Vector2(x, 74f), new Vector2(x + (i % 2 == 0 ? -4f : 4f), 112f), 18f, 4f, outer);
                c.FillCapsule(new Vector2(x, 72f), new Vector2(x, 98f), 11f, 3f, mid);
                c.FillCircle(x, 76f, 6f, core);
            }

            return c.DownsampleToTexture2D();
        }

        private static Texture2D DrawHighBranch()
        {
            SSCanvas c = new SSCanvas(384, 320, 2);

            Color woodBase = new Color(0.32f, 0.18f, 0.11f);
            Color woodDark = new Color(0.20f, 0.11f, 0.07f);
            Color woodRim = new Color(0.56f, 0.32f, 0.16f);
            Color smokeDark = new Color(0.16f, 0.13f, 0.19f, 0.94f);
            Color smokeMid = new Color(0.25f, 0.20f, 0.28f, 0.92f);
            Color flameOuter = new Color(0.95f, 0.28f, 0.06f, 0.96f);
            Color flameCore = new Color(1f, 0.78f, 0.18f, 0.98f);

            // Side vertical timber posts leaving center archway (y = 0..176) wide open for sliding
            c.FillCapsule(new Vector2(24f, 12f), new Vector2(28f, 212f), 14f, 12f, woodDark);
            c.FillCapsule(new Vector2(360f, 12f), new Vector2(356f, 212f), 14f, 12f, woodDark);

            // Gnarled overhead horizontal branch beam
            c.FillQuadraticBezierStroke(
                new Vector2(18f, 198f),
                new Vector2(192f, 224f),
                new Vector2(366f, 194f),
                22f,
                22f,
                woodBase);
            c.FillQuadraticBezierStroke(
                new Vector2(24f, 188f),
                new Vector2(192f, 212f),
                new Vector2(360f, 184f),
                10f,
                10f,
                woodDark);
            c.FillQuadraticBezierStroke(
                new Vector2(36f, 208f),
                new Vector2(192f, 234f),
                new Vector2(348f, 204f),
                8f,
                8f,
                woodRim);

            // Billowing smoke clouds & flames sitting on top of the beam
            c.FillCircle(84f, 246f, 44f, smokeDark);
            c.FillCircle(152f, 260f, 50f, smokeDark);
            c.FillCircle(232f, 262f, 52f, smokeDark);
            c.FillCircle(300f, 244f, 44f, smokeDark);

            c.FillCircle(104f, 250f, 30f, smokeMid);
            c.FillCircle(192f, 268f, 36f, smokeMid);
            c.FillCircle(276f, 248f, 30f, smokeMid);

            c.FillCapsule(new Vector2(110f, 214f), new Vector2(102f, 272f), 20f, 5f, flameOuter);
            c.FillCapsule(new Vector2(272f, 214f), new Vector2(282f, 274f), 20f, 5f, flameOuter);
            c.FillCircle(110f, 222f, 11f, flameCore);
            c.FillCircle(272f, 222f, 11f, flameCore);

            c.AddInkOutline(InkColor, 2.5f);
            return c.DownsampleToTexture2D();
        }

        private static Texture2D DrawWaterPickup()
        {
            SSCanvas c = new SSCanvas(160, 160, 2);

            // Soft cyan aura
            c.FillCircle(80f, 80f, 68f, new Color(0f, 0.78f, 1f, 0.22f));
            c.FillCircle(80f, 80f, 54f, new Color(0f, 0.85f, 1f, 0.35f));

            // Glossy hydro orb with cel-shaded shadow & specular shine
            c.FillCircle(80f, 80f, 42f, new Color(0.02f, 0.78f, 0.98f, 1f));
            c.FillCircle(90f, 70f, 34f, new Color(0.01f, 0.50f, 0.82f, 0.85f), insideExistingAlpha: true);
            c.FillCircle(74f, 88f, 28f, new Color(0.28f, 0.93f, 1f, 0.90f), insideExistingAlpha: true);
            c.FillEllipse(62f, 98f, 12f, 8f, new Color(0.92f, 1f, 1f, 0.96f));
            c.FillCircle(54f, 84f, 4.5f, new Color(1f, 1f, 1f, 0.90f));

            c.AddInkOutline(new Color(0.04f, 0.16f, 0.28f, 1f), 2.2f);
            return c.DownsampleToTexture2D();
        }

        private static Texture2D DrawWaterProjectile()
        {
            SSCanvas c = new SSCanvas(64, 112, 2);

            // High-pressure hydro bolt teardrop
            c.FillCapsule(new Vector2(32f, 24f), new Vector2(32f, 88f), 11f, 18f, new Color(0f, 0.85f, 1f, 0.94f));
            c.FillCapsule(new Vector2(32f, 34f), new Vector2(32f, 92f), 6f, 11f, new Color(0.75f, 0.98f, 1f, 0.98f));
            c.FillEllipse(32f, 82f, 5f, 10f, Color.white);

            // Trailing droplets
            c.FillCircle(26f, 14f, 4f, new Color(0.45f, 0.95f, 1f, 0.85f));
            c.FillCircle(39f, 10f, 3.5f, new Color(0.45f, 0.95f, 1f, 0.80f));

            return c.DownsampleToTexture2D();
        }

        private static Texture2D DrawSteamPuff()
        {
            SSCanvas c = new SSCanvas(128, 128, 2);
            Color cloudShadow = new Color(0.76f, 0.90f, 0.98f, 0.85f);
            Color cloudMain = new Color(0.95f, 0.99f, 1f, 0.92f);

            c.FillCircle(46f, 54f, 30f, cloudShadow);
            c.FillCircle(82f, 54f, 30f, cloudShadow);
            c.FillCircle(64f, 76f, 34f, cloudMain);
            c.FillCircle(48f, 60f, 24f, cloudMain);
            c.FillCircle(80f, 60f, 24f, cloudMain);
            return c.DownsampleToTexture2D();
        }

        private static Texture2D DrawSideTree()
        {
            SSCanvas c = new SSCanvas(288, 448, 2);

            Color trunkBase = new Color(0.17f, 0.10f, 0.08f);
            Color trunkRim = new Color(0.36f, 0.19f, 0.11f);
            Color foliageDark = new Color(0.08f, 0.17f, 0.10f);
            Color foliageMid = new Color(0.13f, 0.27f, 0.14f);
            Color foliageHighlight = new Color(0.22f, 0.40f, 0.18f);

            // Rooted Kalimantan Meranti trunk
            Vector2[] trunk =
            {
                new Vector2(104f, 8f),
                new Vector2(184f, 8f),
                new Vector2(166f, 44f),
                new Vector2(164f, 248f),
                new Vector2(124f, 248f),
                new Vector2(122f, 44f)
            };
            c.FillPolygon(trunk, trunkBase);
            c.FillCapsule(new Vector2(158f, 26f), new Vector2(160f, 232f), 7f, 5f, trunkRim, insideExistingAlpha: true);

            // Multi-tiered canopy clusters (3-tone cel shading)
            c.FillEllipse(144f, 252f, 108f, 74f, foliageDark);
            c.FillEllipse(92f, 244f, 58f, 52f, foliageDark);
            c.FillEllipse(196f, 244f, 58f, 52f, foliageDark);

            c.FillEllipse(144f, 314f, 92f, 68f, foliageMid);
            c.FillEllipse(144f, 368f, 64f, 52f, foliageMid);

            // Soft upper-inner foliage highlight (clean cel-shaded leaf volume)
            c.FillEllipse(174f, 326f, 44f, 48f, foliageHighlight, insideExistingAlpha: true);
            c.FillEllipse(164f, 376f, 32f, 34f, foliageHighlight, insideExistingAlpha: true);

            c.AddInkOutline(InkColor, 2.5f);
            return c.DownsampleToTexture2D();
        }

        private static Texture2D DrawHorizonSky()
        {
            const int w = 1280;
            const int h = 320;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[w * h];

            Color skyTop = new Color(0.11f, 0.06f, 0.14f, 1f);
            Color skyMid = new Color(0.42f, 0.14f, 0.18f, 1f);
            Color skyLow = new Color(0.85f, 0.33f, 0.13f, 1f);
            Color skyGlow = new Color(1.00f, 0.56f, 0.19f, 1f);

            Color ridgeFar = new Color(0.36f, 0.12f, 0.14f, 1f);
            Color ridgeMid = new Color(0.24f, 0.09f, 0.11f, 1f);
            Color ridgeNear = new Color(0.12f, 0.06f, 0.08f, 1f);

            for (int y = 0; y < h; y++)
            {
                float ty = y / (float)(h - 1);
                Color baseSky = ty < 0.35f
                    ? Color.Lerp(skyLow, skyMid, ty / 0.35f)
                    : Color.Lerp(skyMid, skyTop, (ty - 0.35f) / 0.65f);

                for (int x = 0; x < w; x++)
                {
                    float nx = (x / (float)(w - 1)) - 0.5f;
                    float glowDist = Mathf.Sqrt(nx * nx * 2.6f + (ty - 0.08f) * (ty - 0.08f) * 3.8f);
                    float glowFactor = Mathf.Clamp01(1f - glowDist) * 0.72f;
                    Color c = Color.Lerp(baseSky, skyGlow, glowFactor);

                    // Layered rainforest ridges with smooth anti-aliased silhouettes
                    float hFar = 74f + Mathf.Sin(x * 0.008f) * 26f + Mathf.Cos(x * 0.023f) * 14f + Mathf.Abs(Mathf.Sin(x * 0.065f)) * 10f;
                    float hMid = 52f + Mathf.Cos(x * 0.011f + 1.2f) * 20f + Mathf.Abs(Mathf.Sin(x * 0.048f)) * 14f;
                    float hNear = 28f + Mathf.Sin(x * 0.014f + 2.4f) * 12f + Mathf.Abs(Mathf.Cos(x * 0.072f)) * 12f;

                    c = Color.Lerp(c, ridgeFar, Mathf.Clamp01(0.5f + hFar - y));
                    c = Color.Lerp(c, ridgeMid, Mathf.Clamp01(0.5f + hMid - y));
                    c = Color.Lerp(c, ridgeNear, Mathf.Clamp01(0.5f + hNear - y));

                    pixels[y * w + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawTrackGround()
        {
            const int w = 1280;
            const int h = 512;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[w * h];

            Color forestDeep = new Color(0.08f, 0.05f, 0.06f, 1f);
            Color forestVerge = new Color(0.14f, 0.09f, 0.08f, 1f);
            Color shoulderWarm = new Color(0.46f, 0.25f, 0.14f, 1f);
            Color peatBase = new Color(0.24f, 0.14f, 0.10f, 1f);
            Color rutColor = new Color(0.31f, 0.19f, 0.13f, 1f);
            Color laneSeam = new Color(0.19f, 0.11f, 0.08f, 1f);

            const float halfTopNorm = 0.0326f;
            const float halfBottomNorm = 0.311f;

            for (int y = 0; y < h; y++)
            {
                float ty = y / (float)(h - 1);
                float halfWidth = Mathf.Lerp(halfBottomNorm, halfTopNorm, ty);
                float depthShade = Mathf.Lerp(1.0f, 0.68f, ty);

                for (int x = 0; x < w; x++)
                {
                    float nx = Mathf.Abs((x / (float)(w - 1)) - 0.5f);

                    // Crisp perspective track border with subtle organic variation
                    float edgeRipple = (Mathf.Sin(y * 0.18f) + Mathf.Cos(y * 0.43f)) * 0.00055f;
                    float distFromEdge = (nx - (halfWidth + edgeRipple)) * w;

                    Color roadColor = peatBase;

                    // 3-lane subtle worn ruts (center lane & outer lanes)
                    float laneNorm = nx / Mathf.Max(0.001f, halfWidth);
                    float centerRut = Mathf.Exp(-Mathf.Pow(laneNorm / 0.16f, 2f));
                    float sideRut = Mathf.Exp(-Mathf.Pow((laneNorm - 0.67f) / 0.15f, 2f));
                    float seam = Mathf.Exp(-Mathf.Pow((laneNorm - 0.333f) / 0.035f, 2f));

                    roadColor = Color.Lerp(roadColor, rutColor, Mathf.Max(centerRut, sideRut) * 0.85f);
                    roadColor = Color.Lerp(roadColor, laneSeam, seam * 0.55f);

                    // Warm amber border shoulder
                    float borderGlow = Mathf.Clamp01(1f - Mathf.Abs(distFromEdge + 3f) / 7f);
                    roadColor = Color.Lerp(roadColor, shoulderWarm, borderGlow * 0.75f);

                    // Smooth outer forest fade
                    float vergeMask = Mathf.Clamp01(1f - Mathf.Max(0f, nx - halfWidth) / 0.12f);
                    Color outerColor = Color.Lerp(forestDeep, forestVerge, vergeMask);

                    float roadMask = Mathf.Clamp01(0.5f - distFromEdge * 0.45f);
                    Color finalColor = Color.Lerp(outerColor, roadColor, roadMask);

                    finalColor.r = Mathf.Clamp01(finalColor.r * depthShade);
                    finalColor.g = Mathf.Clamp01(finalColor.g * depthShade);
                    finalColor.b = Mathf.Clamp01(finalColor.b * depthShade);
                    finalColor.a = 1f;

                    pixels[y * w + x] = finalColor;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawLaneDash()
        {
            SSCanvas c = new SSCanvas(64, 64, 2);
            c.FillPolygon(new[]
            {
                new Vector2(18f, 8f),
                new Vector2(46f, 8f),
                new Vector2(40f, 54f),
                new Vector2(24f, 54f)
            }, new Color(0.95f, 0.84f, 0.58f, 0.90f));
            return c.DownsampleToTexture2D();
        }

        private static Texture2D DrawSolidPixel(Color c)
        {
            Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[256];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = c;
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawHpDrop(bool filled)
        {
            SSCanvas c = new SSCanvas(128, 128, 2);

            Color fillColor = filled ? new Color(0.04f, 0.84f, 1f, 1f) : new Color(0.16f, 0.18f, 0.24f, 0.82f);
            Color shadeColor = filled ? new Color(0.02f, 0.52f, 0.82f, 1f) : new Color(0.10f, 0.11f, 0.16f, 0.82f);

            // Smooth teardrop shape: bottom sphere + tapered top tip
            c.FillCircle(64f, 48f, 34f, fillColor);
            c.FillCapsule(new Vector2(64f, 54f), new Vector2(64f, 108f), 32f, 3f, fillColor);

            c.FillCircle(74f, 40f, 26f, shadeColor, insideExistingAlpha: true);

            if (filled)
            {
                c.FillEllipse(52f, 54f, 9f, 13f, new Color(0.85f, 0.98f, 1f, 0.95f));
                c.FillCircle(49f, 40f, 3.5f, Color.white);
            }

            c.AddInkOutline(filled ? new Color(0.05f, 0.15f, 0.24f, 1f) : new Color(0.45f, 0.50f, 0.58f, 0.9f), 2.4f);
            return c.DownsampleToTexture2D();
        }

        private static Texture2D DrawUiPanel()
        {
            SSCanvas c = new SSCanvas(96, 96, 2);
            c.FillRoundedRect(48f, 48f, 92f, 92f, 14f, Color.white);
            c.AddInkOutline(new Color(1f, 1f, 1f, 0.35f), 1.5f);
            return c.DownsampleToTexture2D();
        }

        // =====================================================================
        // Procedural 16-bit 44.1kHz WAV SFX & Ambience Synthesizers
        // =====================================================================

        private static List<string> GenerateAllAudioAssets()
        {
            List<string> paths = new List<string>();
            paths.Add(WriteWav($"{AudioDir}/sfx_water_shoot.wav", SynthWaterShoot()));
            paths.Add(WriteWav($"{AudioDir}/sfx_fire_hit.wav", SynthFireHit()));
            paths.Add(WriteWav($"{AudioDir}/sfx_fire_extinguish.wav", SynthFireExtinguish()));
            paths.Add(WriteWav($"{AudioDir}/sfx_lane_switch.wav", SynthLaneSwitch()));
            paths.Add(WriteWav($"{AudioDir}/sfx_jump.wav", SynthJump()));
            paths.Add(WriteWav($"{AudioDir}/sfx_slide.wav", SynthSlide()));
            paths.Add(WriteWav($"{AudioDir}/sfx_pickup_heal.wav", SynthPickupHeal()));
            paths.Add(WriteWav($"{AudioDir}/sfx_overdrive.wav", SynthOverdrive()));
            paths.Add(WriteWav($"{AudioDir}/sfx_player_hit.wav", SynthPlayerHit()));
            paths.Add(WriteWav($"{AudioDir}/sfx_game_over.wav", SynthGameOver()));
            paths.Add(WriteWav($"{AudioDir}/sfx_ui_click.wav", SynthUiClick()));
            paths.Add(WriteWav($"{AudioDir}/amb_wildfire_loop.wav", SynthWildfireAmbience()));
            return paths;
        }

        private static Dictionary<string, AudioClip> LoadGeneratedAudioClips(List<string> paths)
        {
            Dictionary<string, AudioClip> result = new Dictionary<string, AudioClip>();
            foreach (string path in paths)
            {
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null)
                {
                    result[path] = clip;
                }
            }

            return result;
        }

        private static string WriteWav(string assetPath, float[] samples)
        {
            string fullPath = Path.GetFullPath(assetPath);
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            int dataByteCount = samples.Length * 2;
            using (FileStream fs = new FileStream(fullPath, FileMode.Create, FileAccess.Write))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                bw.Write(new[] { 'R', 'I', 'F', 'F' });
                bw.Write(36 + dataByteCount);
                bw.Write(new[] { 'W', 'A', 'V', 'E' });

                bw.Write(new[] { 'f', 'm', 't', ' ' });
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write((short)1); // Mono
                bw.Write(AudioSampleRate);
                bw.Write(AudioSampleRate * 2);
                bw.Write((short)2);
                bw.Write((short)16);

                bw.Write(new[] { 'd', 'a', 't', 'a' });
                bw.Write(dataByteCount);

                for (int i = 0; i < samples.Length; i++)
                {
                    float limited = (float)Math.Tanh(samples[i]);
                    short pcm = (short)Mathf.Clamp(Mathf.RoundToInt(limited * 32767f), -32767, 32767);
                    bw.Write(pcm);
                }
            }

            return assetPath;
        }

        private static float[] SynthWaterShoot()
        {
            int count = Mathf.RoundToInt(AudioSampleRate * 0.10f);
            float[] samples = new float[count];
            System.Random rng = new System.Random(101);
            float lp = 0f;
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float env = Mathf.Min(1f, t * 18f) * Mathf.Pow(1f - t, 1.8f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, noise, 0.24f);
                float hp = noise - lp;

                float freq = Mathf.Lerp(760f, 320f, t);
                phase += 2f * Mathf.PI * freq / AudioSampleRate;
                samples[i] = (hp * 0.45f + Mathf.Sin(phase) * 0.28f) * env * 0.85f;
            }

            return samples;
        }

        private static float[] SynthFireHit()
        {
            int count = Mathf.RoundToInt(AudioSampleRate * 0.11f);
            float[] samples = new float[count];
            System.Random rng = new System.Random(202);
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float env = Mathf.Min(1f, t * 22f) * Mathf.Pow(1f - t, 1.5f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, noise, 0.18f);
                float sizzle = noise - lp;
                samples[i] = sizzle * env * 0.9f;
            }

            return samples;
        }

        private static float[] SynthFireExtinguish()
        {
            int count = Mathf.RoundToInt(AudioSampleRate * 0.42f);
            float[] samples = new float[count];
            System.Random rng = new System.Random(303);
            float lp = 0f;
            float p1 = 0f;
            float p2 = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float steamEnv = Mathf.Min(1f, t * 14f) * Mathf.Pow(1f - t, 1.6f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, noise, Mathf.Lerp(0.32f, 0.08f, t));
                float steam = (noise - lp * 0.5f) * steamEnv * 0.55f;

                float chimeEnv = Mathf.Min(1f, t * 24f) * Mathf.Pow(1f - t, 1.4f);
                p1 += 2f * Mathf.PI * 523.25f / AudioSampleRate;
                p2 += 2f * Mathf.PI * 783.99f / AudioSampleRate;
                float chime = (Mathf.Sin(p1) * 0.55f + Mathf.Sin(p2) * 0.45f) * chimeEnv * 0.48f;

                samples[i] = steam + chime;
            }

            return samples;
        }

        private static float[] SynthLaneSwitch()
        {
            int count = Mathf.RoundToInt(AudioSampleRate * 0.11f);
            float[] samples = new float[count];
            System.Random rng = new System.Random(404);
            float lp = 0f;
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float env = Mathf.Sin(Mathf.PI * t);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, noise, 0.16f);
                float freq = Mathf.Lerp(280f, 520f, t);
                phase += 2f * Mathf.PI * freq / AudioSampleRate;
                samples[i] = (lp * 0.45f + Mathf.Sin(phase) * 0.25f) * env * 0.8f;
            }

            return samples;
        }

        private static float[] SynthJump()
        {
            int count = Mathf.RoundToInt(AudioSampleRate * 0.18f);
            float[] samples = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float env = Mathf.Min(1f, t * 20f) * Mathf.Pow(1f - t, 1.3f);
                float freq = Mathf.Lerp(230f, 640f, Mathf.Sqrt(t));
                phase += 2f * Mathf.PI * freq / AudioSampleRate;
                float tone = Mathf.Sin(phase) * 0.65f + Mathf.Sin(phase * 2f) * 0.18f;
                samples[i] = tone * env * 0.78f;
            }

            return samples;
        }

        private static float[] SynthSlide()
        {
            int count = Mathf.RoundToInt(AudioSampleRate * 0.30f);
            float[] samples = new float[count];
            System.Random rng = new System.Random(505);
            float lp = 0f;
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float env = Mathf.Min(1f, t * 18f) * Mathf.Pow(1f - t, 1.3f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, noise, Mathf.Lerp(0.30f, 0.08f, t));
                float freq = Mathf.Lerp(360f, 130f, t);
                phase += 2f * Mathf.PI * freq / AudioSampleRate;
                samples[i] = (lp * 0.70f + Mathf.Sin(phase) * 0.22f) * env * 0.88f;
            }

            return samples;
        }

        private static float[] SynthPickupHeal()
        {
            int count = Mathf.RoundToInt(AudioSampleRate * 0.34f);
            float[] samples = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float freq = t < 0.42f ? 659.25f : 987.77f;
                phase += 2f * Mathf.PI * freq / AudioSampleRate;
                float noteLocalT = t < 0.42f ? (t / 0.42f) : ((t - 0.42f) / 0.58f);
                float env = Mathf.Min(1f, noteLocalT * 24f) * Mathf.Pow(1f - noteLocalT, 1.5f);
                samples[i] = (Mathf.Sin(phase) * 0.75f + Mathf.Sin(phase * 2f) * 0.15f) * env * 0.72f;
            }

            return samples;
        }

        private static float[] SynthOverdrive()
        {
            int count = Mathf.RoundToInt(AudioSampleRate * 0.54f);
            float[] samples = new float[count];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f };
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                int noteIdx = Mathf.Min(notes.Length - 1, Mathf.FloorToInt(t * notes.Length));
                float localT = (t * notes.Length) - noteIdx;
                phase += 2f * Mathf.PI * notes[noteIdx] / AudioSampleRate;
                float env = Mathf.Min(1f, localT * 20f) * Mathf.Pow(1f - localT, 1.1f) * Mathf.Pow(1f - t * 0.4f, 1f);
                samples[i] = (Mathf.Sin(phase) * 0.7f + Mathf.Sin(phase * 1.5f) * 0.2f) * env * 0.78f;
            }

            return samples;
        }

        private static float[] SynthPlayerHit()
        {
            int count = Mathf.RoundToInt(AudioSampleRate * 0.28f);
            float[] samples = new float[count];
            System.Random rng = new System.Random(606);
            float lp = 0f;
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float env = Mathf.Min(1f, t * 40f) * Mathf.Pow(1f - t, 1.6f);
                float freq = Mathf.Lerp(150f, 44f, Mathf.Sqrt(t));
                phase += 2f * Mathf.PI * freq / AudioSampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, noise, 0.25f);
                samples[i] = (Mathf.Sin(phase) * 0.85f + lp * 0.45f) * env * 0.95f;
            }

            return samples;
        }

        private static float[] SynthGameOver()
        {
            int count = Mathf.RoundToInt(AudioSampleRate * 0.72f);
            float[] samples = new float[count];
            float[] notes = { 392.00f, 311.13f, 261.63f };
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                int idx = Mathf.Min(notes.Length - 1, Mathf.FloorToInt(t * notes.Length));
                float localT = (t * notes.Length) - idx;
                phase += 2f * Mathf.PI * notes[idx] / AudioSampleRate;
                float env = Mathf.Min(1f, localT * 18f) * Mathf.Pow(1f - localT, 1.2f);
                samples[i] = (Mathf.Sin(phase) * 0.72f + Mathf.Sin(phase * 0.5f) * 0.25f) * env * 0.75f;
            }

            return samples;
        }

        private static float[] SynthUiClick()
        {
            int count = Mathf.RoundToInt(AudioSampleRate * 0.06f);
            float[] samples = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float env = Mathf.Min(1f, t * 35f) * Mathf.Pow(1f - t, 2.2f);
                float freq = Mathf.Lerp(920f, 460f, t);
                phase += 2f * Mathf.PI * freq / AudioSampleRate;
                samples[i] = Mathf.Sin(phase) * env * 0.65f;
            }

            return samples;
        }

        private static float[] SynthWildfireAmbience()
        {
            int count = AudioSampleRate * 3;
            float[] raw = new float[count];
            System.Random rng = new System.Random(707);
            float lp = 0f;
            float crackleEnv = 0f;

            for (int i = 0; i < count; i++)
            {
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, noise, 0.035f);

                if (rng.NextDouble() < 0.0022)
                {
                    crackleEnv = 0.55f + (float)rng.NextDouble() * 0.45f;
                }
                else
                {
                    crackleEnv *= 0.992f;
                }

                float crackle = (noise - lp) * crackleEnv * 0.36f;
                raw[i] = lp * 0.55f + crackle;
            }

            // Crossfade tail into head for a click-free seamless loop
            int fadeLen = Mathf.RoundToInt(AudioSampleRate * 0.25f);
            float[] looped = new float[count - fadeLen];
            Array.Copy(raw, 0, looped, 0, looped.Length);
            for (int i = 0; i < fadeLen; i++)
            {
                float blend = i / (float)fadeLen;
                looped[i] = Mathf.Lerp(raw[looped.Length + i], raw[i], blend);
            }

            return looped;
        }
    }
}
