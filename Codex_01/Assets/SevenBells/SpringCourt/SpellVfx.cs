using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SevenBells
{
    // Battlefield cues for guards, defeat and regional boss arrivals. Spells share the same scene lifetime.
    public sealed class SpellVfx : MonoBehaviour
    {
        enum Mode { Billboard, Ground, Streak }
        sealed class Puff
        {
            public Transform t; public MeshRenderer r; public Mode mode; public Texture tex;
            public Vector3 vel; public float age, life, size0, size1, gravity, drag, spin, rot, stretch, fadeIn;
            public Color color;
        }

        Camera lens; Material glow; Mesh quad;
        Texture2D dot, ring, spark, star;
        readonly List<Puff> live = new List<Puff>(), idle = new List<Puff>();
        MaterialPropertyBlock block;
        int layer;
        internal WorldSpellBank Spells { get; private set; }
        static readonly int MainTex = Shader.PropertyToID("_MainTex");
        static readonly int Tint = Shader.PropertyToID("_Color");

        static readonly Color[] Second = { new Color(1f, .22f, .05f), new Color(.75f, .97f, 1f), new Color(.55f, .7f, 1f), new Color(.85f, 1f, .3f), new Color(1f, .98f, .85f) };

        public static SpellVfx Create(Camera lens, Material glow, int layer, Transform owner)
        {
            var v = new GameObject("SpellFX").AddComponent<SpellVfx>();
            v.transform.SetParent(owner, true);
            lens.GetUniversalAdditionalCameraData().requiresDepthTexture=true;
            lens.GetUniversalAdditionalCameraData().requiresColorTexture=true;
            v.Spells = new WorldSpellBank(v.transform,layer,lens);
            v.lens = lens; v.glow = glow; v.layer = layer; v.Init();
            return v;
        }

        void Init()
        {
            block = new MaterialPropertyBlock();
            quad = new Mesh { name = "이펙트 쿼드" };
            quad.SetVertices(new[] { new Vector3(-.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f), new Vector3(.5f, -.5f) });
            quad.SetUVs(0, new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) });
            quad.SetColors(new[] { Color.white, Color.white, Color.white, Color.white });
            quad.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0); quad.RecalculateBounds();
            dot = Tex("빛 점", 64, (u, v) => { float d = Vector2.Distance(new Vector2(u, v), new Vector2(.5f, .5f)) * 2; return Mathf.Pow(Mathf.Clamp01(1 - d), 2.2f); });
            ring = Tex("빛 고리", 128, (u, v) => { float d = Vector2.Distance(new Vector2(u, v), new Vector2(.5f, .5f)) * 2; return Mathf.Clamp01(1 - Mathf.Abs(d - .82f) / .14f) * (d < 1 ? 1 : 0) + Mathf.Clamp01(1 - d) * .12f; });
            spark = Tex("불꽃 줄", 64, (u, v) => { float x = Mathf.Abs(u - .5f) * 2, y = Mathf.Abs(v - .5f) * 2; return Mathf.Clamp01(1 - x * x - y * .9f) * Mathf.Clamp01(1 - y); });
            star = Tex("별빛", 64, (u, v) => { float x = Mathf.Abs(u - .5f) * 2, y = Mathf.Abs(v - .5f) * 2; float cross = Mathf.Clamp01(1 - x * 6) * Mathf.Clamp01(1 - y) + Mathf.Clamp01(1 - y * 6) * Mathf.Clamp01(1 - x); return Mathf.Clamp01(cross + Mathf.Pow(Mathf.Clamp01(1 - Mathf.Sqrt(x * x + y * y) * 2.2f), 2)); });
        }

        static Texture2D Tex(string name, int size, System.Func<float, float, float> f)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(f((x + .5f) / size, (y + .5f) / size)));
            t.SetPixels32(pixels);
            t.Apply(false, true);
            return t;
        }

        float R => Random.value;

        Puff Spawn(Mode mode, Texture tex, Vector3 at, Color color, float life, float size0, float size1)
        {
            Puff p;
            if (idle.Count > 0) { p = idle[idle.Count - 1]; idle.RemoveAt(idle.Count - 1); p.t.gameObject.SetActive(true); }
            else
            {
                var go = new GameObject("Effect", typeof(MeshFilter), typeof(MeshRenderer)); go.layer = layer;
                go.transform.SetParent(transform, false);
                go.GetComponent<MeshFilter>().sharedMesh = quad;
                var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = glow; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
                p = new Puff { t = go.transform, r = r };
            }
            p.mode = mode; p.tex = tex; p.t.position = at; p.color = color; p.life = life; p.size0 = size0; p.size1 = size1;
            p.age = 0; p.vel = Vector3.zero; p.gravity = 0; p.drag = 0; p.spin = 0; p.rot = R * 360; p.stretch = 1; p.fadeIn = .08f;
            live.Add(p);
            return p;
        }

        // ---------- 공개 API ----------
        internal void HeraldBoss(Vector3 feet, Color tint, float radius,int region)
        {
            if(Spells.Drawn){Spells.Art.Herald(feet,radius,Spells.Tile);return;}
            var origin=feet+Vector3.up*.08f;
            CastCrown(origin,tint,radius);
            if(region>0)
            {
                // Start the cue outside the front hooves and leave the face clear.
                // Each movement anticipates the local guardian's technique.
                var gleam=Color.Lerp(tint,Color.white,.28f);
                Spawn(Mode.Ground,ring,origin,tint*.82f,.93f,radius*.67f,radius*2.95f);
                // Stage the impact around the actor in world space; the combat board stays still.
                if(region==4 || region==6 || region==13 || region==14 || region==3)
                {
                    for(int side=-1;side<=1;side+=2)
                        for(int j=0;j<4;j++)
                        {
                            var wake=Spawn(Mode.Streak,spark,origin+new Vector3(side*radius*(.34f+j*.12f),.09f,radius*(.22f-j*.20f)),gleam,.47f+j*.065f,radius*.13f,0);
                            wake.vel=new Vector3(side*(.65f+j*.16f),.48f+j*.08f,1.1f);wake.gravity=1.2f;wake.stretch=2.9f;
                        }
                }
                else if(region==5 || region==8 || region==10 || region==16 || region==19)
                {
                    for(int j=0;j<3;j++){
                        var crest=Spawn(Mode.Ground,ring,origin+Vector3.up*(.018f*j),j==1?gleam:tint,
                            .57f+j*.22f,radius*(.26f+j*.27f),radius*(2.3f+j*.6f));
                        crest.fadeIn=.16f;
                    }
                }
                for(int i=0;i<16;i++)
                {
                    float a=i*2*Mathf.PI/16;
                    var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    var tangent=new Vector3(-radial.z,0,radial.x);
                    var start=origin+radial*radius*(1.04f+.07f*(i%3));
                    if(region==1 || region==10 || region==13){
                        var ember=Spawn(Mode.Streak,spark,start,gleam,.79f+.11f*(i%4),radius*.095f,.018f);
                        ember.vel=radial*(.18f+.10f*(i%3))+Vector3.up*(.72f+.22f*(i%4));ember.gravity=.44f;ember.stretch=1.8f;
                    }else if(region==2 || region==6 || region==15 || region==19){
                        var orbit=Spawn(Mode.Billboard,star,start+Vector3.up*(.20f+(i%4)*.095f),gleam,1.03f,radius*.15f,.022f);
                        orbit.vel=tangent*.84f+Vector3.up*.21f;orbit.spin=45;
                    }else if(region==3 || region==4 || region==12 || region==17){
                        var shard=Spawn(Mode.Streak,spark,start,gleam,.82f,radius*.105f,.023f);
                        shard.vel=radial*.57f+Vector3.up*(.46f+.14f*(i%3));shard.gravity=.86f;shard.stretch=2.25f;
                    }else{
                        var mote=Spawn(Mode.Billboard,dot,start,tint,.95f+.13f*(i%3),radius*.19f,.024f);
                        mote.vel=radial*.30f+tangent*.26f+Vector3.up*(.32f+.11f*(i%4));
                    }
                }
                return;
            }
            Spawn(Mode.Ground,ring,origin,tint*1.4f,1.35f,radius*.65f,radius*3.9f);
            Spawn(Mode.Ground,ring,origin+Vector3.up*.03f,tint,1.8f,radius*.40f,radius*3.05f);
            for(int i=0;i<18;i++){
                float angle=i*2*Mathf.PI/18;
                var direction=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                var sparkAt=origin+direction*radius*(i%2==0?.78f:1.12f);
                var flare=Spawn(Mode.Billboard,star,sparkAt,Color.Lerp(tint,Color.white,(i%3)*.18f)*1.65f,
                    1.20f+.13f*(i%5),radius*.21f,radius*.055f);
                flare.vel=direction*.14f+Vector3.up*(.55f+.12f*(i%4));flare.spin=28;
            }
        }

        public void Guard(Vector3 at)
        {
            if(Spells.Drawn){Spells.Art.Blocked(at,Spells.Tile);return;}
            var foot=at-Vector3.up*.36f;
            Spells.Cast(1,10,foot,foot,1.0f,0,0,true);
        }

        public void CastCrown(Vector3 origin, Color tint, float radius)
        {
            if(Spells.Drawn){Spells.Art.Alarm(origin,radius,Spells.Tile);return;}
            // Foreshorten the expanding gold ring against the floor, then lift its six points.
            var rim=Spawn(Mode.Ground,ring,origin+Vector3.up*.05f,tint,.63f,radius*.7f,radius*2.6f);
            rim.fadeIn=.05f;
            for (int i=0; i<6; i++)
            {
                float a=i*Mathf.PI/3;
                var side=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var lance=Spawn(Mode.Streak,spark,origin+side*radius*.78f,
                    Color.Lerp(tint,Color.white,.32f),.49f+i%2*.12f,.18f*radius,.025f);
                lance.vel=side*.38f+Vector3.up*(1.65f+i%2*.45f);
                lance.stretch=3.4f; lance.gravity=2.4f;
            }
        }

        public void Defeat(Vector3 origin, int element, bool guardian)
        {
            if(Spells.Drawn){Spells.Art.Defeated(origin,guardian,Spells.Tile);return;}
            float size=guardian?1.8f:1f;
            Color gold=new Color(1,.78f,.37f);
            Spawn(Mode.Ground,ring,origin+Vector3.up*.06f,gold,.53f,.42f*size,1.93f*size);
            for(int i=0; i<(guardian?12:6); i++)
            {
                float a=i*2.4f;
                var petal=Spawn(Mode.Billboard,star,origin+Vector3.up*.3f,
                    i%3==0?gold:Second[Mathf.Clamp(element,0,4)],.45f+.06f*(i%4),.21f*size,.012f);
                petal.vel=new Vector3(Mathf.Cos(a)*1.35f,1.3f+.3f*(i%3),Mathf.Sin(a)*1.35f)*size;
                petal.gravity=2.6f; petal.spin=65;
            }
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            Spells.Tick(dt);
            var right = lens.transform.right; var up = lens.transform.up;
            var camRot = lens.transform.rotation;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i];
                p.age += dt;
                if (p.age >= p.life) { p.t.gameObject.SetActive(false); live.RemoveAt(i); idle.Add(p); continue; }
                float k = p.age / p.life;
                p.vel.y -= p.gravity * dt; p.vel *= Mathf.Max(0, 1 - p.drag * dt);
                p.t.position += p.vel * dt; p.rot += p.spin * dt;
                float size = Mathf.Lerp(p.size0, p.size1, 1 - (1 - k) * (1 - k));
                float alpha = Mathf.Clamp01(p.age / Mathf.Max(.001f, p.fadeIn)) * (1 - k * k);
                switch (p.mode)
                {
                    case Mode.Billboard: p.t.rotation = camRot * Quaternion.Euler(0, 0, p.rot); p.t.localScale = Vector3.one * size; break;
                    case Mode.Ground: p.t.rotation = Quaternion.Euler(90, p.rot, 0); p.t.localScale = Vector3.one * size; break;
                    default:
                        float ang = Mathf.Atan2(Vector3.Dot(p.vel, up), Vector3.Dot(p.vel, right)) * Mathf.Rad2Deg - 90;
                        p.t.rotation = camRot * Quaternion.Euler(0, 0, ang);
                        p.t.localScale = new Vector3(size, size * p.stretch, 1);
                        break;
                }
                var tint=p.color;
                tint.a=Mathf.Clamp01(tint.a)*alpha;
                block.Clear(); block.SetTexture(MainTex, p.tex); block.SetColor(Tint, tint);
                p.r.SetPropertyBlock(block);
            }
        }

        void OnDestroy()
        {
            Destroy(quad);
            Destroy(dot); Destroy(ring); Destroy(spark); Destroy(star);
            Spells?.Dispose();
        }
    }
}
