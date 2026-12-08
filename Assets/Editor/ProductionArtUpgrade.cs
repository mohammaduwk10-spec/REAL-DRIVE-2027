#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using RealDrive;

namespace RealDrive.Editor
{
    /// <summary>
    /// Adds a richer, deterministic procedural art/audio pass to the prototype.
    /// Generated audio is synthesized placeholder material, not a substitute for licensed recordings.
    /// </summary>
    public static class ProductionArtUpgrade
    {
        const string GeneratedRoot = "Assets/Generated";
        const string TextureRoot = GeneratedRoot + "/Textures";
        const string AudioRoot = GeneratedRoot + "/Audio";
        const string MeshRoot = GeneratedRoot + "/Meshes";
        static Material asphalt, shoulder, terrain, curbRed, curbWhite, foliageA, foliageB, rock, signMat, metal, glass;
        static Transform artRoot;

        public static void Apply()
        {
            GameObject oldRoot = GameObject.Find("REAL DRIVE - Production Art");
            if (oldRoot != null) UnityEngine.Object.DestroyImmediate(oldRoot);
            artRoot = new GameObject("REAL DRIVE - Production Art").transform;
            EnsureFolders();
            BuildMaterials();
            ApplySkyAndLighting();
            ApplyGroundSurface();
            ApplyRoadSurface();
            AddTracksideDetail();
            AddCinematicScenery();
            UpgradeCars();
            UpgradeHUD();
            GenerateAudioAssets();
            WireAudio();
            AttachCameraPolish();
            AttachCockpitAnimators();
            AttachDamageSystems();
            WorldExpansion.Apply();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("REAL DRIVE: production art pass, procedural textures and synthesized audio generated.");
        }

        [MenuItem("Tools/REAL DRIVE/Apply Production Art Upgrade")]
        public static void ApplyFromMenu() { Apply(); }

