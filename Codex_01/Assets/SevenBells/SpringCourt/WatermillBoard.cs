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
        Material reliefPaint, dungeonPaint;
        Vector4 visibleBed;
        RenderTexture target;
        SevenBellsGame game;
        MeshFilter bed,rack;
        RawImage view;
        Mesh regionalMesh, regionalRack, regionalMount, regionalDetail, brookMount;
        GameObject moorings;
        readonly MeshFilter[] details = new MeshFilter[2];
        BuoyGeometry.RegionalBed relief;
        int bedRegion = -1;
        int bedDungeon = -1;
        float pitch;
        Mesh vaultCoin, glassBead;
        readonly Mesh[] quarryStones=new Mesh[2];
        readonly Material[] stonePaint=new Material[2];
        Mesh limestoneChip;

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
            var contours = JsonUtility.FromJson<BuoyGeometry.Outlines>(GameContent.Load<TextAsset>("Watermill/reliefs").text);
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
            if(bedDungeon>0)return;
            reliefPaint.SetFloat("_Night",night?1:0);
            if(!night)return;
            var cool=new Color(.20f,.22f,.44f,1);
            lens.backgroundColor=cool;
            game.court.chapterArt.tray.color=cool;
        }
        internal void SetRegion(int region)
        {
            int dungeon=game.Battle.Dungeon;
            if (bedRegion == region && bedDungeon == dungeon) return;
            bedDungeon=dungeon;
            ReleaseRelief();
            var tray=game.court.chapterArt.tray;
            bool brook=dungeon==0 && region==0;
            view.maskable=brook;
            view.RecalculateClipping();
            Sprite sprite=brook ? WatermillArt.Get("sluice") : null;
            relief=dungeon==0 && !brook ? new BuoyGeometry.RegionalBed(region) : null;
            if(dungeon>0)
            {
                regionalMesh=DungeonInterior.Floor(dungeon,RuneBoard.Width,RuneBoard.Height,true);
                dungeonPaint=DungeonInterior.Paint(dungeon,true);
                var extra=new Vector2(ViewWidth-RuneBoard.Width,ViewHeight-RuneBoard.Height)*.5f;
                dungeonPaint.SetVector("_View",new Vector4(-extra.x,-extra.y,RuneBoard.Width+extra.x,RuneBoard.Height+extra.y));
                bed.GetComponent<MeshRenderer>().sharedMaterial=dungeonPaint;
                lens.backgroundColor=Color.black;
            }
            else if(brook)
            {
                regionalMesh=BuoyGeometry.Water(sprite,Color.white);
                bed.GetComponent<MeshRenderer>().sharedMaterial=Paint(sprite.texture);
                lens.backgroundColor=WatermillArt.Lagoon;
            }
            else
            {
                // The terrain fits the actual tray below. Its border is outside the playable area.
                regionalRack=relief.Rack();regionalMount=relief.Mount();regionalDetail=relief.Ornament();
                reliefPaint.mainTexture=GameContent.Load<Texture2D>("Watermill/Regions/"+RaidCodex.RouteKey(region)+"-bed");
                reliefPaint.SetFloat("_Region",region);
                bed.GetComponent<MeshRenderer>().sharedMaterial=reliefPaint;
                lens.backgroundColor=relief.BaseColor;
            }
            bed.sharedMesh=regionalMesh;
            rack.sharedMesh=regionalRack;rack.gameObject.SetActive(regionalRack!=null);
            foreach(var b in floats)
            {
                b.wave.SetActive(brook || relief!=null && region==9);
                b.mount.gameObject.SetActive(dungeon==0);
                b.mount.sharedMesh=brook?brookMount:regionalMount;
            }
            moorings.SetActive(brook);
            foreach(var part in details)
            {
                part.sharedMesh=regionalDetail;
                part.gameObject.SetActive(regionalDetail!=null);
            }
            tray.sprite=sprite;tray.type=Image.Type.Simple;
            tray.color=brook?Color.white:lens.backgroundColor;
            bedRegion = region;
            if(dungeon>0 || relief!=null)FrameTray();
            else FitCamera(Vector2.zero,ViewWidth,ViewHeight);
        }

        void FrameTray()
        {
            var tray=game.hud.PuzzleTray;
            // Fit the background camera to the complete tray. Its projection
            // stays in rune-pitch units, so the gems still land on the input cells.
            var lo=board.InverseTransformPoint(tray.TransformPoint(tray.rect.min))/pitch;
            var hi=board.InverseTransformPoint(tray.TransformPoint(tray.rect.max))/pitch;
            var bounds=new Vector4(lo.x,lo.y,hi.x,hi.y);
            float width=hi.x-lo.x,height=hi.y-lo.y;
            if(width<1 || height<1 || (bounds-visibleBed).sqrMagnitude<.000001f)return;
            visibleBed=bounds;
            var center=(lo+hi)*.5f;
            FitCamera(center,width,height);
            if(relief!=null){
                var previous=regionalMesh;
                regionalMesh=relief.Terrain(width+.02f,height+.02f,reliefPaint.mainTexture);
                bed.sharedMesh=regionalMesh;
                bed.transform.localPosition=new Vector3(center.x,center.y,0);
                if(previous)Destroy(previous);
                return;
            }
            var half=new Vector2(RuneBoard.Width,RuneBoard.Height)*.5f;
            dungeonPaint.SetVector("_View",bounds+new Vector4(half.x,half.y,half.x,half.y));
            DungeonInterior.FramePainting(dungeonPaint,game,tray);
        }
        void FitCamera(Vector2 center,float width,float height)
        {
            var rect=view.rectTransform;
            rect.anchoredPosition=center*pitch;
            rect.sizeDelta=new Vector2(width,height)*pitch;
            lens.transform.localPosition=new Vector3(center.x,center.y,-8);
            lens.orthographicSize=height*.5f;lens.aspect=width/height;
            int pixels=Mathf.Clamp(Mathf.RoundToInt(target.width*height/width),256,1400);
            if(target.height!=pixels)
            {
                target.Release();target.height=pixels;target.Create();
            }
        }

        void ReleaseRelief()
        {
            if(regionalMesh) Destroy(regionalMesh);
            if(regionalRack) Destroy(regionalRack);
            if(regionalMount) Destroy(regionalMount);
            if(regionalDetail) Destroy(regionalDetail);
            if(dungeonPaint)Destroy(dungeonPaint);
            regionalMesh=regionalRack=regionalMount=regionalDetail=null;
            dungeonPaint=null;
            if(bed)bed.transform.localPosition=Vector3.zero;
            visibleBed=Vector4.zero;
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
        internal void SetRune(int index,Rune rune,bool selected,int matchColor=-1)
        {
            var b=floats[index];
            int rock=game.Battle.Workshop?.Rocks[index]??0;
            int symbol=rock>0 ? 7+rock : rune.glass?7:rune.coin?6:rune.star?5:rune.color;
            if (b.symbol!=symbol)
            {
                b.symbol=symbol;
                if (rune.coin && !vaultCoin) vaultCoin=Own(BuoyGeometry.VaultCoin());
                if (rune.glass && !glassBead) glassBead=Own(BuoyGeometry.FireflyBead());
                if(rock>0 && !quarryStones[rock-1])
                {
                    var sprite=GameContent.Load<Sprite>("Watermill/Dungeons/quarry-"+(rock==1?"split":"solid"));
                    quarryStones[rock-1]=Own(BuoyGeometry.Card(sprite));
                    stonePaint[rock-1]=Paint(sprite.texture);
                }
                b.emblem.sharedMesh=rock>0?quarryStones[rock-1]:rune.glass?glassBead:rune.coin?vaultCoin:emblems[symbol];
                b.emblemRenderer.sharedMaterial=rock>0?stonePaint[rock-1]:symbol>=6?Paint(Texture2D.whiteTexture):paints[symbol];
            }
            b.selected=selected;
            int id=rock==0 && !rune.coin && !rune.glass && rune.essence?(rune.owner>=0?rune.owner:game.Battle.hero):-1;
            bool matching=matchColor>=0 && rock==0 && rune.MatchKey==matchColor;
            b.halo.gameObject.SetActive(matchColor>=0 ? matching : id>=0);
            b.halo.localScale=Vector3.one*(matching?1.12f:.94f);
            if(id<0)
            {
                if(b.owner>=0)b.emblem.transform.SetParent(b.hull,false);
                b.emblem.transform.localPosition=new Vector3(0,rock>0?0:bedDungeon>0?.018f:.035f,-.13f);
                b.emblem.transform.localScale=Vector3.one*(rock>0?.88f:.69f);
            }
            if (b.owner==id) return;
            b.owner=id;
            b.gear.gameObject.SetActive(id>=0);
            if(id<0)return;
            // Keep the actual matching gem in front, even when a tall weapon tilts towards the camera.
            b.emblem.transform.SetParent(b.root,false);
            b.emblem.transform.localPosition=new Vector3(-.19f,-.165f,-.72f);
            b.emblem.transform.localScale=Vector3.one*.46f;
            int itemId=game.Profile.BattleWeapon(id)?.id ?? id;
            var art=game.progression.EquipmentIcon(itemId);
            if(!itemMeshes.TryGetValue(art,out var mesh))itemMeshes[art]=mesh=Own(BuoyGeometry.Card(art));
            b.gear.sharedMesh=mesh;b.gearRenderer.sharedMaterial=Paint(art.texture);
            b.gear.transform.localScale=Vector3.one*.74f;
        }
        internal void Collecting(int cell,bool collecting) => floats[cell].gearRenderer.enabled=!collecting;

        // Work in board coordinates. The settling pieces may already occupy the same
        // socket when playback resumes, so the departing stone owns its transform.
        sealed class Breakup
        {
            public MeshFilter gem, chips;
            public MeshRenderer face;
            public Vector3 origin, scale;
            public Quaternion pose;
            public float age;
            public bool across;
            public int spin;
        }
        readonly List<Breakup> fragments=new();
        readonly Mesh[] splinters=new Mesh[6];
        static readonly Color32[] cuts={new(255,84,44,255),new(44,181,249,255),new(171,82,250,255),
            new(117,209,59,255),new(255,184,27,255),new(91,226,205,255)};
        Mesh Facets(int color)
        {
            if(splinters[color])return splinters[color];
            var vertices=new List<Vector3>();var colours=new List<Color>();var triangles=new List<int>();
            for(int i=0;i<3;i++){
                float a=.18f+i*2.0944f;
                var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                var n=new Vector3(-d.y,d.x,0);
                Vector3 p=d*(.31f+.04f*i);
                int k=vertices.Count;
                vertices.Add(p+d*.10f);vertices.Add(p+n*.046f);vertices.Add(p-d*.076f);vertices.Add(p-n*.046f);
                vertices.Add(p+Vector3.back*.04f);
                Color hue=cuts[color];
                colours.Add(Color.white);colours.Add(Color.Lerp(hue,Color.white,.6f));colours.Add(hue*.7f);
                colours.Add(hue);colours.Add(hue);
                for(int j=0;j<4;j++){triangles.Add(k+j);triangles.Add(k+4);triangles.Add(k+(j+1)%4);}
            }
            var m=Own(new Mesh{name="Gem facets"});
            m.SetVertices(vertices);m.SetColors(colours);m.SetTriangles(triangles,0);m.RecalculateNormals();
            return splinters[color]=m;
        }
        internal void Crack(int cell,int element,bool across,bool large)
        {
            var b=floats[cell];
            if(!b.root.gameObject.activeSelf || b.symbol>=8)return;
            Breakup bit=null;
            foreach(var f in fragments)if(!f.gem.gameObject.activeSelf){bit=f;break;}
            if(bit==null)
            {
                var paint=Paint(Texture2D.whiteTexture);
                bit=new Breakup{gem=Part(stage,"Releasing stone",null,paint),chips=Part(stage,"Cut facets",null,paint)};
                bit.face=bit.gem.GetComponent<MeshRenderer>();
                fragments.Add(bit);
            }
            var original=b.emblem.transform;
            bit.gem.gameObject.SetActive(true);bit.gem.sharedMesh=b.emblem.sharedMesh;
            bit.face.sharedMaterial=b.emblemRenderer.sharedMaterial;
            bit.origin=stage.InverseTransformPoint(original.position);
            bit.pose=Quaternion.Inverse(stage.rotation)*original.rotation;
            bit.scale=Vector3.Scale(b.root.localScale,original.localScale);
            bit.spin=cell%2==0?1:-1;bit.age=0;bit.across=across;
            bit.chips.sharedMesh=Facets(large?5:Mathf.Clamp(element,0,5));
            bit.chips.gameObject.SetActive(true);
        }
        void AdvanceBreaks()
        {
            foreach(var b in fragments){
                if(!b.gem.gameObject.activeSelf)continue;
                float t=Mathf.Clamp01(b.age/.205f);
                if(t>=1){b.gem.gameObject.SetActive(false);b.chips.gameObject.SetActive(false);continue;}
                float k=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.58f,t));
                var gem=b.gem.transform;
                gem.localPosition=b.origin+new Vector3(0,.045f,-.08f)*k;
                gem.localRotation=b.pose*Quaternion.Euler(-17*k,7*k*b.spin,0);
                gem.localScale=b.scale*((1-k)*(1+.045f*Mathf.Sin(Mathf.PI*t)));
                var chips=b.chips.transform;
                chips.localPosition=b.origin+new Vector3(0,.075f*t-.15f*t*t,-.20f);
                chips.localRotation=Quaternion.Euler(0,0,(b.across?0:90)+b.spin*(18*t+13));
                float s=Mathf.SmoothStep(0,1,t/.36f)*(1-Mathf.SmoothStep(0,1,(t-.51f)/.49f));
                chips.localScale=new Vector3(b.across?1:.8f,b.across?.8f:1,1)*s;
                b.age+=Time.deltaTime;
            }
        }

        readonly Stack<Transform> spareChips=new();
        internal void ChipQuarryStone(int cell,bool broken)
        {
            var position=board.InverseTransformPoint(game.tiles[cell].rectTransform.position)/pitch;
            int count=broken?5:3;
            if(!limestoneChip)limestoneChip=Own(DungeonInterior.QuarryChip());
            for(int i=0;i<count;i++)
            {
                var chip=spareChips.Count>0?spareChips.Pop():
                    Part(stage,"Limestone chip",limestoneChip,Paint(Texture2D.whiteTexture)).transform;
                chip.gameObject.SetActive(true);
                StartCoroutine(ScatterChip(chip,position,i,cell,count));
            }
        }
        System.Collections.IEnumerator ScatterChip(Transform chip,Vector3 start,int index,int cell,int count)
        {
            float angle=(index+.17f*cell)*2*Mathf.PI/count;
            var direction=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)*.53f);
            float size=.11f+.034f*(index%3);
            for(float t=0;t<1;t+=Time.deltaTime/.33f)
            {
                var xy=(Vector2)start+direction*(.13f+.52f*t)+Vector2.up*(.36f*Mathf.Sin(t*Mathf.PI)-.13f*t*t);
                chip.localPosition=new Vector3(xy.x,xy.y,-.6f);
                chip.localRotation=Quaternion.Euler(17,0,angle*Mathf.Rad2Deg+t*110);
                chip.localScale=Vector3.one*size*(1-t*t);
                yield return null;
            }
            chip.gameObject.SetActive(false);spareChips.Push(chip);
        }

        void LateUpdate()
        {
            if(!stage || game.Battle==null)return;
            if(dungeonPaint || relief!=null)FrameTray();
            AdvanceBreaks();
            float time=Time.time;
            if(regionalDetail) for(int i=0;i<details.Length;i++) relief.Animate(details[i].transform,2*i-1,time);
            for(int i=0;i<floats.Length;i++)
            {
                var b=floats[i];bool visible=b.socket.enabled && b.socket.gameObject.activeInHierarchy;
                if(visible!=b.root.gameObject.activeSelf)b.root.gameObject.SetActive(visible);
                if(!visible)continue;
                var pos=board.InverseTransformPoint(b.socket.rectTransform.position)/pitch;
                float beat=time*1.8f+i*1.73f;
                b.root.localPosition=new Vector3(pos.x,pos.y,b.selected?-.3f:0);
                b.root.localScale=b.socket.rectTransform.localScale*(b.selected?1.12f:game.HintScale(i));
                b.hull.localPosition=bedDungeon>0 || relief!=null ? Vector3.zero : new Vector3(0,Mathf.Sin(beat)*.017f,0);
                b.hull.localRotation=bedDungeon>0 ? Quaternion.Euler(b.symbol>=8?3:14,0,0) : relief!=null ? Quaternion.Euler(23,0,0) : Quaternion.Euler(29+2*Mathf.Sin(beat),3*Mathf.Cos(beat),2*Mathf.Sin(beat*.81f));
                if(b.owner<0)continue;
                b.gear.transform.localPosition=new Vector3(.08f,-.045f+(bedDungeon==0 && relief==null?.013f*Mathf.Sin(beat*1.4f):0),-.29f);
                b.gear.transform.localRotation=bedDungeon>0 || relief!=null ? Quaternion.Euler(-8,0,0) : Quaternion.Euler(-21,0,3*Mathf.Sin(beat));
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
