// CritterAR - one-click project setup.
//
// Menu: CritterAR > 1. Configure Project   (player settings, ARKit, input, iOS target)
//       CritterAR > 2. Build Game Scene    (materials, creature + AR prefabs, scene, touch UI, wiring)
//
// Both are safe to run again: assets are overwritten in place.

using System;
using System.IO;
using CritterAR.AR;
using CritterAR.Character;
using CritterAR.Controls;
using CritterAR.Game;
using CritterAR.UI;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;

namespace CritterAR.EditorTools
{
    public static class CritterARSetup
    {
        private const string BundleId = "com.hassanabouzeid.critterar";
        private const string Root = "Assets/CritterAR";
        private const string MatDir = Root + "/Art/Materials";
        private const string PrefabDir = Root + "/Prefabs";
        private const string UiDir = Root + "/Art/UI";
        private const string ScenePath = Root + "/Scenes/Game.unity";

        // ------------------------------------------------------------------ 1. Configure

        [MenuItem("CritterAR/1. Configure Project", priority = 1)]
        public static void ConfigureProject()
        {
            var log = new System.Text.StringBuilder();

            PlayerSettings.companyName = "Hassan Abouzeid";
            PlayerSettings.productName = "CritterAR";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);
            PlayerSettings.iOS.cameraUsageDescription = "Shows your creature in the room through the camera.";
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.SetArchitecture(NamedBuildTarget.iOS, 1); // ARM64
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            PlayerSettings.iOS.appleDeveloperTeamID = "R6U4638K62"; // Personal Team: no re-selecting in Xcode after each export
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.bundleVersion = "0.6.0";
            PlayerSettings.iOS.buildNumber = "6";
            log.AppendLine($"Player: {BundleId} v0.6.0, iOS 15+, ARM64, portrait + landscape, automatic signing.");

            if (SetActiveInputHandlerBoth())
                log.AppendLine("Input handling set to 'Both' (accept the restart prompt).");

            try
            {
                if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey,
                        out XRGeneralSettingsPerBuildTarget perTarget) || perTarget == null)
                {
                    Directory.CreateDirectory("Assets/XR");
                    perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                    AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                    EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
                }
                if (!perTarget.HasSettingsForBuildTarget(BuildTargetGroup.iOS))
                    perTarget.CreateDefaultSettingsForBuildTarget(BuildTargetGroup.iOS);
                if (!perTarget.HasManagerSettingsForBuildTarget(BuildTargetGroup.iOS))
                    perTarget.CreateDefaultManagerSettingsForBuildTarget(BuildTargetGroup.iOS);

