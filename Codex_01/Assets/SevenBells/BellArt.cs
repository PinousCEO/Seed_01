using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // Pixel rectangles use the top left of each original 1536 x 1024 sheet.
    internal static class BellArt
    {
        internal enum Part { Banner, Track, Heart, Shield, Swords, Star, Pause, Panel, Gold, Blue, Ivory, Castle, Camp, Bell }
        static Texture2D hud,menu;

        internal static RawImage Make(Transform parent,Part part,string name=null)
        {
            Rect crop=part switch {
                Part.Banner=>new Rect(40,9,1456,151),
                Part.Track=>new Rect(43,182,1450,124),
                Part.Heart=>new Rect(29,349,330,211),
                Part.Shield=>new Rect(388,328,214,235),
                Part.Swords=>new Rect(644,332,263,231),
                Part.Star=>new Rect(945,330,240,226),
                Part.Pause=>new Rect(1231,328,243,241),
                Part.Panel=>new Rect(19,10,686,998),
                Part.Gold=>new Rect(747,25,740,159),
                Part.Blue=>new Rect(747,189,740,157),
                Part.Ivory=>new Rect(747,351,740,158),
                Part.Castle=>new Rect(708,737,265,252),
                Part.Camp=>new Rect(978,747,283,249),
                Part.Bell=>new Rect(1263,740,255,252),
                _=>throw new System.ArgumentOutOfRangeException(nameof(part))
            };
            var graphic=UiKit.Rect(name??part.ToString(),parent).gameObject.AddComponent<RawImage>();
            if(part<Part.Panel)
            {
                if(!hud)hud=Resources.Load<Texture2D>("BellHud");
                graphic.texture=hud;
            }
            else
            {
                if(!menu)menu=Resources.Load<Texture2D>("BellMenu");
                graphic.texture=menu;
            }
            graphic.uvRect=new Rect(crop.x/1536f,1-crop.yMax/1024f,crop.width/1536f,crop.height/1024f);
            graphic.raycastTarget=false;
            return graphic;
        }
    }
}
