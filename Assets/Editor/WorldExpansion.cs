#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace RealDrive.Editor
{
    /// <summary>Deterministic second-pass world dressing for the mobile demo circuit.</summary>
    public static class WorldExpansion
    {
        const string RootName = "REAL DRIVE - World Expansion";
        static Transform root;
        static Material barrierMat, darkMetal, lightMat, boardMat, seatMat, tunnelMat;
        static Material cityGlass, cityConcrete, railMat, trainMat, runwayMat, planeMat;
        static Material seaMat, sandMat, cropMat, fieldMat, desertMat, palmMat, whiteMat;
        static Material serviceRoadMat, markingMat, signFaceMat, fuelMat, trafficBodyMat, trafficGlassMat;

        public static void Apply()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Generated")) AssetDatabase.CreateFolder("Assets", "Generated");
            GameObject old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);
            GameObject holder = new GameObject(RootName);
            root = holder.transform;
            barrierMat = Make("Safety Barrier - Concrete", new Color(.66f,.69f,.7f), .18f, .35f);
            darkMetal = Make("Track Structure - Graphite", new Color(.035f,.05f,.065f), .72f, .58f);
            lightMat = Make("Track Lighting - LED", new Color(.72f,.88f,1f), .1f, .9f);
            boardMat = Make("Track Branding - Electric Blue", new Color(.015f,.12f,.24f), .3f, .52f);
            seatMat = Make("Grandstand Seats - Racing Red", new Color(.55f,.035f,.025f), .12f, .38f);
            tunnelMat = Make("Tunnel Concrete", new Color(.31f,.34f,.36f), .08f, .3f);
            cityGlass = Make("City Blue Glass", new Color(.055f,.22f,.34f), .62f, .82f);
            cityConcrete = Make("City Warm Concrete", new Color(.48f,.49f,.46f), .12f, .28f);
            railMat = Make("Rail Steel", new Color(.22f,.25f,.28f), .82f, .72f);
            trainMat = Make("Regional Train Red", new Color(.62f,.045f,.025f), .28f, .52f);
            runwayMat = Make("Airport Runway", new Color(.16f,.18f,.2f), .05f, .22f);
            planeMat = Make("Airport Aircraft White", new Color(.84f,.87f,.9f), .28f, .55f);
            seaMat = Make("Coastal Deep Blue Sea", new Color(.018f,.22f,.34f), .28f, .72f);
            sandMat = Make("Coastal Pale Sand", new Color(.72f,.61f,.39f), 0f, .18f);
            cropMat = Make("Agriculture Crop Green", new Color(.24f,.39f,.095f), 0f, .12f);
            fieldMat = Make("Agriculture Soil", new Color(.28f,.19f,.095f), 0f, .12f);
            desertMat = Make("Desert Dune Ochre", new Color(.68f,.39f,.16f), 0f, .12f);
            palmMat = Make("Palm Trunk", new Color(.28f,.16f,.075f), 0f, .1f);
            whiteMat = Make("Airport Markings", new Color(.92f,.93f,.88f), 0f, .25f);
            serviceRoadMat = Make("Regional Service Road Asphalt", new Color(.105f,.115f,.12f), .04f, .2f);
            markingMat = Make("Road Markings Warm White", new Color(.92f,.91f,.82f), 0f, .2f);
            signFaceMat = Make("Highway Sign Blue", new Color(.018f,.12f,.24f), .15f, .35f);
            fuelMat = Make("Fuel Station Accent Amber", new Color(.95f,.36f,.035f), .12f, .4f);
            trafficBodyMat = Make("Ambient Traffic Deep Red", new Color(.48f,.025f,.018f), .25f, .48f);
            trafficGlassMat = Make("Ambient Traffic Glass", new Color(.045f,.13f,.18f), .65f, .72f);

            MeshFilter road = FindRoad();
            if (road == null || road.sharedMesh == null)
            {
                Debug.LogWarning("REAL DRIVE: World Expansion skipped; race track mesh was not found.");
                return;
            }
            Vector3[] vertices = road.sharedMesh.vertices;
            int count = vertices.Length / 2;
            if (count < 20) return;
            BuildSafetyBarriers(road.transform, vertices, count);
            BuildLightTowers(road.transform, vertices, count);
            BuildOverheadGates(road.transform, vertices, count);
            BuildGrandstands(road.transform, vertices, count);
            BuildTunnelPortal(road.transform, vertices, count);
            BuildTunnelInteriorLighting(road.transform, vertices, count);
            BuildMountainPass(road.transform, vertices, count);
            BuildMountainSilhouette(road.transform, vertices, count);
            BuildRegionalWorld(road.transform, vertices, count);
            EditorSceneManagerMarkDirty();
            Debug.Log("REAL DRIVE: city, rail, airport, coastal, agricultural and desert regions generated.");
        }

        [MenuItem("Tools/REAL DRIVE/Apply World Expansion")]
        public static void ApplyFromMenu() { Apply(); }

        static MeshFilter FindRoad()
        {
            GameObject road = GameObject.Find("Race Track - Asphalt");
            return road != null ? road.GetComponent<MeshFilter>() : null;
        }

        static void BuildSafetyBarriers(Transform road, Vector3[] v, int count)
        {
            for (int i = 7; i < count - 7; i += 4)
            {
                Vector3 left = road.TransformPoint(v[i * 2]);
                Vector3 right = road.TransformPoint(v[i * 2 + 1]);
                Vector3 tangent = (road.TransformPoint(v[Mathf.Min(count - 1, i + 1) * 2]) - road.TransformPoint(v[Mathf.Max(0, i - 1) * 2])).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;
                BuildBarrierSegment(left - side * 1.05f, road.TransformPoint(v[(i + 1) * 2]) - side * 1.05f);
                BuildBarrierSegment(right + side * 1.05f, road.TransformPoint(v[(i + 1) * 2 + 1]) + side * 1.05f);
            }
        }

        static void BuildBarrierSegment(Vector3 a, Vector3 b)
        {
            Vector3 delta = b - a;
            GameObject rail = Cube("Continuous Armco Safety Rail", (a + b) * .5f + Vector3.up * .72f,
                new Vector3(.22f, .72f, delta.magnitude + .15f), Quaternion.LookRotation(delta), barrierMat);
            rail.isStatic = true;
            if (Mathf.FloorToInt((a.z + b.z) * .5f) % 16 < 4)
                Cube("Barrier Reflector", (a + b) * .5f + Vector3.up * 1.14f,
                    new Vector3(.25f,.09f,.42f), Quaternion.LookRotation(delta), lightMat);
        }

        static void BuildLightTowers(Transform road, Vector3[] v, int count)
        {
            int[] samples = { count / 8, count / 3, count * 2 / 3, count * 7 / 8 };
            foreach (int index in samples)
            {
                Vector3 l = road.TransformPoint(v[index * 2]);
                Vector3 r = road.TransformPoint(v[index * 2 + 1]);
                Vector3 center = (l + r) * .5f;
                Vector3 tangent = (road.TransformPoint(v[Mathf.Min(count - 1,index + 1) * 2]) - road.TransformPoint(v[Mathf.Max(0,index - 1) * 2])).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector3 basePos = center + side * sign * 15f;
                    Cube("Circuit Floodlight Mast", basePos + Vector3.up * 8f, new Vector3(.28f,8f,.28f), Quaternion.identity, darkMetal);
                    Cube("Floodlight Cross Arm", basePos + Vector3.up * 15.8f + tangent * 1.2f, new Vector3(3.2f,.22f,.35f), Quaternion.LookRotation(tangent), darkMetal);
                    GameObject lamp = Cube("LED Floodlight Array", basePos + Vector3.up * 15.55f + tangent * 1.2f, new Vector3(2.4f,.12f,.55f), Quaternion.LookRotation(tangent), lightMat);
                    lamp.isStatic = true;
                }
            }
        }

        static void BuildOverheadGates(Transform road, Vector3[] v, int count)
        {
            int[] samples = { count / 5, count * 3 / 5 };
            foreach (int index in samples)
            {
                Vector3 left = road.TransformPoint(v[index * 2]);
                Vector3 right = road.TransformPoint(v[index * 2 + 1]);
                Vector3 tangent = (road.TransformPoint(v[(index + 1) * 2]) - road.TransformPoint(v[(index - 1) * 2])).normalized;
                Vector3 mid = (left + right) * .5f;
                Cube("Overhead Racing Gantry Beam", mid + Vector3.up * 7.3f,
                    new Vector3(18.5f,.65f,.7f), Quaternion.LookRotation(tangent), darkMetal);
                for (int sign = -1; sign <= 1; sign += 2)
                    Cube("Gantry Support Column", mid + Vector3.up * 3.65f + Vector3.right * sign * 8.65f,
                        new Vector3(.55f,7.3f,.65f), Quaternion.identity, darkMetal);
                Cube("Digital Timing Display", mid + Vector3.up * 6.55f,
                    new Vector3(5.2f,.75f,.18f), Quaternion.LookRotation(tangent), boardMat);
                for (int light = -2; light <= 2; light++)
                    Cube("Gantry LED Segment", mid + Vector3.up * 7.3f + tangent * .39f + Vector3.right * light * .75f,
                        new Vector3(.42f,.12f,.08f), Quaternion.identity, lightMat);
            }
        }

        static void BuildGrandstands(Transform road, Vector3[] v, int count)
        {
            int index = count / 2;
            Vector3 left = road.TransformPoint(v[index * 2]);
            Vector3 right = road.TransformPoint(v[index * 2 + 1]);
            Vector3 center = (left + right) * .5f;
            Vector3 tangent = (road.TransformPoint(v[index * 2 + 2]) - road.TransformPoint(v[index * 2 - 2])).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 origin = center + side * sign * 25f;
                for (int tier = 0; tier < 5; tier++)
                {
                    Vector3 p = origin + Vector3.up * (1.1f + tier * .62f) - tangent * tier * .9f;
                    Cube("Grandstand Seating Tier", p, new Vector3(18f,.48f,2.2f), Quaternion.LookRotation(tangent), seatMat);
                }
                Cube("Grandstand Roof Canopy", origin + Vector3.up * 5.7f - tangent * 2.3f,
                    new Vector3(19f,.3f,7f), Quaternion.LookRotation(tangent), darkMetal);
                for (int post = -1; post <= 1; post += 2)
                    Cube("Grandstand Roof Support", origin + Vector3.up * 2.8f + Vector3.right * post * 8.8f - tangent * 2.3f,
                        new Vector3(.35f,5.6f,.35f), Quaternion.identity, darkMetal);
            }
        }

        static void BuildTunnelPortal(Transform road, Vector3[] v, int count)
        {
            int index = count * 3 / 4;
            Vector3 left = road.TransformPoint(v[index * 2]);
            Vector3 right = road.TransformPoint(v[index * 2 + 1]);
            Vector3 center = (left + right) * .5f;
            Vector3 tangent = (road.TransformPoint(v[(index + 1) * 2]) - road.TransformPoint(v[(index - 1) * 2])).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;
            // Sculpted portal cheeks and crown frame the road without closing the drivable opening.
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Cube("Tunnel Portal Wing", center + side * sign * 9.1f + Vector3.up * 3.2f,
                    new Vector3(2.2f,6.4f,1.5f), Quaternion.LookRotation(tangent), tunnelMat);
                Cube("Tunnel Portal Accent", center + side * sign * 7.9f + Vector3.up * 5.2f,
                    new Vector3(.22f,2.1f,.18f), Quaternion.LookRotation(tangent), lightMat);
            }
            Cube("Tunnel Portal Crown", center + Vector3.up * 6.25f,
                new Vector3(20f,1.5f,1.8f), Quaternion.LookRotation(tangent), tunnelMat);
            Cube("Tunnel Name Panel", center + Vector3.up * 6.45f + tangent * .95f,
                new Vector3(7f,.65f,.12f), Quaternion.LookRotation(tangent), boardMat);
        }

        // Adds a readable tunnel sequence and mountain-cut scenery without changing the drivable mesh.
        static void BuildTunnelInteriorLighting(Transform road, Vector3[] v, int count)
        {
            int start = count * 3 / 4;
            for (int step = -8; step <= 8; step += 2)
            {
                int index = Mathf.Clamp(start + step, 2, count - 3);
                Vector3 left = road.TransformPoint(v[index * 2]);
                Vector3 right = road.TransformPoint(v[index * 2 + 1]);
                Vector3 center = (left + right) * .5f;
                Vector3 tangent = (road.TransformPoint(v[(index + 1) * 2]) - road.TransformPoint(v[(index - 1) * 2])).normalized;
                Cube("TUNNEL | Ceiling Light Housing", center + Vector3.up * 5.65f,
                    new Vector3(1.25f,.18f,1.9f), Facing(tangent), darkMetal);
                Cube("TUNNEL | LED Light Panel", center + Vector3.up * 5.52f,
                    new Vector3(.82f,.08f,1.25f), Facing(tangent), lightMat);
                for (int sign = -1; sign <= 1; sign += 2)
                    Cube("TUNNEL | Reflective Wall Marker", center + Vector3.up * 1.1f +
                        Vector3.Cross(Vector3.up, tangent).normalized * sign * 7.55f,
                        new Vector3(.12f,.38f,.16f), Facing(tangent), fuelMat);
            }
        }

        static void BuildMountainPass(Transform road, Vector3[] v, int count)
        {
            int start = count * 68 / 100;
            int end = count * 82 / 100;
            for (int i = start; i <= end; i += 5)
            {
                int index = Mathf.Clamp(i, 2, count - 3);
                Vector3 left = road.TransformPoint(v[index * 2]);
                Vector3 right = road.TransformPoint(v[index * 2 + 1]);
                Vector3 center = (left + right) * .5f;
                Vector3 tangent = (road.TransformPoint(v[(index + 1) * 2]) - road.TransformPoint(v[(index - 1) * 2])).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector3 shoulder = center + side * sign * (19f + (index % 3) * 2f);
                    GameObject rock = Sphere("MOUNTAIN | Layered Rock Cut", shoulder + Vector3.up * (3.2f + (index % 4)),
                        new Vector3(13f + (index % 3) * 2f, 8f + (index % 4), 19f), tunnelMat, Facing(tangent));
                    rock.isStatic = true;
                    Cube("MOUNTAIN | Retaining Wall Segment", center + side * sign * 10.2f + Vector3.up * 1.1f,
                        new Vector3(.65f,2.2f,7.5f), Facing(tangent), barrierMat);
                    Cube("MOUNTAIN | Reflective Delineator", center + side * sign * 9.1f + Vector3.up * .72f,
                        new Vector3(.12f,1.15f,.16f), Facing(tangent), lightMat);
                }
            }
            // Scenic bridge piers sit beyond the racing surface to suggest a larger elevated route.
            int bridgeIndex = count / 2;
            Vector3 bridgeLeft = road.TransformPoint(v[bridgeIndex * 2]);
            Vector3 bridgeRight = road.TransformPoint(v[bridgeIndex * 2 + 1]);
            Vector3 bridgeCenter = (bridgeLeft + bridgeRight) * .5f;
            Vector3 bridgeTangent = (road.TransformPoint(v[(bridgeIndex + 1) * 2]) - road.TransformPoint(v[(bridgeIndex - 1) * 2])).normalized;
            Vector3 bridgeSide = Vector3.Cross(Vector3.up, bridgeTangent).normalized;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 pier = bridgeCenter + bridgeSide * sign * 13.5f;
                Cube("VIADUCT | Scenic Support Pier", pier + Vector3.down * 1.6f,
                    new Vector3(1.8f,3.2f,2.2f), Facing(bridgeTangent), darkMetal);
                Cube("VIADUCT | Pier Cap", pier + Vector3.up * .12f,
                    new Vector3(3.2f,.38f,3.4f), Facing(bridgeTangent), barrierMat);
            }
        }

        static void BuildMountainSilhouette(Transform road, Vector3[] v, int count)
        {
            Material mountain = Make("Distant Mountain Silhouette", new Color(.12f,.17f,.21f), 0f, .12f);
            Vector3 center = road.TransformPoint(v[count / 2 * 2]);
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI * 2f / 12f;
                Vector3 p = center + new Vector3(Mathf.Cos(angle) * 185f, 0f, Mathf.Sin(angle) * 185f);
                GameObject peak = CreateCone("Layered Distant Mountain Peak", 24);
                peak.transform.SetParent(root, true);
                peak.transform.position = p + Vector3.up * (18f + (i % 4) * 5f);
                peak.transform.localScale = new Vector3(55f,45f + (i % 4) * 12f,48f);
                peak.GetComponent<Renderer>().sharedMaterial = mountain;
                peak.isStatic = true;
            }
        }



        // Six distinct roadside biomes are placed at separated track samples. All scenery is
        // static, collider-free and outside the road safety corridor for mobile performance.
        static void BuildRegionalWorld(Transform road, Vector3[] v, int count)
        {
            BuildCityRegion(Zone(road, v, count, count / 10, 1));
            BuildRailRegion(Zone(road, v, count, count * 28 / 100, -1));
            BuildAirportRegion(Zone(road, v, count, count * 45 / 100, 1));
            BuildCoastalRegion(Zone(road, v, count, count * 61 / 100, -1));
            BuildAgricultureRegion(Zone(road, v, count, count * 77 / 100, 1));
            BuildDesertRegion(Zone(road, v, count, count * 91 / 100, -1));
            BuildRoadsideNetwork(road, v, count);
        }

        struct ZoneFrame { public Vector3 center, tangent, side; }
        static ZoneFrame Zone(Transform road, Vector3[] v, int count, int index, int sign)
        {
            index = Mathf.Clamp(index, 2, count - 3);
            Vector3 left = road.TransformPoint(v[index * 2]);
            Vector3 right = road.TransformPoint(v[index * 2 + 1]);
            Vector3 tangent = (road.TransformPoint(v[(index + 2) * 2]) - road.TransformPoint(v[(index - 2) * 2])).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized * sign;
            return new ZoneFrame { center = (left + right) * .5f, tangent = tangent, side = side };
        }

        static Quaternion Facing(Vector3 tangent) { return Quaternion.LookRotation(tangent, Vector3.up); }

        static void BuildCityRegion(ZoneFrame f)
        {
            Cube("CITY | Urban Plaza", f.center + f.side * 65f + Vector3.down * .15f,
                new Vector3(92f,.3f,82f), Facing(f.tangent), cityConcrete);
            for (int i = 0; i < 13; i++)
            {
                float x = (i % 5 - 2) * 16f;
                float z = (i / 5 - 1) * 23f;
                float h = 12f + (i * 17 % 5) * 5.5f;
                Vector3 p = f.center + f.side * (67f + z) + f.tangent * x;
                Material m = (i % 3 == 0) ? cityGlass : cityConcrete;
                Cube("CITY | Skyline Tower", p + Vector3.up * (h * .5f), new Vector3(10f,h,11f), Facing(f.tangent), m);
                if (i % 2 == 0)
                    Cube("CITY | Rooftop Crown", p + Vector3.up * (h + .5f), new Vector3(6f,1f,6f), Facing(f.tangent), darkMetal);
            }
            Cube("CITY | Elevated Road", f.center + f.side * 47f + Vector3.up * 4f,
                new Vector3(5f,.45f,74f), Facing(f.tangent), darkMetal);
            Cube("CITY | Neon District Sign", f.center + f.side * 35f + Vector3.up * 7f,
                new Vector3(12f,2f,.35f), Facing(f.tangent), boardMat);
        }

        static void BuildRailRegion(ZoneFrame f)
        {
            Vector3 origin = f.center + f.side * 58f;
            // Parallel double track with sleepers and steel rails.
            for (int track = -1; track <= 1; track += 2)
            {
                Vector3 c = origin + f.side * track * 3.2f;
                for (int i = 0; i < 38; i++)
                    Cube("RAIL | Concrete Sleeper", c + f.tangent * (i * 2.1f - 39f) + Vector3.up * .18f,
                        new Vector3(5.2f,.22f,.48f), Facing(f.tangent), cityConcrete);
                for (int rail = -1; rail <= 1; rail += 2)
                    Cube("RAIL | Steel Track", c + f.side * rail * 1.15f + Vector3.up * .42f,
                        new Vector3(.16f,.18f,82f), Facing(f.tangent), railMat);
            }
            // Keep the whole train as one lightweight animated assembly.
            Transform previousRoot = root;
            GameObject trainAssembly = new GameObject("TRAIN | Moving Passenger Train");
            trainAssembly.transform.SetParent(previousRoot, true);
            trainAssembly.transform.position = origin;
            root = trainAssembly.transform;
            for (int car = 0; car < 3; car++)
            {
                Vector3 p = origin + f.tangent * ((car - 1) * 14f) + Vector3.up * 2.1f;
                Cube("TRAIN | Passenger Carriage", p, new Vector3(5.1f,3.5f,13f), Facing(f.tangent), trainMat);
                Cube("TRAIN | Window Band", p + Vector3.up * .45f + f.side * 2.58f,
                    new Vector3(4.2f,1.05f,10.5f), Facing(f.tangent), cityGlass);
                Cube("TRAIN | Opposite Window Band", p - f.side * 2.58f + Vector3.up * .45f,
                    new Vector3(4.2f,1.05f,10.5f), Facing(f.tangent), cityGlass);
                Cube("TRAIN | Roof", p + Vector3.up * 1.82f, new Vector3(5.25f,.28f,13.2f), Facing(f.tangent), whiteMat);
                for (int axle = -1; axle <= 1; axle += 2)
                    for (int side = -1; side <= 1; side += 2)
                        Sphere("TRAIN | Wheel", p + f.tangent * axle * 4.3f + f.side * side * 2.45f + Vector3.down * 1.75f,
                            new Vector3(.9f,.9f,.55f), railMat);
            }
            AmbientVehicleMotion trainMotion = trainAssembly.AddComponent<AmbientVehicleMotion>();
            trainMotion.worldDirection = f.tangent;
            trainMotion.travelDistance = 24f;
            trainMotion.speed = 2.8f;
            trainMotion.phaseOffset = 0f;
            root = previousRoot;
            for (int i = -1; i <= 1; i += 2)
                Cube("RAIL | Overhead Catenary Mast", origin + f.side * i * 7f + Vector3.up * 4.5f,
                    new Vector3(.3f,9f,.3f), Quaternion.identity, darkMetal);
            Cube("RAIL | Overhead Power Line", origin + Vector3.up * 8.7f,
                new Vector3(14f,.12f,.12f), Facing(f.tangent), railMat);
        }

        static void BuildAirportRegion(ZoneFrame f)
        {
            Vector3 c = f.center + f.side * 78f;
            Cube("AIRPORT | Runway", c + Vector3.down * .12f, new Vector3(42f,.22f,112f), Facing(f.tangent), runwayMat);
            for (int i = -5; i <= 5; i++)
                Cube("AIRPORT | Runway Center Marking", c + f.tangent * (i * 9f) + Vector3.up * .02f,
                    new Vector3(.38f,.035f,4.2f), Facing(f.tangent), whiteMat);
            Cube("AIRPORT | Terminal Building", c + f.side * 31f + Vector3.up * 5f,
                new Vector3(34f,10f,48f), Facing(f.tangent), cityGlass);
            Cube("AIRPORT | Terminal Roof", c + f.side * 31f + Vector3.up * 10.4f,
                new Vector3(37f,.8f,51f), Facing(f.tangent), whiteMat);
            Cube("AIRPORT | Control Tower Shaft", c + f.side * 55f + Vector3.up * 13f,
                new Vector3(4f,25f,4f), Facing(f.tangent), cityConcrete);
            Cube("AIRPORT | Control Tower Glass", c + f.side * 55f + Vector3.up * 26f,
                new Vector3(8f,3.2f,8f), Facing(f.tangent), cityGlass);
            Vector3 plane = c + f.tangent * 9f + f.side * 2f + Vector3.up * 2.7f;
            // Aircraft performs a slow taxi loop on the runway as ambient world traffic.
            Transform previousRoot = root;
            GameObject aircraftAssembly = new GameObject("AIRPORT | Taxiing Passenger Aircraft");
            aircraftAssembly.transform.SetParent(previousRoot, true);
            aircraftAssembly.transform.position = plane;
            root = aircraftAssembly.transform;
            Cube("AIRPORT | Passenger Aircraft Fuselage", plane,
                new Vector3(3.4f,3.2f,28f), Facing(f.tangent), planeMat);
            Cube("AIRPORT | Aircraft Wings", plane + Vector3.up * .1f,
                new Vector3(27f,.45f,5.5f), Facing(f.tangent), planeMat);
            Cube("AIRPORT | Tail Fin", plane + Vector3.up * 3f - f.tangent * 11.5f,
                new Vector3(.45f,5.8f,4.5f), Facing(f.tangent), trainMat);
            for (int side = -1; side <= 1; side += 2)
                Cube("AIRPORT | Engine Pod", plane + f.side * side * 7f - f.tangent * 1.5f,
                    new Vector3(2.2f,2.2f,5f), Facing(f.tangent), darkMetal);
            AmbientVehicleMotion aircraftMotion = aircraftAssembly.AddComponent<AmbientVehicleMotion>();
            aircraftMotion.worldDirection = f.tangent;
            aircraftMotion.travelDistance = 26f;
            aircraftMotion.speed = 1.7f;
            aircraftMotion.phaseOffset = 8f;
            root = previousRoot;
        }

        static void BuildCoastalRegion(ZoneFrame f)
        {
            Vector3 shore = f.center + f.side * 72f;
            Cube("COAST | Sea Plane", shore + f.side * 65f + Vector3.down * .65f,
                new Vector3(145f,.35f,170f), Facing(f.tangent), seaMat);
            Cube("COAST | Sandy Beach", shore + f.side * 12f + Vector3.down * .2f,
                new Vector3(38f,.28f,115f), Facing(f.tangent), sandMat);
            for (int i = 0; i < 9; i++)
            {
                Vector3 p = shore + f.side * (i % 3 * 10f) + f.tangent * ((i - 4) * 11f);
                Cylinder("COAST | Palm Trunk", p + Vector3.up * 3f, new Vector3(.55f,3f,.55f), palmMat);
                for (int leaf = 0; leaf < 5; leaf++)
                {
                    float a = leaf * Mathf.PI * 2f / 5f;
                    Vector3 dir = f.tangent * Mathf.Cos(a) + f.side * Mathf.Sin(a);
                    Sphere("COAST | Palm Frond", p + Vector3.up * 6f + dir * 2.2f,
                        new Vector3(1.2f,.22f,3.5f), cropMat, Quaternion.LookRotation(dir));
                }
            }
            Cylinder("COAST | Lighthouse Tower", shore + f.side * 26f + Vector3.up * 7f,
                new Vector3(2.4f,7f,2.4f), whiteMat);
            Cube("COAST | Lighthouse Lantern", shore + f.side * 26f + Vector3.up * 14.5f,
                new Vector3(4f,2f,4f), Facing(f.tangent), lightMat);
        }

        static void BuildAgricultureRegion(ZoneFrame f)
        {
            Vector3 field = f.center + f.side * 75f;
            Cube("FARMLAND | Cultivated Field", field, new Vector3(115f,.22f,125f), Facing(f.tangent), fieldMat);
            for (int row = -5; row <= 5; row++)
                Cube("FARMLAND | Crop Row", field + f.tangent * (row * 9f) + Vector3.up * .16f,
                    new Vector3(2.2f,.28f,108f), Facing(f.tangent), cropMat);
            Cube("FARMLAND | Barn", field + f.side * 32f + Vector3.up * 4f,
                new Vector3(15f,8f,18f), Facing(f.tangent), trainMat);
            Cube("FARMLAND | Barn Roof", field + f.side * 32f + Vector3.up * 8.6f,
                new Vector3(17f,1f,20f), Facing(f.tangent), trainMat);
            for (int silo = 0; silo < 3; silo++)
            {
                Vector3 p = field + f.side * (20f + silo * 7f) + f.tangent * 25f;
                Cylinder("FARMLAND | Grain Silo", p + Vector3.up * 4f,
                    new Vector3(3f,4f,3f), whiteMat);
                CreateCone("FARMLAND | Silo Roof", 16).transform.SetParent(root, true);
                GameObject roof = root.GetChild(root.childCount - 1).gameObject;
                roof.transform.position = p + Vector3.up * 8.2f;
                roof.transform.localScale = new Vector3(3.2f,1.5f,3.2f);
                roof.GetComponent<Renderer>().sharedMaterial = railMat;
                roof.isStatic = true;
            }
            Cylinder("FARMLAND | Windmill Mast", field + f.tangent * 38f + Vector3.up * 7f,
                new Vector3(.35f,7f,.35f), whiteMat);
            Vector3 hub = field + f.tangent * 38f + Vector3.up * 14f;
            for (int blade = 0; blade < 4; blade++)
                Cube("FARMLAND | Windmill Blade", hub + Quaternion.Euler(0f,0f,blade * 90f) * Vector3.up * 3f,
                    new Vector3(.35f,6f,.55f), Quaternion.Euler(0f,0f,blade * 90f), whiteMat);
        }

        static void BuildDesertRegion(ZoneFrame f)
        {
            Vector3 d = f.center + f.side * 74f;
            for (int i = 0; i < 11; i++)
            {
                Vector3 p = d + f.tangent * ((i % 4 - 1.5f) * 27f) + f.side * ((i / 4) * 24f);
                Sphere("DESERT | Rolling Sand Dune", p + Vector3.up * 1.4f,
                    new Vector3(34f,4f,24f), desertMat);
            }
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = d + f.tangent * ((i - 3.5f) * 15f) + f.side * 22f;
                Cylinder("DESERT | Cactus", p + Vector3.up * 1.6f,
                    new Vector3(.65f,1.6f,.65f), cropMat);
                Cube("DESERT | Cactus Arm", p + f.side * .8f + Vector3.up * 2f,
                    new Vector3(1.6f,.45f,.45f), Facing(f.tangent), cropMat);
            }
            Cube("DESERT | Oasis Water", d + f.side * 40f + Vector3.down * .05f,
                new Vector3(18f,.18f,22f), Facing(f.tangent), seaMat);
            for (int i = 0; i < 5; i++)
                CreateCone("DESERT | Rocky Mesa", 8).transform.SetParent(root, true);
            for (int i = 0; i < 5; i++)
            {
                GameObject mesa = root.GetChild(root.childCount - 1 - i).gameObject;
                mesa.transform.position = d + f.tangent * ((i - 2) * 38f) + f.side * 58f + Vector3.up * 12f;
                mesa.transform.localScale = new Vector3(20f,24f,22f);
                mesa.GetComponent<Renderer>().sharedMaterial = desertMat;
                mesa.isStatic = true;
            }
        }


        // Roadside infrastructure is deliberately decorative and kept beyond the race safety corridor.
        static void BuildRoadsideNetwork(Transform road, Vector3[] v, int count)
        {
            ZoneFrame city = Zone(road, v, count, count / 10, 1);
            ZoneFrame coast = Zone(road, v, count, count * 61 / 100, -1);
            ZoneFrame farm = Zone(road, v, count, count * 77 / 100, 1);
            ZoneFrame desert = Zone(road, v, count, count * 91 / 100, -1);
            BuildServiceLane(city, 22f, 92f, true);
            BuildHighwaySigns(city);
            BuildFuelAndRestStop(farm);
            BuildRoadsideMarkers(coast, 3);
            BuildRoadsideMarkers(desert, 4);
        }

        static void BuildServiceLane(ZoneFrame f, float offset, float length, bool traffic)
        {
            Vector3 c = f.center + f.side * offset;
            Cube("ROAD | Parallel Urban Service Lane", c + Vector3.down * .05f,
                new Vector3(8.5f,.18f,length), Facing(f.tangent), serviceRoadMat);
            for (int i = -4; i <= 4; i++)
            {
                Cube("ROAD | Broken Lane Divider", c + f.tangent * (i * 10f) + Vector3.up * .055f,
                    new Vector3(.13f,.025f,4.2f), Facing(f.tangent), markingMat);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = -4; i <= 4; i += 2)
                    Cube("ROAD | Reflective Edge Marker", c + f.side * side * 4.25f + f.tangent * (i * 10f) + Vector3.up * .42f,
                        new Vector3(.14f,.85f,.18f), Facing(f.tangent), whiteMat);
            }
            if (!traffic) return;
            // A small number of low-poly background cars; they stay on this separate visual lane.
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = c + f.tangent * ((i - 1) * 24f) + f.side * ((i % 2 == 0) ? -1.8f : 1.8f) + Vector3.up * .9f;
                Transform oldRoot = root;
                GameObject car = new GameObject("TRAFFIC | Ambient Civilian Vehicle");
                car.transform.SetParent(oldRoot, true);
                car.transform.SetPositionAndRotation(p, Facing(f.tangent));
                root = car.transform;
                Cube("TRAFFIC | Lower Body", p, new Vector3(2.05f, .75f, 4.3f), Facing(f.tangent), trafficBodyMat);
                Cube("TRAFFIC | Cabin", p + Vector3.up * .62f - f.tangent * .2f,
                    new Vector3(1.65f,.78f,2.15f), Facing(f.tangent), trafficGlassMat);
                for (int axle = -1; axle <= 1; axle += 2)
                    for (int side = -1; side <= 1; side += 2)
                        Sphere("TRAFFIC | Wheel", p + f.tangent * axle * 1.35f + f.side * side * .98f - Vector3.up * .42f,
                            new Vector3(.42f,.42f,.22f), darkMetal, Facing(f.tangent));
                AmbientVehicleMotion motion = car.AddComponent<AmbientVehicleMotion>();
                motion.worldDirection = f.tangent * ((i % 2 == 0) ? 1f : -1f);
                motion.travelDistance = 34f;
                motion.speed = 2.2f + i * .35f;
                motion.phaseOffset = i * 11f;
                root = oldRoot;
            }
        }

        static void BuildHighwaySigns(ZoneFrame f)
        {
            Vector3 p = f.center + f.side * 31f + f.tangent * 13f;
            for (int side = -1; side <= 1; side += 2)
                Cube("ROAD | Highway Sign Support", p + f.tangent * side * 5.3f + Vector3.up * 3.2f,
                    new Vector3(.22f,6.4f,.22f), Quaternion.identity, darkMetal);
            Cube("ROAD | Overhead Direction Sign", p + Vector3.up * 6.5f,
                new Vector3(11f,2.4f,.28f), Facing(f.tangent), signFaceMat);
            // Simple reflective route arrows, represented as clean geometric symbols rather than baked text.
            Cube("ROAD | Sign Arrow Stem", p + Vector3.up * 6.45f + f.tangent * .2f,
                new Vector3(.12f,.12f,1.15f), Facing(f.tangent), markingMat);
            Cube("ROAD | Sign Arrow Head", p + Vector3.up * 6.45f + f.tangent * .75f,
                new Vector3(.72f,.12f,.12f), Quaternion.Euler(0f,90f,0f) * Facing(f.tangent), markingMat);
        }

        static void BuildFuelAndRestStop(ZoneFrame f)
        {
            Vector3 c = f.center + f.side * 48f + f.tangent * 18f;
            Cube("SERVICE | Fuel Station Forecourt", c + Vector3.down * .12f,
                new Vector3(30f,.22f,34f), Facing(f.tangent), serviceRoadMat);
            Cube("SERVICE | Fuel Station Shop", c + f.side * 12f + Vector3.up * 2.2f,
                new Vector3(12f,4.4f,10f), Facing(f.tangent), cityConcrete);
            Cube("SERVICE | Fuel Station Canopy", c + Vector3.up * 5f,
                new Vector3(17f,.45f,13f), Facing(f.tangent), whiteMat);
            for (int pump = -1; pump <= 1; pump++)
            {
                Vector3 q = c + f.tangent * (pump * 4.2f) - f.side * 2f;
                Cube("SERVICE | Fuel Pump", q + Vector3.up * 1.05f,
                    new Vector3(.8f,2.1f,.75f), Facing(f.tangent), fuelMat);
                Cube("SERVICE | Pump Display", q + Vector3.up * 1.55f + f.tangent * .39f,
                    new Vector3(.52f,.38f,.06f), Facing(f.tangent), trafficGlassMat);
            }
            Cube("SERVICE | Rest Area Shelter", c - f.side * 12f + Vector3.up * 1.8f,
                new Vector3(9f,3.6f,7f), Facing(f.tangent), darkMetal);
            for (int post = -1; post <= 1; post += 2)
                Cube("SERVICE | Shelter Post", c - f.side * 12f + f.tangent * post * 3.6f + Vector3.up * .9f,
                    new Vector3(.2f,1.8f,.2f), Quaternion.identity, whiteMat);
        }

        static void BuildRoadsideMarkers(ZoneFrame f, int count)
        {
            Vector3 c = f.center + f.side * 18f;
            for (int i = 0; i < count; i++)
            {
                Vector3 p = c + f.tangent * ((i - (count - 1) * .5f) * 22f);
                Cube("ROAD | Chevron Warning Board", p + Vector3.up * 1.55f,
                    new Vector3(1.8f,1.1f,.18f), Facing(f.tangent), signFaceMat);
                Cube("ROAD | Chevron Reflector", p + Vector3.up * 1.55f + f.tangent * .12f,
                    new Vector3(.16f,.78f,.08f), Facing(f.tangent), fuelMat);
                Cylinder("ROAD | Delineator Post", p + f.side * 2.8f + Vector3.up * .58f,
                    new Vector3(.12f,.58f,.12f), whiteMat);
            }
        }

        static GameObject Sphere(string name, Vector3 pos, Vector3 scale, Material mat, Quaternion? rotation = null)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name; go.transform.SetParent(root, true);
            go.transform.position = pos; go.transform.localScale = scale;
            if (rotation.HasValue) go.transform.rotation = rotation.Value;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Collider c = go.GetComponent<Collider>(); if (c != null) Object.DestroyImmediate(c);
            go.isStatic = true; return go;
        }

        static GameObject Cylinder(string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name; go.transform.SetParent(root, true);
            go.transform.position = pos; go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Collider c = go.GetComponent<Collider>(); if (c != null) Object.DestroyImmediate(c);
            go.isStatic = true; return go;
        }

        static GameObject CreateCone(string name, int segments)
        {
            GameObject go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            Vector3[] vertices = new Vector3[segments + 2];
            int[] triangles = new int[segments * 6];
            vertices[0] = new Vector3(0f, 1f, 0f);
            vertices[1] = new Vector3(0f, -1f, 0f);
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                vertices[i + 2] = new Vector3(Mathf.Cos(a), -1f, Mathf.Sin(a));
                int n = i * 6;
                int current = i + 2;
                int next = ((i + 1) % segments) + 2;
                triangles[n] = 0; triangles[n + 1] = current; triangles[n + 2] = next;
                triangles[n + 3] = 1; triangles[n + 4] = next; triangles[n + 5] = current;
            }
            Mesh mesh = new Mesh { name = name + " Mesh" };
            mesh.vertices = vertices; mesh.triangles = triangles; mesh.RecalculateNormals();
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            return go;
        }

        static GameObject Cube(string name, Vector3 position, Vector3 scale, Quaternion rotation, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(root, true);
            go.transform.SetPositionAndRotation(position, rotation); go.transform.localScale = scale;
            Renderer r = go.GetComponent<Renderer>(); r.sharedMaterial = material;
            Collider c = go.GetComponent<Collider>(); if (c != null) Object.DestroyImmediate(c);
            go.isStatic = true;
            return go;
        }

        static Material Make(string name, Color color, float metallic, float smoothness)
        {
            string path = "Assets/Generated/" + name.Replace(' ', '_') + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                Shader shader = Shader.Find("Standard");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
                m = new Material(shader); AssetDatabase.CreateAsset(m, path);
            }
            m.color = color; m.enableInstancing = true;
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m); return m;
        }

        static void EditorSceneManagerMarkDirty()
        {
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
        }
    }
}
#endif
