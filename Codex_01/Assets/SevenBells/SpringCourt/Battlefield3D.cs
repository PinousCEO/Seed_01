using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SevenBells
{
    // 전투 그리드 둘레를 감싸는 스타일라이즈드 3D 지형. 모든 형상은 코드로 생성해 몇 개의 큰 메시로 합칩니다.
    // 풀/꽃(바람), 나무와 덤불, 왼쪽 강과 뒤쪽 냇물, 나무다리, 사원 바닥돌.
    public sealed partial class Battlefield3D : MonoBehaviour
    {
        public GladeBattlefield court;
        public Material solid, grass, leaves, water, glow, canopy, gem, glowAdd;
        Transform root;
        int builtRegion = -1;
        System.Random rng;
        Material leafMaterial, regionalGround;
        static Texture2D leafTexture;

        // ---------- 팔레트 ----------
        struct Palette
        {
            public Color grassLow, grassHigh, grassTip, soil, sand, stone, stoneDark, moss, trunk, leafDark, leafLight, rock;
            public Color[] flowers;
        }
        static Color H(int hex) => new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f);
        static readonly Palette Meadow = new Palette
        {
            grassLow = H(0x1c6b2e), grassHigh = H(0x3fa83f), grassTip = H(0xa8e05c), soil = H(0x24622e), sand = H(0xe2c98f),
            stone = H(0xa8916c), stoneDark = H(0x7a6650), moss = H(0x5a8f36), trunk = H(0x5e3f2b), leafDark = H(0x12471f), leafLight = H(0x74c64a),
            rock = H(0x8a979a),
            flowers = new[] { H(0xffffff), H(0xfff6d8), H(0xffe14a), H(0xffffff), H(0xbfe2ff), H(0xffb3c8) }
        };
        Palette P = Meadow;

        // ---------- 퍼즐판 주변 UI를 숲 분위기에 맞게 ----------
        public void SkinHud(SevenBellsGame game) => BattleSkin.Apply(game);

        // ---------- 공개 API ----------
        // 몬스터 발밑에 빛 방향으로 살짝 밀린 부드러운 그림자
        static Material shadowMaterial;
        static Mesh shadowMesh;
        public void Shadow(Transform actor, float size)
        {
            if (!shadowMaterial)
            {
                const int S = 64;
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "발밑 그림자" };
                for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
                {
                    float d = new Vector2(x - S * .5f + .5f, y - S * .5f + .5f).magnitude / (S * .5f);
                    tex.SetPixel(x, y, new Color(.04f, .1f, .05f, (1 - Mathf.SmoothStep(.3f, 1f, d)) * .62f));
                }
                tex.Apply();
                shadowMaterial = new Material(Shader.Find("UI/Default")) { mainTexture = tex, renderQueue = 3000, name = "발밑 그림자" };
                shadowMaterial.SetInt("unity_GUIZTestMode", (int)CompareFunction.LessEqual);
                shadowMesh = new Mesh { name = "발밑 그림자" };
                shadowMesh.SetVertices(new[] { new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f) });
                shadowMesh.SetUVs(0, new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) });
                shadowMesh.SetColors(new[] { Color.white, Color.white, Color.white, Color.white });
                shadowMesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
                shadowMesh.RecalculateBounds();
            }
            var go = new GameObject("Shadow", typeof(MeshFilter), typeof(MeshRenderer));
            go.layer = actor.gameObject.layer;
            var t = go.transform; t.SetParent(actor, false);
            t.rotation = Quaternion.identity;
            t.position = actor.position + new Vector3(.05f, .025f, -.16f);
            float k = actor.lossyScale.x > .0001f ? 1 / actor.lossyScale.x : 1;
            t.localScale = new Vector3(size * 1.1f, 1, size * .72f) * k;
            go.GetComponent<MeshFilter>().sharedMesh = shadowMesh;
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = shadowMaterial; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.sortingOrder = -20;
        }

        // 코드로 조형한 3D 몬스터를 붙입니다. 모델이 없는 종은 null (기존 그림 유지).
        Material creature;
        readonly Dictionary<int,(Mesh mesh,Matrix4x4 fromStudio,RangeInt tailVertices)> creatureMeshes=new();
        readonly List<Mesh> terrainMeshes=new List<Mesh>();
        readonly Dictionary<int,GuardianRig.Binding> skeletons=new();
        public Renderer Sculpt(int species, Transform parent, float size, bool featured)
        {
            int key=(builtProps+1)*128+species;
            if (!creatureMeshes.TryGetValue(key, out var model))
            {
                if(builtProps==VaultProps)
                {
                    model.mesh=MonsterSculptor.VaultGuard(species%5,out model.tailVertices);
                    model.fromStudio=Matrix4x4.identity;
                }
                else if(WorkshopDungeon.For(builtProps) is WorkshopDungeon site)
                {
                    model.mesh=MonsterSculptor.WorkshopCreature(site,species%5);
                    model.fromStudio=Matrix4x4.identity;
                }
                else model.mesh = MonsterSculptor.Build(species, out model.fromStudio);
                if (!model.mesh) return null;
                if((builtProps==VaultProps || WorkshopDungeon.For(builtProps)!=null) && QualitySettings.activeColorSpace==ColorSpace.Linear)
                    model.mesh.colors=System.Array.ConvertAll(model.mesh.colors,c=>c.linear);
                creatureMeshes.Add(key, model);
            }
            if (!creature)
            {
                creature = new Material(solid) { name = "Monster finish" };
                creature.SetFloat("_Detail", .03f); creature.SetFloat("_RimStrength", .45f);
                creature.SetFloat("_ShadeStep", -.15f); creature.SetFloat("_ShadeSoft", .22f);
                creature.SetColor("_ShadeColor", new Color(.66f, .6f, .78f));
                creature.SetFloat("_Cull", 0); creature.SetFloat("_OutlineWidth", .013f);
            }
            var go = new GameObject("MonsterModel");
            go.layer = parent.gameObject.layer;
            var t = go.transform; t.SetParent(parent, false);
            t.rotation = Quaternion.identity; t.position = parent.position + Vector3.up * .005f;
            float k = parent.lossyScale.x > .0001f ? 1 / parent.lossyScale.x : 1;
            t.localScale = Vector3.one * size * k;
            if(!skeletons.TryGetValue(key,out var data))
            {
                data=GuardianRig.Prepare(model.mesh,species,model.fromStudio,builtProps,model.tailVertices);
                skeletons.Add(key,data);
            }
            var r=go.AddComponent<SkinnedMeshRenderer>();
            go.AddComponent<GuardianRig>().Bind(r,data,featured);
            creature.SetFloat("_GuardianFinish",WorkshopDungeon.For(builtProps)!=null?1:0);
            r.sharedMaterial = creature; r.shadowCastingMode = ShadowCastingMode.On; r.receiveShadows = true;
            return r;
        }

        GameObject[] glowFrames;
        public void Glow(int cell, float amount)
        {
            if (glowFrames == null || cell < 0 || cell >= glowFrames.Length || !glowFrames[cell]) return;
            glowFrames[cell].SetActive(amount > .04f);
        }

        bool night, builtNight;
        int builtProps, builtDungeon;
        public void Build(int region, bool atNight = false, int props = NoProps, int dungeon = 0)
        {
            if (region == builtRegion && atNight == builtNight && props == builtProps && dungeon == builtDungeon && root) return;
            night = builtNight = atNight; builtProps = props; builtDungeon = dungeon;
            SetWorkshopGrading(dungeon>0);
            ReleaseRegionMeshes();
            if (root) Destroy(root.gameObject);
            builtRegion = region;
            P = RegionPalette(region);
            rng = new System.Random(7919 * (region + 1));
            int layer = court.groundCells[0].gameObject.layer;
            root = new GameObject("Battlefield_Region" + region).transform;
            root.SetParent(transform, false);
            if (!leafTexture) leafTexture = MakeLeafTexture();
            if (!leafMaterial) { leafMaterial = new Material(leaves); leafMaterial.SetTexture("_BaseMap", leafTexture); }

            Vector3 a = court.groundCells[0].transform.position, z = court.groundCells[court.groundCells.Length - 1].transform.position;
            cw = (z.x - a.x) / (BellBattle.Columns - 1); ch = (z.z - a.z) / (BellBattle.Rows - 1);
            minX = a.x - cw * .5f; maxX = z.x + cw * .5f; minZ = a.z - ch * .5f; maxZ = z.z + ch * .5f;
            midX = (minX + maxX) * .5f;

            movingWork=null;
            if(dungeon>0)BuildDungeonFloor(dungeon,a.y);
            else BuildRegionalTerrain(region, props);
            GlowFrames();

            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            foreach (var c in court.groundCells) c.enabled = false;
            if (court.garden) court.garden.gameObject.SetActive(false);
            Atmosphere();
        }

        void BuildRegionalTerrain(int region, int props)
        {
            PlanLayout();
            var ground = new MB(); solidMB = ground; canopyMB = new MB(); var foliage = new MB(); var leafCards = new MB(); var pond = new MB();
            // The reef illustration already contains the lighthouse, seawall, shells and coral.
            // Give it a flat receiver below the actual 3D paving so none of it floats off shore.
            if(region==9){
                var a=new Vector3(minX-24,GroundY,minZ-32);
                var b=new Vector3(maxX+24,GroundY,maxZ+32);
                Quad(ground,a,new Vector3(a.x,a.y,b.z),b,new Vector3(b.x,b.y,a.z),Vector3.up,P.soil);
                for(int i=0;i<ground.uv.Count;i++)ground.uv[i]=new Vector2(-3,0);
            }
            else Ground(ground);

            if(region>0)
            {
                if(!regionalGround)regionalGround=new Material(Resources.Load<Shader>("Watermill/RegionalGround"));
                regionalGround.mainTexture=GameContent.Load<Texture2D>("Watermill/Regions/"+RaidCodex.RouteKey(region)+"-court");
                regionalGround.SetVector("_CourtRect",new Vector4(minX-cw*.86f,minZ-ch*.50f,
                    1f/(maxX-minX+1.72f*cw),1f/(maxZ-minZ+1.42f*ch)));
                // Only the banks carry the habitat painting. The court is lit stone,
                // timber or ceramic, with a separate mesh and local brush texture.
                Emit("RegionalBanks",ground,regionalGround,true);
                var paving=new MB();
                Tiles(paving);
                Emit("CourtSurface",paving,regionalGround,true);
                if(region==9){
                    movingWork=null;
                    FrameWorkshopCourt();
                    return;
                }
                ground=new MB();solidMB=ground;
            }
            if (region == 0)
            {
                Tiles(ground);
                Water(pond, ground, foliage);
                Bridge(ground);
            }
            bool planted=region==0 || region==5 || region==8 || region==11 || region==14 || region==18;
            if(planted)Trees(ground, leafCards);
            Rocks(ground);
            if(planted){Grass(foliage);TileTufts(foliage);}
            movingWork=null;
            if(region!=0)
            {
                if(props==NoProps){RegionalSurround(ground,region);RegionalWorkshop(ground,region);}
            }
            if(props==NoProps)RegionLandmark(ground, region);
            else DungeonProps(ground, props);

            Emit("Terrain", ground, solid, true);
            Emit("GroundFoliage", foliage, grass, false);
            Emit("Canopy", canopyMB, canopy ? canopy : solid, true);
            Emit("Leaves", leafCards, leafMaterial, true);
            if (region == 0) Emit("Pond", pond, water, false);
        }

        void ReleaseRegionMeshes()
        {
            foreach(var model in creatureMeshes.Values)if(model.mesh)Destroy(model.mesh);
            foreach(var mesh in terrainMeshes)if(mesh)Destroy(mesh);
            creatureMeshes.Clear();skeletons.Clear();terrainMeshes.Clear();
            if(dungeonPaint)Destroy(dungeonPaint);
            dungeonPaint=null;
        }
        void OnDestroy()
        {
            ReleaseRegionMeshes();
            if(leafMaterial)Destroy(leafMaterial);
            if(regionalGround)Destroy(regionalGround);
            if(creature)Destroy(creature);
        }

        // ---------- 배치 계획 ----------
        float cw, ch, minX, maxX, minZ, maxZ, midX;
        MB solidMB, canopyMB;
        readonly List<Vector3> treeSpots = new List<Vector3>(); // x, z, 크기
        float R => (float)rng.NextDouble();
        float Range(float a, float b) => a + (b - a) * R;

        void PlanLayout()
        {
            treeSpots.Clear();
            // 오른쪽 숲
            for (float zz = minZ - 4; zz < maxZ + 7; zz += Range(1.3f, 1.9f))
            {
                float x = maxX + Range(1.25f, 4.2f);
                if (WaterDepth(new Vector2(x, zz)) > -.6f) continue;
                treeSpots.Add(new Vector3(x, zz, Range(.8f, 1.15f)));
            }
            // 왼쪽 강 건너편 숲
            for (float zz = minZ - 4; zz < maxZ + 7; zz += Range(1.3f, 1.9f))
            {
                float x = RiverX(zz) - RiverHalf(zz) - Range(.9f, 3.6f);
                treeSpots.Add(new Vector3(x, zz, Range(.85f, 1.2f)));
            }
            // 뒤쪽 냇물 건너편 숲 (다리 앞은 비웁니다)
            for (float x = midX - 11; x < midX + 11; x += Range(1.0f, 1.4f))
            {
                float z = BackZ(x) + .55f + Range(.9f, 2.4f);
                if (Mathf.Abs(x - midX) < 1.3f || WaterDepth(new Vector2(x, z)) > -.6f) continue;
                treeSpots.Add(new Vector3(x, z, Range(.9f, 1.3f)));
            }
            for (float x = midX - 11; x < midX + 11; x += Range(1.1f, 1.5f))
                treeSpots.Add(new Vector3(x, BackZ(x) + Range(3.4f, 5.4f), Range(1.0f, 1.35f)));
        }
        // ---------- 물: 왼쪽 강 + 뒤쪽 냇물 ----------
        float RiverX(float z) => minX - 1.2f + Mathf.Sin(z * .45f + .6f) * .22f;
        float RiverHalf(float z) => .95f + Mathf.Sin(z * .8f + 1.1f) * .12f;
        float BackZ(float x) => maxZ + 1.05f + Mathf.Sin(x * .55f + .3f) * .14f;
        float FieldGap(Vector2 p) => Mathf.Max(Mathf.Max(minX - p.x, p.x - maxX), Mathf.Max(minZ - p.y, p.y - maxZ));
        // 1 = 깊은 곳, 0 = 물가, 음수 = 뭍
        float WaterDepth(Vector2 p)
        {
            if (builtRegion != 0) return -2f;
            float left = 1 - Mathf.Abs(p.x - RiverX(p.y)) / RiverHalf(p.y);
            float back = 1 - Mathf.Abs(p.y - BackZ(p.x)) / .6f;
            return Mathf.Min(Mathf.Max(left, back), (FieldGap(p) - .62f) * 2.5f);
        }
        bool InWater(Vector2 p, float pad = 0) => WaterDepth(p) > -pad;
        bool InField(Vector2 p, float pad) => FieldGap(p) < pad;
        float TreeShade(Vector2 p)
        {
            float s = 0;
            foreach (var t in treeSpots) { float d = (new Vector2(t.x + .45f, t.y + .5f) - p).magnitude / (t.z * 1.35f); s = Mathf.Max(s, 1 - d); }
            return Mathf.Clamp01(s);
        }
        static float Noise(float x, float y) => Mathf.PerlinNoise(x * .35f + 13.1f, y * .35f + 7.7f);
        float Height(Vector2 p)
        {
            float y = GroundY;
            if (!InField(p, 1.0f)) y += (Noise(p.x, p.y) - .5f) * .28f;
            float edgeDist = Mathf.Max(Mathf.Max(minX - p.x, p.x - maxX), Mathf.Max(minZ - p.y, p.y - maxZ));
            if(builtRegion>0)
            {
                float ridge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.23f,2.6f,edgeDist));
                float crest=.20f+Noise(p.x*2.1f,p.y*2.1f)*1.10f;
                if(builtRegion==1 || builtRegion==3 || builtRegion==4 || builtRegion==17)crest*=1.55f;
                return y+ridge*crest;
            }
            float wd = WaterDepth(p);
            if (wd > -.15f) y = Mathf.Lerp(y, GroundY - .45f, Mathf.Clamp01((wd + .15f) * 2.5f));
            return y;
        }

        // ---------- 지면 ----------
        const float GroundY = -.4f;
        void Ground(MB m)
        {
            float x0 = minX - 12, x1 = maxX + 12, z0 = minZ - 9, z1 = maxZ + 14, step = .4f;
            int nx = Mathf.CeilToInt((x1 - x0) / step), nz = Mathf.CeilToInt((z1 - z0) / step);
            int start = m.v.Count;
            for (int j = 0; j <= nz; j++)
            for (int i = 0; i <= nx; i++)
            {
                var p = new Vector2(x0 + i * step, z0 + j * step);
                var c = Color.Lerp(P.soil, P.grassLow, Noise(p.x * 2.2f, p.y * 2.2f));
                float wd = WaterDepth(p);
                if (wd > -.3f) c = Color.Lerp(c, P.sand, Mathf.Clamp01((wd + .3f) * 4));
                if (InField(p, .25f)) c = H(0x5a4630);
                else if (InField(p, .7f)) c = Color.Lerp(c, H(0x6b5438), .5f);
                c *= 1 - TreeShade(p) * .35f;
                c.a = 0;
                var normal = builtRegion == 0 ? Vector3.up : new Vector3(
                    Height(p-Vector2.right*.12f)-Height(p+Vector2.right*.12f),.24f,
                    Height(p-Vector2.up*.12f)-Height(p+Vector2.up*.12f)).normalized;
                m.v.Add(new Vector3(p.x, Height(p), p.y)); m.n.Add(normal); m.c.Add(c); m.uv.Add(new Vector2(-1,0));
            }
            for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                int a = start + j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                m.t.Add(a); m.t.Add(c); m.t.Add(b); m.t.Add(b); m.t.Add(c); m.t.Add(d);
            }
        }

        // ---------- 전투 타일 ----------
        // 땅에 묻힌 사원 바닥: 사암 판석, 새긴 테두리 홈, 금 간 판석, 이끼
        // 전장을 한 단 높인 돌 축대: 윗면은 줄눈 흙, 옆면은 두 줄로 쌓은 돌
        const float PlatformTop = -.03f;
        void Platform(MB m)
        {
            float pad = .14f, bottom = GroundY - .06f;
            float x0 = minX - pad, x1 = maxX + pad, z0 = minZ - pad, z1 = maxZ + pad;
            Bevel(m, new Vector3(midX, (PlatformTop + bottom) * .5f, (z0 + z1) * .5f), new Vector3(x1 - x0, PlatformTop - bottom, z1 - z0), H(0x4a3a28), P.moss, 0, .02f);
            float course = (PlatformTop - bottom) / 2, depth = .16f;
            for (int c = 0; c < 2; c++)
            {
                float y = bottom + course * (c + .5f);
                float mossAmount = c == 0 ? .55f : .3f;
                void Run(Vector3 from, Vector3 dir, float length, Vector3 outward)
                {
                    float t = c == 1 ? -Range(.15f, .3f) : 0;
                    while (t < length)
                    {
                        float len = Range(.42f, .68f), a = Mathf.Max(0, t), b = Mathf.Min(length, t + len);
                        if (b - a > .08f)
                        {
                            var center = from + dir * ((a + b) * .5f) + outward * (depth * .5f - .05f) + Vector3.up * (y + Range(-.008f, .008f));
                            var along = new Vector3(Mathf.Abs(dir.x), 0, Mathf.Abs(dir.z)) * (b - a - .025f);
                            var across = new Vector3(Mathf.Abs(outward.x), 0, Mathf.Abs(outward.z)) * depth;
                            var tint = Color.Lerp(P.stone, P.stoneDark, R * .7f) * Range(.86f, .98f);
                            Bevel(m, center, along + across + Vector3.up * (course - .018f), tint, P.moss, mossAmount, .035f);
                        }
                        t += len;
                    }
                }
                Run(new Vector3(x0, 0, z0), Vector3.right, x1 - x0, Vector3.back);
                Run(new Vector3(x0, 0, z1), Vector3.right, x1 - x0, Vector3.forward);
                Run(new Vector3(x0, 0, z0), Vector3.forward, z1 - z0, Vector3.left);
                Run(new Vector3(x1, 0, z0), Vector3.forward, z1 - z0, Vector3.right);
            }
        }
        void Tiles(MB m)
        {
            int platformStart=m.v.Count;
            Platform(m);
            if(builtRegion>0)
            {
                for(int i=0;i<platformStart;i++)m.uv[i]=new Vector2(-1,0);
                for(int i=platformStart;i<m.v.Count;i++)m.uv[i]=new Vector2(-2,0);
            }
            for (int i = 0; i < court.groundCells.Length; i++)
            {
                var p = court.groundCells[i].transform.position;
                int col = i % BellBattle.Columns, row = i / BellBattle.Columns;
                var tint = Color.Lerp(P.stone, P.stoneDark, R * .45f) * Range(.94f, 1.05f);
                bool edge = col == 0 || col == BellBattle.Columns - 1 || row == 0 || row == BellBattle.Rows - 1;
                if(builtRegion>0)tint=Color.Lerp(tint,P.sand,.24f+.11f*Noise(p.x,p.z));
                float moss = (edge ? .45f : .12f) + (R < .2f ? .4f : 0);
                float w = cw * .93f, d = ch * .93f, top = .0f, hgt = .1f;
                float yaw = Range(-2.5f, 2.5f);
                var center = new Vector3(p.x + Range(-.012f, .012f), top - hgt * .5f + Range(-.01f, .006f), p.z + Range(-.012f, .012f));
                int start = m.v.Count;
                if (R < .16f)
                {
                    // 금이 간 판석: 두 조각과 그 사이 틈
                    bool alongX = R < .5f; float cut = Range(.35f, .65f), gap = .025f;
                    if (alongX)
                    {
                        float a = w * cut, b = w - a - gap;
                        Bevel(m, center + new Vector3(-w * .5f + a * .5f, 0, 0), new Vector3(a, hgt, d), tint, P.moss, moss, .05f);
                        Bevel(m, center + new Vector3(w * .5f - b * .5f, -.008f, 0), new Vector3(b, hgt, d), tint * .97f, P.moss, moss + .2f, .05f);
                    }
                    else
                    {
                        float a = d * cut, b = d - a - gap;
                        Bevel(m, center + new Vector3(0, 0, -d * .5f + a * .5f), new Vector3(w, hgt, a), tint, P.moss, moss, .05f);
                        Bevel(m, center + new Vector3(0, -.008f, d * .5f - b * .5f), new Vector3(w, hgt, b), tint * .97f, P.moss, moss + .2f, .05f);
                    }
                }
                else
                {
                    Bevel(m, center, new Vector3(w, hgt, d), tint, P.moss, moss, .05f);
                    // 새긴 테두리 홈
                    float y = center.y + hgt * .5f + .002f, ix = w * .5f - w * .13f, iz = d * .5f - d * .13f, g = .028f;
                    var groove = tint * .74f; groove.a = 0;
                    Quad(m, center + new Vector3(-ix, 0, -iz) + Vector3.up * (y - center.y), center + new Vector3(-ix, 0, -iz + g) + Vector3.up * (y - center.y), center + new Vector3(ix, 0, -iz + g) + Vector3.up * (y - center.y), center + new Vector3(ix, 0, -iz) + Vector3.up * (y - center.y), Vector3.up, groove);
                    Quad(m, center + new Vector3(-ix, 0, iz - g) + Vector3.up * (y - center.y), center + new Vector3(-ix, 0, iz) + Vector3.up * (y - center.y), center + new Vector3(ix, 0, iz) + Vector3.up * (y - center.y), center + new Vector3(ix, 0, iz - g) + Vector3.up * (y - center.y), Vector3.up, groove);
                    Quad(m, center + new Vector3(-ix, 0, -iz) + Vector3.up * (y - center.y), center + new Vector3(-ix, 0, iz) + Vector3.up * (y - center.y), center + new Vector3(-ix + g, 0, iz) + Vector3.up * (y - center.y), center + new Vector3(-ix + g, 0, -iz) + Vector3.up * (y - center.y), Vector3.up, groove);
                    Quad(m, center + new Vector3(ix - g, 0, -iz) + Vector3.up * (y - center.y), center + new Vector3(ix - g, 0, iz) + Vector3.up * (y - center.y), center + new Vector3(ix, 0, iz) + Vector3.up * (y - center.y), center + new Vector3(ix, 0, -iz) + Vector3.up * (y - center.y), Vector3.up, groove);
                }
                if(builtRegion>0)
                    for(int v=start;v<m.v.Count;v++)
                    {
                        var local=m.v[v]-center;
                        m.uv[v]=new Vector2(.5f+local.x/w,.5f+local.z/d);
                    }
                Rotate(m, start, center, yaw);
            }
            // 가장자리를 덮는 흙과 자갈
            for (int k = 0; k < 60; k++)
            {
                float t = R; bool horizontal = R < .5f;
                var at = horizontal ? new Vector2(Mathf.Lerp(minX, maxX, t), R < .5f ? minZ - Range(.02f, .2f) : maxZ + Range(.02f, .2f))
                                    : new Vector2(R < .5f ? minX - Range(.02f, .2f) : maxX + Range(.02f, .2f), Mathf.Lerp(minZ, maxZ, t));
                int pebbleStart=m.v.Count;
                Rock(m, new Vector3(at.x, -.06f, at.y), Vector3.one * Range(.05f, .12f), Color.Lerp(P.rock, P.stoneDark, .5f));
                if(builtRegion>0)for(int v=pebbleStart;v<m.v.Count;v++)m.uv[v]=new Vector2(-1,0);
            }
        }
        static void Rotate(MB m, int start, Vector3 center, float yaw)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            for (int i = start; i < m.v.Count; i++) { m.v[i] = center + q * (m.v[i] - center); m.n[i] = q * m.n[i]; }
        }

        // 돌 틈과 모서리에 자라는 풀
        void TileTufts(MB m)
        {
            for (int row = 0; row <= BellBattle.Rows; row++)
            for (int col = 0; col <= BellBattle.Columns; col++)
            {
                if (R < .35f) continue;
                var c = new Vector3(minX + col * cw, PlatformTop, minZ + row * ch);
                int blades = 3 + rng.Next(4);
                for (int k = 0; k < blades; k++)
                    Blade(m, c + new Vector3(Range(-.07f, .07f), 0, Range(-.07f, .07f)), Range(.12f, .22f), .04f, new Vector2(Range(-.2f, .2f), Range(-.2f, .2f)), P.grassLow, P.grassTip);
            }
        }

        // ---------- 강과 냇물 ----------
        void Water(MB w, MB ground, MB foliage)
        {
            float x0 = minX - 7, x1 = maxX + 9, z0 = minZ - 7, z1 = maxZ + 4, step = .2f;
            int nx = Mathf.CeilToInt((x1 - x0) / step), nz = Mathf.CeilToInt((z1 - z0) / step);
            var index = new int[(nx + 1) * (nz + 1)];
            var depth = new float[index.Length];
            for (int j = 0; j <= nz; j++)
            for (int i = 0; i <= nx; i++)
            {
                int k = j * (nx + 1) + i; index[k] = -1;
                depth[k] = WaterDepth(new Vector2(x0 + i * step, z0 + j * step));
            }
            int V(int i, int j)
            {
                int k = j * (nx + 1) + i;
                if (index[k] < 0)
                {
                    index[k] = w.v.Count;
                    w.v.Add(new Vector3(x0 + i * step, GroundY - .13f, z0 + j * step)); w.n.Add(Vector3.up);
                    w.c.Add(new Color(Mathf.Clamp01(depth[k] * 1.3f), 0, 0, 0)); w.uv.Add(Vector2.zero);
                }
                return index[k];
            }
            for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                int k = j * (nx + 1) + i;
                if (Mathf.Max(Mathf.Max(depth[k], depth[k + 1]), Mathf.Max(depth[k + nx + 1], depth[k + nx + 2])) < -.12f) continue;
                int a = V(i, j), b = V(i + 1, j), c = V(i, j + 1), d = V(i + 1, j + 1);
                w.t.Add(a); w.t.Add(c); w.t.Add(b); w.t.Add(b); w.t.Add(c); w.t.Add(d);
            }
            // 수련잎과 꽃
            for (int n = 0, tries = 0; n < 26 && tries < 600; tries++)
            {
                var p = new Vector2(Range(x0, x1), Range(z0, z1));
                float d = WaterDepth(p);
                if (d < .25f || d > .85f || Mathf.Abs(p.x - midX) < .9f) continue;
                n++;
                Disk(ground, new Vector3(p.x, GroundY - .118f, p.y), Range(.13f, .24f), Color.Lerp(P.leafDark, P.leafLight, R * .6f), true);
                if (R < .35f) Disk(ground, new Vector3(p.x + .05f, GroundY - .09f, p.y), .06f, H(0xffc2d6), false);
            }
            // 물가 갈대와 돌
            for (int n = 0, tries = 0; n < 220 && tries < 6000; tries++)
            {
                var p = new Vector2(Range(x0, x1), Range(z0, z1));
                float d = WaterDepth(p);
                if (d < -.18f || d > .06f || FieldGap(p) < .2f || Mathf.Abs(p.x - midX) < .8f) continue;
                n++;
                var b = new Vector3(p.x, Height(p), p.y);
                if (R < .12f) { float s = Range(.1f, .24f); Rock(ground, b - Vector3.up * .03f, new Vector3(s * 1.3f, s * .7f, s), P.rock); continue; }
                if (R < .35f)
                {
                    float h = Range(.42f, .66f);
                    Blade(foliage, b, h, .04f, new Vector2(Range(-.08f, .08f), Range(-.08f, .08f)), P.grassLow, P.grassHigh);
                    Cyl(foliage, b + Vector3.up * h * .76f, .03f, .12f, H(0x7a4526), 1);
                }
                else Blade(foliage, b, Range(.25f, .42f), .05f, new Vector2(Range(-.2f, .2f), Range(-.2f, .2f)), P.grassLow, P.grassTip);
            }
        }

        // ---------- 뒤쪽 냇물을 건너는 나무다리 (몬스터가 건너오는 길) ----------
        void Bridge(MB m)
        {
            var wood = H(0x8a5a36); var dark = H(0x5b3a24);
            float zc = BackZ(midX), len = 1.9f, width = 1.15f, y = GroundY - .02f;
            for (float z = zc - len * .5f; z < zc + len * .5f; z += .19f)
                Bevel(m, new Vector3(midX + Range(-.02f, .02f), y, z + .08f), new Vector3(width + Range(-.06f, .06f), .07f, .16f), wood * Range(.9f, 1.08f), dark, .2f, .025f);
            foreach (float s in new[] { -1f, 1f })
            {
                Bevel(m, new Vector3(midX + s * width * .5f, y - .06f, zc), new Vector3(.09f, .09f, len + .1f), dark, dark, 0, .02f);
                foreach (float e in new[] { -1f, 1f })
                    Bevel(m, new Vector3(midX + s * width * .52f, y + .08f, zc + e * len * .48f), new Vector3(.1f, .34f, .1f), dark, P.moss, .3f, .02f);
            }
        }

        // ---------- 나무와 덤불 ----------
        void Trees(MB m, MB leafCards)
        {
            foreach (var t in treeSpots)
            {
                var b = new Vector3(t.x, Height(new Vector2(t.x, t.y)), t.y);
                float s = t.z, h = Range(1.0f, 1.45f) * s;
                Trunk(m, b, h, .12f * s);
                var crown = b + Vector3.up * h * 1.05f;
                Clump(leafCards, crown, .82f * s, 1);
                int clumps = 3 + rng.Next(3);
                for (int k = 0; k < clumps; k++)
                {
                    float ang = R * Mathf.PI * 2;
                    Clump(leafCards, crown + new Vector3(Mathf.Cos(ang) * .55f * s, Range(-.25f, .3f) * s, Mathf.Sin(ang) * .55f * s), Range(.48f, .66f) * s, 1);
                }
                if (R < .55f) Bush(leafCards, b + new Vector3(Range(-.7f, .7f), 0, Range(-.7f, .2f)), Range(.38f, .55f));
            }
            for (float zz = minZ - 1; zz < maxZ + 1.5f; zz += Range(.8f, 1.3f))
                foreach (float side in new[] { -1f, 1f })
                {
                    var p = new Vector2(side < 0 ? minX - Range(.7f, 1.1f) : maxX + Range(.7f, 1.1f), zz);
                    if (InWater(p, .35f) || R > .55f) continue;
                    Bush(leafCards, new Vector3(p.x, Height(p), p.y), Range(.3f, .46f));
                }
        }
        void Bush(MB leafCards, Vector3 at, float s)
        {
            Clump(leafCards, at + Vector3.up * s * .55f, s, .85f);
            Clump(leafCards, at + new Vector3(s * .5f, s * .35f, s * .1f), s * .7f, .85f);
            Clump(leafCards, at + new Vector3(-s * .45f, s * .3f, -s * .1f), s * .65f, .85f);
        }
        // 수관 덩어리: 매끈한 구 형태에 툰 명암(위 연두, 아래 짙은 초록), 가장자리에만 잎을 조금 내밉니다.
        void Clump(MB m, Vector3 center, float radius, float light)
        {
            // 큰 덩어리 하나 + 위쪽으로 몰린 작은 덩어리들: 틈새는 어둡고 봉우리는 빛을 받습니다.
            Blob(center, radius * .78f, light);
            int subs = 5 + rng.Next(3);
            for (int k = 0; k < subs; k++)
            {
                var d = Random3(); d.y = Mathf.Abs(d.y) * .8f + .15f; d.Normalize();
                Blob(center + d * radius * Range(.38f, .52f), radius * Range(.42f, .58f), light);
            }
            int cards = Mathf.Clamp(Mathf.RoundToInt(radius * radius * 26), 6, 30);
            for (int i = 0; i < cards; i++)
            {
                var dir = Random3();
                dir.y = Mathf.Clamp(dir.y, -.2f, .75f);
                dir.Normalize();
                var pos = center + dir * radius * Range(.92f, 1.04f);
                float size = radius * Range(.32f, .46f);
                var up = Vector3.Cross(dir, Vector3.Cross(Vector3.up, dir).normalized + Random3() * .3f).normalized;
                var right = Vector3.Cross(dir, up).normalized;
                float shade = Mathf.Clamp01(dir.y * .7f + .5f);
                var col = Color.Lerp(P.leafDark, P.leafLight, shade * light); col.a = .15f;
                int s0 = m.v.Count;
                for (int k = 0; k < 4; k++)
                {
                    var o = ((k & 1) == 0 ? -right : right) * size * .5f + (k < 2 ? -up : up) * size * .5f;
                    m.v.Add(pos + o); m.n.Add(dir); m.c.Add(col); m.uv.Add(new Vector2(k & 1, k >> 1));
                }
                m.t.Add(s0); m.t.Add(s0 + 2); m.t.Add(s0 + 1); m.t.Add(s0 + 1); m.t.Add(s0 + 2); m.t.Add(s0 + 3);
            }
        }
        void Blob(Vector3 center, float radius, float light)
        {
            var (verts, faces) = Ico(radius > .45f ? 2 : 1);
            int s = canopyMB.v.Count;
            float seed = R * 40;
            foreach (var v0 in verts)
            {
                float bump = 1 + (Mathf.PerlinNoise(v0.x * 2.3f + seed, v0.z * 2.3f + v0.y * 1.7f) - .5f) * .28f;
                var v = v0 * radius * bump;
                if (v.y < -radius * .45f) v.y = -radius * .45f + (v.y + radius * .45f) * .3f;
                canopyMB.v.Add(center + v);
                canopyMB.n.Add((v0 + Vector3.up * .25f).normalized);
                float shade = Mathf.Clamp01(v0.y * .55f + .5f);
                var c = Color.Lerp(P.leafDark, P.leafLight, shade * light); c.a = .15f;
                canopyMB.c.Add(c); canopyMB.uv.Add(Vector2.zero);
            }
            foreach (int f in faces) canopyMB.t.Add(s + f);
        }
        Vector3 Random3() { var v = new Vector3(Range(-1, 1), Range(-1, 1), Range(-1, 1)); return v.sqrMagnitude < .001f ? Vector3.up : v.normalized; }
        void Trunk(MB m, Vector3 b, float h, float r)
        {
            int sides = 7, start = m.v.Count;
            float lean = Range(-.1f, .1f);
            for (int ring = 0; ring <= 3; ring++)
            {
                float t = ring / 3f, rr = r * (1.2f - t * .5f);
                var c = b + new Vector3(lean * t * t, h * t, 0);
                for (int s = 0; s <= sides; s++)
                {
                    float ang = s * Mathf.PI * 2 / sides;
                    var n = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                    var col = P.trunk * (.8f + .2f * t); col.a = 0;
                    m.v.Add(c + n * rr); m.n.Add(n); m.c.Add(col); m.uv.Add(Vector2.zero);
                }
            }
            for (int ring = 0; ring < 3; ring++)
            for (int s = 0; s < sides; s++)
            {
                int a = start + ring * (sides + 1) + s, bb = a + 1, c = a + sides + 1, d = c + 1;
                m.t.Add(a); m.t.Add(c); m.t.Add(bb); m.t.Add(bb); m.t.Add(c); m.t.Add(d);
            }
        }

        // ---------- 바위 ----------
        void Rocks(MB m)
        {
            for (int i = 0; i < 30; i++)
            {
                float side = i % 2 == 0 ? -1 : 1;
                var p = new Vector2(side < 0 ? minX - Range(2.4f, 6f) : maxX + Range(.55f, 4.5f), Range(minZ - 3, maxZ + 4));
                if (InWater(p, .25f)) continue;
                float s = Range(.16f, .42f);
                Rock(m, new Vector3(p.x, Height(p) - .02f, p.y), new Vector3(s * 1.3f, s * .8f, s), P.rock);
            }
        }

        // ---------- 풀과 꽃 ----------
        void Grass(MB m)
        {
            float x0 = minX - 6, x1 = maxX + 6, z0 = minZ - 4, z1 = maxZ + 9;
            for (float zz = z0; zz < z1; zz += .08f)
            for (float x = x0; x < x1; x += .08f)
            {
                var p = new Vector2(x + Range(-.06f, .06f), zz + Range(-.06f, .06f));
                if (InField(p, .2f) || InWater(p, .1f)) continue;
                float dense = Noise(p.x * 1.6f, p.y * 1.6f);
                if (R > .6f + dense * .4f) continue;
                float shade = TreeShade(p);
                float h = Range(.15f, .28f) * (.75f + dense * .7f);
                var low = Color.Lerp(P.grassLow, P.grassHigh, Noise(p.x * 3, p.y * 3) * .55f) * (1 - shade * .4f);
                var tip = Color.Lerp(P.grassHigh, P.grassTip, Mathf.Clamp01(Noise(p.x * 2.4f + 9, p.y * 2.4f) * .95f + Range(-.1f, .2f))) * (1 - shade * .3f);
                float y = Height(p);
                Blade(m, new Vector3(p.x, y, p.y), h, Range(.034f, .052f), new Vector2(Range(-.15f, .15f), Range(-.25f, .05f)), low, tip);
                if (R < .05f)
                {
                    var fc = P.flowers[rng.Next(P.flowers.Length)];
                    Disk(m, new Vector3(p.x + Range(-.04f, .04f), y + h * Range(.95f, 1.3f), p.y), Range(.035f, .055f), fc, false);
                }
            }
        }

        // ---------- 빛과 하늘 ----------
        void Atmosphere()
        {
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type != LightType.Directional) continue;
                // 오른쪽 앞으로 떨어지는 그림자가 화면에 보이도록 왼쪽 뒤에서 비춥니다.
                l.transform.rotation = Quaternion.Euler(44, 68, 0);
                l.color = new Color(1f, .95f, .86f);
                l.intensity = 1.05f; l.shadows = LightShadows.Soft; l.shadowStrength = 1f;
                break;
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.5f, .6f, .76f);
            RenderSettings.ambientEquatorColor = new Color(.34f, .42f, .38f);
            RenderSettings.ambientGroundColor = new Color(.24f, .28f, .23f);
            RenderSettings.fog = false;
            court.lens.clearFlags = CameraClearFlags.SolidColor;
            court.lens.backgroundColor = P.grassLow;
            if (night)
            {
                // Moonlight through the tower: cold key light, deep blue shadows.
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                {
                    if (l.type != LightType.Directional) continue;
                    l.color = new Color(.62f, .72f, 1f); l.intensity = 1.0f;
                    break;
                }
                RenderSettings.ambientSkyColor = new Color(.24f, .29f, .54f);
                RenderSettings.ambientEquatorColor = new Color(.18f, .20f, .40f);
                RenderSettings.ambientGroundColor = new Color(.10f, .11f, .24f);
                court.lens.backgroundColor = new Color(.04f, .05f, .12f);
            }
        }

        // ---------- 메시 생성 도구 ----------
        sealed class MB
        {
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            public readonly List<Color> c = new List<Color>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<int> t = new List<int>();
        }
        MeshRenderer Emit(string name, MB b, Material mat, bool castShadows)
        {
            if (b.v.Count == 0) return null;
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            terrainMeshes.Add(mesh);
            mesh.SetVertices(b.v); mesh.SetNormals(b.n); mesh.SetColors(b.c); mesh.SetUVs(0, b.uv); mesh.SetTriangles(b.t, 0);
            mesh.RecalculateBounds();
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = true;
            return r;
        }
        void Blade(MB m, Vector3 b, float h, float w, Vector2 bend, Color low, Color tip)
        {
            float ang = R * Mathf.PI;
            var side = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * w * .5f;
            var lean = new Vector3(bend.x, 0, bend.y) * h;
            int s = m.v.Count;
            var mid = b + Vector3.up * h * .55f + lean * .3f;
            var top = b + Vector3.up * h + lean;
            low.a = 0; var midC = Color.Lerp(low, tip, .55f); midC.a = .45f; tip.a = 1;
            m.v.Add(b - side); m.v.Add(b + side); m.v.Add(mid - side * .7f); m.v.Add(mid + side * .7f); m.v.Add(top);
            for (int k = 0; k < 5; k++) { m.n.Add(Vector3.up); m.uv.Add(Vector2.zero); }
            m.c.Add(low); m.c.Add(low); m.c.Add(midC); m.c.Add(midC); m.c.Add(tip);
            m.t.Add(s); m.t.Add(s + 2); m.t.Add(s + 1); m.t.Add(s + 1); m.t.Add(s + 2); m.t.Add(s + 3); m.t.Add(s + 2); m.t.Add(s + 4); m.t.Add(s + 3);
        }
        void Disk(MB m, Vector3 c, float r, Color col, bool notch)
        {
            int seg = 8, s = m.v.Count;
            col.a = notch ? 0 : 1;
            m.v.Add(c); m.n.Add(Vector3.up); m.c.Add(col); m.uv.Add(Vector2.zero);
            var rim = col * .9f; rim.a = col.a;
            for (int k = 0; k <= seg; k++)
            {
                float ang = k * Mathf.PI * 2 / seg, rr = notch && k == 0 ? r * .2f : r;
                m.v.Add(c + new Vector3(Mathf.Cos(ang) * rr, 0, Mathf.Sin(ang) * rr)); m.n.Add(Vector3.up); m.c.Add(rim); m.uv.Add(Vector2.zero);
            }
            for (int k = 0; k < seg; k++) { m.t.Add(s); m.t.Add(s + 2 + k); m.t.Add(s + 1 + k); }
        }
        void Cyl(MB m, Vector3 b, float r, float h, Color col, float alpha)
        {
            int sides = 6, s = m.v.Count; col.a = alpha;
            for (int ring = 0; ring <= 1; ring++)
            for (int k = 0; k <= sides; k++)
            {
                float ang = k * Mathf.PI * 2 / sides; var n = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                m.v.Add(b + n * r + Vector3.up * h * ring); m.n.Add(n); m.c.Add(col); m.uv.Add(Vector2.zero);
            }
            for (int k = 0; k < sides; k++) { int a = s + k, bb = a + 1, c = a + sides + 1, d = c + 1; m.t.Add(a); m.t.Add(c); m.t.Add(bb); m.t.Add(bb); m.t.Add(c); m.t.Add(d); }
        }
        // 모서리를 깎은 상자: 윗면과 경사면에 이끼색을 섞습니다.
        void Bevel(MB m, Vector3 c, Vector3 size, Color stoneCol, Color mossCol, float moss, float bevel)
        {
            var h = size * .5f; float b = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * .8f);
            Vector3 Q(float x, float y, float z) => c + new Vector3(x, y, z);
            var topCol = Color.Lerp(stoneCol, mossCol, moss * R * .8f) * 1.04f; topCol.a = 0;
            var sideCol = stoneCol * .88f; sideCol.a = 0;
            var lip = Color.Lerp(stoneCol, mossCol, moss); lip.a = 0;
            Quad(m, Q(-h.x + b, h.y, -h.z + b), Q(-h.x + b, h.y, h.z - b), Q(h.x - b, h.y, h.z - b), Q(h.x - b, h.y, -h.z + b), Vector3.up, topCol);
            Quad(m, Q(-h.x, h.y - b, -h.z), Q(-h.x + b, h.y, -h.z + b), Q(h.x - b, h.y, -h.z + b), Q(h.x, h.y - b, -h.z), new Vector3(0, .7f, -.7f), lip);
            Quad(m, Q(h.x, h.y - b, h.z), Q(h.x - b, h.y, h.z - b), Q(-h.x + b, h.y, h.z - b), Q(-h.x, h.y - b, h.z), new Vector3(0, .7f, .7f), lip);
            Quad(m, Q(-h.x, h.y - b, h.z), Q(-h.x + b, h.y, h.z - b), Q(-h.x + b, h.y, -h.z + b), Q(-h.x, h.y - b, -h.z), new Vector3(-.7f, .7f, 0), lip);
            Quad(m, Q(h.x, h.y - b, -h.z), Q(h.x - b, h.y, -h.z + b), Q(h.x - b, h.y, h.z - b), Q(h.x, h.y - b, h.z), new Vector3(.7f, .7f, 0), lip);
            Quad(m, Q(-h.x, -h.y, -h.z), Q(-h.x, h.y - b, -h.z), Q(h.x, h.y - b, -h.z), Q(h.x, -h.y, -h.z), Vector3.back, sideCol);
            Quad(m, Q(h.x, -h.y, h.z), Q(h.x, h.y - b, h.z), Q(-h.x, h.y - b, h.z), Q(-h.x, -h.y, h.z), Vector3.forward, sideCol);
            Quad(m, Q(-h.x, -h.y, h.z), Q(-h.x, h.y - b, h.z), Q(-h.x, h.y - b, -h.z), Q(-h.x, -h.y, -h.z), Vector3.left, sideCol);
            Quad(m, Q(h.x, -h.y, -h.z), Q(h.x, h.y - b, -h.z), Q(h.x, h.y - b, h.z), Q(h.x, -h.y, h.z), Vector3.right, sideCol);
        }
        static void Quad(MB m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Color col)
        {
            int s = m.v.Count; n.Normalize();
            m.v.Add(a); m.v.Add(b); m.v.Add(c); m.v.Add(d);
            for (int k = 0; k < 4; k++) { m.n.Add(n); m.c.Add(col); m.uv.Add(Vector2.zero); }
            m.t.Add(s); m.t.Add(s + 1); m.t.Add(s + 2); m.t.Add(s); m.t.Add(s + 2); m.t.Add(s + 3);
        }
        // 매끈한 바위: 2번 분할한 정이십면체에 노이즈 변형, 윗면은 이끼색
        void Rock(MB m, Vector3 at, Vector3 size, Color col)
        {
            var (verts, faces) = Ico();
            int s = m.v.Count;
            float seed = R * 50;
            foreach (var v0 in verts)
            {
                float d = 1 + (Mathf.PerlinNoise(v0.x * 1.7f + seed, v0.z * 1.7f + v0.y * 1.3f) - .5f) * .45f;
                var v = Vector3.Scale(v0 * d, size);
                if (v.y < 0) v.y *= .25f;
                m.v.Add(at + v + Vector3.up * size.y * .3f);
                m.n.Add(Vector3.Scale(v0, new Vector3(1 / size.x, 1 / size.y, 1 / size.z)).normalized);
                var c = Color.Lerp(col * .85f, P.moss, Mathf.Clamp01(v0.y * 1.6f - .5f) * .7f);
                c.a = 0;
                m.c.Add(c); m.uv.Add(Vector2.zero);
            }
            foreach (int f in faces) m.t.Add(s + f);
        }
        static readonly Dictionary<int, (List<Vector3>, List<int>)> icoCache = new Dictionary<int, (List<Vector3>, List<int>)>();
        static (List<Vector3>, List<int>) Ico(int detail = 2)
        {
            if (icoCache.TryGetValue(detail, out var cached)) return cached;
            float t = (1 + Mathf.Sqrt(5)) / 2;
            var v = new List<Vector3> { new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0), new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t), new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1) };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            var f = new List<int> { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            for (int d = 0; d < detail; d++)
            {
                var mid = new Dictionary<long, int>();
                int Mid(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (mid.TryGetValue(key, out int i)) return i;
                    v.Add(((v[a] + v[b]) * .5f).normalized); mid[key] = v.Count - 1; return v.Count - 1;
                }
                var nf = new List<int>();
                for (int i = 0; i < f.Count; i += 3)
                {
                    int a = f[i], b = f[i + 1], c = f[i + 2], ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    nf.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                f = nf;
            }
            icoCache[detail] = (v, f);
            return (v, f);
        }

        // ---------- 잎사귀 텍스처 (코드로 그림) ----------
        static Texture2D MakeLeafTexture()
        {
            const int S = 256;
            var px = new Color32[S * S];
            var r = new System.Random(5);
            for (int k = 0; k < 26; k++)
            {
                float ang = (float)r.NextDouble() * Mathf.PI * 2, dist = Mathf.Sqrt((float)r.NextDouble()) * .3f;
                float cx = .5f + Mathf.Cos(ang) * dist, cy = .5f + Mathf.Sin(ang) * dist;
                float rot = (float)r.NextDouble() * Mathf.PI * 2, len = .16f + (float)r.NextDouble() * .09f, wid = len * .52f;
                float tone = .78f + (float)r.NextDouble() * .22f;
                float ca = Mathf.Cos(rot), sa = Mathf.Sin(rot);
                int x0 = Mathf.Max(0, (int)((cx - len) * S)), x1 = Mathf.Min(S - 1, (int)((cx + len) * S)), y0 = Mathf.Max(0, (int)((cy - len) * S)), y1 = Mathf.Min(S - 1, (int)((cy + len) * S));
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x / (float)S - cx, dy = y / (float)S - cy;
                    float u = dx * ca + dy * sa, v = -dx * sa + dy * ca;
                    float taper = wid * (1 - .35f * u / len);
                    float shape = (u / len) * (u / len) + (v / taper) * (v / taper);
                    if (shape > 1) continue;
                    float bright = tone * (.82f + .18f * (1 - Mathf.Abs(v) / taper)) * (1 - .12f * Mathf.Clamp01(u / len + .2f));
                    if (Mathf.Abs(v) < .006f && u > -len * .8f) bright *= .9f;
                    byte g = (byte)(Mathf.Clamp01(bright) * 255);
                    int idx = y * S + x;
                    if (px[idx].a == 0 || g > px[idx].r) px[idx] = new Color32(g, g, g, 255);
                }
            }
            for (int i = 0; i < px.Length; i++) if (px[i].a == 0) px[i] = new Color32(205, 205, 205, 0);
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "잎사귀" };
            tex.SetPixels32(px); tex.Apply(true);
            return tex;
        }

        // 몬스터가 한 칸 전진할 때 해당 칸을 감싸는 빛 테두리
        void GlowFrames()
        {
            glowFrames = new GameObject[court.groundCells.Length];
            for (int i = 0; i < glowFrames.Length; i++)
            {
                var p = court.groundCells[i].transform.position;
                var mb = new MB();
                float hx = cw * .47f, hz = ch * .47f, w = .07f;
                var col = new Color(1f, .62f, .22f);
                Quad(mb, new Vector3(-hx, 0, -hz), new Vector3(-hx, 0, -hz + w), new Vector3(hx, 0, -hz + w), new Vector3(hx, 0, -hz), Vector3.up, col);
                Quad(mb, new Vector3(-hx, 0, hz - w), new Vector3(-hx, 0, hz), new Vector3(hx, 0, hz), new Vector3(hx, 0, hz - w), Vector3.up, col);
                Quad(mb, new Vector3(-hx, 0, -hz), new Vector3(-hx, 0, hz), new Vector3(-hx + w, 0, hz), new Vector3(-hx + w, 0, -hz), Vector3.up, col);
                Quad(mb, new Vector3(hx - w, 0, -hz), new Vector3(hx - w, 0, hz), new Vector3(hx, 0, hz), new Vector3(hx, 0, -hz), Vector3.up, col);
                var keep = root;
                var holder = new GameObject("AdvanceMarker" + (i + 1)).transform; holder.SetParent(root, false); holder.localPosition = p + Vector3.up * .012f;
                root = holder; Emit("Rim", mb, glow, false); root = keep;
                holder.gameObject.SetActive(false);
                glowFrames[i] = holder.gameObject;
            }
        }
    }
}