                var manager = perTarget.ManagerSettingsForBuildTarget(BuildTargetGroup.iOS);
                bool ok = XRPackageMetadataStore.AssignLoader(manager, "UnityEngine.XR.ARKit.ARKitLoader", BuildTargetGroup.iOS);
                perTarget.SettingsForBuildTarget(BuildTargetGroup.iOS).InitManagerOnStart = true;
                EditorUtility.SetDirty(perTarget);
                log.AppendLine(ok ? "XR: ARKit enabled for iOS." : "XR: tick Apple ARKit in Project Settings > XR Plug-in Management > iOS.");
            }
            catch (Exception e)
            {
                log.AppendLine("XR: automatic setup failed (" + e.Message + "). Tick Apple ARKit manually.");
            }

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS, BuildTarget.iOS);
                log.AppendLine("Switched build target to iOS.");
            }

            AssetDatabase.SaveAssets();
            Report("Configure Project", log.ToString());
        }

        // ------------------------------------------------------------------ 2. Build scene

        [MenuItem("CritterAR/2. Build Game Scene", priority = 2)]
        public static void BuildGameScene()
        {
            if (!Quiet && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            foreach (var dir in new[] { MatDir, PrefabDir, Root + "/Scenes" }) Directory.CreateDirectory(dir);

            // Materials (saved as assets so the shaders ship in the build).
            var mint = Mat("Sprout_Body", "Standard", new Color(0.45f, 0.85f, 0.66f), 0.35f);
            var cream = Mat("Sprout_Cream", "Standard", new Color(0.98f, 0.93f, 0.80f), 0.3f);
            var leaf = Mat("Sprout_Leaf", "Standard", new Color(0.24f, 0.62f, 0.30f), 0.4f);
            var eye = Mat("Sprout_Eye", "Standard", new Color(0.07f, 0.09f, 0.12f), 0.8f);
            var white = Mat("Sprout_Highlight", "Standard", Color.white, 0.9f);
            var feet = Mat("Sprout_Feet", "Standard", new Color(0.30f, 0.66f, 0.50f), 0.3f);
            var planeMat = Mat("Scan_Plane", "Sprites/Default", new Color(1f, 1f, 1f, 0.12f), 0f);
            var meshMat = Mat("Scan_Mesh", "Sprites/Default", new Color(0.2f, 0.8f, 1f, 0.22f), 0f);
            var reticleMat = Mat("Reticle", "Sprites/Default", new Color(1f, 1f, 1f, 0.6f), 0f);

            BuildCreaturePrefab(mint, cream, leaf, eye, white, feet); // Sprout stays available as an alternative

            // v0.6 retro palette: red, blue, white, yellow and black, drawn with the cartoon shader.
            // Names match the Blender materials, so the FBX models remap onto these automatically.
            var rBlue = MatToon("Retro_Blue", new Color(0.14f, 0.31f, 0.68f));
            var rRed = MatToon("Retro_Red", new Color(0.83f, 0.14f, 0.13f));
            var rWhite = MatToon("Retro_White", new Color(0.95f, 0.93f, 0.87f));
            var rYellow = MatToon("Retro_Yellow", new Color(0.98f, 0.79f, 0.13f));
            var rBlack = MatToon("Retro_Black", new Color(0.08f, 0.08f, 0.10f));
            var rVisor = MatToon("Retro_Visor", new Color(0.04f, 0.05f, 0.09f), spec: 0.8f);
            var rGlow = MatToon("Retro_Glow", new Color(1f, 0.86f, 0.30f), emission: new Color(1f, 0.78f, 0.2f) * 0.9f);
            MatToon("Retro_HoverGlow", new Color(0.35f, 0.65f, 1f), emission: new Color(0.3f, 0.6f, 1f) * 1.1f);
            MatFade("Retro_Glass", new Color(0.62f, 0.80f, 1f, 0.28f), Color.black).SetFloat("_Glossiness", 0.95f);
            var shieldMat = Mat("Bulkbot_Shield", "Sprites/Default", new Color(0.30f, 0.55f, 1f, 0.26f), 0f);
            var crateMat = MatToon("Foam_Crate", new Color(0.98f, 0.79f, 0.13f));
            var botOrange = rBlue; var botCream = rWhite; var botDark = rBlack; var botVisor = rVisor; var botGlow = rGlow; // fallback primitives

            ImportUISprites();
            var explosionPrefab = BuildExplosionPrefab();
            var rocketPrefab = BuildRocketPrefab(botCream, botOrange, botDark, explosionPrefab);
            var cratePrefab = BuildCratePrefab(crateMat);
            var creaturePrefab = BuildBulkbotSet(botOrange, botCream, botDark, botVisor, botGlow, shieldMat, rocketPrefab);
            var planePrefab = BuildPlanePrefab(planeMat);
            var meshPrefab = BuildMeshPrefab(meshMat);

            // ---- Scene
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            bool sessionOk = EditorApplication.ExecuteMenuItem("GameObject/XR/AR Session");
            bool originOk = EditorApplication.ExecuteMenuItem("GameObject/XR/XR Origin (Mobile AR)");
            var origin = UnityEngine.Object.FindFirstObjectByType<XROrigin>();
            if (!sessionOk || !originOk || origin == null)
            {
                Report("Build Game Scene", "Could not create AR Session / XR Origin. Is AR Foundation installed?");
                return;
            }
            var originGo = origin.gameObject;

            originGo.AddComponent<WorldScale>();
            var planeManager = GetOrAdd<ARPlaneManager>(originGo);
            planeManager.planePrefab = planePrefab;
            // Horizontal only: ARKit keeps vertical planes after the real object moves (an opened door stays a wall).
            // Walls and doors come from the LiDAR mesh instead, which can be refreshed.
            planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal;
            var raycastManager = GetOrAdd<ARRaycastManager>(originGo);

            // LiDAR scene mesh: ARMeshManager must be a child of the XR Origin with an identity transform.
            var meshingGo = new GameObject("Meshing");
            meshingGo.transform.SetParent(originGo.transform, false);
            var meshManager = meshingGo.AddComponent<ARMeshManager>();
            meshManager.meshPrefab = meshPrefab.GetComponent<MeshFilter>();
            meshManager.density = 1.0f; // finest LiDAR detail: rugs, cables, book edges
            meshManager.normals = true;

            // Real objects hide the creature when it walks behind them (LiDAR depth).
            var cam = origin.Camera;
            // The origin is scaled up (WorldScale), so clip planes are in game units:
            // 200 units = 25 m real at scale 8; the default 20 would clip at 2.5 m.
            cam.farClipPlane = 200f;
            var occlusion = GetOrAdd<AROcclusionManager>(cam.gameObject);
            occlusion.requestedEnvironmentDepthMode = EnvironmentDepthMode.Medium;
            occlusion.environmentDepthTemporalSmoothingRequested = true; // steadier occlusion edges
            occlusion.requestedOcclusionPreferenceMode = OcclusionPreferenceMode.PreferEnvironmentOcclusion;

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var reticle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            reticle.name = "Placement Reticle";
            UnityEngine.Object.DestroyImmediate(reticle.GetComponent<Collider>());
            reticle.transform.localScale = new Vector3(0.7f, 0.004f, 0.7f);
            reticle.GetComponent<Renderer>().sharedMaterial = reticleMat;
            reticle.SetActive(false);

            var placement = originGo.AddComponent<ARPlacementController>();
            placement.raycastManager = raycastManager;
            placement.planeManager = planeManager;
            placement.origin = origin;
            placement.creaturePrefab = creaturePrefab;
            placement.reticle = reticle.transform;

            var environment = originGo.AddComponent<EnvironmentManager>();
            environment.planeManager = planeManager;
            environment.meshManager = meshManager;

            // ---- UI
            var ui = BuildUI(out Hud h);

            var gameGo = new GameObject("Game");
            var input = gameGo.AddComponent<CritterInputHub>();
            input.arCamera = cam;
            input.joystick = h.joystick;
            input.jumpButton = h.jump; input.runButton = h.run; input.attackButton = h.attack;
            input.fireButton = h.fire; input.rollButton = h.roll; input.shieldButton = h.shield;
            input.upButton = h.up; input.downButton = h.down; input.boostButton = h.boost; input.flightFireButton = h.flightFire;

            var modes = gameGo.AddComponent<ModeController>();
            modes.input = input;
            modes.groundControls = h.groundControls;
            modes.flightControls = h.flightControls;
            modes.boardButton = h.board;
            modes.boardLabel = h.boardLabel;
            modes.boardIcon = h.boardIcon;
            modes.boardSprite = h.boardSprite;
            modes.landSprite = h.landSprite;
            modes.boardGroup = h.boardGroup;
            h.boardPulse.modes = modes;
            foreach (var ring in h.cooldowns) ring.modes = modes;

            var sfx = gameGo.AddComponent<SfxPlayer>();
            sfx.modes = modes;
            sfx.click = Clip("ui_click"); sfx.placed = Clip("placed");
            sfx.jump = Clip("jump"); sfx.land = Clip("land"); sfx.bump = Clip("bump"); sfx.pound = Clip("pound");
            sfx.roll = Clip("roll"); sfx.shieldOn = Clip("shield_on"); sfx.shieldOff = Clip("shield_off");
            sfx.rocketLaunch = Clip("rocket_launch"); sfx.explosion = Clip("explosion");
            sfx.craftBoard = Clip("craft_board"); sfx.craftLand = Clip("craft_land"); sfx.hoverLoop = Clip("hover_loop");
            sfx.canopy = Clip("canopy"); sfx.wings = Clip("wings");
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();

            var toys = gameGo.AddComponent<ToySpawner>();
            toys.cratePrefab = cratePrefab;
            var flash = h.flash;

            var shot = gameGo.AddComponent<ScreenshotCapture>();
            shot.hud = ui.GetComponent<Canvas>();
            shot.flash = flash;

            var game = gameGo.AddComponent<GameController>();
            game.placement = placement;
            game.environment = environment;
            game.input = input;
            game.modes = modes;
            game.toys = toys;
            game.hintText = h.hint;
            game.playControls = h.playControls;
            game.replaceButton = h.replace;
            game.scanToggleButton = h.scan;
            game.photoButton = h.photo;
            game.refreshButton = h.refresh;
            game.toysButton = h.toys;
            game.screenshot = shot;

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Report("Build Game Scene", $"Scene saved to {ScenePath} and set as the build scene.\nCharacter: {PrefabDir}/Bulkbot Set.prefab (robot + hover-tug)");
        }

        // ------------------------------------------------------------------ Creature

        /// <summary>
        /// Placeholder creature "Sprout": an original round, mint-green creature with two leaf sprouts,
        /// built from primitives until the Blender model is ready. Scale: about 1 unit tall, pivot at the feet.
        /// </summary>
        private static GameObject BuildCreaturePrefab(Material body, Material cream, Material leaf, Material eye, Material white, Material feet)
        {
            var root = new GameObject("Sprout");
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            Part(visual, PrimitiveType.Sphere, "Body", new Vector3(0f, 0.45f, 0f), new Vector3(0.86f, 0.82f, 0.8f), body);
            Part(visual, PrimitiveType.Sphere, "Belly", new Vector3(0f, 0.38f, 0.28f), new Vector3(0.52f, 0.5f, 0.28f), cream);
            Part(visual, PrimitiveType.Sphere, "Eye_L", new Vector3(-0.16f, 0.6f, 0.34f), Vector3.one * 0.17f, eye);
            Part(visual, PrimitiveType.Sphere, "Eye_R", new Vector3(0.16f, 0.6f, 0.34f), Vector3.one * 0.17f, eye);
            Part(visual, PrimitiveType.Sphere, "Shine_L", new Vector3(-0.13f, 0.64f, 0.42f), Vector3.one * 0.05f, white);
            Part(visual, PrimitiveType.Sphere, "Shine_R", new Vector3(0.19f, 0.64f, 0.42f), Vector3.one * 0.05f, white);
            var l1 = Part(visual, PrimitiveType.Sphere, "Leaf_L", new Vector3(-0.09f, 0.95f, -0.02f), new Vector3(0.13f, 0.34f, 0.06f), leaf);
            l1.localRotation = Quaternion.Euler(0f, 20f, 25f);
            var l2 = Part(visual, PrimitiveType.Sphere, "Leaf_R", new Vector3(0.09f, 0.93f, -0.02f), new Vector3(0.11f, 0.28f, 0.06f), leaf);
            l2.localRotation = Quaternion.Euler(0f, -20f, -30f);
            Part(visual, PrimitiveType.Sphere, "Foot_L", new Vector3(-0.2f, 0.06f, 0.08f), new Vector3(0.22f, 0.12f, 0.3f), feet);
            Part(visual, PrimitiveType.Sphere, "Foot_R", new Vector3(0.2f, 0.06f, 0.08f), new Vector3(0.22f, 0.12f, 0.3f), feet);
            Part(visual, PrimitiveType.Sphere, "Tail", new Vector3(0f, 0.32f, -0.42f), Vector3.one * 0.24f, cream);

            var cc = root.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 0.5f, 0f);
            cc.height = 1.0f;
            cc.radius = 0.34f;
            cc.stepOffset = 0.3f;
            cc.skinWidth = 0.03f;
            cc.slopeLimit = 50f;
            cc.minMoveDistance = 0f;

            root.AddComponent<CritterMotor>();
            var anim = root.AddComponent<CritterAnimator>();
            anim.visual = visual;

            // Ignore Raycast layer: the motor's ledge probes and AR taps must not hit the creature itself.
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/Sprout.prefab");
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static Transform Part(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }

        // ------------------------------------------------------------------ Bulkbot

        /// <summary>
        /// "Bulkbot Set": the original heavy robot plus its hover-tug, under one root that the placement
        /// controller spawns. ModeController detaches them so each moves on its own.
        /// Placeholder geometry from primitives until the Blender models are ready.
        /// </summary>
        private static GameObject BuildBulkbotSet(Material orange, Material cream, Material dark, Material visor,
                                                  Material glow, Material shieldMat, GameObject rocketPrefab)
        {
            var set = new GameObject("Bulkbot Set");

            // ---------------- Robot: round barrel body, visor face, mitten hands, stubby legs (~1.3 units tall)
            var robot = new GameObject("Bulkbot");
            robot.transform.SetParent(set.transform, false);
            var v = new GameObject("Visual").transform;
            v.SetParent(robot.transform, false);

            var botModel = LoadModel(BulkbotModelPath);
            if (botModel != null) AttachModel(botModel, v, "Bulkbot Model", Quaternion.identity);
            else
            {
            Part(v, PrimitiveType.Sphere, "Body", new Vector3(0f, 0.68f, 0f), new Vector3(1.12f, 1.0f, 1.0f), orange);
            Part(v, PrimitiveType.Sphere, "BellyPlate", new Vector3(0f, 0.6f, 0.36f), new Vector3(0.7f, 0.62f, 0.34f), cream);
            Part(v, PrimitiveType.Sphere, "Visor", new Vector3(0f, 0.98f, 0.34f), new Vector3(0.62f, 0.24f, 0.26f), visor);
            Part(v, PrimitiveType.Sphere, "Eye_L", new Vector3(-0.12f, 0.99f, 0.46f), Vector3.one * 0.08f, glow);
            Part(v, PrimitiveType.Sphere, "Eye_R", new Vector3(0.12f, 0.99f, 0.46f), Vector3.one * 0.08f, glow);
            Part(v, PrimitiveType.Cylinder, "Antenna", new Vector3(0.18f, 1.25f, -0.05f), new Vector3(0.04f, 0.1f, 0.04f), dark);
            Part(v, PrimitiveType.Sphere, "AntennaTip", new Vector3(0.18f, 1.36f, -0.05f), Vector3.one * 0.09f, glow);
            Part(v, PrimitiveType.Sphere, "Arm_L", new Vector3(-0.62f, 0.66f, 0f), new Vector3(0.28f, 0.42f, 0.28f), orange);
            Part(v, PrimitiveType.Sphere, "Arm_R", new Vector3(0.62f, 0.66f, 0f), new Vector3(0.28f, 0.42f, 0.28f), orange);
            Part(v, PrimitiveType.Sphere, "Mitten_L", new Vector3(-0.68f, 0.4f, 0.08f), Vector3.one * 0.3f, cream);
            Part(v, PrimitiveType.Cylinder, "Cannon", new Vector3(0.68f, 0.42f, 0.2f), new Vector3(0.16f, 0.14f, 0.16f), dark)
                .localRotation = Quaternion.Euler(90f, 0f, 0f);
            Part(v, PrimitiveType.Cylinder, "Leg_L", new Vector3(-0.26f, 0.14f, 0f), new Vector3(0.22f, 0.12f, 0.22f), dark);
            Part(v, PrimitiveType.Cylinder, "Leg_R", new Vector3(0.26f, 0.14f, 0f), new Vector3(0.22f, 0.12f, 0.22f), dark);
            Part(v, PrimitiveType.Sphere, "Foot_L", new Vector3(-0.26f, 0.06f, 0.07f), new Vector3(0.32f, 0.14f, 0.4f), dark);
            Part(v, PrimitiveType.Sphere, "Foot_R", new Vector3(0.26f, 0.06f, 0.07f), new Vector3(0.32f, 0.14f, 0.4f), dark);
            } // primitive fallback

            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(v, false);
            muzzle.localPosition = new Vector3(0.68f, 0.42f, 0.42f);

            var shield = Part(v, PrimitiveType.Sphere, "Shield", new Vector3(0f, 0.68f, 0f), Vector3.one * 1.9f, shieldMat).gameObject;

            var rcc = robot.AddComponent<CharacterController>();
            rcc.center = new Vector3(0f, 0.68f, 0f);
            rcc.height = 1.36f;
            rcc.radius = 0.52f;
            rcc.stepOffset = 0.3f;
            rcc.skinWidth = 0.04f;
            rcc.slopeLimit = 45f;
            rcc.minMoveDistance = 0f;

            var motor = robot.AddComponent<CritterMotor>();
            // Heavy: slower, lower jumps, harder landings.
            motor.walkSpeed = 1.5f;
            motor.runSpeed = 3.2f;
            motor.acceleration = 9f;
            motor.turnSpeedDegrees = 480f;
            motor.jumpHeight = 1.0f;
            motor.gravityScale = 1.35f;
            motor.maxClimbHeight = 1.0f;
            motor.climbDuration = 0.6f;

            var anim = robot.AddComponent<CritterAnimator>();
            anim.visual = v;
            anim.bobHeight = 0.04f;
            anim.bobFrequency = 7f;
            anim.leanDegrees = 8f;

            var abilities = robot.AddComponent<RobotAbilities>();
            abilities.muzzle = muzzle;
            abilities.rocketPrefab = rocketPrefab.GetComponent<Rocket>();
            abilities.shieldVisual = shield;

            // ---------------- Hover ship: sleek anti-gravity craft with a hinged canopy and retractable wings,
            // parked to Bulkbot's right (clear of its extended wings).
            var craft = new GameObject("Hover Ship");
            craft.transform.SetParent(set.transform, false);
            craft.transform.localPosition = new Vector3(2.9f, 0f, 0f);
            var cv = new GameObject("Visual").transform;
            cv.SetParent(craft.transform, false);

            var fans = new System.Collections.Generic.List<Spinner>();
            ShipRig rig = null;
            var shipModel = LoadModel(HoverShipModelPath);
            if (shipModel != null)
            {
                var m = AttachModel(shipModel, cv, "Hover Ship Model", Quaternion.identity);
                rig = craft.AddComponent<ShipRig>();
                // Pivots at the hinge / wing roots (same positions as in HoverShip.blend); parts found by name.
                rig.canopyHinge = MakePivot(m.transform, n => n.StartsWith("Canopy"), cv, "Canopy Hinge", new Vector3(0f, 0.98f, -0.66f));
                rig.leftWing = MakePivot(m.transform, n => n.StartsWith("Wing") && n.EndsWith("_L"), cv, "Wing Pivot L", new Vector3(-0.78f, 0.55f, -0.05f));
                rig.rightWing = MakePivot(m.transform, n => n.StartsWith("Wing") && n.EndsWith("_R"), cv, "Wing Pivot R", new Vector3(0.78f, 0.55f, -0.05f));
                // Glass: see-through, no shadow (Bulkbot is visible inside).
                foreach (var r in m.GetComponentsInChildren<Renderer>(true))
                    if (r.name.StartsWith("CanopyGlass")) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
            }
            else
            {
                Part(cv, PrimitiveType.Sphere, "Hull", new Vector3(0f, 0.55f, 0f), new Vector3(1.9f, 0.9f, 3.0f), cream);
                Part(cv, PrimitiveType.Sphere, "Canopy", new Vector3(0f, 1.0f, 0.06f), new Vector3(1.3f, 1.2f, 1.5f), shieldMat);
            }
            var seat = new GameObject("Seat").transform;
            seat.SetParent(cv, false);
            seat.localPosition = new Vector3(0f, 0.12f, 0.05f);   // Bulkbot stands low inside: dome + visor show under the glass

            var ccc = craft.AddComponent<CharacterController>();
            ccc.center = new Vector3(0f, 1.0f, 0f);   // capsule covers hull + canopy (y 0.05 .. 1.95)
            ccc.radius = 0.95f;
            ccc.height = 1.9f;
            ccc.stepOffset = 0.1f;
            ccc.skinWidth = 0.04f;
            ccc.minMoveDistance = 0f;

            var flight = craft.AddComponent<FlightMotor>();
            flight.visual = cv;
            flight.seat = seat;
            flight.fans = fans.ToArray();
            flight.rig = rig;

            // Ignore Raycast layer: motor probes and AR taps must not hit the characters themselves.
            foreach (var t in set.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;

            var prefab = PrefabUtility.SaveAsPrefabAsset(set, PrefabDir + "/Bulkbot Set.prefab");
            UnityEngine.Object.DestroyImmediate(set);
            return prefab;
        }

        /// <summary>
        /// Bulkbot's rocket, "Barrel Buster" (design A): a fat cartoon barrel in Bulkbot's cream and orange
        /// stripes, a dark riveted band, a big round orange dome nose, four chunky swept fins, a two-tone
        /// cartoon flame and a smoke trail. About 1.1 units long; Bulkbot is 1.36 tall.
        /// Built from primitives along +Z (forward). Explodes on the first solid thing it touches.
        /// </summary>
        private static GameObject BuildRocketPrefab(Material cream, Material orange, Material dark, GameObject explosionPrefab)
        {
            var flameMat = MatFx("Rocket_Flame", "Legacy Shaders/Particles/Additive", new Color(1f, 0.45f, 0.1f, 1f));
            var coreMat = MatFx("Rocket_FlameCore", "Legacy Shaders/Particles/Additive", new Color(1f, 0.9f, 0.5f, 1f));
            var trailMat = MatFx("Rocket_Trail", "Legacy Shaders/Particles/Alpha Blended", new Color(0.85f, 0.85f, 0.88f, 0.55f));
            var rivetMat = Mat("Rocket_Rivet", "Standard", new Color(0.62f, 0.62f, 0.65f), 0.8f);

            var root = new GameObject("Rocket");
            var v = new GameObject("Visual").transform;
            v.SetParent(root.transform, false);
            var alongZ = Quaternion.Euler(90f, 0f, 0f); // cylinders are 2 units tall along Y

            // Preferred: the Blender model (Art/Blender/BarrelBuster.blend -> Art/Models/BarrelBuster.fbx).
            var model = LoadModel(RocketModelPath);
            if (model != null)
                AttachModel(model, v, "BarrelBuster", Quaternion.Euler(0f, 180f, 0f)); // this FBX's nose comes in along -Z; rockets fly along +Z
            else
            {

            // Barrel: straight core + a squashed sphere that bulges out in the middle.
            const float barrelZ = -0.06f, bulgeR = 0.26f, bulgeHalf = 0.33f;
            Part(v, PrimitiveType.Cylinder, "Barrel", new Vector3(0f, 0f, barrelZ), new Vector3(0.44f, 0.3f, 0.44f), cream).localRotation = alongZ;
            Part(v, PrimitiveType.Sphere, "Bulge", new Vector3(0f, 0f, barrelZ), new Vector3(bulgeR * 2f, bulgeR * 2f, bulgeHalf * 2f), cream);

            // Two orange stripes hugging the bulge.
            foreach (float dz in new[] { -0.13f, 0.1f })
            {
                float r = bulgeR * Mathf.Sqrt(1f - (dz / bulgeHalf) * (dz / bulgeHalf)) + 0.006f;
                Part(v, PrimitiveType.Cylinder, "Stripe", new Vector3(0f, 0f, barrelZ + dz), new Vector3(r * 2f, 0.04f, r * 2f), orange)
                    .localRotation = alongZ;
            }

            // Dark band with rivets, then the dome nose.
            const float bandZ = 0.25f;
            Part(v, PrimitiveType.Cylinder, "Band", new Vector3(0f, 0f, bandZ), new Vector3(0.5f, 0.025f, 0.5f), dark).localRotation = alongZ;
            for (int i = 0; i < 8; i++)
            {
                var dir = Quaternion.Euler(0f, 0f, i * 45f) * Vector3.up;
                Part(v, PrimitiveType.Sphere, "Rivet", dir * 0.25f + new Vector3(0f, 0f, bandZ), Vector3.one * 0.035f, rivetMat);
            }
            Part(v, PrimitiveType.Sphere, "Nose", new Vector3(0f, 0f, bandZ + 0.02f), new Vector3(0.46f, 0.46f, 0.56f), orange);

            // Nozzle and four chunky fins swept back.
            Part(v, PrimitiveType.Cylinder, "Nozzle", new Vector3(0f, 0f, -0.42f), new Vector3(0.26f, 0.06f, 0.26f), dark).localRotation = alongZ;
            for (int i = 0; i < 4; i++)
            {
                var spin = Quaternion.Euler(0f, 0f, i * 90f + 45f);
                var fin = Part(v, PrimitiveType.Cube, "Fin", spin * new Vector3(0f, 0.27f, -0.3f), new Vector3(0.06f, 0.22f, 0.2f), orange);
                fin.localRotation = spin * Quaternion.Euler(-28f, 0f, 0f);
            }
            } // primitive fallback

            // Cartoon flame: orange outer, yellow core, plus a smoke trail.
            var flame = new GameObject("Flame").transform;
            flame.SetParent(root.transform, false);
            flame.localPosition = new Vector3(0f, 0f, -0.46f);
            Part(flame, PrimitiveType.Sphere, "Fire", new Vector3(0f, 0f, -0.2f), new Vector3(0.26f, 0.26f, 0.48f), flameMat);
            Part(flame, PrimitiveType.Sphere, "Core", new Vector3(0f, 0f, -0.12f), new Vector3(0.15f, 0.15f, 0.28f), coreMat);
            var trail = flame.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = trailMat;
            trail.time = 0.5f;
            trail.startWidth = 0.28f;
            trail.endWidth = 0.04f;
            trail.minVertexDistance = 0.05f;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var r in flame.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            var rocket = root.AddComponent<Rocket>();
            rocket.explosionPrefab = explosionPrefab.GetComponent<Explosion>();
            rocket.flame = flame;
            rocket.radius = 0.24f; // fat body: sweep with a wider sphere

            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/Rocket.prefab");
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private const string RocketModelPath = Root + "/Art/Models/BarrelBuster.fbx";

        private const string BulkbotModelPath = Root + "/Art/Models/Bulkbot.fbx";
        private const string HoverShipModelPath = Root + "/Art/Models/HoverShip.fbx";

        /// <summary>
        /// Creates a pivot under `alignTo` at `localPos` (axes aligned with the ship) and moves every model part
        /// whose name matches into it, keeping their world placement. Scripts then rotate / slide the pivot.
        /// </summary>
        private static Transform MakePivot(Transform modelRoot, System.Func<string, bool> match, Transform alignTo, string pivotName, Vector3 localPos)
        {
            var pivot = new GameObject(pivotName).transform;
            pivot.SetParent(alignTo, false);
            pivot.localPosition = localPos;
            pivot.localRotation = Quaternion.identity;
            var parts = new System.Collections.Generic.List<Transform>();
            foreach (Transform t in modelRoot) if (match(t.name)) parts.Add(t);
            foreach (var t in parts) t.SetParent(pivot, true);
            if (parts.Count == 0) Debug.LogWarning($"[CritterAR] No model parts found for {pivotName}");
            return pivot;
        }
        private const string ExplosionModelPath = Root + "/Art/Models/Explosion.fbx";

        /// <summary>
        /// Loads a Blender model (Art/Blender/*.blend exported to Art/Models/*.fbx) if it exists, after setting
        /// its importer up as a static prop that reuses the project's materials (matched by name) instead of
        /// the copies inside the FBX. Returns null when the file is missing, so callers fall back to primitives.
        /// </summary>
        private static GameObject LoadModel(string path, bool remapMaterials = true)
        {
            if (AssetImporter.GetAtPath(path) is not ModelImporter mi) return null;
            bool dirty = false;
            if (mi.animationType != ModelImporterAnimationType.None) { mi.animationType = ModelImporterAnimationType.None; dirty = true; }
            if (mi.importAnimation) { mi.importAnimation = false; dirty = true; }
            if (mi.isReadable) { mi.isReadable = false; dirty = true; }
            if (mi.importCameras || mi.importLights) { mi.importCameras = false; mi.importLights = false; dirty = true; }
            if (mi.materialImportMode != ModelImporterMaterialImportMode.ImportStandard) { mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; dirty = true; }
            if (dirty) mi.SaveAndReimport();
            if (remapMaterials)
            {
                mi.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Everywhere);
                mi.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        /// <summary>Places an unpacked copy of a model under `parent` (the animated "Visual" transform).</summary>
        private static GameObject AttachModel(GameObject model, Transform parent, string name, Quaternion rotation)
        {
            var m = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            m.name = name;
            m.transform.SetParent(parent, false);
            m.transform.localPosition = Vector3.zero;
            m.transform.localRotation = rotation;
            foreach (var r in m.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
            }
            return m;
        }

        /// <summary>Fireball + smoke puff + light flash; Explosion.cs animates it and pushes nearby props.</summary>
        private static GameObject BuildExplosionPrefab()
        {
            // Lit + fading (Standard, Fade mode) so the cartoon puffs get soft shading; the fire also glows.
            var fireMat = MatFade("Explosion_Fire", new Color(1f, 0.62f, 0.18f, 1f), new Color(1f, 0.42f, 0.08f) * 1.4f);
            var smokeMat = MatFade("Explosion_Smoke", new Color(0.30f, 0.29f, 0.29f, 0.85f), Color.black);
            smokeMat.SetFloat("_Glossiness", 0f);   // matte, so it reads as soot rather than white cotton

            var burstMat = MatFx("Explosion_Burst", "Legacy Shaders/Particles/Additive", new Color(1f, 0.92f, 0.55f, 1f));

            var root = new GameObject("Explosion");
            Transform smoke, fire, burst = null;
            var fxModel = LoadModel(ExplosionModelPath, remapMaterials: false);
            if (fxModel != null)
            {
                // Cartoon puffs from Blender, each sized to fit a 1-unit ball like the old spheres.
                var m = AttachModel(fxModel, root.transform, "Cartoon FX", Quaternion.identity);
                smoke = m.transform.Find("Smoke");
                fire = m.transform.Find("Fireball");
                burst = m.transform.Find("Burst");
                smoke.GetComponent<Renderer>().sharedMaterial = smokeMat;
                fire.GetComponent<Renderer>().sharedMaterial = fireMat;
                burst.GetComponent<Renderer>().sharedMaterial = burstMat;
                smoke.localScale = Vector3.one * 0.3f;
                fire.localScale = Vector3.one * 0.2f;
                burst.localScale = Vector3.one * 0.3f;
            }
            else
            {
                smoke = Part(root.transform, PrimitiveType.Sphere, "Smoke", Vector3.zero, Vector3.one * 0.3f, smokeMat);
                fire = Part(root.transform, PrimitiveType.Sphere, "Fireball", Vector3.zero, Vector3.one * 0.2f, fireMat);
            }
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            var lightGo = new GameObject("Flash");
            lightGo.transform.SetParent(root.transform, false);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.65f, 0.3f);
            light.range = 8f;
            light.intensity = 6f;

            var ex = root.AddComponent<Explosion>();
            ex.fireball = fire.GetComponent<Renderer>();
            ex.smoke = smoke.GetComponent<Renderer>();
            ex.flash = light;
            if (burst != null) ex.burst = burst.GetComponent<Renderer>();

            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/Explosion.prefab");
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildCratePrefab(Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Foam Crate";
            go.transform.localScale = Vector3.one * 0.45f;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.4f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            // Default layer: crates are climbable and block the robot like real objects.
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/Foam Crate.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        // ------------------------------------------------------------------ AR prefabs

        private static GameObject BuildPlanePrefab(Material mat)
        {
            var go = new GameObject("AR Plane");
            go.AddComponent<ARPlane>();
            go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.enabled = false;                        // hidden unless the Scan overlay is on
            go.AddComponent<MeshCollider>();           // the creature stands on this
            go.AddComponent<PlaneMeshCollider>();      // keeps mesh + collider in sync with the plane
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/AR Plane.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject BuildMeshPrefab(Material mat)
        {
            var go = new GameObject("AR Mesh Chunk");
            go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.enabled = false;                        // hidden unless the Scan overlay is on
            go.AddComponent<MeshCollider>();           // real objects become climbable
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/AR Mesh Chunk.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        // ------------------------------------------------------------------ UI

        private class Hud
        {
            public Text hint, boardLabel;
            public GameObject playControls, groundControls, flightControls;
            public Button replace, scan, photo, refresh, toys, board;
            public VirtualJoystick joystick;
            public HoldButton jump, run, attack, fire, roll, shield, up, down, boost, flightFire;
            public Image flash, boardIcon;
            public Sprite boardSprite, landSprite;
            public CanvasGroup boardGroup;
            public Pulse boardPulse;
            public System.Collections.Generic.List<CooldownRing> cooldowns = new();
        }

        // HUD design (v0.4)
        //  * Round glass buttons with white line icons and a short label underneath; the main action of
        //    each mode (JUMP / UP) is the big orange one. Thumb-sized, laid out in an arc on the right.
        //  * Floating joystick: touch anywhere in the lower-left; it appears under the thumb.
        //  * BOARD / LAND is a pill above the joystick; it breathes when usable and dims when not.
        //  * Top bar: small icon buttons; hint text sits in a pill that fades out when empty.
        private static GameObject BuildUI(out Hud h)
        {
            h = new Hud();
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var canvasGo = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1170, 2532);
            scaler.matchWidthOrHeight = 0.5f;

            // Everything sits inside a safe-area root (Dynamic Island / home indicator move in landscape).
            var safeGo = new GameObject("SafeArea", typeof(RectTransform));
            safeGo.transform.SetParent(canvasGo.transform, false);
            var safe = (RectTransform)safeGo.transform;
            safe.anchorMin = Vector2.zero; safe.anchorMax = Vector2.one; safe.offsetMin = Vector2.zero; safe.offsetMax = Vector2.zero;
            canvasGo.AddComponent<ResponsiveCanvas>().safeArea = safe;
            var uiRoot = safeGo.transform;

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var glass = Spr("btn_glass");
            var primary = Spr("btn_primary");
            var cooldown = Spr("cooldown");
            var pillGlass = Spr("pill_glass");
            var pillPrimary = Spr("pill_primary");

            // ---- Hint pill (top centre, under the top bar)
            var hintPill = MakeImage(uiRoot, "Hint", pillGlass, Color.white, new Vector2(0.5f, 1f), new Vector2(0f, -300f), new Vector2(920f, 120f));
            var hintImg = hintPill.GetComponent<Image>();
            hintImg.type = Image.Type.Sliced; hintImg.raycastTarget = false;
            var hintGroup = hintPill.AddComponent<CanvasGroup>();
            hintGroup.blocksRaycasts = false; hintGroup.interactable = false;
            h.hint = AddLabel(hintPill.transform, "", font, 40, Vector2.zero, Vector2.zero);
            ((RectTransform)h.hint.transform).offsetMin = new Vector2(40f, 0f);
            ((RectTransform)h.hint.transform).offsetMax = new Vector2(-40f, 0f);
            h.hint.fontStyle = FontStyle.Normal;
            h.hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            var banner = hintPill.AddComponent<HintBanner>();
            banner.text = h.hint; banner.group = hintGroup;

            // ---- Top bar: small icon buttons
            h.photo = MakeIconButton(uiRoot, "Photo", "icon_camera", glass, font, new Vector2(0f, 1f), new Vector2(110f, -110f));
            h.toys = MakeIconButton(uiRoot, "Toys", "icon_crates", glass, font, new Vector2(0f, 1f), new Vector2(265f, -110f));
            h.replace = MakeIconButton(uiRoot, "Re-place", "icon_place", glass, font, new Vector2(1f, 1f), new Vector2(-110f, -110f));
            h.scan = MakeIconButton(uiRoot, "Scan", "icon_scan", glass, font, new Vector2(1f, 1f), new Vector2(-265f, -110f));
            h.refresh = MakeIconButton(uiRoot, "Refresh", "icon_refresh", glass, font, new Vector2(1f, 1f), new Vector2(-420f, -110f));

            // ---- Flash overlay on its own canvas, so it still shows while the HUD is hidden for the capture.
            var flashCanvasGo = new GameObject("Flash", typeof(Canvas));
            var flashCanvas = flashCanvasGo.GetComponent<Canvas>();
            flashCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            flashCanvas.sortingOrder = 100;
            var flashGo = new GameObject("FlashImage", typeof(RectTransform), typeof(Image));
            flashGo.transform.SetParent(flashCanvasGo.transform, false);
            var fr = (RectTransform)flashGo.transform;
            fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = Vector2.zero; fr.offsetMax = Vector2.zero;
            h.flash = flashGo.GetComponent<Image>();
            h.flash.color = new Color(1f, 1f, 1f, 0f);
            h.flash.raycastTarget = false;
            flashGo.SetActive(false);

            // ---- Play controls (hidden until placed)
            h.playControls = Stretch(uiRoot, "PlayControls");
            var play = h.playControls.transform;

            // Floating joystick: invisible touch zone over the lower-left of the screen.
            var zoneGo = new GameObject("Joystick Zone", typeof(RectTransform), typeof(Image));
            zoneGo.transform.SetParent(play, false);
            var zone = (RectTransform)zoneGo.transform;
            zone.anchorMin = Vector2.zero; zone.anchorMax = new Vector2(0.45f, 0.6f);
            zone.pivot = Vector2.zero; zone.offsetMin = Vector2.zero; zone.offsetMax = Vector2.zero;
            zoneGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f); // catches touches, draws nothing
            var bg = MakeImage(zone, "Base", Spr("joystick_base"), Color.white, Vector2.zero, new Vector2(250f, 360f), new Vector2(380f, 380f));
            bg.GetComponent<Image>().raycastTarget = false;
            var knob = MakeImage(bg.transform, "Knob", Spr("joystick_knob"), Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170f, 170f));
            knob.GetComponent<Image>().raycastTarget = false;
            h.joystick = zoneGo.AddComponent<VirtualJoystick>();
            h.joystick.background = (RectTransform)bg.transform;
            h.joystick.handle = (RectTransform)knob.transform;
            h.joystick.group = bg.AddComponent<CanvasGroup>();
            h.joystick.group.blocksRaycasts = false;

            // BOARD / LAND pill above the joystick (left thumb).
            var pill = MakeImage(play, "Board Button", pillPrimary, Color.white, Vector2.zero, new Vector2(250f, 650f), new Vector2(340f, 110f));
            var pillImg = pill.GetComponent<Image>();
            pillImg.type = Image.Type.Sliced;
            h.boardSprite = Spr("icon_board");
            h.landSprite = Spr("icon_land");
            var icon = MakeImage(pill.transform, "Icon", h.boardSprite, Color.white, new Vector2(0f, 0.5f), new Vector2(72f, 0f), new Vector2(78f, 78f));
            h.boardIcon = icon.GetComponent<Image>();
            h.boardIcon.raycastTarget = false;
            h.boardLabel = AddLabel(pill.transform, "BOARD", font, 44, Vector2.zero, Vector2.zero);
            ((RectTransform)h.boardLabel.transform).offsetMin = new Vector2(110f, 0f);
            h.boardLabel.alignment = TextAnchor.MiddleLeft;
            h.board = pill.AddComponent<Button>();
            h.board.targetGraphic = pillImg;
            h.board.colors = PressColors();
            pill.AddComponent<ButtonFeedback>();
            h.boardGroup = pill.AddComponent<CanvasGroup>();
            h.boardPulse = pill.AddComponent<Pulse>();

            // Ground controls (bottom-right arc)
            h.groundControls = Stretch(play, "GroundControls");
            var g = h.groundControls.transform;
            h.jump = MakeAction(g, "JUMP", "icon_jump", primary, font, new Vector2(-190f, 300f), 230f, false, true);
            h.attack = MakeAction(g, "BUMP", "icon_bump", glass, font, new Vector2(-440f, 230f), 165f, false, false);
            h.fire = MakeAction(g, "ROCKET", "icon_rocket", glass, font, new Vector2(-200f, 560f), 175f, false, false);
            h.cooldowns.Add(AddCooldown(h.fire.transform, cooldown));
            h.roll = MakeAction(g, "ROLL", "icon_roll", glass, font, new Vector2(-430f, 460f), 150f, false, false);
            h.shield = MakeAction(g, "SHIELD", "icon_shield", glass, font, new Vector2(-420f, 670f), 150f, false, false);
            h.run = MakeAction(g, "RUN", "icon_run", glass, font, new Vector2(-195f, 790f), 140f, true, false);

            // Flight controls (bottom-right)
            h.flightControls = Stretch(play, "FlightControls");
            var fl = h.flightControls.transform;
            h.up = MakeAction(fl, "UP", "icon_up", primary, font, new Vector2(-190f, 530f), 220f, false, true);
            h.down = MakeAction(fl, "DOWN", "icon_down", glass, font, new Vector2(-190f, 280f), 190f, false, false);
            h.boost = MakeAction(fl, "BOOST", "icon_boost", glass, font, new Vector2(-430f, 280f), 165f, false, false);
            h.flightFire = MakeAction(fl, "ROCKET", "icon_rocket", glass, font, new Vector2(-430f, 530f), 175f, false, false);
            h.cooldowns.Add(AddCooldown(h.flightFire.transform, cooldown));
            h.flightControls.SetActive(false);

            return canvasGo;
        }

        private static ColorBlock PressColors()
        {
            var c = ColorBlock.defaultColorBlock;
            c.normalColor = Color.white;
            c.highlightedColor = Color.white;
            c.selectedColor = Color.white;
            c.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            c.disabledColor = new Color(1f, 1f, 1f, 0.4f);
            c.fadeDuration = 0.06f;
            return c;
        }

        private static GameObject Stretch(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return go;
        }

        private static GameObject MakeImage(Transform parent, string name, Sprite sprite, Color color,
                                            Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = sprite; img.color = color;
            return go;
        }

        /// <summary>Round action button: background disc, centred icon, label underneath.</summary>
        private static HoldButton MakeAction(Transform parent, string label, string iconName, Sprite bgSprite, Font font,
                                             Vector2 pos, float size, bool toggle, bool isPrimary)
        {
            var go = MakeImage(parent, label + " Button", bgSprite, Color.white, new Vector2(1f, 0f), pos, new Vector2(size, size));
            var icon = MakeImage(go.transform, "Icon", Spr(iconName), Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * size * 0.56f);
            icon.GetComponent<Image>().raycastTarget = false;
            var text = AddLabel(go.transform, label, font, Mathf.Clamp(Mathf.RoundToInt(size * 0.15f), 24, 32),
                                new Vector2(0f, -size * 0.5f - 24f), new Vector2(size + 80f, 40f), true);
            text.color = new Color(1f, 1f, 1f, 0.92f);
            var hb = go.AddComponent<HoldButton>();
            hb.toggle = toggle;
            hb.background = go.GetComponent<Image>();
            hb.normalColor = Color.white;
            // Orange buttons darken when pressed; glass buttons warm up (and RUN stays warm while toggled on).
            hb.activeColor = isPrimary ? new Color(0.82f, 0.82f, 0.82f, 1f) : new Color(1f, 0.72f, 0.42f, 1f);
            return hb;
        }

        private static CooldownRing AddCooldown(Transform button, Sprite sprite)
        {
            var go = new GameObject("Cooldown", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(button, false);
            go.transform.SetSiblingIndex(0); // drawn over the background disc, under the icon
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            go.GetComponent<Image>().sprite = sprite;
            var ring = go.AddComponent<CooldownRing>();
            go.GetComponent<Image>().fillAmount = 0f;
            return ring;
        }

        /// <summary>Small top-bar icon button with a caption.</summary>
        private static Button MakeIconButton(Transform parent, string label, string iconName, Sprite bgSprite, Font font,
                                             Vector2 anchor, Vector2 pos)
        {
            const float size = 118f;
            var go = MakeImage(parent, label + " Button", bgSprite, Color.white, anchor, pos, new Vector2(size, size));
            var icon = MakeImage(go.transform, "Icon", Spr(iconName), Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * size * 0.56f);
            icon.GetComponent<Image>().raycastTarget = false;
            AddLabel(go.transform, label, font, 24, new Vector2(0f, -size * 0.5f - 20f), new Vector2(size + 60f, 34f), true);
            var b = go.AddComponent<Button>();
            b.targetGraphic = go.GetComponent<Image>();
            b.colors = PressColors();
            go.AddComponent<ButtonFeedback>();
            return b;
        }

        /// <summary>
        /// Adds a text label. With size zero it fills the parent; otherwise it is a box of that size,
        /// centred at pos relative to the parent's centre (used for captions under buttons).
        /// </summary>
        private static Text AddLabel(Transform parent, string text, Font font, int fontSize, Vector2 pos, Vector2 size, bool shadow = false)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            if (size == Vector2.zero)
            {
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            }
            else
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = pos; rt.sizeDelta = size;
            }
            var t = go.GetComponent<Text>();
            t.text = text; t.font = font; t.fontSize = fontSize; t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter; t.color = Color.white; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (shadow)
            {
                var sh = go.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.6f);
                sh.effectDistance = new Vector2(0f, -2f);
            }
            return t;
        }

        // ------------------------------------------------------------------ Helpers

        private static Material Mat(string name, string shader, Color color, float smoothness)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = Shader.Find(shader);
            mat.color = color;
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Effect material (flame, smoke) with a fallback if the legacy particle shaders are missing.</summary>
        private static Material MatFx(string name, string shader, Color color)
        {
            var sh = Shader.Find(shader) ?? Shader.Find("Sprites/Default");
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = sh;
            if (mat.HasProperty("_TintColor")) mat.SetColor("_TintColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Retro cartoon material (CritterAR/RetroToon): flat two-tone shading + ink outline.</summary>
        private static Material MatToon(string name, Color color, Color? emission = null, float spec = 0.35f)
        {
            var shader = Shader.Find("CritterAR/RetroToon");
            if (shader == null) return Mat(name, "Standard", color, 0.3f);   // shader missing: plain lit fallback
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            mat.SetColor("_Color", color);
            mat.SetColor("_EmissionColor", emission ?? Color.black);
            mat.SetFloat("_SpecStrength", spec);
            mat.SetFloat("_OutlineWidth", 2.4f);
            mat.SetColor("_OutlineColor", new Color(0.04f, 0.04f, 0.06f, 1f));
            mat.renderQueue = -1;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Standard shader in Fade mode (alpha fades out like the particle shaders, but lit).</summary>
        private static Material MatFade(string name, Color color, Color emission)
        {
            var mat = Mat(name, "Standard", color, 0.15f);
            mat.SetFloat("_Mode", 2f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            if (emission.maxColorComponent > 0f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else mat.DisableKeyword("_EMISSION");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static AudioClip Clip(string name)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/{name}.wav");
            if (clip == null) Debug.LogWarning($"[CritterAR] Missing sound {name}.wav");
            return clip;
        }

        private static Sprite Spr(string name)
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiDir}/{name}.png");
            if (sp == null) Debug.LogWarning($"[CritterAR] Missing UI sprite {name}.png");
            return sp;
        }

        /// <summary>Marks the generated HUD artwork as UI sprites (pills get 9-slice borders so they stretch cleanly).</summary>
        private static void ImportUISprites()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { UiDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is not TextureImporter ti) continue;
                bool pill = Path.GetFileName(path).StartsWith("pill_");
                var border = pill ? new Vector4(90f, 0f, 90f, 0f) : Vector4.zero;
                if (ti.textureType == TextureImporterType.Sprite && ti.spriteBorder == border && !ti.mipmapEnabled) continue;
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.spriteBorder = border;
                ti.SaveAndReimport();
            }
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        private static bool SetActiveInputHandlerBoth()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return false;
            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop == null || prop.intValue == 2) return false;
            prop.intValue = 2; // 0 = old, 1 = Input System, 2 = both
            so.ApplyModifiedProperties();
            return true;
        }

        /// <summary>Set by automation (e.g. Claude via MCP for Unity) to skip the blocking result dialogs.</summary>
        public static bool Quiet;

        /// <summary>Runs both setup steps without dialogs and returns what they logged.</summary>
        public static string RunAllQuiet()
        {
            Quiet = true;
            try { ConfigureProject(); BuildGameScene(); }
            finally { Quiet = false; }
            return "done";
        }

        private static void Report(string title, string message)
        {
            Debug.Log($"[CritterAR] {title}\n{message}");
            if (!Quiet) EditorUtility.DisplayDialog("CritterAR - " + title, message, "OK");
        }
    }
}
