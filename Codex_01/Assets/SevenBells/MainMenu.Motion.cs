using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        // Ellipses are in the original portrait illustration's UVs (origin at bottom left).
        static readonly (Vector4 light, float waterline, Color32 tint)[] Atmospheres = {
            (new Vector4(.74f,.84f,.42f,.55f), 0,    new Color32(255,201,115,255)),
            (new Vector4(.82f,.84f,.35f,.31f), 0,    new Color32(143,204,255,255)),
            (new Vector4(.22f,.83f,.45f,.42f), .25f, new Color32(151,242,172,255)),
            (new Vector4(.45f,.80f,.55f,.65f), 0,    new Color32(255,209,121,255)),
            (new Vector4(.85f,.54f,.19f,.20f), .45f, new Color32(211,145,255,255)),
            (new Vector4(.51f,.49f,.30f,.23f), .35f, new Color32(255,201,98,255)),
            (new Vector4(.24f,.77f,.42f,.51f), 0,    new Color32(255,171,121,255))
        };

        static readonly int ClockId = Shader.PropertyToID("_Clock");
        static readonly int ArrivalId = Shader.PropertyToID("_Arrival");
        readonly Image[] tabLights = new Image[Navigation.Length];
        Material sceneLight, mapLight, selectionLight;
        float pageOpened;

        void BuildMenuMotion()
        {
            sceneLight = new Material(Resources.Load<Shader>("Watermill/MenuScenery"));
            var shader = Resources.Load<Shader>("Watermill/NavigationLight");
            mapLight = new Material(shader);
            selectionLight = new Material(shader);
            scenery.material = sceneLight;
            mapLight.SetColor("_Tint", new Color32(255,188,66,255));
            mapLight.SetFloat("_Map", 1);
        }

        void SetPageMotion(Page page)
        {
            var art = Atmospheres[(int)page];
            sceneLight.SetVector("_Source", art.light);
            sceneLight.SetFloat("_Waterline", art.waterline);
            sceneLight.SetColor("_Tint", art.tint);
            selectionLight.SetColor("_Tint", art.tint);
            selectionLight.SetFloat("_Strength", .68f);
            pageOpened = Time.unscaledTime;
            AnimateMenuLight();
        }

        void AnimateMenuLight()
        {
            float now = Time.unscaledTime;
            float arrival = Mathf.Clamp01(1f - (now - pageOpened) / .75f);
            sceneLight.SetFloat(ClockId, now);
            selectionLight.SetFloat(ClockId, now);
            mapLight.SetFloat(ArrivalId, tab == Page.Expedition ? arrival : 0);
            selectionLight.SetFloat(ArrivalId, arrival);
        }

        void OnDestroy()
        {
            if (sceneLight) Destroy(sceneLight);
            if (mapLight) Destroy(mapLight);
            if (selectionLight) Destroy(selectionLight);
        }
    }
}
