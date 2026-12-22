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
            PlayerSettings.bundleVersion = "0.2.0";
            PlayerSettings.iOS.buildNumber = "2";
            log.AppendLine($"Player: {BundleId} v0.2.0, iOS 15+, ARM64, portrait + landscape, automatic signing.");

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
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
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

            var botOrange = Mat("Bulkbot_Orange", "Standard", new Color(0.96f, 0.55f, 0.18f), 0.45f);
            var botCream = Mat("Bulkbot_Cream", "Standard", new Color(0.97f, 0.92f, 0.80f), 0.35f);
            var botDark = Mat("Bulkbot_Dark", "Standard", new Color(0.22f, 0.23f, 0.26f), 0.5f);
            var botVisor = Mat("Bulkbot_Visor", "Standard", new Color(0.08f, 0.22f, 0.27f), 0.95f);
            var botGlow = Mat("Bulkbot_Glow", "Standard", new Color(0.55f, 0.95f, 1f), 0.9f);
            botGlow.EnableKeyword("_EMISSION");
            botGlow.SetColor("_EmissionColor", new Color(0.45f, 0.9f, 1f) * 1.5f);
            var shieldMat = Mat("Bulkbot_Shield", "Sprites/Default", new Color(0.45f, 0.85f, 1f, 0.28f), 0f);
            var foamMat = Mat("Foam_Pellet", "Standard", new Color(1f, 0.85f, 0.25f), 0.2f);
            var crateMat = Mat("Foam_Crate", "Standard", new Color(0.55f, 0.75f, 0.95f), 0.2f);

            var pelletPrefab = BuildPelletPrefab(foamMat);
            var cratePrefab = BuildCratePrefab(crateMat);
            var creaturePrefab = BuildBulkbotSet(botOrange, botCream, botDark, botVisor, botGlow, shieldMat, pelletPrefab);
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
                                                  Material glow, Material shieldMat, GameObject pelletPrefab)
        {
            var set = new GameObject("Bulkbot Set");

            // ---------------- Robot: round barrel body, visor face, mitten hands, stubby legs (~1.3 units tall)
            var robot = new GameObject("Bulkbot");
            robot.transform.SetParent(set.transform, false);
            var v = new GameObject("Visual").transform;
            v.SetParent(robot.transform, false);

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
            abilities.pelletPrefab = pelletPrefab.GetComponent<FoamPellet>();
            abilities.shieldVisual = shield;

            // ---------------- Hover-tug: a stubby flying tub with four fans, parked to Bulkbot's right
            var craft = new GameObject("Hover-tug");
            craft.transform.SetParent(set.transform, false);
            craft.transform.localPosition = new Vector3(1.6f, 0f, 0f);
            var cv = new GameObject("Visual").transform;
            cv.SetParent(craft.transform, false);

            Part(cv, PrimitiveType.Sphere, "Tub", new Vector3(0f, 0.42f, 0f), new Vector3(1.5f, 0.6f, 1.2f), cream);
            Part(cv, PrimitiveType.Cylinder, "Rim", new Vector3(0f, 0.62f, 0f), new Vector3(1.4f, 0.05f, 1.1f), orange);
            var fans = new System.Collections.Generic.List<Spinner>();
            foreach (var (x, z) in new[] { (-0.8f, 0.55f), (0.8f, 0.55f), (-0.8f, -0.55f), (0.8f, -0.55f) })
            {
                Part(cv, PrimitiveType.Cylinder, "FanRing", new Vector3(x, 0.55f, z), new Vector3(0.5f, 0.04f, 0.5f), dark);
                var hub = new GameObject("Fan").transform;
                hub.SetParent(cv, false);
                hub.localPosition = new Vector3(x, 0.6f, z);
                Part(hub, PrimitiveType.Cube, "Blade", Vector3.zero, new Vector3(0.44f, 0.02f, 0.07f), orange);
                Part(hub, PrimitiveType.Cube, "Blade", Vector3.zero, new Vector3(0.07f, 0.02f, 0.44f), orange);
                fans.Add(hub.gameObject.AddComponent<Spinner>());
            }
            var seat = new GameObject("Seat").transform;
            seat.SetParent(cv, false);
            seat.localPosition = new Vector3(0f, 0.35f, 0f);

            var ccc = craft.AddComponent<CharacterController>();
            ccc.center = new Vector3(0f, 0.6f, 0f);
            ccc.radius = 0.6f;
            ccc.height = 1.2f;
            ccc.stepOffset = 0.1f;
            ccc.skinWidth = 0.04f;
            ccc.minMoveDistance = 0f;

            var flight = craft.AddComponent<FlightMotor>();
            flight.visual = cv;
            flight.seat = seat;
            flight.fans = fans.ToArray();
            foreach (var f in fans) f.speedMultiplier = 0.15f; // idle while parked

            // Ignore Raycast layer: motor probes and AR taps must not hit the characters themselves.
            foreach (var t in set.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;

            var prefab = PrefabUtility.SaveAsPrefabAsset(set, PrefabDir + "/Bulkbot Set.prefab");
            UnityEngine.Object.DestroyImmediate(set);
            return prefab;
        }

        private static GameObject BuildPelletPrefab(Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Foam Pellet";
            go.transform.localScale = Vector3.one * 0.16f;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.05f;
            go.AddComponent<FoamPellet>();
            go.layer = 2; // the robot's probes ignore pellets
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/Foam Pellet.prefab");
            UnityEngine.Object.DestroyImmediate(go);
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
            public Image flash;
        }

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
            var knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            var rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            // Hint text (top)
            var hintGo = new GameObject("Hint", typeof(RectTransform), typeof(Text), typeof(Shadow));
            hintGo.transform.SetParent(uiRoot, false);
            var hr = (RectTransform)hintGo.transform;
            hr.anchorMin = new Vector2(0f, 1f); hr.anchorMax = new Vector2(1f, 1f); hr.pivot = new Vector2(0.5f, 1f);
            hr.anchoredPosition = new Vector2(0f, -220f); hr.sizeDelta = new Vector2(-120f, 200f);
            h.hint = hintGo.GetComponent<Text>();
            h.hint.font = font; h.hint.fontSize = 52; h.hint.alignment = TextAnchor.MiddleCenter; h.hint.color = Color.white;
            h.hint.raycastTarget = false;

            // Utility buttons: top-right column, Photo + Toys top-left
            var size = new Vector2(280f, 100f);
            h.replace = MakeButton(uiRoot, "Re-place", font, rounded, new Vector2(1f, 1f), new Vector2(-180f, -100f), size);
            h.scan = MakeButton(uiRoot, "Scan", font, rounded, new Vector2(1f, 1f), new Vector2(-180f, -215f), size);
            h.refresh = MakeButton(uiRoot, "Refresh", font, rounded, new Vector2(1f, 1f), new Vector2(-180f, -330f), size);
            h.photo = MakeButton(uiRoot, "Photo", font, rounded, new Vector2(0f, 1f), new Vector2(180f, -100f), size);
            h.toys = MakeButton(uiRoot, "Toys", font, rounded, new Vector2(0f, 1f), new Vector2(180f, -215f), size);

            // Flash overlay on its own canvas, so it still shows while the HUD is hidden for the capture.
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

            // Play controls (hidden until placed)
            h.playControls = Stretch(uiRoot, "PlayControls");
            var play = h.playControls.transform;

            // Joystick (bottom-left), shared by both modes
            var bg = MakeImage(play, "Joystick", knob, new Color(1f, 1f, 1f, 0.25f),
                               new Vector2(0f, 0f), new Vector2(300f, 380f), new Vector2(420f, 420f));
            var handle = MakeImage(bg.transform, "Handle", knob, new Color(1f, 1f, 1f, 0.7f),
                                   new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(180f, 180f));
            handle.GetComponent<Image>().raycastTarget = false;
            h.joystick = bg.AddComponent<VirtualJoystick>();
            h.joystick.handle = (RectTransform)handle.transform;

            // BOARD / LAND (bottom centre-ish, above the joystick)
            h.board = MakeButton(play, "BOARD", font, rounded, new Vector2(0f, 0f), new Vector2(300f, 720f), new Vector2(300f, 110f));
            h.boardLabel = h.board.GetComponentInChildren<Text>();

            // Ground controls (bottom-right)
            h.groundControls = Stretch(play, "GroundControls");
            var g = h.groundControls.transform;
            h.jump = MakeHoldButton(g, "JUMP", font, knob, new Vector2(-220f, 300f), 250f, false);
            h.attack = MakeHoldButton(g, "BUMP", font, knob, new Vector2(-480f, 220f), 180f, false);
            h.fire = MakeHoldButton(g, "FIRE", font, knob, new Vector2(-220f, 560f), 180f, false);
            h.roll = MakeHoldButton(g, "ROLL", font, knob, new Vector2(-460f, 450f), 165f, false);
            h.shield = MakeHoldButton(g, "SHIELD", font, knob, new Vector2(-220f, 780f), 165f, false);
            h.run = MakeHoldButton(g, "RUN", font, knob, new Vector2(-460f, 670f), 150f, true);

            // Flight controls (bottom-right)
            h.flightControls = Stretch(play, "FlightControls");
            var fl = h.flightControls.transform;
            h.up = MakeHoldButton(fl, "UP", font, knob, new Vector2(-220f, 540f), 210f, false);
            h.down = MakeHoldButton(fl, "DOWN", font, knob, new Vector2(-220f, 290f), 210f, false);
            h.boost = MakeHoldButton(fl, "BOOST", font, knob, new Vector2(-480f, 290f), 180f, false);
            h.flightFire = MakeHoldButton(fl, "FIRE", font, knob, new Vector2(-480f, 540f), 180f, false);
            h.flightControls.SetActive(false);

            return canvasGo;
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

        private static HoldButton MakeHoldButton(Transform parent, string label, Font font, Sprite sprite, Vector2 pos, float size, bool toggle)
        {
            var go = MakeImage(parent, label + " Button", sprite, new Color(1f, 1f, 1f, 0.35f), new Vector2(1f, 0f), pos, new Vector2(size, size));
            AddLabel(go.transform, label, font, Mathf.RoundToInt(size * 0.2f));
            var hb = go.AddComponent<HoldButton>();
            hb.toggle = toggle;
            return hb;
        }

        private static Button MakeButton(Transform parent, string label, Font font, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = MakeImage(parent, label + " Button", sprite, new Color(0f, 0f, 0f, 0.45f), anchor, pos, size);
            go.GetComponent<Image>().type = Image.Type.Sliced;
            AddLabel(go.transform, label, font, 44);
            return go.AddComponent<Button>();
        }

        private static void AddLabel(Transform parent, string text, Font font, int fontSize)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var t = go.GetComponent<Text>();
            t.text = text; t.font = font; t.fontSize = fontSize; t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter; t.color = Color.white; t.raycastTarget = false;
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

        private static void Report(string title, string message)
        {
            Debug.Log($"[CritterAR] {title}\n{message}");
            EditorUtility.DisplayDialog("CritterAR - " + title, message, "OK");
        }
    }
}
