using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed class WindMailSky : RawImage
    {
        const string Art = "Watermill/Atelier/";
        const float TanHalfFov = .3443276f;
        internal const float HighAngle = 38;
        internal float CameraLift { get; private set; }
        Material water;
        HarborMarks gulls;
        float departure, opened, cutterAspect;
        bool holding;

        public void Open()
        {
            opened = Time.unscaledTime;
            texture = GameContent.Load<Texture2D>(Art + "MailHarbor");
            water = new Material(Resources.Load<Shader>(Art + "HarborWater"));
            material = water;
            water.SetTexture("_Upper", GameContent.Load<Texture2D>(Art + "WindVault"));
            water.SetTexture("_WaterMask", GameContent.Load<Texture2D>(Art + "HarborWaterMask"));
            water.SetTexture("_Detail", GameContent.Load<Texture2D>(Art + "HarborCaustics"));
            var ship = GameContent.Load<Texture2D>(Art + "PaintedCutter");
            cutterAspect = (float)ship.width / ship.height;
            water.SetTexture("_Cutter", ship);
            raycastTarget = false;
            gulls = UiKit.Rect("HarborGulls", transform).gameObject.AddComponent<HarborMarks>();
            UiKit.Fill(gulls.rectTransform);
            gulls.raycastTarget = false;
            Place();
        }

        public void Depart(float seconds) { departure = seconds; }
        public void HoldSky()
        {
            holding = true;
            CameraLift = HighAngle;
            Place();
            gulls.gameObject.SetActive(false);
        }

        void LateUpdate() { if (water && !holding) Place(); }
        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            if (water && gulls) Place();
        }

        void Place()
        {
            Vector2 size = rectTransform.rect.size;
            if (size.x <= 0 || size.y <= 0) return;
            float aspect = size.x / size.y, plateAspect = (float)texture.width / texture.height;
            float w = Mathf.Min(1, aspect/plateAspect), h = Mathf.Min(1, plateAspect/aspect);
            uvRect = new Rect((1-w)*.47f, (1-h)*.39f, w, h);
            float clock = Time.unscaledTime - opened;
            float run = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.18f, 4.25f, departure));
            Vector2 keel = Vector2.Lerp(new Vector2(.416f,.307f), new Vector2(.69f,.44f), run);
            float width = Mathf.Lerp(.595f,.336f,run);
            float hullHeight = width * plateAspect / cutterAspect;
            float lift = Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.28f,4.89f,departure));
            CameraLift = HighAngle * (holding ? 1 : lift);
            float horizon = ((.565f-uvRect.y)/h-.5f)*2*TanHalfFov;
            float ray = ((keel.y-uvRect.y)/h-.5f)*2*TanHalfFov;
            const float eyeHeight=.68f;
            float reach = eyeHeight / Mathf.Max(.012f,horizon-ray);
            Vector2 sea = reach * new Vector2(((keel.x-uvRect.x)/w-.5f)*2*TanHalfFov*aspect*Mathf.Sqrt(1+horizon*horizon),1+ray*horizon);
            water.SetFloat("_Tide",clock);
            water.SetVector("_Keel",new Vector4(keel.x,keel.y,width,hullHeight));
            water.SetVector("_Ship",new Vector4(sea.x,sea.y,eyeHeight,Mathf.SmoothStep(0,1,departure)));
            water.SetVector("_Course",new Vector4(.87f,.493f,run*2,departure));
            water.SetVector("_Aperture",new Vector4(uvRect.x,uvRect.y,w,h));
            water.SetVector("_Orbit",new Vector4(CameraLift*Mathf.Deg2Rad,HighAngle*Mathf.Deg2Rad,aspect,TanHalfFov));
            gulls.Fly(clock,departure,CameraLift*Mathf.Deg2Rad,uvRect);
        }

        protected override void OnDestroy()
        {
            if (water) Destroy(water);
            base.OnDestroy();
        }
    }
}
