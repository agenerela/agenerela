using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheHunted.Editor
{
    /// <summary>
    /// Builds the grey-box lab: one containment room with a broken specimen tank, a corridor to a
    /// sealed door, dark fog and failing lights. Safe to re-run; it rebuilds the scene from scratch.
    /// </summary>
    public static class LabRoomBuilder
    {
        private const string Root = "Assets/TheHunted";
        private const string ScenePath = Root + "/Scenes/Lab.unity";
        private const string MaterialFolder = Root + "/Materials";
        private const string SettingsFolder = Root + "/Settings";

        // The room runs x -5..5, z 0..12, floor at y 0; the corridor runs south to z -4.
        private const float Height = 3.2f;
        private const float Wall = 0.2f;
        private const float DoorWidth = 1.4f;
        private const float DoorHeight = 2.2f;

        [MenuItem("TheHunted/Build Lab Room")]
        public static void Build()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Folder(Root + "/Scenes");
            Folder(MaterialFolder);
            Folder(SettingsFolder);

            Material concrete = Lit("Concrete", new Color(0.32f, 0.33f, 0.33f), 0.15f);
            Material tile = Lit("WallTile", new Color(0.46f, 0.52f, 0.49f), 0.35f);
            Material metal = Lit("Metal", new Color(0.24f, 0.25f, 0.27f), 0.6f);
            Material bench = Lit("BenchTop", new Color(0.12f, 0.12f, 0.13f), 0.5f);
            Material door = Lit("Door", new Color(0.22f, 0.15f, 0.1f), 0.3f);
            Material paper = Lit("Paper", new Color(0.85f, 0.83f, 0.76f), 0.05f);
            Material glass = Glowing("TankGlass", new Color(0.3f, 0.55f, 0.45f), new Color(0.05f, 0.35f, 0.2f));
            Material tube = Glowing("FluorescentTube", new Color(0.9f, 0.95f, 1f), new Color(1.6f, 1.75f, 1.9f));
            Material alarm = Glowing("AlarmLamp", new Color(0.6f, 0.05f, 0.05f), new Color(2.5f, 0.1f, 0.1f));

            BuildRoom(concrete, tile);
            BuildCorridor(concrete, tile, door);
            BuildProps(metal, bench, paper, glass);
            BuildLights(tube, alarm);
            BuildPlayer();
            BuildAtmosphere();

            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("TheHunted: built " + ScenePath);
        }

        private static void BuildRoom(Material floor, Material walls)
        {
            Transform room = new GameObject("Containment Room").transform;
            Block("Floor", room, new Vector3(0f, -0.05f, 6f), new Vector3(10f, 0.1f, 12f), floor);
            Block("Ceiling", room, new Vector3(0f, Height + 0.05f, 6f), new Vector3(10f, 0.1f, 12f), floor);
            Block("Wall North", room, new Vector3(0f, Height / 2f, 12f + Wall / 2f), new Vector3(10f, Height, Wall), walls);
            Block("Wall West", room, new Vector3(-5f - Wall / 2f, Height / 2f, 6f), new Vector3(Wall, Height, 12f), walls);
            Block("Wall East", room, new Vector3(5f + Wall / 2f, Height / 2f, 6f), new Vector3(Wall, Height, 12f), walls);

            // The south wall has a doorway into the corridor.
            float side = (10f - DoorWidth) / 2f;
            Block("Wall South Left", room, new Vector3(-5f + side / 2f, Height / 2f, -Wall / 2f), new Vector3(side, Height, Wall), walls);
            Block("Wall South Right", room, new Vector3(5f - side / 2f, Height / 2f, -Wall / 2f), new Vector3(side, Height, Wall), walls);
            Block("Wall Over Door", room, new Vector3(0f, (DoorHeight + Height) / 2f, -Wall / 2f), new Vector3(DoorWidth, Height - DoorHeight, Wall), walls);
        }

        private static void BuildCorridor(Material floor, Material walls, Material doorMaterial)
        {
            Transform corridor = new GameObject("Corridor").transform;
            Block("Floor", corridor, new Vector3(0f, -0.05f, -2f), new Vector3(2.2f, 0.1f, 4f), floor);
            Block("Ceiling", corridor, new Vector3(0f, Height + 0.05f, -2f), new Vector3(2.2f, 0.1f, 4f), floor);
            Block("Wall West", corridor, new Vector3(-1.1f - Wall / 2f, Height / 2f, -2f), new Vector3(Wall, Height, 4f), walls);
            Block("Wall East", corridor, new Vector3(1.1f + Wall / 2f, Height / 2f, -2f), new Vector3(Wall, Height, 4f), walls);
            Block("Wall End", corridor, new Vector3(0f, Height / 2f, -4f - Wall / 2f), new Vector3(2.2f, Height, Wall), walls);
            Block("Sealed Door", corridor, new Vector3(0f, 1.05f, -3.95f), new Vector3(1.2f, 2.1f, 0.08f), doorMaterial);
        }

        private static void BuildProps(Material metal, Material benchTop, Material paper, Material glass)
        {
            Transform props = new GameObject("Props").transform;

            LabBench("Lab Bench West", props, new Vector3(-3.4f, 0f, 5f), metal, benchTop);
            LabBench("Lab Bench East", props, new Vector3(3.4f, 0f, 7f), metal, benchTop);
            Block("Filing Cabinet", props, new Vector3(4.5f, 0.65f, 1.5f), new Vector3(0.6f, 1.3f, 0.6f), metal);
            Block("Desk", props, new Vector3(3.8f, 0.38f, 10.6f), new Vector3(1.4f, 0.76f, 0.7f), benchTop);
            Block("Research Note", props, new Vector3(3.7f, 0.765f, 10.5f), new Vector3(0.21f, 0.005f, 0.3f), paper).transform.Rotate(0f, 18f, 0f);

            // A locker the player can hide in later.
            Block("Hiding Locker", props, new Vector3(-4.5f, 1f, 9.8f), new Vector3(0.8f, 2f, 0.6f), metal);

            // A vent grate high on the east wall, the kind of way a monster gets around.
            Block("Vent Grate", props, new Vector3(4.98f, 2.6f, 4f), new Vector3(0.05f, 0.5f, 0.8f), metal);

            // The tank the monster broke out of: a base, the cracked glass, and shards on the floor.
            Block("Tank Base", props, new Vector3(0f, 0.15f, 10f), new Vector3(1.6f, 0.3f, 1.6f), metal);
            Shape(PrimitiveType.Cylinder, "Tank Glass", props, new Vector3(0f, 1.25f, 10f), Vector3.zero, new Vector3(1.2f, 0.95f, 1.2f), glass);
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 1.1f;
                Vector3 at = new Vector3(Mathf.Cos(angle) * (1.1f + i * 0.15f), 0.02f, 10f - Mathf.Abs(Mathf.Sin(angle)) * (1.2f + i * 0.2f));
                Block("Glass Shard", props, at, new Vector3(0.25f, 0.02f, 0.12f), glass).transform.Rotate(0f, i * 47f, 0f);
            }

            // A chair knocked over near the tank.
            Block("Knocked Chair", props, new Vector3(1.4f, 0.22f, 7.5f), new Vector3(0.45f, 0.45f, 0.45f), metal).transform.rotation = Quaternion.Euler(0f, 35f, 80f);
        }

        private static void BuildLights(Material tube, Material alarm)
        {
            Transform lights = new GameObject("Lights").transform;

            // One failing ceiling light over the middle of the room.
            GameObject fixture = Block("Fluorescent Fixture", lights, new Vector3(0f, Height - 0.03f, 6f), new Vector3(1.2f, 0.05f, 0.18f), tube);
            Object.DestroyImmediate(fixture.GetComponent<Collider>());
            Light flicker = Lamp("Fluorescent Light", lights, new Vector3(0f, Height - 0.3f, 6f), new Color(0.75f, 0.85f, 1f), 3f, 11f);
            flicker.gameObject.AddComponent<FlickerLight>().Tube = fixture.GetComponent<Renderer>();

            // A red emergency lamp over the doorway.
            GameObject lamp = Block("Alarm Lamp", lights, new Vector3(0f, DoorHeight + 0.25f, 0.12f), new Vector3(0.25f, 0.12f, 0.08f), alarm);
            Object.DestroyImmediate(lamp.GetComponent<Collider>());
            Lamp("Alarm Light", lights, new Vector3(0f, DoorHeight + 0.1f, 0.5f), new Color(1f, 0.1f, 0.08f), 1.5f, 6f);

            // A faint green glow from the broken tank.
            Lamp("Tank Glow", lights, new Vector3(0f, 1.2f, 10f), new Color(0.3f, 1f, 0.55f), 1.2f, 4.5f);
        }

        private static void BuildPlayer()
        {
            GameObject player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 0.05f, -3f);
            CharacterController body = player.AddComponent<CharacterController>();
            body.height = 1.8f;
            body.radius = 0.3f;
            body.center = new Vector3(0f, 0.9f, 0f);

            GameObject head = new GameObject("Head");
            head.tag = "MainCamera";
            head.transform.SetParent(player.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.68f, 0f);
            Camera camera = head.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.nearClipPlane = 0.05f;
            camera.fieldOfView = 70f;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            head.AddComponent<AudioListener>();

            GameObject torch = new GameObject("Flashlight");
            torch.transform.SetParent(head.transform, false);
            torch.transform.localPosition = new Vector3(0.18f, -0.15f, 0.1f);
            Light beam = torch.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.color = new Color(1f, 0.93f, 0.8f);
            beam.intensity = 9f;
            beam.range = 25f;
            beam.spotAngle = 55f;
            beam.innerSpotAngle = 25f;
            beam.shadows = LightShadows.Soft;

            FirstPersonPlayer controls = player.AddComponent<FirstPersonPlayer>();
            controls.Head = head.transform;
            controls.Flashlight = beam;
        }

        // Near-black ambient light, thick fog, no sky, and a grim post-process look.
        private static void BuildAtmosphere()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.035f, 0.04f, 0.05f);
            RenderSettings.reflectionIntensity = 0f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.04f;
            RenderSettings.fogColor = new Color(0.008f, 0.01f, 0.012f);

            LightingSettings lighting = Asset<LightingSettings>(SettingsFolder + "/LabLighting.lighting", () => new LightingSettings());
            lighting.bakedGI = false;
            lighting.realtimeGI = false;
            Lightmapping.lightingSettings = lighting;

            VolumeProfile profile = Asset<VolumeProfile>(SettingsFolder + "/LabVolume.asset", ScriptableObject.CreateInstance<VolumeProfile>);
            Override<Tonemapping>(profile).mode.Override(TonemappingMode.ACES);
            ColorAdjustments colour = Override<ColorAdjustments>(profile);
            colour.postExposure.Override(0.3f);
            colour.saturation.Override(-35f);
            colour.contrast.Override(15f);
            Override<Vignette>(profile).intensity.Override(0.45f);
            FilmGrain grain = Override<FilmGrain>(profile);
            grain.type.Override(FilmGrainLookup.Medium3);
            grain.intensity.Override(0.35f);
            Bloom bloom = Override<Bloom>(profile);
            bloom.intensity.Override(0.6f);
            bloom.threshold.Override(1f);
            EditorUtility.SetDirty(profile);

            Volume volume = new GameObject("Post Processing").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        private static void LabBench(string name, Transform parent, Vector3 at, Material frame, Material top)
        {
            Transform bench = new GameObject(name).transform;
            bench.SetParent(parent, false);
            bench.position = at;
            Block("Cabinet", bench, at + new Vector3(0f, 0.44f, 0f), new Vector3(2.3f, 0.88f, 0.8f), frame);
            Block("Top", bench, at + new Vector3(0f, 0.92f, 0f), new Vector3(2.4f, 0.08f, 0.9f), top);
            Shape(PrimitiveType.Cylinder, "Beaker", bench, at + new Vector3(-0.6f, 1.04f, 0.1f), Vector3.zero, new Vector3(0.12f, 0.08f, 0.12f), top);
            Shape(PrimitiveType.Cylinder, "Beaker Tipped", bench, at + new Vector3(0.4f, 1.01f, -0.1f), new Vector3(0f, 0f, 90f), new Vector3(0.1f, 0.07f, 0.1f), top);
        }

        private static GameObject Block(string name, Transform parent, Vector3 at, Vector3 size, Material material)
        {
            return Shape(PrimitiveType.Cube, name, parent, at, Vector3.zero, size, material);
        }

        private static GameObject Shape(PrimitiveType type, string name, Transform parent, Vector3 at, Vector3 euler, Vector3 size, Material material)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            shape.transform.SetParent(parent, false);
            shape.transform.position = at;
            shape.transform.eulerAngles = euler;
            shape.transform.localScale = size;
            shape.GetComponent<Renderer>().sharedMaterial = material;
            shape.isStatic = true;
            return shape;
        }

        private static Light Lamp(string name, Transform parent, Vector3 at, Color colour, float intensity, float range)
        {
            Light light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.position = at;
            light.type = LightType.Point;
            light.color = colour;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.Soft;
            return light;
        }

        private static Material Lit(string name, Color colour, float smoothness)
        {
            Material material = Asset<Material>(MaterialFolder + "/" + name + ".mat", () => new Material(Shader.Find("Universal Render Pipeline/Lit")));
            material.SetColor("_BaseColor", colour);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Glowing(string name, Color colour, Color glow)
        {
            Material material = Lit(name, colour, 0.8f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", glow);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return material;
        }

        // Loads the asset at path, or creates it there. Reusing it keeps its GUID across rebuilds.
        private static T Asset<T>(string path, System.Func<T> create) where T : Object
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                return existing;
            }

            T made = create();
            AssetDatabase.CreateAsset(made, path);
            return made;
        }

        private static T Override<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T component))
            {
                return component;
            }

            component = profile.Add<T>(true);
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        private static void Folder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
                Folder(parent);
                AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
            }
        }
    }
}
