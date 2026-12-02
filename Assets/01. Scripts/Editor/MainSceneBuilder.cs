// 메인 게임 씬의 기본 구조(주방, 주문 창구, 야외 카운터, 조명)를 처음 한 번 만드는 에디터 메뉴
using System.IO;
using Dosirak.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Dosirak.EditorTools
{
    public static class MainSceneBuilder
    {
        private const string SceneDir = "Assets/04. Scenes/Main";
        private const string ScenePath = SceneDir + "/Main.unity";
        private const string SharedDir = "Assets/07. Materials/Shared";
        private const string DevDir = "Assets/07. Materials/Dev";
        private const string VolumePath = "Assets/02. Data/Volumes/VP_Global.asset";
        private const string CookerPath = "Assets/05. Art/Models/Equipment/SM_Equip_RiceCooker.fbx";
        private const string InputPath = "Assets/02. Data/Input/PlayerControls.inputactions";

        // 주방 크기 (x 0~W, z 0~D). 위쪽 벽(z = D)에 주문 창구, 왼쪽 벽(x = 0)에 야외로 나가는 문이 있다.
        private const float W = 6f, D = 5f, H = 2.8f, T = 0.1f;
        private const float WindowX0 = 3.2f, WindowX1 = 5.2f, WindowSill = 0.95f, WindowTop = 2.0f;
        private const float DoorZ0 = 3.8f, DoorZ1 = 4.8f, DoorTop = 2.1f;

        [MenuItem("Dosirak/Main/Build Main Scene")]
        public static void Build()
        {
            // 씬을 손으로 고친 뒤 실수로 덮어쓰지 않도록 묻는다.
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("메인 씬 다시 만들기", "손으로 고친 내용이 모두 사라진다. 다시 만들겠습니까?", "다시 만들기", "취소")) return;
            EnsureFolder(SceneDir);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var ground = DevMaterial("M_Dev_Ground", "#8A8784", 0.9f);
            var root = new GameObject("가게").transform;

            // 바깥 바닥과 주방 바닥
            Box(root, "바깥 바닥", new Vector3(2f, -0.06f, 5f), new Vector3(20f, 0.08f, 20f), ground);
            Box(root, "주방 바닥", new Vector3(W / 2f, -0.025f, D / 2f), new Vector3(W, 0.05f, D), "M_Tile_WarmGray");

            // 주방 벽. 위쪽 벽은 주문 창구, 왼쪽 벽은 문 자리를 비운다.
            var walls = new GameObject("주방 벽").transform;
            walls.SetParent(root);
            Wall(walls, "아래 벽", 0f, W, -T / 2f, T / 2f, 0f, H);
            Wall(walls, "오른 벽", W - T / 2f, W + T / 2f, 0f, D, 0f, H);
            Wall(walls, "위 벽 왼쪽", 0f, WindowX0, D - T / 2f, D + T / 2f, 0f, H);
            Wall(walls, "위 벽 오른쪽", WindowX1, W, D - T / 2f, D + T / 2f, 0f, H);
            Wall(walls, "창구 아래", WindowX0, WindowX1, D - T / 2f, D + T / 2f, 0f, WindowSill);
            Wall(walls, "창구 위", WindowX0, WindowX1, D - T / 2f, D + T / 2f, WindowTop, H);
            Wall(walls, "왼 벽 아래쪽", -T / 2f, T / 2f, 0f, DoorZ0, 0f, H);
            Wall(walls, "왼 벽 위쪽", -T / 2f, T / 2f, DoorZ1, D, 0f, H);
            Wall(walls, "문 위", -T / 2f, T / 2f, DoorZ0, DoorZ1, DoorTop, H);
            Box(root, "주방 천장", new Vector3(W / 2f, H + 0.05f, D / 2f), new Vector3(W + T, 0.1f, D + T), "M_Paint_Cream");

            // 주문 창구 선반. 벽을 가로질러 안팎에서 모두 닿는다. 완성 음식을 올리면 바깥에서 포장한다.
            Box(root, "주문 창구 선반", new Vector3((WindowX0 + WindowX1) / 2f, WindowSill + 0.02f, D), new Vector3(WindowX1 - WindowX0, 0.04f, 0.6f), "M_Steel_Tray");

            // 야외 카운터 구역. 주방 위쪽 바깥과 왼쪽 문 밖을 L자로 덮는 차양 아래다.
            var outside = new GameObject("야외 카운터 구역").transform;
            outside.SetParent(root);
            Box(outside, "차양 앞", new Vector3(1.5f, 2.95f, 6.15f), new Vector3(9f, 0.1f, 2.3f), "M_Paint_Cream");
            Box(outside, "차양 옆", new Vector3(-1.5f, 2.95f, 4.15f), new Vector3(3f, 0.1f, 1.7f), "M_Paint_Cream");
            Box(outside, "야외 카운터 몸통", new Vector3(1.5f, 0.43f, 6.9f), new Vector3(8f, 0.86f, 0.6f), "M_Wood_Light");
            Box(outside, "야외 카운터 상판", new Vector3(1.5f, 0.88f, 6.9f), new Vector3(8.04f, 0.04f, 0.64f), "M_Steel_Tray");
            Box(outside, "POS기 자리", new Vector3(4.6f, 0.98f, 6.95f), new Vector3(0.35f, 0.16f, 0.3f), "M_Plastic_BlackMatte");
            Box(outside, "포장대", new Vector3(-2.2f, 0.45f, 5.3f), new Vector3(0.7f, 0.9f, 1.6f), "M_Steel_Tray");

            // 주방 기구 자리. 지금은 크기만 잡은 상자이고, 모델이 생기면 바꾼다.
            var kitchen = new GameObject("주방 기구").transform;
            kitchen.SetParent(root);
            Counter(kitchen, "작업대 1", 0.3f, 1.8f, 0.05f, 0.75f, 0.9f);
            Counter(kitchen, "튀김기 1", 1.9f, 2.5f, 0.05f, 0.75f, 0.9f);
            Counter(kitchen, "튀김기 2", 2.55f, 3.15f, 0.05f, 0.75f, 0.9f);
            Counter(kitchen, "튀김 워머", 3.25f, 4.05f, 0.05f, 0.75f, 0.9f);
            Counter(kitchen, "싱크대", 4.2f, 5.4f, 0.05f, 0.75f, 0.9f);
            Counter(kitchen, "가운데 작업대", 2.0f, 4.0f, 2.2f, 2.9f, 0.9f);
            Counter(kitchen, "냉장고", 5.2f, 5.95f, 1.2f, 2.0f, 1.9f);
            Counter(kitchen, "밥솥 받침대", 5.25f, 5.95f, 2.2f, 3.6f, 0.75f);
            Counter(kitchen, "재료 선반", 0.05f, 0.5f, 0.9f, 3.3f, 1.8f);
            var cooker = AssetDatabase.LoadAssetAtPath<GameObject>(CookerPath);
            if (cooker != null)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(cooker, kitchen);
                // 모델 앞면이 +Z라서 -90도 돌려 주방 안쪽(-X)을 보게 한다.
                go.transform.SetPositionAndRotation(new Vector3(5.6f, 0.75f, 2.9f), Quaternion.Euler(0f, -90f, 0f));
            }

            BuildLighting(root);
            BuildPlayer();

            EditorSceneManager.SaveScene(scene, ScenePath);
            var probe = Object.FindAnyObjectByType<ReflectionProbe>();
            foreach (var r in Object.FindObjectsByType<MeshRenderer>()) GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.ReflectionProbeStatic);
            EnsureFolder(SceneDir + "/Main");
            Lightmapping.BakeReflectionProbe(probe, SceneDir + "/Main/ReflectionProbe-0.exr");
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"메인 씬을 만들었다. {ScenePath}");
        }

        // 조명: 아트 가이드 2절 초안 값에서 시작한다. 천장 4000K, 창문 햇빛 5500K. 밝기는 LookDev 보정값(천장 6.6)을 따른다.
        private static void BuildLighting(Transform root)
        {
            GraphicsSettings.lightsUseLinearIntensity = true;
            GraphicsSettings.lightsUseColorTemperature = true;
            RenderSettings.skybox = SkyMaterial();
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.42f, 0.44f, 0.47f);
            RenderSettings.ambientEquatorColor = new Color(0.36f, 0.35f, 0.33f);
            RenderSettings.ambientGroundColor = new Color(0.18f, 0.17f, 0.16f);

            var lights = new GameObject("조명").transform;
            lights.SetParent(root);
            var shadowed = 0;
            foreach (var x in new[] { 1f, 3f, 5f })
            foreach (var z in new[] { 1.25f, 3.75f })
                Spot(lights, $"주방 천장 조명 ({x}, {z})", new Vector3(x, H - 0.05f, z), 4000f, 6.6f, shadowed++ < 2);
            Spot(lights, "차양 조명 1", new Vector3(-0.5f, 2.85f, 6.2f), 4000f, 6.6f, false);
            Spot(lights, "차양 조명 2", new Vector3(3f, 2.85f, 6.2f), 4000f, 6.6f, false);

            var sun = new GameObject("햇빛").AddComponent<Light>();
            sun.transform.SetParent(lights);
            sun.transform.rotation = Quaternion.Euler(50f, 160f, 0f);
            sun.type = LightType.Directional;
            sun.useColorTemperature = true;
            sun.colorTemperature = 5500f;
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;

            var probe = new GameObject("주방 반사 프로브").AddComponent<ReflectionProbe>();
            probe.transform.SetParent(lights);
            probe.transform.position = new Vector3(W / 2f, H / 2f, D / 2f);
            probe.size = new Vector3(W, H, D);
            probe.mode = ReflectionProbeMode.Baked;

            var volume = new GameObject("Global Volume").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
        }

        private static void BuildPlayer()
        {
            var input = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            var player = new GameObject("Player");
            player.layer = LayerMask.NameToLayer("Ignore Raycast");
            player.transform.position = new Vector3(3f, 0f, 1.6f);
            var characterController = player.AddComponent<CharacterController>();
            characterController.height = 1.8f;
            characterController.radius = 0.3f;
            characterController.center = new Vector3(0f, 0.9f, 0f);

            var cameraRoot = new GameObject("CameraRoot");
            cameraRoot.tag = "MainCamera";
            cameraRoot.transform.SetParent(player.transform, false);
            cameraRoot.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            var cam = cameraRoot.AddComponent<Camera>();
            cam.nearClipPlane = 0.03f;
            cam.fieldOfView = 70f;
            cameraRoot.AddComponent<AudioListener>();
            cameraRoot.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;

            var holdPoint = new GameObject("HoldPoint");
            holdPoint.transform.SetParent(cameraRoot.transform, false);
            holdPoint.transform.localPosition = new Vector3(0.25f, -0.22f, 0.5f);

            var controller = player.AddComponent<PlayerController>();
            Set(controller, "actions", input);
            Set(controller, "cameraRoot", cameraRoot.transform);
            var interactor = player.AddComponent<PlayerInteractor>();
            Set(interactor, "actions", input);
            Set(interactor, "cam", cam);
            Set(interactor, "holdPoint", holdPoint.transform);
            Set(interactor, "controller", controller);
            var preview = player.AddComponent<PlacementPreview>();
            Set(interactor, "preview", preview);
            var carrier = player.AddComponent<FixtureCarrier>();
            Set(carrier, "holdPoint", holdPoint.transform);
            Set(carrier, "preview", preview);
            Set(carrier, "grid", player.AddComponent<PlacementGrid>());
            Set(interactor, "carrier", carrier);
        }

        private static void Spot(Transform parent, string name, Vector3 position, float kelvin, float intensity, bool shadows)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent);
            light.transform.SetPositionAndRotation(position, Quaternion.Euler(90f, 0f, 0f));
            light.type = LightType.Spot;
            light.useColorTemperature = true;
            light.colorTemperature = kelvin;
            light.intensity = intensity;
            // 천장 LED 패널처럼 넓게 퍼지도록 각도를 크게 준다.
            light.spotAngle = 160f;
            light.innerSpotAngle = 100f;
            light.range = 6f;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        }

        // x0~x1, z0~z1, y0~y1 범위를 채우는 벽 조각
        private static void Wall(Transform parent, string name, float x0, float x1, float z0, float z1, float y0, float y1)
        {
            Box(parent, name, new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, y1 - y0, z1 - z0), "M_Paint_Cream");
        }

        // 바닥에 놓이는 기구 자리 상자
        private static void Counter(Transform parent, string name, float x0, float x1, float z0, float z1, float height)
        {
            Box(parent, name, new Vector3((x0 + x1) / 2f, height / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, height, z1 - z0), "M_Steel_Tray");
        }

        private static void Box(Transform parent, string name, Vector3 position, Vector3 size, string sharedMaterial)
        {
            Box(parent, name, position, size, AssetDatabase.LoadAssetAtPath<Material>($"{SharedDir}/{sharedMaterial}.mat"));
        }

        private static void Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = position;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        // 바깥 하늘. 창구와 문 너머로 보이고 반사 프로브에도 찍힌다. 임시로 Unity 기본 절차 하늘을 쓴다.
        private static Material SkyMaterial()
        {
            var path = $"{DevDir}/M_Dev_Sky.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("Skybox/Procedural"));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        // 아직 공용 머티리얼이 없는 바깥 바닥용 임시 머티리얼
        private static Material DevMaterial(string name, string hex, float roughness)
        {
            var path = $"{DevDir}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta);
            material.SetFloat("_Smoothness", 1f - roughness);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var slash = path.LastIndexOf('/');
            var parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }
    }
}
