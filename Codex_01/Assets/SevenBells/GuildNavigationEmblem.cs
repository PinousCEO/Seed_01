using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // Illustrated tabs share one texture with their copies in the guild and summon screens.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class GuildNavigationEmblem : RawImage
    {
        static Texture2D atlas;

        internal static GuildNavigationEmblem Make(Transform parent, MainMenu.Page page) =>
            Cell(parent,"Emblem",(int)page);

        internal static GuildNavigationEmblem Settings(Transform parent) =>
            Cell(parent,"SettingsIcon",7);

        static GuildNavigationEmblem Cell(Transform parent,string name,int slot)
        {
            var graphic=UiKit.Rect(name,parent).gameObject.AddComponent<GuildNavigationEmblem>();
            graphic.raycastTarget=false;
            if(!atlas)atlas=GameContent.Load<Texture2D>("Watermill/GuildUI/GuildEmblems");
            graphic.texture=atlas;
            graphic.enabled=atlas;
            // The sheet reads left to right from the top. Unity UVs start at the bottom.
            const int columns=4, rows=2;
            graphic.uvRect=new Rect((slot%columns)/(float)columns,1-(slot/columns+1)/(float)rows,1f/columns,1f/rows);
            return graphic;
        }

        internal void SetSelected(bool value)
        {
            rectTransform.localScale=Vector3.one*(value ? 1.09f : 1);
        }
    }
}