        static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder(GeneratedRoot)) AssetDatabase.CreateFolder("Assets", "Generated");
            if (!AssetDatabase.IsValidFolder(TextureRoot)) AssetDatabase.CreateFolder(GeneratedRoot, "Textures");
            if (!AssetDatabase.IsValidFolder(AudioRoot)) AssetDatabase.CreateFolder(GeneratedRoot, "Audio");
            if (!AssetDatabase.IsValidFolder(MeshRoot)) AssetDatabase.CreateFolder(GeneratedRoot, "Meshes");
        }

        static Material Mat(string name, Color color, float metallic, float smoothness)
        {
            string path = GeneratedRoot + "/" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                Shader s = Shader.Find("Standard");
                if (s == null) s = Shader.Find("Universal Render Pipeline/Lit");
                m = new Material(s);
                AssetDatabase.CreateAsset(m, path);
            }
            m.color = color;
            m.enableInstancing = true;
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void BuildMaterials()
        {
            asphalt = Mat("Asphalt_PBR_Procedural", Color.white, .12f, .68f);
            shoulder = Mat("Track_Shoulder", new Color(.24f,.25f,.25f), .05f, .35f);
            terrain = Mat("Grass_Terrain_Procedural", Color.white, 0f, .18f);
            terrain.mainTexture = CreateGrassTexture();
            if (terrain.HasProperty("_MainTex")) terrain.SetTextureScale("_MainTex", new Vector2(18f, 34f));
            curbRed = Mat("Kerb_Red", new Color(.82f,.035f,.025f), .12f, .42f);
            curbWhite = Mat("Kerb_White", new Color(.86f,.88f,.9f), .08f, .4f);
            foliageA = Mat("Foliage_Deep", new Color(.045f,.19f,.09f), 0f, .82f);
            foliageB = Mat("Foliage_Light", new Color(.12f,.3f,.12f), 0f, .78f);
            rock = Mat("Rock_Weathered", new Color(.29f,.3f,.28f), .02f, .72f);
            signMat = Mat("Sign_DeepBlue", new Color(.012f,.075f,.16f), .35f, .4f);
            metal = Mat("Brushed_Metal", new Color(.28f,.33f,.39f), .78f, .55f);
            glass = Mat("Tinted_Glass", new Color(.025f,.11f,.16f), .72f, .88f);
            Texture2D tex = CreateAsphaltTexture();
            asphalt.mainTexture = tex;
            if (asphalt.HasProperty("_MainTex")) asphalt.SetTextureScale("_MainTex", new Vector2(2.4f, 34f));
            EditorUtility.SetDirty(asphalt);
            EditorUtility.SetDirty(terrain);
        }

        static Texture2D CreateGrassTexture()
        {
            const string path = TextureRoot + "/Grass_Grain_512.png";
            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing == null)
            {
                const int size = 512;
                Texture2D t = new Texture2D(size, size, TextureFormat.RGB24, true, true);
                System.Random rng = new System.Random(519);
                Color[] pixels = new Color[size * size];
                for (int i = 0; i < pixels.Length; i++)
                {
                    float n = (float)rng.NextDouble();
                    float blade = (float)rng.NextDouble();
                    float g = .16f + n * .12f + (blade > .985f ? .12f : 0f);
                    pixels[i] = new Color(g * .55f, g, g * .48f, 1f);
                }
                t.SetPixels(pixels); t.Apply(true, false);
                File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), path), t.EncodeToPNG());
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Repeat; importer.filterMode = FilterMode.Trilinear; importer.anisoLevel = 8;
            importer.textureCompression = TextureImporterCompression.Compressed; importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Texture2D CreateAsphaltTexture()
        {
            const string path = TextureRoot + "/Asphalt_Grain_512.png";
            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing == null)
            {
                const int size = 512;
                Texture2D t = new Texture2D(size, size, TextureFormat.RGB24, true, true);
                t.name = "Asphalt Fine Aggregate";
                System.Random rng = new System.Random(82027);
                Color[] pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float n = (float)rng.NextDouble();
                    float grain = (float)rng.NextDouble();
                    float v = .105f + n * .055f + (grain > .992f ? .12f : 0f);
                    pixels[y * size + x] = new Color(v * .82f, v * .9f, v, 1f);
                }
                t.SetPixels(pixels); t.Apply(true, false);
                File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), path), t.EncodeToPNG());
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 8;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void ApplySkyAndLighting()
        {
            Shader sky = Shader.Find("Skybox/Procedural");
            if (sky != null)
            {
                const string skyPath = GeneratedRoot + "/REAL_DRIVE_Procedural_Sky.mat";
                Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
                if (skyMat == null) { skyMat = new Material(sky); AssetDatabase.CreateAsset(skyMat, skyPath); }
                skyMat.SetColor("_SkyTint", new Color(.58f,.68f,.82f));
                skyMat.SetColor("_GroundColor", new Color(.28f,.31f,.34f));
                skyMat.SetFloat("_AtmosphereThickness", 1.15f);
                skyMat.SetFloat("_Exposure", 1.18f);
                EditorUtility.SetDirty(skyMat);
                RenderSettings.skybox = skyMat;
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.48f,.57f,.7f);
            RenderSettings.ambientEquatorColor = new Color(.36f,.39f,.4f);
            RenderSettings.ambientGroundColor = new Color(.16f,.18f,.17f);
            RenderSettings.reflectionIntensity = .8f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.59f,.68f,.77f);
            RenderSettings.fogDensity = .00075f;
            QualitySettings.shadowDistance = 105f;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.antiAliasing = 2;
            Light[] lights = UnityEngine.Object.FindObjectsOfType<Light>();
            foreach (Light l in lights)
            {
                if (l.type == LightType.Directional)
                {
                    l.color = new Color(1f,.91f,.79f);
                    l.intensity = 1.42f;
                    l.shadows = LightShadows.Soft;
                    l.shadowStrength = .82f;
                    break;
                }
            }
        }

        static void ApplyGroundSurface()
        {
            GameObject ground = GameObject.Find("World Ground");
            if (ground == null) return;
            Renderer r = ground.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = terrain;
        }

        static void ApplyRoadSurface()
        {
            GameObject road = GameObject.Find("Race Track - Asphalt");
            if (road == null) return;
            MeshFilter mf = road.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return;
            road.GetComponent<MeshRenderer>().sharedMaterial = asphalt;
            Vector3[] v = mf.sharedMesh.vertices;
            if (v.Length < 4) return;
            Vector3[] shoulderVerts = new Vector3[v.Length * 2];
            int[] tris = new int[(v.Length / 2 - 1) * 12];
            int ti = 0;
            for (int i = 0; i < v.Length / 2; i++)
            {
                Vector3 left = v[i * 2], right = v[i * 2 + 1];
                Vector3 tangent = (v[Mathf.Min(v.Length - 1, i * 2 + 3)] - v[Mathf.Max(0, i * 2 - 1)]).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;
                shoulderVerts[i * 4] = left;
                shoulderVerts[i * 4 + 1] = left - side * 4.3f;
                shoulderVerts[i * 4 + 2] = right;
                shoulderVerts[i * 4 + 3] = right + side * 4.3f;
                if (i < v.Length / 2 - 1)
                {
                    int b = i * 4;
                    AddQuad(tris, ref ti, b, b + 4, b + 1, b + 1, b + 4, b + 5);
                    AddQuad(tris, ref ti, b + 2, b + 3, b + 6, b + 3, b + 7, b + 6);
                }
            }
            // The shoulder strips use two submeshes for asphalt edge and gravel verge.
            const string meshPath = MeshRoot + "/RoadShoulderMesh.asset";
            Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (m == null)
            {
                m = new Mesh { name = "Road Shoulder Mesh" };
                AssetDatabase.CreateAsset(m, meshPath);
            }
            else m.Clear();
            m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.vertices = shoulderVerts;
            m.triangles = tris;
            m.RecalculateNormals();
            EditorUtility.SetDirty(m);
            GameObject verge = new GameObject("Continuous Roadside Gravel Shoulders");
            verge.isStatic = true;
            verge.AddComponent<MeshFilter>().sharedMesh = m;
            verge.AddComponent<MeshRenderer>().sharedMaterial = shoulder;
            verge.transform.SetParent(artRoot, true);
        }

        static void AddQuad(int[] a, ref int i, int a0, int a1, int a2, int b0, int b1, int b2)
        { a[i++] = a0; a[i++] = a1; a[i++] = a2; a[i++] = b0; a[i++] = b1; a[i++] = b2; }

        static void AddTracksideDetail()
        {
            GameObject road = GameObject.Find("Race Track - Asphalt");
            if (road == null) return;
            Mesh mesh = road.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] v = mesh.vertices;
            System.Random rng = new System.Random(44118);
            for (int i = 12; i < v.Length / 2 - 12; i += 15)
            {
                Vector3 left = v[i * 2], right = v[i * 2 + 1];
                Vector3 tangent = (v[Mathf.Min(v.Length - 1, i * 2 + 3)] - v[Mathf.Max(0, i * 2 - 1)]).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 edge = s < 0 ? left : right;
                    Vector3 p = edge + side * (s * .5f);
                    if (i % 30 == 12) CreateCurb(p, tangent, s);
                    if (i % 45 == 12)
                    {
                        float offset = 11f + (float)rng.NextDouble() * 7f;
                        Vector3 vegetation = edge + side * (s * offset);
                        CreateBushCluster(vegetation, rng);
                        if (i % 90 == 12) CreateRoadSign(edge + side * (s * 8.2f), tangent, s, i);
                    }
                }
            }
            AddRoadMarkings(v);
            AddCloudBanks();
        }

        static void CreateCurb(Vector3 p, Vector3 tangent, int sideSign)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = "Raised Red White Racing Kerb";
            g.transform.position = p + Vector3.up * .11f;
            g.transform.rotation = Quaternion.LookRotation(tangent);
            g.transform.localScale = new Vector3(1.15f,.16f,2.8f);
            g.GetComponent<Renderer>().sharedMaterial = (Mathf.FloorToInt(p.z / 3f) % 2 == 0) ? curbRed : curbWhite;
            RemoveCollider(g);
            g.isStatic = true;
            g.transform.SetParent(artRoot, true);
        }

        static void CreateBushCluster(Vector3 p, System.Random rng)
        {
            int count = 2 + rng.Next(0, 3);
            for (int n = 0; n < count; n++)
            {
                float scale = .75f + (float)rng.NextDouble() * 1.25f;
                GameObject b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                b.name = "Layered Roadside Shrub";
                b.transform.position = p + new Vector3(((float)rng.NextDouble() - .5f) * 3f, scale * .5f, ((float)rng.NextDouble() - .5f) * 3f);
                b.transform.localScale = new Vector3(scale * 1.5f, scale, scale * 1.25f);
                b.GetComponent<Renderer>().sharedMaterial = rng.Next(0, 2) == 0 ? foliageA : foliageB;
                RemoveCollider(b); b.isStatic = true;
                b.transform.SetParent(artRoot, true);
            }
            if (rng.Next(0, 3) == 0)
            {
                GameObject boulder = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                boulder.name = "Roadside Weathered Boulder";
                boulder.transform.position = p + new Vector3(2f, .6f, -1.5f);
                boulder.transform.localScale = new Vector3(2.8f, 1.2f, 2.1f);
                boulder.GetComponent<Renderer>().sharedMaterial = rock;
                RemoveCollider(boulder); boulder.isStatic = true;
                boulder.transform.SetParent(artRoot, true);
            }
        }

        static void CreateRoadSign(Vector3 p, Vector3 tangent, int side, int index)
        {
            Quaternion rot = Quaternion.LookRotation(tangent);
            GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "Road Sign Post";
            pole.transform.position = p + Vector3.up * 2.2f;
            pole.transform.rotation = rot;
            pole.transform.localScale = new Vector3(.09f, 2.2f, .09f);
            pole.GetComponent<Renderer>().sharedMaterial = metal; RemoveCollider(pole); pole.isStatic = true;
            pole.transform.SetParent(artRoot, true);
            GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "Trackside Distance Board";
            board.transform.position = p + Vector3.up * 4.05f + rot * Vector3.right * (side * .45f);
            board.transform.rotation = rot;
            board.transform.localScale = new Vector3(1.65f, .95f, .12f);
            board.GetComponent<Renderer>().sharedMaterial = signMat; RemoveCollider(board); board.isStatic = true;
            board.transform.SetParent(artRoot, true);
        }

        static void AddRoadMarkings(Vector3[] v)
        {
            for (int i = 20; i < v.Length / 2 - 2; i += 10)
            {
                Vector3 tangent = (v[i * 2 + 3] - v[i * 2 - 1]).normalized;
                for (int sideIndex = 0; sideIndex < 2; sideIndex++)
                {
                    Vector3 edge = v[i * 2 + sideIndex] + Vector3.up * .055f;
                    GameObject stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    stripe.name = "Reflective Road Edge Stripe";
                    stripe.transform.position = edge;
                    stripe.transform.rotation = Quaternion.LookRotation(tangent);
                    stripe.transform.localScale = new Vector3(.12f,.025f,2.3f);
                    stripe.GetComponent<Renderer>().sharedMaterial = curbWhite;
                    RemoveCollider(stripe); stripe.isStatic = true;
                    stripe.transform.SetParent(artRoot, true);
                }
            }
        }

        static void AddCloudBanks()
        {
            Material cloud = Mat("HighAltitude_Cloud", new Color(.88f,.91f,.95f), 0f, .15f);
            System.Random r = new System.Random(20261208);
            for (int i = 0; i < 12; i++)
            {
                GameObject c = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                c.name = "Distant Soft Cloud Bank";
                c.transform.position = new Vector3(-150f + (float)r.NextDouble() * 300f, 95f + (float)r.NextDouble() * 35f, 20f + i * 38f);
                c.transform.localScale = new Vector3(35f + (float)r.NextDouble() * 30f, 7f + (float)r.NextDouble() * 9f, 17f + (float)r.NextDouble() * 20f);
                c.GetComponent<Renderer>().sharedMaterial = cloud;
                RemoveCollider(c); c.isStatic = true;
                c.transform.SetParent(artRoot, true);
            }
        }


        static void AddCinematicScenery()
        {
            GameObject road = GameObject.Find("Race Track - Asphalt");
            if (road == null) return;
            MeshFilter mf = road.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return;
            Vector3[] v = mf.sharedMesh.vertices;
            Material trunk = Mat("Tree_Bark_Warm", new Color(.19f,.105f,.055f), .02f, .22f);
            Material pineA = Mat("Pine_Deep_Green", new Color(.025f,.12f,.075f), 0f, .24f);
            Material pineB = Mat("Pine_Mid_Green", new Color(.055f,.2f,.11f), 0f, .28f);
            Material banner = Mat("Trackside_Emissive_Blue", new Color(.025f,.18f,.32f), .35f, .7f);
            if (banner.HasProperty("_EmissionColor")) { banner.EnableKeyword("_EMISSION"); banner.SetColor("_EmissionColor", new Color(.015f,.22f,.55f)); }
            for (int i = 24; i < v.Length / 2 - 24; i += 30)
            {
                Vector3 left = v[i * 2], right = v[i * 2 + 1];
                Vector3 tangent = (v[Mathf.Min(v.Length - 1, i * 2 + 3)] - v[Mathf.Max(0, i * 2 - 1)]).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector3 edge = sign < 0 ? left : right;
                    Vector3 treePos = edge + side * (sign * (19f + (i % 3) * 2.5f));
                    float h = 5.5f + (i % 4) * .65f;
                    GameObject stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    stem.name = "Cinematic Pine Trunk"; stem.transform.position = treePos + Vector3.up * (h * .25f);
                    stem.transform.localScale = new Vector3(.42f, h * .25f, .42f); stem.GetComponent<Renderer>().sharedMaterial = trunk;
                    RemoveCollider(stem); stem.isStatic = true; stem.transform.SetParent(artRoot, true);
                    for (int tier = 0; tier < 3; tier++)
                    {
                        GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        crown.name = "Layered Low Poly Pine Crown";
                        crown.transform.position = treePos + Vector3.up * (h * (.43f + tier * .19f));
                        float radius = 2.5f - tier * .58f;
                        crown.transform.localScale = new Vector3(radius, h * .17f, radius);
                        crown.GetComponent<Renderer>().sharedMaterial = tier % 2 == 0 ? pineA : pineB;
                        RemoveCollider(crown); crown.isStatic = true; crown.transform.SetParent(artRoot, true);
                    }
                    if (i % 60 == 24)
                    {
                        GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        panel.name = "Illuminated Trackside Sponsor Panel";
                        panel.transform.position = edge + side * (sign * 10.5f) + Vector3.up * 2.25f;
                        panel.transform.rotation = Quaternion.LookRotation(tangent);
                        panel.transform.localScale = new Vector3(4.8f, 1.55f, .16f);
                        panel.GetComponent<Renderer>().sharedMaterial = banner;
                        RemoveCollider(panel); panel.isStatic = true; panel.transform.SetParent(artRoot, true);
                    }
                }
            }
        }

        static void AttachCameraPolish()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            CinematicCameraPolish polish = cam.GetComponent<CinematicCameraPolish>();
            if (polish == null) polish = cam.gameObject.AddComponent<CinematicCameraPolish>();
            SimpleFollowCamera follow = cam.GetComponent<SimpleFollowCamera>();
            if (follow != null && follow.target != null) polish.target = follow.target.GetComponent<CarController>();
            EditorUtility.SetDirty(polish);
        }

        static void UpgradeHUD()
        {
            GameObject canvasObject = GameObject.Find("REAL DRIVE MOBILE HUD");
            if (canvasObject == null) return;
            Transform safe = canvasObject.transform.Find("Safe Area");
            if (safe == null || safe.Find("Production HUD Panels") != null) return;
            GameObject root = new GameObject("Production HUD Panels", typeof(RectTransform));
            root.transform.SetParent(safe, false);
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero; rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = rootRect.offsetMax = Vector2.zero;
            root.transform.SetAsFirstSibling();
            CreateHudPanel(root.transform, "Speed Cluster Glass", new Vector2(.5f,.72f), new Vector2(620f,310f), new Color(.008f,.025f,.05f,.62f));
            CreateHudPanel(root.transform, "Steering Control Glass", new Vector2(.17f,.17f), new Vector2(420f,250f), new Color(.008f,.025f,.05f,.42f));
            CreateHudPanel(root.transform, "Throttle Control Glass", new Vector2(.84f,.17f), new Vector2(390f,250f), new Color(.008f,.025f,.05f,.42f));
            CreateHudPanel(root.transform, "Race Status Glass", new Vector2(.5f,.46f), new Vector2(420f,260f), new Color(.008f,.025f,.05f,.28f));
            Text tag = new GameObject("HUD World Tour Label", typeof(RectTransform), typeof(Text), typeof(Shadow)).GetComponent<Text>();
            tag.transform.SetParent(safe, false);
            RectTransform tr = tag.rectTransform; tr.anchorMin = tr.anchorMax = new Vector2(.5f,.985f); tr.sizeDelta = new Vector2(500f,28f);
            tag.text = "WORLD TOUR  /  CINEMATIC SERIES";
            tag.font = Resources.GetBuiltinResource<Font>("Arial.ttf"); tag.fontSize = 14; tag.fontStyle = FontStyle.Bold;
            tag.alignment = TextAnchor.MiddleCenter; tag.color = new Color(.45f,.75f,1f);
            tag.raycastTarget = false;
        }

        static void CreateHudPanel(Transform parent, string name, Vector2 anchor, Vector2 size, Color color)
        {
            GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline));
            panel.transform.SetParent(parent, false);
            RectTransform rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor; rt.sizeDelta = size;
            Image image = panel.GetComponent<Image>(); image.color = color; image.raycastTarget = false;
            Outline outline = panel.GetComponent<Outline>(); outline.effectColor = new Color(.12f,.55f,.9f,.42f); outline.effectDistance = new Vector2(1.5f,-1.5f);
            panel.transform.SetAsFirstSibling();
        }

        static void UpgradeCars()
        {
            CarController[] cars = UnityEngine.Object.FindObjectsOfType<CarController>();
            Material carbon = Mat("Forged_Carbon_Fiber", new Color(.018f,.023f,.03f), .62f, .72f);
            Material alloy = Mat("Machined_Alloy", new Color(.48f,.54f,.61f), .88f, .82f);
            Material darkMetal = Mat("Brake_Disc_Steel", new Color(.12f,.14f,.16f), .82f, .48f);
            Material caliper = Mat("Performance_Caliper_Red", new Color(.72f,.025f,.018f), .48f, .62f);
            Material lamp = Mat("LED_Light_White", new Color(.72f,.88f,1f), .25f, .88f);
            Material redLamp = Mat("LED_Light_Red", new Color(.8f,.012f,.008f), .25f, .72f);
            if (lamp.HasProperty("_EmissionColor")) { lamp.EnableKeyword("_EMISSION"); lamp.SetColor("_EmissionColor", new Color(.48f,.72f,1f)*1.8f); }
            if (redLamp.HasProperty("_EmissionColor")) { redLamp.EnableKeyword("_EMISSION"); redLamp.SetColor("_EmissionColor", new Color(1f,.012f,.006f)*1.6f); }
            Material black = Mat("Tire_Sidewall_Detail", new Color(.025f,.028f,.03f), .08f, .3f);
            Material interior = Mat("Cabin_Interior_Leather", new Color(.045f,.055f,.065f), .12f, .42f);
            Material seatAccent = Mat("Cabin_Seat_Accent", new Color(.48f,.035f,.022f), .18f, .5f);
            Material display = Mat("Cabin_Digital_Display", new Color(.015f,.42f,.62f), .25f, .72f);
            if (display.HasProperty("_EmissionColor")) { display.EnableKeyword("_EMISSION"); display.SetColor("_EmissionColor", new Color(.02f,.42f,.85f)*1.5f); }
            Material clearGlass = Mat("Cabin_Glass_Transparent", new Color(.12f,.22f,.29f,.22f), .72f, .9f);
            // Standard shader transparent mode: retain reflections while allowing the cockpit to be seen.
            if (clearGlass.HasProperty("_Mode")) clearGlass.SetFloat("_Mode", 3f);
            if (clearGlass.HasProperty("_SrcBlend")) clearGlass.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (clearGlass.HasProperty("_DstBlend")) clearGlass.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (clearGlass.HasProperty("_ZWrite")) clearGlass.SetInt("_ZWrite", 0);
            clearGlass.DisableKeyword("_ALPHATEST_ON"); clearGlass.EnableKeyword("_ALPHABLEND_ON"); clearGlass.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            clearGlass.renderQueue = 3000;

            foreach (CarController car in cars)
            {
                Transform root = car.transform;
                if (root.Find("Production Detail Group") != null) continue;
                GameObject group = new GameObject("Production Detail Group");
                group.transform.SetParent(root, false);
                Material body = null;
                Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
                foreach (Renderer r in renderers)
                    if (r.name == "Sculpted Lower Body") { body = r.sharedMaterial; break; }
                if (body == null) body = Mat("Carbon_Fiber_Detail", new Color(.025f,.03f,.04f), .55f, .55f);

                // Turn the original opaque cabin block into a tinted transparent canopy and build a visible cockpit.
                Transform cabin = FindDeep(root, "Cabin");
                if (cabin != null)
                {
                    Renderer cabinRenderer = cabin.GetComponent<Renderer>();
                    if (cabinRenderer != null) cabinRenderer.sharedMaterial = clearGlass;
                    BuildCockpit(group.transform, interior, seatAccent, carbon, alloy, display);
                }

                // Aerodynamic package and sharper front/rear fascia.
                Part(group.transform, "Front Carbon Splitter", new Vector3(0,.29f,2.25f), new Vector3(2.02f,.075f,.38f), carbon);
                Part(group.transform, "Left Aerodynamic Side Skirt", new Vector3(-.97f,.34f,0), new Vector3(.12f,.17f,2.92f), carbon);
                Part(group.transform, "Right Aerodynamic Side Skirt", new Vector3(.97f,.34f,0), new Vector3(.12f,.17f,2.92f), carbon);
                Part(group.transform, "Front Lower Grille", new Vector3(0,.47f,2.245f), new Vector3(.96f,.14f,.035f), carbon);
                for (int slat=-3; slat<=3; slat++)
                    Part(group.transform, "Grille Vertical Slat", new Vector3(slat*.13f,.47f,2.267f), new Vector3(.025f,.12f,.012f), alloy);
                Part(group.transform, "Left Side Mirror", new Vector3(-.84f,1.18f,.58f), new Vector3(.25f,.13f,.34f), body);
                Part(group.transform, "Right Side Mirror", new Vector3(.84f,1.18f,.58f), new Vector3(.25f,.13f,.34f), body);
                for (int vent=-1; vent<=1; vent++)
                    Part(group.transform, "Hood Heat Extractor", new Vector3(vent*.34f,.895f,1.04f), new Vector3(.075f,.026f,.48f), carbon);
                Part(group.transform, "Rear Diffuser Center Fin", new Vector3(0,.24f,-2.2f), new Vector3(.08f,.19f,.46f), alloy);
                for (int fin=-3; fin<=3; fin++)
                    Part(group.transform, "Rear Diffuser Vane", new Vector3(fin*.19f,.24f,-2.18f), new Vector3(.035f,.14f,.38f), carbon);
                Part(group.transform, "Roof Racing Blade", new Vector3(0,1.405f,-.05f), new Vector3(.12f,.018f,.92f), carbon);
                Part(group.transform, "Front Hood Accent Left", new Vector3(-.48f,.892f,1.15f), new Vector3(.035f,.018f,1.1f), carbon);
                Part(group.transform, "Front Hood Accent Right", new Vector3(.48f,.892f,1.15f), new Vector3(.035f,.018f,1.1f), carbon);
                Color liveryColor = Color.Lerp(body.color, Color.white, .42f);
                Material livery = Mat("Livery_" + car.name.Replace(" ", "_").Replace("-", "_"), liveryColor, .42f, .58f);
                Part(group.transform, "Left Racing Door Stripe", new Vector3(-.994f,.67f,-.08f), new Vector3(.025f,.095f,1.12f), livery);
                Part(group.transform, "Right Racing Door Stripe", new Vector3(.994f,.67f,-.08f), new Vector3(.025f,.095f,1.12f), livery);

                // Window framing, door shut lines and side air outlets.
                Part(group.transform, "Left A Pillar", new Vector3(-.69f,1.12f,.72f), new Vector3(.075f,.63f,.11f), carbon);
                Part(group.transform, "Right A Pillar", new Vector3(.69f,1.12f,.72f), new Vector3(.075f,.63f,.11f), carbon);
                Part(group.transform, "Left B Pillar", new Vector3(-.755f,1.12f,-.25f), new Vector3(.065f,.58f,.09f), carbon);
                Part(group.transform, "Right B Pillar", new Vector3(.755f,1.12f,-.25f), new Vector3(.065f,.58f,.09f), carbon);
                Part(group.transform, "Left Door Accent", new Vector3(-.984f,.62f,-.05f), new Vector3(.018f,.018f,1.12f), alloy);
                Part(group.transform, "Right Door Accent", new Vector3(.984f,.62f,-.05f), new Vector3(.018f,.018f,1.12f), alloy);
                Part(group.transform, "Left Fender Vent", new Vector3(-.985f,.72f,1.02f), new Vector3(.025f,.22f,.42f), carbon);
                Part(group.transform, "Right Fender Vent", new Vector3(.985f,.72f,1.02f), new Vector3(.025f,.22f,.42f), carbon);

                // Twin exhaust outlets and LED details.
                for (int side=-1; side<=1; side+=2)
                {
                    CylinderPart(group.transform, "Titanium Exhaust Tip", new Vector3(side*.55f,.31f,-2.22f), new Vector3(.16f,.16f,.28f), alloy, new Vector3(90f,0,0));
                    Part(group.transform, "Rear LED Segment", new Vector3(side*.67f,.69f,-2.17f), new Vector3(.46f,.045f,.035f), redLamp);
                    Part(group.transform, "Front LED Signature", new Vector3(side*.68f,.72f,2.18f), new Vector3(.34f,.035f,.035f), lamp);
                }

                // Build detailed alloy wheels and visible brake hardware around the existing WheelCollider poses.
                Transform[] wheelRoots = new Transform[4];
                for (int w=0; w<4; w++)
                {
                    Transform wheelRoot = root.Find("Wheel Visual Root");
                    if (car.wheelMeshes != null && w < car.wheelMeshes.Length) wheelRoot = car.wheelMeshes[w];
                    if (wheelRoot == null) continue;
                    wheelRoots[w] = wheelRoot;
                    if (wheelRoot.Find("Performance Wheel Detail") != null) continue;
                    GameObject wheelDetail = new GameObject("Performance Wheel Detail");
                    wheelDetail.transform.SetParent(wheelRoot, false);
                    for (int side=-1; side<=1; side+=2)
                    {
                        CylinderPart(wheelDetail.transform, "Ventilated Brake Rotor", new Vector3(side*.105f,0,0), new Vector3(.57f,.035f,.57f), darkMetal, new Vector3(0,0,90f));
                        CylinderPart(wheelDetail.transform, "Center Lock Hub", new Vector3(side*.145f,0,0), new Vector3(.19f,.055f,.19f), alloy, new Vector3(0,0,90f));
                        for (int spoke=0; spoke<6; spoke++)
                        {
                            GameObject spokeObj = Part(wheelDetail.transform, "Forged Alloy Spoke", new Vector3(side*.151f,0,0), new Vector3(.035f,.31f,.065f), alloy);
                            spokeObj.transform.localRotation = Quaternion.Euler(spoke*60f,0,0);
                        }
                        Part(wheelDetail.transform, "Brake Caliper", new Vector3(side*.105f,.22f,.02f), new Vector3(.09f,.18f,.13f), caliper);
                        for (int lug=0; lug<5; lug++)
                        {
                            float a = lug*Mathf.PI*2f/5f;
                            CylinderPart(wheelDetail.transform, "Wheel Lug", new Vector3(side*.18f,Mathf.Sin(a)*.105f,Mathf.Cos(a)*.105f), new Vector3(.025f,.025f,.025f), black, new Vector3(0,0,90f));
                        }
                    }
                }
            }
        }

        static Transform FindDeep(Transform root, string target)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.name == target) return child;
                Transform found = FindDeep(child, target);
                if (found != null) return found;
            }
            return null;
        }

        static void BuildCockpit(Transform parent, Material upholstery, Material accent, Material carbon, Material alloy, Material screen)
        {
            // Dashboard and center tunnel sit behind the front hood line, inside the canopy.
            Part(parent, "Cockpit Dashboard", new Vector3(0,.91f,.57f), new Vector3(1.34f,.18f,.34f), upholstery);
            Part(parent, "Center Console", new Vector3(0,.69f,-.12f), new Vector3(.34f,.13f,1.05f), carbon);
            Part(parent, "Digital Instrument Cluster", new Vector3(0,1.025f,.49f), new Vector3(.48f,.13f,.035f), screen);
            Part(parent, "Passenger Display", new Vector3(.48f,1.015f,.48f), new Vector3(.28f,.075f,.025f), screen);
            for (int side=-1; side<=1; side+=2)
            {
                float x = side*.43f;
                Part(parent, side < 0 ? "Driver Racing Seat" : "Passenger Racing Seat", new Vector3(x,.78f,-.47f), new Vector3(.48f,.22f,.62f), upholstery);
                Part(parent, side < 0 ? "Driver Seat Back" : "Passenger Seat Back", new Vector3(x,1.02f,-.68f), new Vector3(.49f,.58f,.2f), upholstery);
                Part(parent, side < 0 ? "Driver Seat Shoulder Pad" : "Passenger Seat Shoulder Pad", new Vector3(x,1.06f,-.68f), new Vector3(.51f,.13f,.22f), accent);
                Part(parent, side < 0 ? "Driver Headrest" : "Passenger Headrest", new Vector3(x,1.34f,-.68f), new Vector3(.28f,.16f,.16f), accent);
                Part(parent, "Cockpit Door Armrest", new Vector3(side*.68f,.78f,-.12f), new Vector3(.09f,.12f,.92f), upholstery);
            }
            // Animated steering assembly and a stylized driver silhouette visible through the canopy.
            GameObject wheelPivot = new GameObject("Steering Wheel Pivot");
            wheelPivot.transform.SetParent(parent, false);
            wheelPivot.transform.localPosition = new Vector3(-.43f,.99f,.24f);
            CylinderPart(wheelPivot.transform, "Steering Wheel Rim", Vector3.zero, new Vector3(.34f,.045f,.34f), carbon, new Vector3(90f,0,0));
            CylinderPart(wheelPivot.transform, "Steering Wheel Hub", new Vector3(0,0,-.035f), new Vector3(.12f,.055f,.12f), alloy, new Vector3(90f,0,0));
            Part(wheelPivot.transform, "Steering Wheel Spoke Top", new Vector3(0,.105f,0), new Vector3(.035f,.19f,.035f), alloy);
            Part(wheelPivot.transform, "Steering Wheel Spoke Left", new Vector3(-.105f,-.045f,0), new Vector3(.19f,.035f,.035f), alloy);
            Part(wheelPivot.transform, "Steering Wheel Spoke Right", new Vector3(.105f,-.045f,0), new Vector3(.19f,.035f,.035f), alloy);
            Part(parent, "Steering Column", new Vector3(-.43f,.9f,.34f), new Vector3(.09f,.09f,.28f), alloy);
            // Driver body, helmet, visor, arms and gloves. All pieces are low-poly and collider-free.
            Part(parent, "Driver Racing Suit Torso", new Vector3(-.43f,.99f,-.34f), new Vector3(.43f,.48f,.34f), carbon);
            GameObject helmet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            helmet.name = "Driver Helmet"; helmet.transform.SetParent(parent, false);
            helmet.transform.localPosition = new Vector3(-.43f,1.39f,-.39f);
            helmet.transform.localScale = new Vector3(.32f,.36f,.34f);
            helmet.GetComponent<Renderer>().sharedMaterial = accent; RemoveCollider(helmet);
            Part(parent, "Driver Helmet Visor", new Vector3(-.43f,1.405f,-.215f), new Vector3(.235f,.105f,.035f), carbon);
            CapsuleBetween(parent, "Driver Left Arm", new Vector3(-.61f,1.12f,-.25f), new Vector3(-.56f,1.015f,.16f), .075f, upholstery);
            CapsuleBetween(parent, "Driver Right Arm", new Vector3(-.25f,1.12f,-.25f), new Vector3(-.31f,1.015f,.16f), .075f, upholstery);
            GameObject leftGlove = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            leftGlove.name = "Driver Left Glove"; leftGlove.transform.SetParent(parent,false); leftGlove.transform.localPosition = new Vector3(-.56f,1.015f,.17f); leftGlove.transform.localScale = Vector3.one*.12f; leftGlove.GetComponent<Renderer>().sharedMaterial = accent; RemoveCollider(leftGlove);
            GameObject rightGlove = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rightGlove.name = "Driver Right Glove"; rightGlove.transform.SetParent(parent,false); rightGlove.transform.localPosition = new Vector3(-.31f,1.015f,.17f); rightGlove.transform.localScale = Vector3.one*.12f; rightGlove.GetComponent<Renderer>().sharedMaterial = accent; RemoveCollider(rightGlove);
            Part(parent, "Gear Selector", new Vector3(.12f,.82f,-.12f), new Vector3(.07f,.19f,.07f), alloy);
            Part(parent, "Cockpit Roll Bar Left", new Vector3(-.62f,1.34f,-.37f), new Vector3(.055f,.055f,1.3f), carbon);
            Part(parent, "Cockpit Roll Bar Right", new Vector3(.62f,1.34f,-.37f), new Vector3(.055f,.055f,1.3f), carbon);
        }

        static void CapsuleBetween(Transform parent, string name, Vector3 a, Vector3 b, float radius, Material material)
        {
            GameObject capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.name = name; capsule.transform.SetParent(parent, false);
            Vector3 delta = b - a; capsule.transform.localPosition = (a + b) * .5f;
            capsule.transform.localRotation = Quaternion.FromToRotation(Vector3.up, delta.normalized);
            capsule.transform.localScale = new Vector3(radius * 2f, delta.magnitude * .5f + radius, radius * 2f);
            capsule.GetComponent<Renderer>().sharedMaterial = material; RemoveCollider(capsule);
        }

        static void AttachDamageSystems()
        {
            CarController[] cars = UnityEngine.Object.FindObjectsOfType<CarController>();
            foreach (CarController car in cars)
            {
                if (car.GetComponent<VehicleDamageSystem>() == null)
                    car.gameObject.AddComponent<VehicleDamageSystem>();
            }
        }

        static void AttachCockpitAnimators()
        {
            CarController[] cars = UnityEngine.Object.FindObjectsOfType<CarController>();
            foreach (CarController car in cars)
            {
                VehicleCockpitAnimator animator = car.GetComponent<VehicleCockpitAnimator>();
                if (animator == null) animator = car.gameObject.AddComponent<VehicleCockpitAnimator>();
                EditorUtility.SetDirty(animator);
            }
        }

        static GameObject Part(Transform parent, string name, Vector3 pos, Vector3 scale, Material material)
        {
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            p.name = name; p.transform.SetParent(parent, false); p.transform.localPosition = pos; p.transform.localScale = scale;
            p.GetComponent<Renderer>().sharedMaterial = material; RemoveCollider(p); return p;
        }

        static GameObject CylinderPart(Transform parent, string name, Vector3 pos, Vector3 scale, Material material, Vector3 rotation)
        {
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            p.name = name; p.transform.SetParent(parent, false); p.transform.localPosition = pos;
            p.transform.localScale = scale; p.transform.localRotation = Quaternion.Euler(rotation);
            p.GetComponent<Renderer>().sharedMaterial = material; RemoveCollider(p); return p;
        }

        static void RemoveCollider(GameObject go)
        { Collider c = go.GetComponent<Collider>(); if (c != null) UnityEngine.Object.DestroyImmediate(c); }

        static void GenerateAudioAssets()
        {
            WriteWav("engine_low.wav", 22050, 2.5f, delegate(float t) { float f = 54f + 8f * Mathf.Sin(t * 1.7f); return .24f * (Mathf.Sin(2f*Mathf.PI*f*t) + .32f*Mathf.Sin(4f*Mathf.PI*f*t)); });
            WriteWav("engine_high.wav", 22050, 2.5f, delegate(float t) { float f = 108f + 16f * Mathf.Sin(t * 2.1f); return .13f * (Mathf.Sin(2f*Mathf.PI*f*t) + .2f*Mathf.Sin(6f*Mathf.PI*f*t)); });
            WriteWav("engine_exhaust_layer.wav", 22050, 2.5f, delegate(float t) { float f = 62f + 28f * Mathf.Sin(t * 2.4f); float phase = 2f*Mathf.PI*f*t; return .17f*Mathf.Sin(phase) + .075f*Mathf.Sin(phase*2.02f) + .035f*Mathf.Sin(phase*3.97f); });
            WriteWav("intake_spool_layer.wav", 22050, 2.5f, delegate(float t) { float f = 380f + 310f * (0.5f + 0.5f*Mathf.Sin(t*2.7f)); return .045f*Mathf.Sin(2f*Mathf.PI*f*t) + .022f*Mathf.Sin(2f*Mathf.PI*f*2.1f); });
            WriteWav("turbo_synth.wav", 22050, 2.5f, delegate(float t) { return .09f * Mathf.Sin(2f*Mathf.PI*(420f + 90f*Mathf.Sin(t*4f))*t) + .025f*Mathf.Sin(2f*Mathf.PI*880f*t); });
            System.Random noise = new System.Random(77);
            WriteWav("wind_synth.wav", 22050, 2.5f, delegate(float t) { return ((float)noise.NextDouble()*2f-1f)*.075f + .018f*Mathf.Sin(2f*Mathf.PI*90f*t); });
            System.Random skidNoise = new System.Random(81);
            WriteWav("tire_skid_synth.wav", 22050, 2.5f, delegate(float t) { return ((float)skidNoise.NextDouble()*2f-1f)*.12f * (.75f+.25f*Mathf.Sin(t*13f)); });
            WriteWav("gear_shift_synth.wav", 22050, .42f, delegate(float t) { float e = Mathf.Exp(-t*9f); return e*(.3f*Mathf.Sin(2f*Mathf.PI*(180f+400f*t)*t)+.1f*Mathf.Sin(2f*Mathf.PI*740f*t)); });
            WriteWav("brake_synth.wav", 22050, .5f, delegate(float t) { float e = Mathf.Exp(-t*5f); return e*.22f*Mathf.Sin(2f*Mathf.PI*(900f-500f*t)*t); });
            WriteWav("collision_synth.wav", 22050, .7f, delegate(float t) { float e = Mathf.Exp(-t*7f); return e*(.25f*Mathf.Sin(2f*Mathf.PI*72f*t)+.12f*Mathf.Sin(2f*Mathf.PI*190f*t)); });
            System.Random thunderNoise = new System.Random(88);
            WriteWav("thunder_synth.wav", 22050, 2.8f, delegate(float t) { float e = Mathf.Exp(-t*1.25f); return e*((float)thunderNoise.NextDouble()*2f-1f)*.22f + e*.22f*Mathf.Sin(2f*Mathf.PI*(42f-8f*t)*t); });
            System.Random rainNoise = new System.Random(91);
            WriteWav("rain_ambience_synth.wav", 22050, 2.5f, delegate(float t) { return ((float)rainNoise.NextDouble()*2f-1f)*.055f + .018f*Mathf.Sin(2f*Mathf.PI*240f*t); });
        }

        static void WriteWav(string file, int sampleRate, float seconds, Func<float,float> sample)
        {
            string path = AudioRoot + "/" + file;
            if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), path))) return;
            int count = Mathf.CeilToInt(sampleRate * seconds);
            using (FileStream fs = new FileStream(path, FileMode.Create))
            using (BinaryWriter w = new BinaryWriter(fs))
            {
                int dataBytes = count * 2;
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + dataBytes); w.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                w.Write(System.Text.Encoding.ASCII.GetBytes("fmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(sampleRate);
                w.Write(sampleRate * 2); w.Write((short)2); w.Write((short)16); w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(dataBytes);
                for (int i = 0; i < count; i++)
                {
                    float s = Mathf.Clamp(sample(i / (float)sampleRate), -1f, 1f);
                    w.Write((short)Mathf.RoundToInt(s * 32767f));
                }
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            AudioImporter importer = (AudioImporter)AssetImporter.GetAtPath(path);
            importer.forceToMono = true;
            importer.loadInBackground = true;
            importer.compressionFormat = AudioCompressionFormat.Vorbis;
            importer.quality = .72f;
            importer.SaveAndReimport();
        }

        static AudioClip Clip(string name) { return AssetDatabase.LoadAssetAtPath<AudioClip>(AudioRoot + "/" + name + ".wav"); }

        static AudioSource Source(Transform parent, string name, AudioClip clip, bool loop, float volume)
        {
            Transform existing = parent.Find("Audio - " + name);
            GameObject go = existing != null ? existing.gameObject : new GameObject("Audio - " + name);
            if (existing == null) go.transform.SetParent(parent, false);
            AudioSource s = go.GetComponent<AudioSource>();
            if (s == null) s = go.AddComponent<AudioSource>();
            s.clip = clip; s.loop = loop; s.playOnAwake = false;
            s.spatialBlend = 1f; s.volume = volume; s.dopplerLevel = .25f; s.minDistance = 4f; s.maxDistance = 60f;
            return s;
        }

        static void WireAudio()
        {
            AudioClip low = Clip("engine_low"), high = Clip("engine_high"), exhaust = Clip("engine_exhaust_layer"), intake = Clip("intake_spool_layer"), turbo = Clip("turbo_synth"), wind = Clip("wind_synth"), skid = Clip("tire_skid_synth");
            AudioClip shift = Clip("gear_shift_synth"), brake = Clip("brake_synth"), impact = Clip("collision_synth"), rain = Clip("rain_ambience_synth"), thunder = Clip("thunder_synth");
            CarAudioRig[] rigs = UnityEngine.Object.FindObjectsOfType<CarAudioRig>();
            foreach (CarAudioRig rig in rigs)
            {
                CarController car = rig.GetComponent<CarController>();
                if (car != null)
                {
                    car.skidClip = skid;
                    car.skidSource = Source(car.transform, "Tire Skid Main", skid, true, 0f);
                    EditorUtility.SetDirty(car);
                }
                rig.lowEngine = Source(rig.transform, "Low Engine", low, true, .8f);
                rig.highEngine = Source(rig.transform, "High Engine", high, true, .8f);
                rig.exhaustBass = Source(rig.transform, "Exhaust Bass", exhaust, true, .48f);
                rig.intakeWhistle = Source(rig.transform, "Intake Whistle", intake, true, .22f);
                rig.intakeTurbo = Source(rig.transform, "Turbo", turbo, true, .2f);
                rig.roadWind = Source(rig.transform, "Road Wind", wind, true, .15f);
                rig.tireSkid = Source(rig.transform, "Tire Skid", skid, true, 0f);
                rig.gearShift = Source(rig.transform, "Gear Shift", null, false, .8f);
                rig.brake = Source(rig.transform, "Brake", null, false, .8f);
                rig.collision = Source(rig.transform, "Collision", null, false, .8f);
                rig.gearShiftClips = new[] { shift }; rig.brakeClip = brake; rig.collisionClip = impact;
                EditorUtility.SetDirty(rig);
            }
            RaceWeatherController weather = UnityEngine.Object.FindObjectOfType<RaceWeatherController>();
            if (weather != null)
            {
                weather.weatherAudio = Source(weather.transform, "Weather Ambience", rain, true, .0f);
                weather.weatherAudio.spatialBlend = 0f;
                weather.rainAmbience = rain;
                weather.thunderClip = thunder;
                EditorUtility.SetDirty(weather);
            }
        }
    }
}
#endif
