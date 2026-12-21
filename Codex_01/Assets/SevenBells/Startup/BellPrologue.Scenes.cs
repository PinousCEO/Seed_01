using System;
using UnityEngine;
using UnityEngine.UI;
using static SevenBells.GuildSettings;

namespace SevenBells
{
    internal sealed partial class BellPrologue
    {
        readonly struct Cut
        {
            public readonly Vector2 tl,tr,br,bl;
            public Cut(int x0,int y0,int x1,int y1,int x2,int y2,int x3,int y3)
            {
                tl = new(x0,y0); tr = new(x1,y1); br = new(x2,y2); bl = new(x3,y3);
            }
        }

        // Gutters on a 684 x 1040 sheet. Read each row left to right.
        static readonly Cut[] Cuts = {
            new(  0,  0, 684,  0, 684,278,   0,302),
            new(  0,314, 335,302, 306,655,   0,639),
            new(347,301, 684,290, 684,675, 318,656),
            new(  0,651, 235,663, 270,1040,  0,1040),
            new(247,664, 684,687, 684,1040,282,1040),

            new(  0,  0, 329,  0, 302,333,   0,318),
            new(341,  0, 684,  0, 684,352, 314,334),
            new(  0,330, 684,364, 684,642,   0,676),
            new(  0,688, 336,671, 314,1040,  0,1040),
            new(348,671, 684,654, 684,1040,326,1040),

            new(  0,  0, 684,  0, 684,212,   0,212),
            new(  0,224, 336,224, 336,580,   0,580),
            new(348,224, 684,224, 684,580, 348,580),
            new(  0,592, 684,592, 684,758,   0,783),
            new(  0,795, 684,770, 684,1040,  0,1040)
        };

        const float DialogueBand = 96;

        void BuildPanel(int slot)
        {
            int index = page*PerPage+slot;
            var p = Cuts[index];
            var lo = Vector2.Min(Vector2.Min(p.tl,p.tr),Vector2.Min(p.br,p.bl));
            var hi = Vector2.Max(Vector2.Max(p.tl,p.tr),Vector2.Max(p.br,p.bl));
            var scale = sheet.rect.height/SheetHeight;
            float w = hi.x-lo.x, h = (hi.y-lo.y)*scale;
            var cut = Box(UiKit.Rect("Cut"+(slot+1),sheet),lo.x+w*.5f-sheet.rect.width*.5f,
                sheet.rect.height*.5f-lo.y*scale-h*.5f,w,h);
            resting[slot] = cut.anchoredPosition;
            panels[slot] = cut.gameObject.AddComponent<CanvasGroup>();
            panels[slot].blocksRaycasts = false;
            PrologueInk.Shape(cut,p.tl,p.tr,p.br,p.bl,0,Ink);
            var stencil = Box(UiKit.Rect("Stencil",cut),0,0,w,h);
            PrologueInk.Shape(stencil,p.tl,p.tr,p.br,p.bl,4,Color.white);
            stencil.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var story = Story[index];
            bool strip = story.style==Style.Strip;
            if (strip)
            {
                // Give the jeweler's hands and the three gems the full width above the dialogue.
                var art = Box(UiKit.Rect("Picture",stencil),0,DialogueBand*.5f,w,h-DialogueBand);
                DrawScene(art,index);
                Box(UiKit.Panel("Dialogue",stencil,Cream,0).rectTransform,0,(DialogueBand-h)*.5f,w,DialogueBand);
            }
            else DrawScene(stencil,index);

            var text = English ? story.en : story.ko;
            bool spoken = story.style==Style.Speech || story.style==Style.Voice, sound = story.style==Style.Sound;
            int height = text.Contains("\n") ? 84 : 58;
            float y = story.y<0 ? h+story.y : story.y;
            var card = Box(UiKit.Rect("Caption",cut),story.x-w*.5f,y-h*.5f,story.width,height);
            bubbles[slot] = card.gameObject.AddComponent<CanvasGroup>();
            if (strip)
                Words(card,"Line",text,English?story.enSize:story.koSize,Ink,story.width-24,height-6);
            else if (sound)
            {
                card.localRotation = Quaternion.Euler(0,0,9);
                var lettering = Words(card,"Line",text,English?story.enSize:story.koSize,Gold,story.width-20,60);
                var stroke = lettering.gameObject.AddComponent<Outline>();
                stroke.effectColor = Ink;
                stroke.effectDistance = new Vector2(3,-3);
            }
            else
            {
                int radius = spoken ? 38 : 3;
                UiKit.Fill(UiKit.Panel("Outline",card,Ink,radius).rectTransform);
                if (story.style==Style.Speech) PrologueInk.Layer(card,PrologueInk.Kind.Tail,index);
                UiKit.Fill(UiKit.Panel("Paper",card,spoken?Color.white:Cream,radius).rectTransform,3);
                if (!spoken)
                    Box(UiKit.Panel("Spine",card,new Color32(210,136,46,255),1).rectTransform,9-story.width*.5f,0,5,height-8);
                var line = Words(card,"Line",text,English?story.enSize:story.koSize,Ink,story.width-24,height-6);
                if (!spoken) line.rectTransform.anchoredPosition = new(4,0);
            }
            Pose(slot,0);
        }

