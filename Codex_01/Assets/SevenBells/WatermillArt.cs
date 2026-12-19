using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    internal static class WatermillArt
    {
        // Sample the visible part of an illustration without rescaling either axis independently.
        internal static Rect Cover(Texture art,float aspect,float x=.5f,float y=.5f)
        {
            if(!art || aspect<=0)return new Rect(0,0,1,1);
            float f=aspect*art.height/art.width;
            float w=Mathf.Min(1,f),h=Mathf.Min(1,1/f);
            return new Rect((1-w)*x,(1-h)*y,w,h);
        }

        const int ItemsPerSheet = 20;
        static readonly string[] elements = { "fire", "ice", "storm", "leaf", "sun", "star" };
        public static readonly Color Cream = new Color32(255, 248, 220, 255);
        public static readonly Color Gold = new Color32(255, 214, 111, 255);
        public static readonly Color Lagoon = new Color32(19, 63, 68, 255);

        static readonly string[] DungeonKeys = { "vault", "engraving", "belfry", "stoneworks", "glasshouse", "lampworks", "garden", "ferry" };
        internal static Texture2D DungeonPainting(int mode,bool exterior) =>
            GameContent.Load<Texture2D>("Watermill/"+(exterior?"DungeonPostcards/":"GuildUI/")+DungeonKeys[mode-1]);

        public static Sprite Get(string name)
        {
            return GameContent.Load<Sprite>("Watermill/" + name);
        }

        public static Sprite Rune(int element) => Get(elements[element]);
        public static Sprite Augment(int id) => id switch
        {
            0 => Get("augment_comic_missile"),
            BellCodex.Sharpen => Get("augment_comic_attack"),
            BellCodex.Bulwark => Get("augment_comic_health"),
            _ => Get($"AugmentIcons/augment_{id:D3}")
        };
        public static Sprite ItemIcon(int itemId)
        {
            if (itemId < 0 || itemId >= EquipmentCodex.Count) return null;
            return Get($"GuildItems/items_{itemId / ItemsPerSheet:D2}[item_{itemId:D3}]");
        }

        // The 3D essence renderer samples an individual weapon texture.
        public static Sprite Gear(int itemId, Sprite[] spells, Sprite[] relics)
        {
            if (itemId < 0 || itemId >= EquipmentCodex.Count) return null;
            return Get($"GearIcons/gear_{itemId:D3}")
                ?? Get("gear" + EquipmentCodex.Prototype(itemId))
                ?? EquipmentCodex.FallbackIcon(itemId, spells, relics);
        }
        public static Texture Specimen(int id, Texture fieldArt)
        {
            if (id >= 0 && id < 5) return Get("specimen" + id).texture;
            if (id >= 5 && id % 5 == 3 && id / 5 < RaidCodex.Routes.Length)
                return GameContent.Load<Texture2D>("Watermill/GuardianPortraits/" + RaidCodex.RouteKey(id / 5)) ?? fieldArt;
            return fieldArt;
        }

        public static Image Plate(Image image, string name)
        {
            image.sprite = Get(name);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 2.2f;
            image.color = Color.white;
            return image;
        }

        public static void Lettering(Text label)
        {
            var shadow = label.GetComponent<Shadow>();
            if (!shadow) shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.035f, .10f, .10f, .88f);
            shadow.effectDistance = new Vector2(1.2f, -2f);
        }
    }
}
