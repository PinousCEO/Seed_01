using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace SevenBells
{
    // Only the mill machinery is projected into the painting. The guild plaza stays in its original frame.
    public sealed class PlazaMillwheel : RawImage
    {
        internal const float ArtWidth = 610f, ArtHeight = ArtWidth * 4 / 3;
        internal const float PixelsPerUnit = 59.6f, WaterLevel = -.96f, InletZ = -.07f;
        internal const int Buckets = 12;
        internal const float TurnSeconds = 17.5f;
        const int MillLayer = 26;
        Rect ViewBox => undershot ? Rect.MinMaxRect(100, 112, 256, 272) : Rect.MinMaxRect(100, 12, 425, 272);
        static readonly Vector2 Spindle = new(177.7f, 188.5f);
        static readonly Quaternion ViewAngle = Quaternion.Euler(28f, 36.5f, 0);
        static readonly Vector3 ViewRight = ViewAngle * Vector3.right, ViewUp = ViewAngle * Vector3.up;
        static readonly int Clock = Shader.PropertyToID("_Clock");

        Transform stage, rotor;
        Camera millCamera;
        Material river, timber, water, ink, depthPaint;
        Mesh movingWood, stationaryWood, stream, bucketWater;
        MillwheelModel.Water carried;
        RenderTexture frame;
        RenderTexture sunlightMap;
        CommandBuffer drawShadows;
        RectTransform paintingRect;
        int sampleScale;
        double flowTime;
        int savedInterval, savedSync, savedRate, requestedRate;
        bool pacing,undershot;

        internal static Vector3 AtDepth(Vector2 paper, float z)
        {
            float x = ((paper.x - Spindle.x) / PixelsPerUnit - z * ViewRight.z) / ViewRight.x;
            float y = ((Spindle.y - paper.y) / PixelsPerUnit - x * ViewUp.x - z * ViewUp.z) / ViewUp.y;
            return new Vector3(x, y, z);
        }

        internal static Vector2 Paper(Vector3 point) => Spindle + PixelsPerUnit *
            new Vector2(Vector3.Dot(point, ViewRight), -Vector3.Dot(point, ViewUp));

        internal static void Attach(Image painting,RectTransform riverMount=null)
        {
            var rect = UiKit.Rect("Millwheel", riverMount ? riverMount : painting.transform);
            var wheel = rect.gameObject.AddComponent<PlazaMillwheel>();
            wheel.raycastTarget = false;
            wheel.paintingRect = painting.rectTransform;
            wheel.undershot = riverMount != null;
            var art = new Vector2(ArtWidth, ArtHeight);
            Place(rect, wheel.ViewBox, art);
            if (riverMount)
            {
                riverMount.pivot = new Vector2(Spindle.x / art.x, 1 - Spindle.y / art.y);
                var surface = Paper(new Vector3(0, WaterLevel, 0));
                var contact = Vector2.Scale(surface, riverMount.sizeDelta / art);
                foreach (bool shadow in new[]{true,false})
                {
                    var ripple = UiKit.Rect(shadow ? "WheelShadow" : "WheelWake", riverMount);
                    UiKit.Fill(ripple);
                    if (shadow) ripple.SetAsFirstSibling();
                    ripple.gameObject.AddComponent<VillageAccents>().SetWheel(contact,shadow);
                }
            }
            wheel.Build(painting);
            if (riverMount) return;
            // Original painted front trestle covers the near end of the turning axle.
            var bearing = Layer("MillBearing", painting.transform, Rect.MinMaxRect(251, 328, 407, 506), new Vector2(1086, 1448));
            bearing.texture = GameContent.Load<Texture2D>("Watermill/GuildUI/MillBearing");
        }

        static void Place(RectTransform rect, Rect box, Vector2 art)
        {
            rect.anchorMin = new Vector2(box.xMin / art.x, 1 - box.yMax / art.y);
            rect.anchorMax = new Vector2(box.xMax / art.x, 1 - box.yMin / art.y);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        static RawImage Layer(string label, Transform parent, Rect box, Vector2 art)
        {
            var rect = UiKit.Rect(label, parent);
            Place(rect, box, art);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            return image;
        }

        void Build(Image painting)
        {
            stage = new GameObject("Plaza mill mechanism").transform;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(stage.gameObject, gameObject.scene);
            stage.position = new Vector3(0, -2048, 0);
            var woodShader = Resources.Load<Shader>("Watermill/GuildUI/MillJoinery");
            timber = new Material(woodShader) { mainTexture = painting.sprite.texture };
            timber.SetTexture("_Figure", GameContent.Load<Texture2D>("Watermill/GuildUI/Millwheel"));
            // Light comes from above the left bank, the same side as the highlights on the painted wood.
            Vector3 sunlight = (ViewAngle * new Vector3(-.48f, .77f, -.42f)).normalized;
            timber.SetVector("_Sun", sunlight);
            timber.SetFloat("_StageY", stage.position.y);
            var model = new MillwheelModel();
            movingWood = model.Rotor();
            stationaryWood = undershot ? model.RiverStand() : model.SupportAndSpout();
            rotor = Part("Oak wheel and shaft", movingWood, timber);
            Part("Wheel support", stationaryWood, timber);
            // On the village map the wheel dips straight into the existing channel.
            // The elevated feed and its spray belong only to the mill postcard.
            if (!undershot)
            {
                water = new Material(Resources.Load<Shader>("Watermill/GuildUI/PlazaSpill")) { mainTexture = painting.sprite.texture };
                water.SetFloat("_StageY", stage.position.y);
                stream = model.FeedWater(out float feedTime);
                carried = new MillwheelModel.Water(feedTime);
                bucketWater = carried.Mesh;
                Part("Headwater", stream, water);
                Part("Water in the buckets", bucketWater, water);
            }

            var eye = new GameObject("Plaza mill camera");
            eye.transform.SetParent(stage, false);
            millCamera = eye.AddComponent<Camera>();
            millCamera.enabled = false;
            eye.transform.localRotation = ViewAngle;
            Vector2 offset = (ViewBox.center - Spindle) / PixelsPerUnit;
            eye.transform.localPosition = ViewRight * offset.x - ViewUp * offset.y - ViewAngle * Vector3.forward * 5f;
            millCamera.orthographic = true;
            millCamera.orthographicSize = ViewBox.height / (2 * PixelsPerUnit);
            millCamera.aspect = ViewBox.width / ViewBox.height;
            millCamera.nearClipPlane = .1f;
            millCamera.farClipPlane = 10;
            millCamera.cullingMask = 1 << MillLayer;
            millCamera.depth = -12;
            millCamera.clearFlags = CameraClearFlags.SolidColor;
            millCamera.backgroundColor = Color.clear;
            millCamera.allowHDR = false;
            var data = millCamera.GetUniversalAdditionalCameraData();
            data.SetRenderer(1);
            data.renderShadows = data.renderPostProcessing = false;
            data.antialiasing = AntialiasingMode.None;

            if (!undershot)
            {
                river = new Material(Resources.Load<Shader>("Watermill/GuildUI/PlazaCurrent"));
                river.SetTexture("_FlowMap", GameContent.Load<Texture2D>("Watermill/GuildUI/PlazaFlow"));
                Vector2 surface = Paper(new Vector3(0, WaterLevel, -.16f));
                river.SetVector("_WaterPlane", new Vector4(surface.x, surface.y, -ViewUp.x / ViewRight.x, ArtWidth));
                river.SetVector("_MillBounds", new Vector4(ViewBox.x, ViewBox.y, 1 / ViewBox.width, 1 / ViewBox.height));
                painting.material = river;
            }
            SetUpShadows(sunlight);
            ink = new Material(Resources.Load<Shader>("Watermill/GuildUI/MillInk"));
            ink.SetVector("_Nib", new Vector4(.76f / ViewBox.width, .76f / ViewBox.height, 0, 0));
            material = ink;
            FitTarget();
            BeginPacing();
            flowTime = 0;
            Pose(0);
        }

        Transform Part(string label, Mesh mesh, Material finish)
        {
            var part = new GameObject(label) { layer = MillLayer };
            part.transform.SetParent(stage, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = finish;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return part.transform;
        }

        void FitTarget()
        {
            int k = Mathf.Clamp(Mathf.CeilToInt(paintingRect.rect.width * canvas.scaleFactor / ArtWidth * 2.1f), 3, 5);
            if (sampleScale == k) return;
            sampleScale = k;
            var target = new RenderTexture((int)ViewBox.width * k, (int)ViewBox.height * k, 24, RenderTextureFormat.ARGB32)
                { name = "Plaza mill", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            target.Create();
            timber.SetFloat("_ArtScale",k);
            millCamera.targetTexture = target;
            millCamera.enabled = true;
            texture = target;
            if (river) river.SetTexture("_Mill", target);
            if (frame) { frame.Release(); Destroy(frame); }
            frame = target;
        }

        void Update()
        {
            FitTarget();
            if (!GuildSettings.Motion) return;
            flowTime += Time.unscaledDeltaTime;
            Pose((float)flowTime);
        }

        void Pose(float seconds)
        {
            float angle = Mathf.Repeat(seconds / TurnSeconds, 1f) * 360f;
            rotor.localRotation = Quaternion.AngleAxis(undershot ? -angle : angle, Vector3.forward);
            // Occluders move in the same pose as the visible wheel. The stream and the bucket interiors share their shadows.
            drawShadows.Clear();
            drawShadows.SetRenderTarget(sunlightMap);
            drawShadows.ClearRenderTarget(false,true,Color.white);
            drawShadows.DrawMesh(movingWood,Matrix4x4.Rotate(rotor.localRotation),depthPaint);
            drawShadows.DrawMesh(stationaryWood,Matrix4x4.identity,depthPaint);
            var previous = RenderTexture.active;
            Graphics.ExecuteCommandBuffer(drawShadows);
            RenderTexture.active = previous;
            if (undershot) return;
            carried.Fill(angle * Mathf.Deg2Rad);
            river.SetFloat(Clock, seconds);
            river.SetVectorArray("_Landings",carried.Landings);
            water.SetFloat(Clock, seconds);
        }

        void BeginPacing()
        {
            if (pacing || !Application.isPlaying) return;
            pacing = true;
            savedInterval = OnDemandRendering.renderFrameInterval;
            savedSync = QualitySettings.vSyncCount;
            savedRate = Application.targetFrameRate;
            requestedRate = savedRate;
            if (savedInterval > 1) OnDemandRendering.renderFrameInterval = 1;
            if (savedSync > 1) QualitySettings.vSyncCount = 1;
            if (Application.isMobilePlatform || (savedSync == 0 && savedRate > 0))
            {
                double hz = Screen.currentResolution.refreshRateRatio.value;
                int refresh = hz > 0 ? Mathf.RoundToInt((float)hz) : 60;
                requestedRate = Mathf.Max(refresh, savedRate);
                Application.targetFrameRate = requestedRate;
            }
        }

        void SetUpShadows(Vector3 sun)
        {
            const float extent=1.7f;
            Vector3 horizontal=Vector3.Cross(Vector3.up,sun).normalized;
            Vector3 vertical=Vector3.Cross(sun,horizontal);
            Vector4 Row(Vector3 v)=>new(v.x/(2*extent),v.y/(2*extent),v.z/(2*extent),.5f);
            Matrix4x4 lightSpace=Matrix4x4.identity;
            lightSpace.SetRow(0,Row(horizontal));
            lightSpace.SetRow(1,Row(vertical));
            lightSpace.SetRow(2,Row(-sun));
            depthPaint=new Material(Resources.Load<Shader>("Watermill/GuildUI/MillShadow"));
            depthPaint.SetMatrix("_LightSpace",lightSpace);
            var format=SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RHalf)?RenderTextureFormat.RHalf:RenderTextureFormat.ARGB32;
            sunlightMap=new RenderTexture(256,256,0,format,RenderTextureReadWrite.Linear)
                {name="Mill sunlight",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            sunlightMap.Create();
            drawShadows=new CommandBuffer{name="Mill timber shadows"};
            foreach(var finish in new[]{timber,water})
            {
                if (!finish) continue;
                finish.SetTexture("_Sunlight",sunlightMap);
                finish.SetMatrix("_LightSpace",lightSpace);
            }
            if (!river) return;
            // Invert the illustrated camera projection on the horizontal river surface.
            Vector3 OnWater(Vector2 p)
            {
                float right=(p.x-Spindle.x)/PixelsPerUnit;
                float away=((Spindle.y-p.y)/PixelsPerUnit-ViewUp.y*WaterLevel)/Mathf.Sqrt(1-ViewUp.y*ViewUp.y);
                return new Vector3(ViewRight.x*right-ViewRight.z*away,WaterLevel,ViewRight.z*right+ViewRight.x*away);
            }
            Vector3 origin=OnWater(Vector2.zero);
            var plane=Matrix4x4.identity;
            plane.SetColumn(0,OnWater(Vector2.right)-origin);
            plane.SetColumn(1,OnWater(Vector2.up)-origin);
            plane.SetColumn(3,new Vector4(origin.x,origin.y,origin.z,1));
            river.SetMatrix("_RiverSun",lightSpace*plane);
            river.SetTexture("_Sunlight",sunlightMap);
        }

        protected override void OnDisable()
        {
            if (pacing)
            {
                if (savedRate != requestedRate && Application.targetFrameRate == requestedRate) Application.targetFrameRate = savedRate;
                if (savedSync > 1 && QualitySettings.vSyncCount == 1) QualitySettings.vSyncCount = savedSync;
                if (savedInterval > 1 && OnDemandRendering.renderFrameInterval == 1) OnDemandRendering.renderFrameInterval = savedInterval;
                pacing = false;
            }
            if (stage) stage.gameObject.SetActive(false);
            base.OnDisable();
        }
        protected override void OnEnable()
        {
            base.OnEnable();
            if (stage) { stage.gameObject.SetActive(true); BeginPacing(); }
        }
        protected override void OnDestroy()
        {
            if (millCamera) millCamera.targetTexture = null;
            if (stage) Destroy(stage.gameObject);
            if (frame) { frame.Release(); Destroy(frame); }
            if (movingWood) Destroy(movingWood);
            if (stationaryWood) Destroy(stationaryWood);
            if (stream) Destroy(stream);
            if (bucketWater) Destroy(bucketWater);
            if (timber) Destroy(timber);
            if (water) Destroy(water);
            if (ink) Destroy(ink);
            if (depthPaint) Destroy(depthPaint);
            if (sunlightMap) { sunlightMap.Release(); Destroy(sunlightMap); }
            drawShadows?.Release();
            if (river) Destroy(river);
            base.OnDestroy();
        }
    }
}