        // All the illustrations must be available in the initial Guild pack.
        static Texture2D Art(string key)
        {
            var tex = GameContent.Load<Texture2D>("Watermill/"+key);
            if (!tex) throw new InvalidOperationException(key);
            return tex;
        }

        static void Backdrop(RectTransform pane,Texture2D tex,float x,float y,float zoom=1,float dusk=0,Rect source=default)
        {
            if (source.width==0) source = new Rect(0,0,1,1);
            float ratio = pane.rect.width/pane.rect.height*(tex.height*source.height)/(tex.width*source.width);
            float w = Mathf.Min(1,ratio)/zoom, h = Mathf.Min(1,1/ratio)/zoom;
            var crop = new Rect(source.x+source.width*Mathf.Clamp(x-.5f*w,0,1-w),
                source.y+source.height*Mathf.Clamp(1-y-.5f*h,0,1-h),w*source.width,h*source.height);
            var image = PlazaVillage.Part(pane,"Scene",tex,crop);
            image.color = Color.Lerp(Color.white,new Color32(89,119,160,255),dusk);
            UiKit.Fill(image.rectTransform);
        }

        // Source pixels from the top left of the 1024 x 1536 painting. Leave
        // a gutter inside each panel so filtering can't sample the next scene.
        static void Raid(RectTransform pane,int x,int y,int width,int height,float focus)
        {
            var region = new Rect(x/1024f,1-(y+height)/1536f,width/1024f,height/1536f);
            Backdrop(pane,Art("GuildUI/PrologueRaid"),focus,.5f,source:region);
        }

        // The counterattack is painted on a second sheet. The first two frames
        // leave their dialogue outside the image so all three gems remain visible.
        static void Stand(RectTransform pane,int x,int y,int width,int height,float focus)
        {
            var region = new Rect(x/1122f,1-(y+height)/1402f,width/1122f,height/1402f);
            Backdrop(pane,Art("GuildUI/PrologueStand"),.5f,focus,source:region);
        }

        static void DrawScene(RectTransform pane,int index)
        {
            var river = PlazaVillage.River;
            switch (index)
            {
                case 0:
                    Backdrop(pane,river,.5f,.148f);
                    break;
                case 1:
                    Backdrop(pane,Art("GuildUI/Market"),.50f,.52f,1.04f);
                    break;
                case 2:
                    Backdrop(pane,Art("GuildUI/Forge"),.45f,.635f,1.49f);
                    break;
                case 3:
                    Backdrop(pane,river,.5f,.516f,1.38f,.38f);
                    break;
                case 4:
                    Backdrop(pane,Art("DungeonPostcards/belfry"),.554f,.515f,1.64f,.18f);
                    break;

                case 5:
                    Raid(pane,6,516,500,500,.51f);
                    PrologueInk.Burst(pane,.52f,.39f);
                    break;
                case 6:
                    Backdrop(pane,Art("home"),.578f,.287f,2.05f,.78f);
                    break;
                case 7:
                    Raid(pane,6,6,1012,498,.53f);
                    break;
                case 8:
                    Backdrop(pane,Art("GuildUI/PrologueFlood"),.5f,.5f);
                    break;
                case 9:
                    Raid(pane,518,516,500,500,.48f);
                    break;

                case 10:
                    Raid(pane,6,1030,1012,500,.455f);
                    break;
                case 11:
                    Stand(pane,6,6,548,528,.55f);
                    break;
                case 12:
                    Stand(pane,568,6,548,528,.50f);
                    break;
                case 13:
                    Stand(pane,6,548,1110,378,.46f);
                    break;
                case 14:
                    Stand(pane,6,940,1110,456,.5f);
                    break;
            }
            if (index!=1 && index!=3 && index!=4)
                PrologueInk.Layer(pane,PrologueInk.Kind.Lights,index);
        }
    }
}
