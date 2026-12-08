#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using RealDrive;

namespace RealDrive.Editor
{
    /// <summary>
    /// Builds a polished, asset-free vertical slice so the project opens with a playable race scene.
    /// All generated meshes are placeholders and should later be replaced with production assets.
    /// </summary>
    public static class DemoSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/Bootstrap.unity";
        static readonly Color Asphalt = new Color(.075f, .085f, .105f);
        static readonly Color Blue = new Color(.025f, .22f, .82f);
        static readonly Color Red = new Color(.78f, .045f, .035f);
        static readonly Dictionary<string, Material> MaterialCache = new Dictionary<string, Material>();

        [MenuItem("Tools/REAL DRIVE/Create Demo Scene")]
        public static void CreateDemoScene()
        {
            EnsureGeneratedMeshFolder();
            MaterialCache.Clear();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            RenderSettings.ambientLight = new Color(.48f, .52f, .6f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(.62f, .7f, .78f);
            RenderSettings.fogDensity = .0012f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.53f, .57f, .65f);
            RenderSettings.reflectionIntensity = .65f;
            QualitySettings.shadowDistance = 85f;

            Light sun = Object.FindObjectOfType<Light>();
            if (sun != null)
            {
                sun.type = LightType.Directional;
                sun.intensity = 1.35f;
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = .78f;
                sun.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            }

            GameObject systems = new GameObject("REAL DRIVE - Game Systems");
            systems.AddComponent<TouchInput>();
            systems.AddComponent<AudioManager>();
            systems.AddComponent<MobileGameSettings>();
            systems.AddComponent<RaceWeatherController>();
            CareerProgression career = systems.AddComponent<CareerProgression>();

            // A broad ground plane keeps the landscape solid if a car leaves the asphalt.
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "World Ground";
            ground.isStatic = true;
            ground.transform.position = new Vector3(0f, -.34f, 230f);
            ground.transform.localScale = new Vector3(30f, 1f, 55f);
            ground.GetComponent<Renderer>().sharedMaterial = MakeMaterial(new Color(.13f,.23f,.15f), 0f, .95f);

            List<Vector3> centerline = BuildCenterline();
            BuildRoad(centerline);
            BuildTrackside(centerline);
            BuildGrandstands();
            BuildCitySilhouette();
            BuildCinematicEnvironment(centerline);

            int startIndex = 5;
            Vector3 start = centerline[startIndex];
            Vector3 forward = (centerline[startIndex + 1] - centerline[startIndex]).normalized;

            GameObject player = CreateCar("PLAYER - GT BLUE", start - Vector3.right * 2.2f, forward, Blue, true);
            player.AddComponent<VehicleRecovery>();
            player.AddComponent<PaintCustomization>();
            player.AddComponent<VehicleGarage>();
            GameObject rivalA = CreateCar("RIVAL 01 - GT RED", start - Vector3.right * 2.2f + Vector3.forward * -10f, forward, Red, false);
            GameObject rivalB = CreateCar("RIVAL 02 - GT SILVER", start + Vector3.right * 2.2f + Vector3.forward * -18f, forward, new Color(.58f, .64f, .7f), false);

            Transform[] waypoints = BuildWaypoints(centerline, 18);
            AttachAI(rivalA, waypoints, 152f);
            AttachAI(rivalB, waypoints, 145f);
            rivalA.GetComponent<WaypointDriver>().laneOffset = -2.4f;
            rivalB.GetComponent<WaypointDriver>().laneOffset = 2.4f;

            GameObject finish = CreateFinishGate(centerline[centerline.Count - 8], (centerline[centerline.Count - 7] - centerline[centerline.Count - 8]).normalized);
            Transform[] checkpoints = new Transform[3];
            int[] checkpointIndices = { centerline.Count / 4, centerline.Count / 2, (centerline.Count * 3) / 4 };
            for (int checkpointIndex = 0; checkpointIndex < checkpointIndices.Length; checkpointIndex++)
            {
                int pathIndex = checkpointIndices[checkpointIndex];
                Vector3 direction = (centerline[pathIndex + 1] - centerline[pathIndex]).normalized;
                checkpoints[checkpointIndex] = CreateCheckpointGate(centerline[pathIndex], direction, checkpointIndex + 1).transform;
            }

            Camera exterior = Camera.main;
            if (exterior != null)
            {
                exterior.tag = "MainCamera";
                exterior.transform.position = player.transform.TransformPoint(new Vector3(0f, 4.8f, -9.2f));
                exterior.transform.rotation = Quaternion.LookRotation(player.transform.position + Vector3.forward * 5f - exterior.transform.position);
                exterior.fieldOfView = 62f;
                SimpleFollowCamera follow = exterior.gameObject.AddComponent<SimpleFollowCamera>();
                follow.target = player.transform;
                follow.offset = new Vector3(0f, 4.8f, -9.2f);
                follow.baseFov = 62f;
                follow.speedFovBoost = 12f;
                follow.speedShake = .022f;
                CinematicRaceDirector director = exterior.gameObject.AddComponent<CinematicRaceDirector>();
                director.target = player.transform;
                director.raceCamera = exterior;
                director.followCamera = follow;
            }

            GameObject interiorObject = new GameObject("Cockpit Camera");
            interiorObject.transform.SetParent(player.transform, false);
            interiorObject.transform.localPosition = new Vector3(0f, 1.03f, .48f);
            interiorObject.transform.localRotation = Quaternion.Euler(2f, 0f, 0f);
            Camera interior = interiorObject.AddComponent<Camera>();
            interior.fieldOfView = 76f;
            AudioListener interiorListener = interiorObject.AddComponent<AudioListener>();
            interiorObject.SetActive(false);

            CameraSwitcher switcher = systems.AddComponent<CameraSwitcher>();
            switcher.exteriorCamera = exterior != null ? exterior.gameObject : null;
            switcher.interiorCamera = interiorObject;
            switcher.exteriorListener = exterior != null ? exterior.GetComponent<AudioListener>() : null;
            switcher.interiorListener = interiorListener;

            RaceManager race = systems.AddComponent<RaceManager>();
            race.player = player.transform;
            race.finishLine = finish.transform;
            race.checkpoints = checkpoints;
            race.opponents = new[] { rivalA.transform, rivalB.transform };
            race.career = career;
            CreateNitroPickups(centerline);
            CreateHUD(player.GetComponent<CarController>(), race, career);

            // Adds generated road materials, detailed roadside scenery, vehicle trim and audio assets.
            ProductionArtUpgrade.Apply();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("REAL DRIVE: cinematic sprint demo scene generated.");
        }

        static void EnsureGeneratedMeshFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Generated")) AssetDatabase.CreateFolder("Assets", "Generated");
            if (!AssetDatabase.IsValidFolder("Assets/Generated/Meshes")) AssetDatabase.CreateFolder("Assets/Generated", "Meshes");
        }

        static List<Vector3> BuildCenterline()
        {
            Vector3[] control =
            {
                new Vector3(0,0,0), new Vector3(0,0,55), new Vector3(13,0,95),
                new Vector3(28,0,135), new Vector3(25,0,180), new Vector3(5,0,218),
                new Vector3(-20,0,255), new Vector3(-27,0,300), new Vector3(-12,0,345),
                new Vector3(0,0,405), new Vector3(0,0,465)
            };
            List<Vector3> points = new List<Vector3>();
            for (int i = 0; i < control.Length - 1; i++)
            {
                Vector3 p0 = control[Mathf.Max(0, i - 1)];
                Vector3 p1 = control[i];
                Vector3 p2 = control[i + 1];
                Vector3 p3 = control[Mathf.Min(control.Length - 1, i + 2)];
                int steps = 12;
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps;
                    points.Add(Catmull(p0, p1, p2, p3, t));
                }
            }
            points.Add(control[control.Length - 1]);
            return points;
        }

        static Vector3 Catmull(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            return .5f * ((2f * p1) + (-p0 + p2) * t +
                (2f*p0 - 5f*p1 + 4f*p2 - p3) * t*t +
                (-p0 + 3f*p1 - 3f*p2 + p3) * t*t*t);
        }

        static void BuildRoad(List<Vector3> path)
        {
            float halfWidth = 8.2f;
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            List<Vector2> uv = new List<Vector2>();

            for (int i = 0; i < path.Count; i++)
            {
                Vector3 tangent = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;
                verts.Add(path[i] - side * halfWidth + Vector3.up * .02f);
                verts.Add(path[i] + side * halfWidth + Vector3.up * .02f);
                uv.Add(new Vector2(0, i * .12f));
                uv.Add(new Vector2(1, i * .12f));
                if (i < path.Count - 1)
                {
                    int n = i * 2;
                    tris.Add(n); tris.Add(n + 2); tris.Add(n + 1);
                    tris.Add(n + 1); tris.Add(n + 2); tris.Add(n + 3);
                }
            }

            Mesh roadMesh = new Mesh { name = "Generated Race Track Mesh" };
            roadMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            roadMesh.SetVertices(verts);
            roadMesh.SetTriangles(tris, 0);
            roadMesh.SetUVs(0, uv);
            roadMesh.RecalculateNormals();
            const string meshAssetPath = "Assets/Generated/Meshes/RaceTrackMesh.asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(meshAssetPath) != null) AssetDatabase.DeleteAsset(meshAssetPath);
            AssetDatabase.CreateAsset(roadMesh, meshAssetPath);
            roadMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshAssetPath);

            GameObject road = new GameObject("Race Track - Asphalt");
            road.isStatic = true;
            road.AddComponent<MeshFilter>().sharedMesh = roadMesh;
            road.AddComponent<MeshRenderer>().sharedMaterial = MakeMaterial(Asphalt, .12f, .72f);
            road.AddComponent<MeshCollider>().sharedMesh = roadMesh;

            // Painted edge lines and intermittent center dashes.
            for (int i = 0; i < path.Count - 2; i += 4)
            {
                Vector3 tangent = (path[i + 1] - path[i]).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;
                CreateCube("White Track Edge L", path[i] - side * 7.65f + Vector3.up * .055f,
                    new Vector3(.13f, .035f, 2.1f), Quaternion.LookRotation(tangent), Color.white);
                CreateCube("White Track Edge R", path[i] + side * 7.65f + Vector3.up * .055f,
                    new Vector3(.13f, .035f, 2.1f), Quaternion.LookRotation(tangent), Color.white);
                if (i % 12 == 0)
                    CreateCube("Center Dash", path[i] + Vector3.up * .06f,
                        new Vector3(.16f, .035f, 3.4f), Quaternion.LookRotation(tangent), new Color(.95f,.78f,.12f));
            }
        }

        static void BuildTrackside(List<Vector3> path)
        {
            Material railMat = MakeMaterial(new Color(.25f,.3f,.36f), .65f, .35f);
            for (int i = 3; i < path.Count - 3; i += 5)
            {
                Vector3 tangent = (path[i + 1] - path[i - 1]).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector3 p = path[i] + side * (sign * 9.1f) + Vector3.up * .9f;
                    GameObject rail = CreateCube("Safety Barrier", p, new Vector3(.35f, 1.5f, 5.5f), Quaternion.LookRotation(tangent), new Color(.25f,.3f,.36f));
                    rail.GetComponent<Renderer>().sharedMaterial = railMat;
                }
            }

            // Trees, lamps and sponsor boards provide scale and a readable racing environment.
            for (int i = 10; i < path.Count - 10; i += 13)
            {
                Vector3 tangent = (path[i + 1] - path[i - 1]).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector3 basePos = path[i] + side * (sign * 20f);
                    CreateTree(basePos);
                    if (i % 26 == 0) CreateLamp(basePos + side * (sign * 4f));
                }
            }
        }

        static void BuildGrandstands()
        {
            for (int row = 0; row < 6; row++)
            {
                CreateCube("Grandstand Tier", new Vector3(42f, row * .55f + .3f, 105f + row * 2f),
                    new Vector3(24f, .6f, 2f), Quaternion.identity, new Color(.16f,.2f,.27f));
            }
            for (int i = 0; i < 9; i++)
            {
                Color c = i % 3 == 0 ? Red : (i % 3 == 1 ? Color.white : Blue);
                CreateCube("Stand Seat Block", new Vector3(32f + (i % 3) * 9f, 2.1f, 112f + (i / 3) * 3f),
                    new Vector3(7f, .45f, 2f), Quaternion.identity, c);
            }
        }

        static void BuildCitySilhouette()
        {
            Random.InitState(2027);
            for (int i = 0; i < 28; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * Random.Range(55f, 95f);
                float z = Random.Range(20f, 430f);
                float h = Random.Range(18f, 58f);
                GameObject building = CreateCube("Distant City Building", new Vector3(x, h * .5f, z),
                    new Vector3(Random.Range(8f, 17f), h, Random.Range(9f, 20f)),
                    Quaternion.Euler(0, Random.Range(-4f, 4f), 0), new Color(.32f,.39f,.48f));
                building.GetComponent<Renderer>().sharedMaterial = MakeMaterial(new Color(.32f,.39f,.48f), .2f, .55f);
            }
        }

        static void CreateTree(Vector3 position)
        {
            CreateCylinder("Tree Trunk", position + Vector3.up * 1.1f, new Vector3(.45f, 2.2f, .45f), new Color(.22f,.13f,.07f));
            GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown.name = "Tree Crown";
            crown.isStatic = true;
            crown.transform.position = position + Vector3.up * 3.1f;
            crown.transform.localScale = new Vector3(3.2f, 4.1f, 3.2f);
            crown.GetComponent<Renderer>().sharedMaterial = MakeMaterial(new Color(.08f,.28f,.16f), 0f, .9f);
        }

        static void CreateLamp(Vector3 position)
        {
            CreateCylinder("Track Lamp Pole", position + Vector3.up * 4f, new Vector3(.12f, 8f, .12f), new Color(.18f,.2f,.23f));
            GameObject light = new GameObject("Track Lamp Light");
            light.transform.position = position + Vector3.up * 8f;
            Light l = light.AddComponent<Light>();
            l.type = LightType.Point; l.range = 16f; l.intensity = 1.2f;
        }

        static void BuildCinematicEnvironment(List<Vector3> path)
        {
            // A distant mountain skyline adds depth without expensive terrain meshes.
            Material mountainA = MakeMaterial(new Color(.19f, .24f, .31f), .05f, .9f);
            Material mountainB = MakeMaterial(new Color(.25f, .29f, .34f), .02f, .95f);
            for (int i = 0; i < 18; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * Random.Range(105f, 155f);
                float z = 8f + i * 25f;
                float h = Random.Range(28f, 68f);
                GameObject peak = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                peak.name = "Distant Mountain Ridge";
                peak.isStatic = true;
                peak.transform.position = new Vector3(x, h * .28f, z);
                peak.transform.localScale = new Vector3(Random.Range(28f, 48f), h, Random.Range(22f, 42f));
                peak.GetComponent<Renderer>().sharedMaterial = i % 2 == 0 ? mountainA : mountainB;
                Collider c = peak.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }

            // Track gantry, LED-style sponsor panels and start/finish lighting.
            for (int i = 0; i < path.Count - 1; i += 72)
            {
                Vector3 tangent = (path[i + 1] - path[i]).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;
                Vector3 center = path[i];
                CreateCube("Race Gantry Left Pillar", center - side * 9.2f + Vector3.up * 4.1f,
                    new Vector3(.55f, 8.2f, .65f), Quaternion.LookRotation(tangent), new Color(.07f,.09f,.13f));
                CreateCube("Race Gantry Right Pillar", center + side * 9.2f + Vector3.up * 4.1f,
                    new Vector3(.55f, 8.2f, .65f), Quaternion.LookRotation(tangent), new Color(.07f,.09f,.13f));
                CreateCube("Race Gantry Header", center + Vector3.up * 8.1f,
                    new Vector3(18.8f, .75f, .8f), Quaternion.LookRotation(tangent), new Color(.025f,.08f,.16f));
                for (int lamp = -3; lamp <= 3; lamp++)
                {
                    GameObject glow = new GameObject("Start Gantry LED");
                    glow.transform.position = center + Vector3.up * 7.55f + side * (lamp * 2.2f);
                    Light point = glow.AddComponent<Light>();
                    point.type = LightType.Point;
                    point.color = lamp % 2 == 0 ? new Color(1f,.08f,.035f) : new Color(.1f,.45f,1f);
                    point.range = 5f;
                    point.intensity = .75f;
                }
            }

            // More visual scale along the course: grandstand floodlights and colored barrier blocks.
            for (int i = 20; i < path.Count - 20; i += 24)
            {
                Vector3 tangent = (path[i + 1] - path[i - 1]).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector3 p = path[i] + side * (sign * 10.3f);
                    Color stripe = (i / 24) % 2 == 0 ? new Color(.9f,.08f,.035f) : Color.white;
                    CreateCube("Alternating Track Barrier", p + Vector3.up * .45f,
                        new Vector3(.5f,.9f,4.1f), Quaternion.LookRotation(tangent), stripe);
                }
            }

            // A few large light towers create a stronger night-race silhouette.
            for (int i = 30; i < path.Count - 30; i += 90)
            {
                Vector3 tangent = (path[i + 1] - path[i - 1]).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;
                Vector3 p = path[i] + side * 24f;
                CreateCylinder("Floodlight Tower", p + Vector3.up * 10f, new Vector3(.32f,20f,.32f), new Color(.12f,.15f,.19f));
                GameObject lamp = new GameObject("Cinematic Floodlight");
                lamp.transform.position = p + Vector3.up * 20f;
                Light l = lamp.AddComponent<Light>();
                l.type = LightType.Spot;
                l.range = 42f;
                l.spotAngle = 105f;
                l.intensity = 2.1f;
                l.color = new Color(.78f,.86f,1f);
                l.transform.rotation = Quaternion.LookRotation(Vector3.down);
            }
        }

        static Transform[] BuildWaypoints(List<Vector3> path, int stride)
        {
            List<Transform> result = new List<Transform>();
            GameObject root = new GameObject("AI Racing Line Waypoints");
            for (int i = 8; i < path.Count - 6; i += stride)
            {
                GameObject p = new GameObject("Racing Point " + result.Count);
                p.transform.position = path[i] + Vector3.up * .3f;
                p.transform.SetParent(root.transform);
                result.Add(p.transform);
            }
            return result.ToArray();
        }

        static void AttachAI(GameObject car, Transform[] points, float speed)
        {
            WaypointDriver ai = car.AddComponent<WaypointDriver>();
            ai.waypoints = points;
            ai.targetSpeedKmh = speed;
        }

        static GameObject CreateCar(string name, Vector3 position, Vector3 forward, Color color, bool player)
        {
            GameObject car = new GameObject(name);
            // WheelCollider centers sit 0.34 m above the chassis root; with a 0.38 m
            // tire radius this places the contact patch almost exactly on the road.
            car.transform.position = position + Vector3.up * .04f;
            car.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);

            Rigidbody rb = car.AddComponent<Rigidbody>();
            rb.mass = 1320f;
            rb.drag = .025f;
            rb.angularDrag = .55f;

            Material bodyMat = MakeMaterial(color, .62f, .24f);
            Material glassMat = MakeMaterial(new Color(.025f,.08f,.12f), .88f, .12f);
            Material rubberMat = MakeMaterial(new Color(.018f,.02f,.025f), .05f, .95f);
            Material metalMat = MakeMaterial(new Color(.38f,.42f,.47f), .8f, .28f);

            CreateCarPart(car.transform, "Sculpted Lower Body", new Vector3(0,.52f,0), new Vector3(1.95f,.48f,4.2f), bodyMat);
            CreateCarPart(car.transform, "Hood", new Vector3(0,.79f,1.18f), new Vector3(1.78f,.18f,1.35f), bodyMat);
            CreateCarPart(car.transform, "Cabin", new Vector3(0,1.03f,-.12f), new Vector3(1.52f,.72f,1.85f), glassMat);
            CreateCarPart(car.transform, "Front Bumper", new Vector3(0,.38f,2.12f), new Vector3(1.9f,.22f,.22f), metalMat);
            CreateCarPart(car.transform, "Rear Diffuser", new Vector3(0,.31f,-2.08f), new Vector3(1.65f,.22f,.25f), metalMat);
            CreateCarPart(car.transform, "Rear Wing", new Vector3(0,1.18f,-1.72f), new Vector3(2.05f,.08f,.34f), bodyMat);
            CreateCarPart(car.transform, "Wing Supports", new Vector3(0,1.02f,-1.72f), new Vector3(.12f,.3f,.12f), metalMat);

            Material headlightMat = MakeMaterial(new Color(.75f,.9f,1f), .8f, .18f, true);
            Material tailMat = MakeMaterial(new Color(.9f,.015f,.01f), .5f, .25f, true);
            CreateCarPart(car.transform, "Headlight L", new Vector3(-.68f,.68f,2.13f), new Vector3(.38f,.12f,.08f), headlightMat);
            CreateCarPart(car.transform, "Headlight R", new Vector3(.68f,.68f,2.13f), new Vector3(.38f,.12f,.08f), headlightMat);
            CreateCarPart(car.transform, "Tail Light L", new Vector3(-.68f,.68f,-2.12f), new Vector3(.42f,.13f,.08f), tailMat);
            CreateCarPart(car.transform, "Tail Light R", new Vector3(.68f,.68f,-2.12f), new Vector3(.42f,.13f,.08f), tailMat);

            WheelCollider[] colliders = new WheelCollider[4];
            Transform[] meshes = new Transform[4];
            Vector3[] offsets =
            {
                new Vector3(-.88f,.34f,1.32f), new Vector3(.88f,.34f,1.32f),
                new Vector3(-.88f,.34f,-1.32f), new Vector3(.88f,.34f,-1.32f)
            };

            for (int i = 0; i < 4; i++)
            {
                GameObject wheel = new GameObject("Wheel Collider " + i);
                wheel.transform.SetParent(car.transform, false);
                wheel.transform.localPosition = offsets[i];
                WheelCollider wc = wheel.AddComponent<WheelCollider>();
                wc.radius = .38f;
                wc.suspensionDistance = .22f;
                wc.mass = 24f;
                wc.wheelDampingRate = 1.35f;
                wc.forceAppPointDistance = .12f;
                JointSpring spring = wc.suspensionSpring;
                spring.spring = 39000f; spring.damper = 4700f; spring.targetPosition = .52f;
                wc.suspensionSpring = spring;
                WheelFrictionCurve forwardFriction = wc.forwardFriction;
                forwardFriction.extremumSlip = .4f; forwardFriction.extremumValue = 1f;
                forwardFriction.asymptoteSlip = .8f; forwardFriction.asymptoteValue = .75f;
                forwardFriction.stiffness = 1.35f; wc.forwardFriction = forwardFriction;
                WheelFrictionCurve sideFriction = wc.sidewaysFriction;
                sideFriction.extremumSlip = .22f; sideFriction.extremumValue = 1f;
                sideFriction.asymptoteSlip = .5f; sideFriction.asymptoteValue = .78f;
                sideFriction.stiffness = 1.45f; wc.sidewaysFriction = sideFriction;
                colliders[i] = wc;

                GameObject visualRoot = new GameObject("Wheel Visual Root");
                visualRoot.transform.SetParent(car.transform, false);
                visualRoot.transform.localPosition = offsets[i];
                meshes[i] = visualRoot.transform;

                // Keep the primitive cylinder's axle correction as a child so
                // WheelCollider.GetWorldPose can safely drive the root transform.
                GameObject tyre = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tyre.name = "Tyre";
                tyre.transform.SetParent(visualRoot.transform, false);
                tyre.transform.localRotation = Quaternion.Euler(0,0,90);
                tyre.transform.localScale = new Vector3(.76f,.23f,.76f);
                tyre.GetComponent<Renderer>().sharedMaterial = rubberMat;
                Collider tyreCollider = tyre.GetComponent<Collider>();
                if (tyreCollider != null) Object.DestroyImmediate(tyreCollider);

                GameObject hub = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                hub.name = "Alloy Hub";
                hub.transform.SetParent(visualRoot.transform, false);
                hub.transform.localRotation = Quaternion.Euler(0,0,90);
                hub.transform.localScale = new Vector3(.38f,.245f,.38f);
                hub.GetComponent<Renderer>().sharedMaterial = metalMat;
                Collider hubCollider = hub.GetComponent<Collider>();
                if (hubCollider != null) Object.DestroyImmediate(hubCollider);
            }

            CarController controller = car.AddComponent<CarController>();
            controller.wheels = colliders;
            controller.wheelMeshes = meshes;
            controller.usePlayerInput = player;
            controller.motorTorque = player ? 2500f : 2200f;
            controller.maxSpeedKmh = player ? 245f : 210f;
            car.AddComponent<RaceVisualEffects>();
            car.AddComponent<CarAudioRig>();
            car.AddComponent<VehicleLighting>();
            car.AddComponent<RaceImpactEffects>();
            car.AddComponent<VehicleDamageSystem>();
            return car;
        }

        static void CreateNitroPickups(List<Vector3> centerline)
        {
            if (centerline == null || centerline.Count < 12) return;
            Material pickupMaterial = MakeMaterial(new Color(.05f, .82f, 1f), .72f, .18f);
            if (pickupMaterial.HasProperty("_EmissionColor"))
            {
                pickupMaterial.EnableKeyword("_EMISSION");
                pickupMaterial.SetColor("_EmissionColor", new Color(.02f, .55f, 1f) * 2.4f);
            }
            float[] fractions = { .14f, .39f, .64f, .88f };
            for (int i = 0; i < fractions.Length; i++)
            {
                int index = Mathf.Clamp(Mathf.RoundToInt((centerline.Count - 1) * fractions[i]), 1, centerline.Count - 2);
                Vector3 direction = (centerline[index + 1] - centerline[index - 1]).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, direction).normalized;
                Vector3 position = centerline[index] + side * (i % 2 == 0 ? -1.15f : 1.15f) + Vector3.up * 1.35f;
                GameObject pickup = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                pickup.name = "Collectible Nitro Cell " + (i + 1);
                pickup.transform.position = position;
                pickup.transform.localScale = Vector3.one * .82f;
                pickup.GetComponent<Renderer>().sharedMaterial = pickupMaterial;
                SphereCollider trigger = pickup.GetComponent<SphereCollider>();
                trigger.isTrigger = true;
                pickup.AddComponent<NitroPickup>();
                GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = "Nitro Cell Halo";
                ring.transform.SetParent(pickup.transform, false);
                ring.transform.localPosition = Vector3.zero;
                ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                ring.transform.localScale = new Vector3(1.35f, .035f, 1.35f);
                ring.GetComponent<Renderer>().sharedMaterial = pickupMaterial;
                Collider ringCollider = ring.GetComponent<Collider>();
                if (ringCollider != null) Object.DestroyImmediate(ringCollider);
            }
        }

        static void CreateHUD(CarController car, RaceManager race, CareerProgression career)
        {
            GameObject canvasObject = new GameObject("REAL DRIVE MOBILE HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;

            if (Object.FindObjectOfType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            GameObject safeArea = new GameObject("Safe Area", typeof(RectTransform), typeof(MobileSafeArea));
            safeArea.transform.SetParent(canvasObject.transform, false);
            RectTransform safeRect = safeArea.GetComponent<RectTransform>();
            safeRect.anchorMin = Vector2.zero; safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = safeRect.offsetMax = Vector2.zero;

            Text brand = MakeText(safeArea.transform, "REAL DRIVE", new Vector2(.5f,.94f), new Vector2(460,58), 30, new Color(.68f,.86f,1f));
            brand.fontStyle = FontStyle.Bold;
            Text credit = MakeText(safeArea.transform, "AI DEVELOPMENT PARTNER  •  CHATGPT", new Vector2(.5f,.895f), new Vector2(600,30), 14, new Color(.72f,.78f,.86f));
            Text speed = MakeText(safeArea.transform, "000 KM/H", new Vector2(.5f,.79f), new Vector2(520,105), 66, Color.white);
            speed.fontStyle = FontStyle.Bold;
            Text gear = MakeText(safeArea.transform, "GEAR 1", new Vector2(.5f,.70f), new Vector2(230,42), 24, new Color(.98f,.82f,.35f));
            Text nitro = MakeText(safeArea.transform, "NITRO  100%", new Vector2(.5f,.655f), new Vector2(280,38), 20, new Color(.3f,.88f,1f));
            SpeedometerUI speedUI = canvasObject.AddComponent<SpeedometerUI>();
            speedUI.playerCar = car; speedUI.speedText = speed; speedUI.gearText = gear; speedUI.nitroText = nitro;

            race.statusText = MakeText(safeArea.transform, "3", new Vector2(.5f,.53f), new Vector2(300,90), 62, Color.white);
            race.timerText = MakeText(safeArea.transform, "00:00.0", new Vector2(.5f,.455f), new Vector2(260,45), 25, Color.white);
            race.checkpointText = MakeText(safeArea.transform, "CHECKPOINT 0/3", new Vector2(.5f,.405f), new Vector2(360,34), 18, new Color(.35f,.85f,1f));
            race.positionText = MakeText(safeArea.transform, "1 / 3", new Vector2(.5f,.355f), new Vector2(180,42), 27, new Color(1f,.82f,.34f));
            race.warningText = MakeText(safeArea.transform, "", new Vector2(.5f,.29f), new Vector2(360,42), 26, new Color(1f,.22f,.12f));
            race.warningText.fontStyle = FontStyle.Bold;
            race.challengeText = MakeText(safeArea.transform, "CHALLENGE  •  FINISH TOP 2  +150  |  UNDER 150s  +150", new Vector2(.5f,.245f), new Vector2(900,34), 16, new Color(.98f,.82f,.35f));
            race.challengeText.fontStyle = FontStyle.Bold;
            race.pickupText = MakeText(safeArea.transform, "", new Vector2(.5f,.205f), new Vector2(700,42), 24, new Color(.25f,.9f,1f));
            race.pickupText.fontStyle = FontStyle.Bold;
            career.careerText = MakeText(safeArea.transform, "CREDITS  0     WINS  0     BEST  --:--.-", new Vector2(.5f,.985f), new Vector2(780,32), 17, new Color(.82f,.9f,1f));
            career.resultText = MakeText(safeArea.transform, "", new Vector2(.5f,.59f), new Vector2(520,70), 23, new Color(.3f,1f,.72f));
            career.resultText.fontStyle = FontStyle.Bold;

            MakeButton(safeArea.transform, "PAUSE", new Vector2(.67f,.91f), new Vector2(125,76), TouchAction.Pause);
            MakeButton(safeArea.transform, "WEATHER", new Vector2(.80f,.91f), new Vector2(150,76), TouchAction.WeatherCycle);
            MakeButton(safeArea.transform, "CAM", new Vector2(.94f,.91f), new Vector2(115,76), TouchAction.CameraSwitch);
            MakeButton(safeArea.transform, "RECOVER", new Vector2(.5f,.17f), new Vector2(150,82), TouchAction.Recover);
            MakeButton(safeArea.transform, "ENGINE +", new Vector2(.12f,.91f), new Vector2(150,64), TouchAction.UpgradeEngine);
            MakeButton(safeArea.transform, "GRIP +", new Vector2(.27f,.91f), new Vector2(140,64), TouchAction.UpgradeGrip);
            MakeButton(safeArea.transform, "NITRO +", new Vector2(.42f,.91f), new Vector2(140,64), TouchAction.UpgradeNitro);
            MakeButton(safeArea.transform, "◀", new Vector2(.09f,.17f), new Vector2(150,150), TouchAction.Left);
            MakeButton(safeArea.transform, "▶", new Vector2(.25f,.17f), new Vector2(150,150), TouchAction.Right);
            MakeButton(safeArea.transform, "BRAKE", new Vector2(.76f,.17f), new Vector2(170,145), TouchAction.Brake);
            MakeButton(safeArea.transform, "GAS", new Vector2(.91f,.17f), new Vector2(170,145), TouchAction.Accelerator);
            MakeButton(safeArea.transform, "NITRO", new Vector2(.84f,.37f), new Vector2(145,88), TouchAction.Nitro);
            MakeText(safeArea.transform, "STEER", new Vector2(.17f,.31f), new Vector2(240,34), 16, new Color(.75f,.83f,.92f));
            CreatePauseOverlay(safeArea.transform, car.gameObject);
        }

        static void CreatePauseOverlay(Transform parent, GameObject playerCar)
        {
            GameObject overlay = new GameObject("Pause Overlay", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(parent, false);
            RectTransform rect = overlay.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(.5f, .5f); rect.anchorMax = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(700f, 650f); rect.anchoredPosition = Vector2.zero;
            Image background = overlay.GetComponent<Image>();
            background.color = new Color(.015f, .035f, .065f, .96f);
            PauseMenu menu = parent.gameObject.AddComponent<PauseMenu>();
            menu.panel = overlay;
            menu.paintShop = playerCar != null ? playerCar.GetComponent<PaintCustomization>() : null;
            menu.vehicleGarage = playerCar != null ? playerCar.GetComponent<VehicleGarage>() : null;
            Text heading = MakeText(overlay.transform, "PAUSED  •  RACE GARAGE", new Vector2(.5f,.93f), new Vector2(600,58), 38, Color.white);
            heading.fontStyle = FontStyle.Bold;
            Text carTitle = MakeText(overlay.transform, "VEHICLE SELECT  •  PERFORMANCE CLASS", new Vector2(.5f,.82f), new Vector2(600,34), 20, new Color(.35f,.85f,1f));
            carTitle.fontStyle = FontStyle.Bold;
            menu.vehicleLabel = MakeText(overlay.transform, "TRACK GT  •  1/3 UNLOCKED", new Vector2(.5f,.75f), new Vector2(520,34), 20, Color.white);
            Button previousCar = MakeMenuButton(overlay.transform, "< CAR", new Vector2(.25f,.66f), new Vector2(160,48));
            Button nextCar = MakeMenuButton(overlay.transform, "CAR >", new Vector2(.75f,.66f), new Vector2(160,48));
            Button buyCar = MakeMenuButton(overlay.transform, "UNLOCK NEXT VEHICLE", new Vector2(.5f,.57f), new Vector2(390,48));
            menu.vehicleMessage = MakeText(overlay.transform, "", new Vector2(.5f,.515f), new Vector2(520,28), 16, new Color(.4f,1f,.7f));
            Text paintTitle = MakeText(overlay.transform, "PAINT SHOP", new Vector2(.5f,.435f), new Vector2(520,30), 19, new Color(.35f,.85f,1f));
            paintTitle.fontStyle = FontStyle.Bold;
            menu.paintLabel = MakeText(overlay.transform, "RACING BLUE  •  1/8 UNLOCKED", new Vector2(.5f,.375f), new Vector2(520,30), 18, Color.white);
            Button previousPaint = MakeMenuButton(overlay.transform, "< PAINT", new Vector2(.25f,.29f), new Vector2(160,46));
            Button nextPaint = MakeMenuButton(overlay.transform, "PAINT >", new Vector2(.75f,.29f), new Vector2(160,46));
            Button buyPaint = MakeMenuButton(overlay.transform, "UNLOCK NEXT PAINT", new Vector2(.5f,.205f), new Vector2(390,46));
            menu.paintMessage = MakeText(overlay.transform, "", new Vector2(.5f,.15f), new Vector2(500,24), 15, new Color(.4f,1f,.7f));
            Button resume = MakeMenuButton(overlay.transform, "RESUME", new Vector2(.28f,.065f), new Vector2(240,46));
            Button restart = MakeMenuButton(overlay.transform, "RESTART", new Vector2(.72f,.065f), new Vector2(240,46));
            previousCar.onClick.AddListener(menu.VehiclePrevious);
            nextCar.onClick.AddListener(menu.VehicleNext);
            buyCar.onClick.AddListener(menu.BuyVehicle);
            previousPaint.onClick.AddListener(menu.PaintPrevious);
            nextPaint.onClick.AddListener(menu.PaintNext);
            buyPaint.onClick.AddListener(menu.BuyPaint);
            resume.onClick.AddListener(menu.Resume);
            restart.onClick.AddListener(menu.RestartRace);
            overlay.SetActive(false);
        }

        static Button MakeMenuButton(Transform parent, string label, Vector2 anchor, Vector2 size)
        {
            GameObject go = new GameObject("Menu Button - " + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor; rt.sizeDelta = size;
            Image image = go.GetComponent<Image>(); image.color = new Color(.04f,.36f,.58f,.98f);
            Button button = go.GetComponent<Button>();
            Text text = MakeText(go.transform, label, new Vector2(.5f,.5f), size, 30, Color.white);
            text.fontStyle = FontStyle.Bold; text.raycastTarget = false;
            return button;
        }

        static Text MakeText(Transform parent, string value, Vector2 anchor, Vector2 size, int fontSize, Color color)
        {
            GameObject go = new GameObject("HUD Text - " + value, typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor; rt.sizeDelta = size;
            Text text = go.GetComponent<Text>();
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = fontSize; text.alignment = TextAnchor.MiddleCenter; text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.GetComponent<Shadow>().effectDistance = new Vector2(2f,-2f);
            return text;
        }

        static void MakeButton(Transform parent, string label, Vector2 anchor, Vector2 size, TouchAction action)
        {
            GameObject go = new GameObject("Touch Button - " + label, typeof(RectTransform), typeof(Image), typeof(TouchButton));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor; rt.sizeDelta = size;
            Image image = go.GetComponent<Image>();
            image.color = new Color(.025f,.055f,.09f,.82f);
            image.raycastTarget = true;
            TouchButton touch = go.GetComponent<TouchButton>();
            touch.action = action;

            GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(go.transform, false);
            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero; labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            Text text = labelObject.GetComponent<Text>();
            text.text = label; text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = 28; text.alignment = TextAnchor.MiddleCenter; text.color = Color.white;
            text.raycastTarget = false;
        }

        static GameObject CreateCheckpointGate(Vector3 position, Vector3 forward, int number)
        {
            GameObject root = new GameObject("CHECKPOINT " + number);
            root.transform.position = position;
            root.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            Color gateColor = new Color(.05f, .72f, 1f);
            CreateCube("Checkpoint Left Pillar", position - root.transform.right * 7f + Vector3.up * 2.6f,
                new Vector3(.32f, 5.2f, .38f), root.transform.rotation, gateColor);
            CreateCube("Checkpoint Right Pillar", position + root.transform.right * 7f + Vector3.up * 2.6f,
                new Vector3(.32f, 5.2f, .38f), root.transform.rotation, gateColor);
            CreateCube("Checkpoint Header", position + Vector3.up * 5.15f,
                new Vector3(14.3f, .28f, .4f), root.transform.rotation, gateColor);
            return root;
        }

        static GameObject CreateFinishGate(Vector3 position, Vector3 forward)
        {
            GameObject root = new GameObject("FINISH GATE");
            root.transform.position = position;
            root.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            CreateCube("Finish Left Pillar", position + Vector3.left * 7f + Vector3.up * 3f,
                new Vector3(.7f,6f,.7f), root.transform.rotation, new Color(.08f,.12f,.18f));
            CreateCube("Finish Right Pillar", position + Vector3.right * 7f + Vector3.up * 3f,
                new Vector3(.7f,6f,.7f), root.transform.rotation, new Color(.08f,.12f,.18f));
            CreateCube("Finish Beam", position + Vector3.up * 5.8f,
                new Vector3(14.7f,.8f,.8f), root.transform.rotation, new Color(.02f,.24f,.52f));
            return root;
        }

        static GameObject CreateCarPart(Transform parent, string name, Vector3 localPosition, Vector3 scale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name; part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition; part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
            return part;
        }

        static GameObject CreateCube(string name, Vector3 position, Vector3 scale, Quaternion rotation, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.isStatic = true;
            go.name = name; go.transform.position = position; go.transform.localScale = scale; go.transform.rotation = rotation;
            go.GetComponent<Renderer>().sharedMaterial = MakeMaterial(color, .18f, .7f);
            return go;
        }

        static GameObject CreateCylinder(string name, Vector3 position, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.isStatic = true;
            go.name = name; go.transform.position = position; go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = MakeMaterial(color, 0f, .9f);
            return go;
        }

        static Material MakeMaterial(Color color, float metallic, float smoothness, bool emission = false)
        {
            string key = string.Format("{0:X2}{1:X2}{2:X2}{3:X2}_{4:F2}_{5:F2}_{6}",
                (byte)Mathf.RoundToInt(color.r * 255f), (byte)Mathf.RoundToInt(color.g * 255f),
                (byte)Mathf.RoundToInt(color.b * 255f), (byte)Mathf.RoundToInt(color.a * 255f),
                metallic, smoothness, emission);
            Material cached;
            if (MaterialCache.TryGetValue(key, out cached)) return cached;
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            Material mat = new Material(shader);
            mat.color = color;
            mat.enableInstancing = true;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (emission && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 1.5f);
            }
            MaterialCache.Add(key, mat);
            return mat;
        }
    }
}
#endif
