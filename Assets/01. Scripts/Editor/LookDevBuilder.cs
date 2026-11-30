// 아트 검수용 LookDev 씬(기준 조명, 후처리, 공용 머티리얼)을 만들고 고정 카메라 3개로 스크린샷을 찍는 에디터 메뉴
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Dosirak.EditorTools
{
    public static class LookDevBuilder
    {
        private const string SceneDir = "Assets/04. Scenes/Dev";
        private const string ScenePath = SceneDir + "/LookDev.unity";
        private const string SharedMaterialDir = "Assets/07. Materials/Shared";
        private const string DevMaterialDir = "Assets/07. Materials/Dev";
        private const string ChartTexturePath = DevMaterialDir + "/T_Dev_ColorChecker_BC.png";
        private const string VolumeDir = "Assets/02. Data/Volumes";
        private const string VolumePath = VolumeDir + "/VP_Global.asset";
        private const string CookerPath = "Assets/05. Art/Models/Equipment/SM_Equip_RiceCooker.fbx";
        private const string ShotDir = "References/Tests";
        private const float TableTop = 0.9f;

        // 아트 가이드 4절 재질 표의 값. Smoothness = 1 - Roughness.
        // 스테인리스와 유광 플라스틱은 모서리 하이라이트가 날카롭지 않도록 범위의 가장 거친 값을 쓴다.
        private static readonly (string name, string hex, float metallic, float roughness)[] Materials =
        {
            ("M_Steel_Brushed", "#B8BCBF", 1f, 0.40f),
            ("M_Steel_Tray", "#B8BCBF", 1f, 0.45f),
            ("M_Plastic_BlackMatte", "#1C1B1A", 0f, 0.60f),
            ("M_Plastic_Glossy", "#1C1B1A", 0f, 0.35f),
            ("M_Plastic_LightGray", "#B8BCBF", 0f, 0.35f),
            ("M_Paint_Cream", "#EFE8D8", 0f, 0.88f),
            ("M_Tile_WarmGray", "#6E6862", 0f, 0.62f),
            ("M_Wood_Light", "#C8955E", 0f, 0.52f),
        };

        // 보정용 기준물. 18% 회색 구(sRGB 118), 크롬 구, 컬러 체커 받침.
        private static readonly (string name, string hex, float metallic, float roughness)[] DevMaterials =
        {
            ("M_Dev_Gray18", "#767676", 0f, 0.9f),
            ("M_Dev_Chrome", "#DCDCDC", 1f, 0f),
            ("M_Dev_ChartBack", "#202020", 0f, 0.9f),
        };

        // ColorChecker 24색 sRGB 값. 위 줄 왼쪽부터 1~6, 맨 아래 줄이 흰색에서 검정까지의 회색 6단계.
        private static readonly string[] CheckerHex =
        {
            "#735244", "#C29682", "#627A9D", "#576C43", "#8580B1", "#67BDAA",
            "#D67E2C", "#505BA6", "#C15A63", "#5E3C6C", "#9DBC40", "#E0A32E",
            "#383D96", "#469449", "#AF363C", "#E7C71F", "#BB5695", "#0885A1",
            "#F3F3F2", "#C8C8C8", "#A0A0A0", "#7A7A79", "#555555", "#343434",
        };

        [MenuItem("Dosirak/Dev/Build LookDev Scene")]
        public static void Build()
        {
            EnsureFolder(SceneDir);
            EnsureFolder(SharedMaterialDir);
            EnsureFolder(DevMaterialDir);
            EnsureFolder(VolumeDir);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            foreach (var m in Materials) SharedMaterial(SharedMaterialDir, m.name, m.hex, m.metallic, m.roughness);
            foreach (var m in DevMaterials) SharedMaterial(DevMaterialDir, m.name, m.hex, m.metallic, m.roughness);
            RemapModelMaterials(CookerPath);

            GraphicsSettings.lightsUseLinearIntensity = true;
            GraphicsSettings.lightsUseColorTemperature = true;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex("#EFE8D8") * 0.27f;
            RenderSettings.ambientEquatorColor = Hex("#EFE8D8") * 0.225f;
            RenderSettings.ambientGroundColor = Hex("#6E6862") * 0.18f;

            // 방: 크림 화이트 벽과 천장, 웜 그레이 타일 바닥
            Box("바닥", new Vector3(0f, -0.05f, 0f), new Vector3(6f, 0.1f, 6f), "M_Tile_WarmGray");
            Box("뒷벽", new Vector3(0f, 1.4f, 1.2f), new Vector3(6f, 2.8f, 0.1f), "M_Paint_Cream");
            Box("왼벽", new Vector3(-2.2f, 1.4f, 0f), new Vector3(0.1f, 2.8f, 6f), "M_Paint_Cream");
            Box("오른벽", new Vector3(2.2f, 1.4f, 0f), new Vector3(0.1f, 2.8f, 6f), "M_Paint_Cream");
            // 앞벽이 없으면 반사 프로브에 기본 하늘색이 찍혀 금속이 파랗게 보인다.
            Box("앞벽", new Vector3(0f, 1.4f, -1.8f), new Vector3(6f, 2.8f, 0.1f), "M_Paint_Cream");
            Box("천장", new Vector3(0f, 2.85f, 0f), new Vector3(6f, 0.1f, 6f), "M_Paint_Cream");
            Box("작업대", new Vector3(0f, TableTop / 2f, 0.6f), new Vector3(1.6f, TableTop, 0.7f), "M_Steel_Tray");
            Box("크기 비교 1m 큐브", new Vector3(1.6f, 0.5f, 0.6f), Vector3.one, "M_Wood_Light");

            var cooker = AssetDatabase.LoadAssetAtPath<GameObject>(CookerPath);
            if (cooker != null)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(cooker);
                // 모델 앞면이 +Z를 보므로 카메라 쪽(-Z)으로 돌린다.
                go.transform.SetPositionAndRotation(new Vector3(0f, TableTop, 0.6f), Quaternion.Euler(0f, 180f, 0f));
            }
            else Debug.LogWarning($"밥솥 모델이 없다. {CookerPath}");

            // 보정용 기준물. 작업대 왼쪽에 회색 구와 크롬 구, 오른쪽에 컬러 체커.
            Sphere("18% 회색 구", new Vector3(-0.62f, TableTop + 0.06f, 0.45f), 0.12f, $"{DevMaterialDir}/M_Dev_Gray18.mat");
            Sphere("크롬 구", new Vector3(-0.45f, TableTop + 0.06f, 0.45f), 0.12f, $"{DevMaterialDir}/M_Dev_Chrome.mat");
            ColorChecker(new Vector3(0.52f, TableTop + 0.11f, 0.5f));

            // 조명: 에셋 검수용 중립 조명. 6500K에서 회색 패치가 R, G, B 차이 2 이내로 나온다 (5000K는 24, 4000K는 45만큼 붉었다).
            // 밝기는 컬러 체커의 중간 회색(sRGB 122)이 화면에서 약 114~127로 나오도록 맞췄다. 가게 실제 조명은 가게 씬에서 따로 정한다.
            Light("천장 조명 1", LightType.Spot, new Vector3(-0.6f, 2.75f, 0.2f), Quaternion.Euler(90f, 0f, 0f), 6500f, 6.6f, LightShadows.Soft);
            Light("천장 조명 2", LightType.Spot, new Vector3(0.6f, 2.75f, 0.2f), Quaternion.Euler(90f, 0f, 0f), 6500f, 6.6f, LightShadows.None);
            Light("창문 햇빛", LightType.Directional, Vector3.zero, Quaternion.Euler(45f, 35f, 0f), 6500f, 0.36f, LightShadows.Soft);

            var probe = new GameObject("반사 프로브").AddComponent<ReflectionProbe>();
            probe.transform.position = new Vector3(0f, 1.4f, 0f);
            probe.size = new Vector3(4.4f, 2.8f, 6f);
            probe.mode = ReflectionProbeMode.Baked;

            var volume = new GameObject("Global Volume").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = GlobalProfile();

            // 고정 카메라 3개 (아트 가이드 검수 절차)
            ShotCamera("Cam_1인칭", new Vector3(0f, 1.65f, -0.15f), new Vector3(0f, 1.05f, 0.6f), 60f);
            ShotCamera("Cam_정면", new Vector3(0f, 1.1f, -0.6f), new Vector3(0f, 1.1f, 0.6f), 40f);
            ShotCamera("Cam_근접", new Vector3(0.12f, 1.15f, 0.12f), new Vector3(0f, 1.06f, 0.41f), 50f);
            ShotCamera("Cam_보정", new Vector3(0f, 1.25f, -0.45f), new Vector3(0f, 1.0f, 0.5f), 55f);

            EditorSceneManager.SaveScene(scene, ScenePath);
            // 금속이 방을 비추도록 반사 프로브를 굽는다. 정적 표시가 있어야 프로브에 찍힌다.
            foreach (var r in Object.FindObjectsByType<MeshRenderer>()) GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.ReflectionProbeStatic);
            EnsureFolder(SceneDir + "/LookDev");
            Lightmapping.BakeReflectionProbe(probe, SceneDir + "/LookDev/ReflectionProbe-0.exr");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"LookDev 씬을 만들었다. {ScenePath}");
        }

        [MenuItem("Dosirak/Dev/Capture LookDev Shots")]
        public static void Capture()
        {
            Directory.CreateDirectory(ShotDir);
            foreach (var cam in Object.FindObjectsByType<Camera>())
            {
                var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                var shot = cam.name.Replace("Cam_", "");
                var path = shot == "보정" ? $"{ShotDir}/lookdev_보정.png" : $"{ShotDir}/test_SM_Equip_RiceCooker_v1_{shot}.png";
                File.WriteAllBytes(path, tex.EncodeToPNG());
                cam.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(tex);
                Object.DestroyImmediate(rt);
                Debug.Log($"스크린샷 저장. {path}");
            }
        }

        private static void ShotCamera(string name, Vector3 position, Vector3 lookAt, float fov)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.transform.LookAt(lookAt);
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.03f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("#EFE8D8");
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
        }

        private static void Light(string name, LightType type, Vector3 position, Quaternion rotation, float kelvin, float intensity, LightShadows shadows)
        {
            var go = new GameObject(name);
            go.transform.SetPositionAndRotation(position, rotation);
            var light = go.AddComponent<Light>();
            light.type = type;
            light.useColorTemperature = true;
            light.colorTemperature = kelvin;
            light.color = Color.white;
            light.intensity = intensity;
            light.shadows = shadows;
            if (type != LightType.Spot) return;
            light.spotAngle = 120f;
            light.innerSpotAngle = 60f;
            light.range = 6f;
        }

        // 아트 가이드 3절 후처리 값
        private static VolumeProfile GlobalProfile()
        {
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (existing != null) AssetDatabase.DeleteAsset(VolumePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumePath);

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0f);
            color.contrast.Override(8f);
            color.saturation.Override(-5f);
            var white = profile.Add<WhiteBalance>(true);
            // 가이드 초안 +8은 스테인리스를 누렇게 만들어 0으로 시험 중이다.
            white.temperature.Override(0f);
            white.tint.Override(0f);
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.1f);
            bloom.intensity.Override(0.25f);
            bloom.scatter.Override(0.6f);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.18f);
            vignette.smoothness.Override(0.4f);

            foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        // FBX에 들어 있는 같은 이름의 머티리얼을 공용 머티리얼로 바꿔 끼운다.
        private static void RemapModelMaterials(string modelPath)
        {
            if (!(AssetImporter.GetAtPath(modelPath) is ModelImporter importer)) return;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            foreach (var m in Materials)
            {
                var shared = AssetDatabase.LoadAssetAtPath<Material>($"{SharedMaterialDir}/{m.name}.mat");
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name), shared);
            }
            importer.SaveAndReimport();
        }

        private static Material SharedMaterial(string dir, string name, string hex, float metallic, float roughness)
        {
            var path = $"{dir}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", Hex(hex));
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", 1f - roughness);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void Box(string name, Vector3 position, Vector3 size, string materialName)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{SharedMaterialDir}/{materialName}.mat");
        }

        private static void Sphere(string name, Vector3 position, float diameter, string materialPath)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = Vector3.one * diameter;
            go.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        }

        // 검은 받침 위에 24색 텍스처 한 장을 붙인 컬러 체커. 위를 향해 뒤로 15도 젖혀 세운다.
        private static void ColorChecker(Vector3 position)
        {
            var root = new GameObject("컬러 체커");
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(15f, 0f, 0f));
            var back = GameObject.CreatePrimitive(PrimitiveType.Cube);
            back.name = "받침";
            back.transform.SetParent(root.transform, false);
            back.transform.localPosition = new Vector3(0f, 0f, 0.003f);
            back.transform.localScale = new Vector3(0.29f, 0.2f, 0.004f);
            back.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{DevMaterialDir}/M_Dev_ChartBack.mat");

            // Quad는 -Z를 향하므로 카메라(-Z 쪽)에서 앞면이 보인다.
            var face = GameObject.CreatePrimitive(PrimitiveType.Quad);
            face.name = "24색";
            face.transform.SetParent(root.transform, false);
            face.transform.localScale = new Vector3(0.27f, 0.18f, 1f);
            Object.DestroyImmediate(face.GetComponent<Collider>());
            face.GetComponent<MeshRenderer>().sharedMaterial = CheckerMaterial();
        }

        private static Material CheckerMaterial()
        {
            var tex = new Texture2D(6, 4, TextureFormat.RGB24, false);
            for (var i = 0; i < CheckerHex.Length; i++) tex.SetPixel(i % 6, 3 - i / 6, Hex(CheckerHex[i]));
            File.WriteAllBytes(ChartTexturePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(ChartTexturePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(ChartTexturePath);
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.sRGBTexture = true;
            importer.SaveAndReimport();

            var material = SharedMaterial(DevMaterialDir, "M_Dev_ColorChecker", "#FFFFFF", 0f, 0.9f);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ChartTexturePath));
            return material;
        }

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;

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
