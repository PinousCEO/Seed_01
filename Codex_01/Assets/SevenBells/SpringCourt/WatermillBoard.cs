using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed class WatermillBoard : MonoBehaviour
    {
        const int Layer = 28;
        const float ViewWidth = 8.05f, ViewHeight = 5.22f;
        sealed class Buoy
        {
            public Transform root, hull;
            public MeshFilter emblem, gear, mount;
            public GameObject wave;
            public Transform halo;
            public MeshRenderer emblemRenderer, gearRenderer;
            public Image socket;
            public int symbol = -1, owner = -2;
            public bool selected;
        }
        readonly Buoy[] floats = new Buoy[RuneBoard.Count];
        readonly Mesh[] emblems = new Mesh[6];
        readonly Material[] paints = new Material[6];
        readonly Dictionary<Sprite, Mesh> itemMeshes = new Dictionary<Sprite, Mesh>();
        readonly Dictionary<Texture, Material> materials = new Dictionary<Texture, Material>();
        readonly List<Object> owned = new List<Object>();
        RectTransform board;
        Transform stage;
        Camera lens;
        Shader surface;
        Material reliefPaint;
        RenderTexture target;
        SevenBellsGame game;
        MeshFilter bed,rack;
        RawImage view;
        Mesh regionalMesh, regionalRack, regionalMount, regionalDetail, brookMount;
        GameObject moorings;
        readonly MeshFilter[] details = new MeshFilter[2];
        BuoyGeometry.RegionalBed relief;
        int bedRegion = -1;
        bool vaultTray;
        float pitch;
        Mesh vaultCoin;

        internal void Build(SevenBellsGame owner)
        {
            game = owner; board = (RectTransform)transform;
            pitch = Mathf.Abs(game.tiles[1].rectTransform.anchoredPosition.x-game.tiles[0].rectTransform.anchoredPosition.x);
            stage = new GameObject("BuoyStage").transform;
            stage.position = new Vector3(600,-600,0);
            surface = Resources.Load<Shader>("Watermill/BuoySurface");
            reliefPaint=Own(new Material(Resources.Load<Shader>("Watermill/RegionalRelief")));
            Material cork = Paint(Texture2D.whiteTexture);
            bed = Part(stage, "RegionalRuneBed", null, cork);
            rack=Part(stage,"InlaidRuneRack",null,cork);
            moorings = Part(stage, "Moorings",Own(BuoyGeometry.Moorings()),cork).gameObject;
            for (int i=0;i<details.Length;i++) details[i]=Part(stage,"RegionalMechanism"+i,null,cork);
            brookMount = Own(BuoyGeometry.Float());
            var contours = JsonUtility.FromJson<BuoyGeometry.Outlines>(Resources.Load<TextAsset>("Watermill/reliefs").text);
            for (int i=0;i<emblems.Length;i++)
            {
                var sprite=WatermillArt.Rune(i);
                emblems[i]=Own(BuoyGeometry.Emblem(sprite,contours.symbols[i].edge));
                paints[i]=Paint(sprite.texture);
            }
            var waveMesh=Own(BuoyGeometry.Card(SpriteForRipple()));
            var wavePaint=Own(new Material(Resources.Load<Shader>("Watermill/BuoyRipple")));
            var haloPaint=Own(new Material(Resources.Load<Shader>("Watermill/RelicHalo")));
            for (int i=0;i<floats.Length;i++)
            {
                var b = new Buoy { socket = game.runeIcons[i] }; floats[i]=b;
                b.root=Node(stage, "Buoy"+(i+1)); b.hull=Node(b.root,"Hull");
                var wave=Part(b.root,"Wave",waveMesh,wavePaint).transform;
                wave.localPosition=new Vector3(.015f,-.045f,.32f);wave.localScale=new Vector3(1.09f,.91f,1);
                b.wave=wave.gameObject;
                b.mount=Part(b.hull,"RuneMount",brookMount,cork);
                b.emblem=Part(b.hull,"RuneEmblem",emblems[0],paints[0]);b.emblemRenderer=b.emblem.GetComponent<MeshRenderer>();
                b.gear=Part(b.hull,"EssenceGear",null,cork);b.gearRenderer=b.gear.GetComponent<MeshRenderer>();
                b.gear.gameObject.SetActive(false);
                b.halo=Part(b.hull,"GearHalo",waveMesh,haloPaint).transform;
                b.halo.localPosition=new Vector3(0,0,-.118f);b.halo.localScale=Vector3.one*.94f;b.halo.gameObject.SetActive(false);
            }
            lens = Node(stage,"PuzzleCamera").gameObject.AddComponent<Camera>();
            lens.transform.localPosition=new Vector3(0,0,-8);
            lens.orthographic=true;lens.orthographicSize=ViewHeight*.5f;
            lens.nearClipPlane=.1f;lens.farClipPlane=12;
            lens.cullingMask=1<<Layer; lens.clearFlags=CameraClearFlags.SolidColor;lens.backgroundColor=WatermillArt.Lagoon;
            lens.allowHDR=false;lens.allowMSAA=false;lens.useOcclusionCulling=false;lens.depth=-10;
            var data=lens.GetUniversalAdditionalCameraData();data.SetRenderer(1);data.renderPostProcessing=false;data.renderShadows=false;
            data.requiresDepthTexture=false;data.requiresColorTexture=false;
            target=new RenderTexture(840, Mathf.RoundToInt(840*ViewHeight/ViewWidth), 16,RenderTextureFormat.ARGB32)
                {name="여섯 수로 · 실시간",filterMode=FilterMode.Bilinear};
            lens.targetTexture=target;
            view=UiKit.Rect("CanalView",board).gameObject.AddComponent<RawImage>();
            view.texture=target;view.raycastTarget=false;
            view.rectTransform.sizeDelta=new Vector2(ViewWidth,ViewHeight)*pitch;
            view.transform.SetAsFirstSibling();
        }

        // The Belfry is fought by moonlight: the bed under the runes takes the same cold light as the field.
        internal void SetNight(bool night)
        {
            reliefPaint.SetFloat("_Night",night?1:0);
            if(!night)return;
            var cool=new Color(.20f,.22f,.44f,1);
            lens.backgroundColor=cool;
            game.court.chapterArt.tray.color=cool;
        }
        internal void SetRegion(int region)
        {
            bool vault = game.Battle.Dungeon == 1;
            if (bedRegion == region && vaultTray == vault) return;
            vaultTray = vault;
            var art = game.court.chapterArt;
            ReleaseRelief();
            bool brook = region == 0;
            view.maskable=brook;
            view.RecalculateClipping();
            var sprite = brook ? WatermillArt.Get("sluice") : null;
            relief = brook ? null : new BuoyGeometry.RegionalBed(region);
            regionalMesh = brook ? BuoyGeometry.Water(sprite, Color.white) : relief.Terrain(ViewWidth+.02f,ViewHeight+.02f);
            regionalRack = brook ? null : vault ? relief.VaultLattice() : relief.Rack();
            rack.sharedMesh=regionalRack;
            rack.gameObject.SetActive(!brook);
            regionalMount = brook ? null : vault ? relief.VaultSetting() : relief.Mount();
            regionalDetail = brook || vault ? null : relief.Ornament();
            foreach (var b in floats)
            {
                b.wave.SetActive(brook);
                b.mount.sharedMesh = brook ? brookMount : regionalMount;
            }
            moorings.SetActive(brook);
            foreach (var part in details)
            {
                part.sharedMesh = regionalDetail;
                part.gameObject.SetActive(!brook && !vault);
            }
            bed.sharedMesh = regionalMesh;
            if (!brook && !vault)
            {
                reliefPaint.mainTexture=Resources.Load<Texture2D>("Watermill/Regions/"+RaidCodex.RouteKey(region)+"-bed");
                reliefPaint.SetFloat("_Region",region);
            }
            else reliefPaint.mainTexture=null;
            bed.GetComponent<MeshRenderer>().sharedMaterial = brook ? Paint(sprite.texture) : vault ? Paint(Resources.Load<Texture2D>("Watermill/Regions/vault-workbench")) : reliefPaint;
            lens.backgroundColor = brook ? WatermillArt.Lagoon : relief.BaseColor;
            art.tray.sprite = sprite;
            art.tray.type = Image.Type.Simple;
            art.tray.color = brook ? Color.white : relief.BaseColor;
            bedRegion = region;
        }

        void ReleaseRelief()
        {
            if(regionalMesh) Destroy(regionalMesh);
            if(regionalRack) Destroy(regionalRack);
            if(regionalMount) Destroy(regionalMount);
            if(regionalDetail) Destroy(regionalDetail);
        }

        Sprite SpriteForRipple()
        {
            return Own(Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,Texture2D.whiteTexture.width,Texture2D.whiteTexture.height),
                Vector2.one*.5f,100,0,SpriteMeshType.FullRect));
        }
        T Own<T>(T asset) where T : Object { owned.Add(asset); return asset; }
        Material Paint(Texture texture)
        {
            if(!materials.TryGetValue(texture,out var m))
                materials[texture]=m=Own(new Material(surface){mainTexture=texture});
            return m;
        }
        static Transform Node(Transform parent,string name)
        {
            var t=new GameObject(name).transform;t.gameObject.layer=Layer;t.SetParent(parent,false);return t;
        }
        static MeshFilter Part(Transform parent,string name,Mesh mesh,Material paint)
        {
            var go=Node(parent,name).gameObject;
            var f=go.AddComponent<MeshFilter>();f.sharedMesh=mesh;
            var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=paint;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            return f;
        }
        internal void SetRune(int index,Rune rune,bool selected)
        {
            var b=floats[index];
            int symbol=rune.coin?6:rune.star?5:rune.color;
            if (b.symbol!=symbol)
            {
                b.symbol=symbol;
                if (rune.coin && !vaultCoin) vaultCoin=Own(BuoyGeometry.VaultCoin());
                b.emblem.sharedMesh=rune.coin?vaultCoin:emblems[symbol];
                b.emblemRenderer.sharedMaterial=rune.coin?Paint(Texture2D.whiteTexture):paints[symbol];
            }
            b.selected=selected;
            int id=!rune.coin && rune.essence?(rune.owner>=0?rune.owner:game.Battle.hero):-1;
            if (b.owner==id) return;
            b.owner=id;
            b.gear.gameObject.SetActive(id>=0);
            b.halo.gameObject.SetActive(id>=0);
            b.emblem.transform.localPosition=id<0?new Vector3(0,.035f,-.13f):new Vector3(-.24f,-.245f,-.22f);
            b.emblem.transform.localScale=Vector3.one*(id<0?.69f:.235f);
            if(id<0)return;
            int itemId=game.Profile.BattleWeapon(id)?.id ?? id;
            var art=game.progression.EquipmentIcon(itemId);
            if(!itemMeshes.TryGetValue(art,out var mesh))itemMeshes[art]=mesh=Own(BuoyGeometry.Card(art));
            b.gear.sharedMesh=mesh;b.gearRenderer.sharedMaterial=Paint(art.texture);
            b.gear.transform.localScale=Vector3.one*.9f;
        }
        internal void Collecting(int cell,bool collecting) => floats[cell].gearRenderer.enabled=!collecting;

        void LateUpdate()
        {
            if(!stage || game.Battle==null)return;
            float time=Time.time;
            if(relief!=null) for(int i=0;i<details.Length;i++) relief.Animate(details[i].transform,2*i-1,time);
            for(int i=0;i<floats.Length;i++)
            {
                var b=floats[i];bool visible=b.socket.enabled && b.socket.gameObject.activeInHierarchy;
                if(visible!=b.root.gameObject.activeSelf)b.root.gameObject.SetActive(visible);
                if(!visible)continue;
                var pos=board.InverseTransformPoint(b.socket.rectTransform.position)/pitch;
                float beat=time*1.8f+i*1.73f;
                b.root.localPosition=new Vector3(pos.x,pos.y,b.selected?-.3f:0);
                b.root.localScale=b.socket.rectTransform.localScale*(b.selected?1.12f:1);
                b.hull.localPosition=relief!=null ? Vector3.zero : new Vector3(0,Mathf.Sin(beat)*.017f,0);
                b.hull.localRotation=relief!=null ? Quaternion.Euler(23,0,0) : Quaternion.Euler(29+2*Mathf.Sin(beat),3*Mathf.Cos(beat),2*Mathf.Sin(beat*.81f));
                if(b.owner<0)continue;
                b.gear.transform.localPosition=new Vector3(.025f,-.115f+(relief==null?.013f*Mathf.Sin(beat*1.4f):0),-.29f);
                b.gear.transform.localRotation=relief!=null ? Quaternion.Euler(-8,0,0) : Quaternion.Euler(-21,0,3*Mathf.Sin(beat));
            }
        }
        void OnDisable(){if(stage)stage.gameObject.SetActive(false);}
        void OnEnable(){if(stage)stage.gameObject.SetActive(true);}
        void OnDestroy()
        {
            if(lens)lens.targetTexture=null;
            if(stage)Destroy(stage.gameObject);
            ReleaseRelief();
            if(target){target.Release();Destroy(target);}
            foreach(var item in owned)if(item)Destroy(item);
        }
    }
}
