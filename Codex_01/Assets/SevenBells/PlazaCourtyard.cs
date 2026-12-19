using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace SevenBells
{
    // The menu looks through one perspective camera onto the same ground, wheel and water meshes.
    // The low-resolution mirrored view lets moving paddles and nearby buildings appear in the stream.
    public sealed class PlazaCourtyard : MonoBehaviour
    {
        const int LandLayer = 26, WaterLayer = 27;
        const float WaterLevel = .035f, WheelPeriod = 16f;
        const string ResourcesPath = "Watermill/Courtyard/";
        static readonly int ReflectionMap = Shader.PropertyToID("_MillReflection");
        static readonly int WaterMode = Shader.PropertyToID("_WaterMode");
        static readonly int PaddlePhase = Shader.PropertyToID("_PaddlePhase");

        RawImage display;
        Transform stage, wheel;
        Quaternion channelDirection;
        Camera lens, mirror;
        Material daylight, river, channel, spray;
        RenderTexture frame, reflection;
        float age, nextReflection;
        int pixelWidth, pixelHeight;

        void Awake()
        {
            display = gameObject.AddComponent<RawImage>();
            display.raycastTarget = false;
            stage = new GameObject("Mill Courtyard").transform;
            // A canvas may have a screen-space scale or camera transform. Keep world metres independent.
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(stage.gameObject, gameObject.scene);
            daylight = new Material(Resources.Load<Shader>(ResourcesPath + "Daylight"));
            river = new Material(Resources.Load<Shader>(ResourcesPath + "Millwater"));
            daylight.SetTexture("_Chart", Resources.Load<Texture2D>(ResourcesPath + "Survey"));
            daylight.SetTexture("_Foliage", Resources.Load<Texture2D>(ResourcesPath + "Foliage"));
            channel = new Material(river);
            channel.SetFloat(WaterMode, 1);
            spray = new Material(river);
            spray.SetFloat(WaterMode, 2);
            var model = Resources.Load<CourtyardModel>(ResourcesPath + "Courtyard");
            foreach (var mesh in model.scenery) Place(mesh, daylight, LandLayer);
            wheel = Place(model.wheel, daylight, LandLayer);
            wheel.localPosition = model.axle;
            channelDirection = Quaternion.Euler(0, model.channelYaw, 0);
            wheel.localRotation = channelDirection;
            Place(model.river, river, WaterLayer);
            Place(model.headwater, channel, WaterLayer);
            Place(model.cascade, spray, WaterLayer);
            var sun = Child("Courtyard Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(42, 38, 0);
            sun.cullingMask = (1 << LandLayer) | (1 << WaterLayer);
            sun.color = Color.white;
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .88f;
            sun.shadowBias = .055f;
            sun.shadowNormalBias = .22f;
            lens = CameraFor("Courtyard Camera", -8, sun.cullingMask, true);
            mirror = CameraFor("Stream Reflection", -9, 1 << LandLayer, false);
            lens.enabled = mirror.enabled = false;
        }

        GameObject Child(string objectName)
        {
            var part = new GameObject(objectName);
            part.layer = LandLayer;
            part.transform.SetParent(stage, false);
            return part;
        }

        Transform Place(Mesh mesh, Material material, int layer)
        {
            var part = Child(mesh.name);
            part.layer = layer;
            if (mesh.isReadable) mesh.UploadMeshData(true);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var surface = part.AddComponent<MeshRenderer>();
            surface.sharedMaterial = material;
            surface.lightProbeUsage = LightProbeUsage.Off;
            surface.reflectionProbeUsage = ReflectionProbeUsage.Off;
            if (layer == WaterLayer) surface.shadowCastingMode = ShadowCastingMode.Off;
            return part.transform;
        }

        Camera CameraFor(string objectName, float depth, int mask, bool shadows)
        {
            var cam = Child(objectName).AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(173, 206, 207, 255);
            cam.cullingMask = mask;
            cam.depth = depth;
            cam.nearClipPlane = .25f;
            cam.farClipPlane = 74;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.useOcclusionCulling = false;
            var data = cam.GetUniversalAdditionalCameraData();
            data.SetRenderer(1);
            data.renderShadows = shadows;
            data.renderPostProcessing = false;
            data.requiresColorOption = CameraOverrideOption.Off;
            data.requiresDepthOption = CameraOverrideOption.Off;
            return cam;
        }

        void LateUpdate()
        {
            var rect = display.rectTransform.rect;
            if (rect.width < 1 || rect.height < 1) return;
            float canvasScale = display.canvas ? display.canvas.scaleFactor : 1;
            float scale = Mathf.Min(canvasScale * 1.2f, 1536f / Mathf.Max(rect.width, rect.height));
            int width = Mathf.Max(2, Mathf.RoundToInt(rect.width * scale));
            int height = Mathf.Max(2, Mathf.RoundToInt(rect.height * scale));
            if (pixelWidth != width || pixelHeight != height) Resize(width, height);
            age += Time.unscaledDeltaTime;
            float aspect = rect.width / rect.height;
            // A short lens shift is enough to reveal the depth without rocking the horizon.
            float drift = Mathf.Sin(age * .17f);
            Vector3 focus = new(-.31f, .77f, 1.12f);
            lens.transform.position = new Vector3(-2.90f + .22f * drift, 10.8f, -15.35f);
            lens.transform.LookAt(focus + Vector3.right * (.055f * drift));
            lens.aspect = aspect;
            lens.fieldOfView = Mathf.Max(41.5f, Camera.HorizontalToVerticalFieldOfView(26f, aspect));
            wheel.localRotation = channelDirection * Quaternion.AngleAxis(age * (360f / WheelPeriod), Vector3.forward);
            spray.SetFloat(PaddlePhase, age * (12f / WheelPeriod));
            mirror.enabled = age >= nextReflection;
            if (!mirror.enabled) return;
            nextReflection = age + 1f / 18f;
            Vector3 eye = lens.transform.position;
            mirror.transform.position = new Vector3(eye.x, 2 * WaterLevel - eye.y, eye.z);
            mirror.transform.rotation = Quaternion.LookRotation(Vector3.Reflect(lens.transform.forward, Vector3.up), Vector3.up);
            var flip = Matrix4x4.Scale(new Vector3(1, -1, 1));
            flip.m13 = 2 * WaterLevel;
            var view = lens.worldToCameraMatrix * flip;
            mirror.worldToCameraMatrix = view;
            mirror.aspect = aspect;
            mirror.fieldOfView = lens.fieldOfView;
            Vector3 normal = view.MultiplyVector(Vector3.up);
            Vector3 point = view.MultiplyPoint(new Vector3(0, WaterLevel + .014f, 0));
            mirror.projectionMatrix = lens.CalculateObliqueMatrix(new Vector4(normal.x, normal.y, normal.z, -Vector3.Dot(point, normal)));
        }

        void Resize(int width, int height)
        {
            ReleaseTargets();
            pixelWidth = width;
            pixelHeight = height;
            frame = Target("Courtyard", width, height);
            reflection = Target("Water reflection", Mathf.Max(2, width / 3), Mathf.Max(2, height / 3));
            lens.targetTexture = frame;
            mirror.targetTexture = reflection;
            river.SetTexture(ReflectionMap, reflection);
            display.texture = frame;
            lens.enabled = true;
            nextReflection = age;
        }

        static RenderTexture Target(string label, int width, int height)
        {
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
                { name = label, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            target.Create();
            return target;
        }

        void OnEnable() { if (stage) { stage.gameObject.SetActive(true); nextReflection = age; } }
        void OnDisable() { if (stage) stage.gameObject.SetActive(false); }

        void ReleaseTargets()
        {
            if (display) display.texture = null;
            if (lens) lens.targetTexture = null;
            if (mirror) mirror.targetTexture = null;
            if (frame) { frame.Release(); Destroy(frame); }
            if (reflection) { reflection.Release(); Destroy(reflection); }
        }

        void OnDestroy()
        {
            ReleaseTargets();
            if (stage) Destroy(stage.gameObject);
            if (daylight) Destroy(daylight);
            if (river) Destroy(river);
            if (channel) Destroy(channel);
            if (spray) Destroy(spray);
        }
    }
}
