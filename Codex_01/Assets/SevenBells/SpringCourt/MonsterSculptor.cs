using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SevenBells
{
    // 몬스터 3D 모델을 코드로 조형합니다. 모든 모델은 -z(카메라 쪽)를 바라보고 발바닥이 y=0입니다.
    // 색은 버텍스 컬러, 재질은 전장과 같은 툰 셰이더를 씁니다.
    public static partial class MonsterSculptor
    {
        sealed class B
        {
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            public readonly List<Color> c = new List<Color>();
            public readonly List<RangeInt> eyes=new();
            public readonly List<int> t = new List<int>();
        }
        static Color H(int hex) => new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, 0);

        public static Mesh Build(int species) => Build(species,out _);

        internal static Mesh Build(int species,out Matrix4x4 fromStudio)
        {
            fromStudio=Matrix4x4.identity;
            var b = new B();
            switch (species)
            {
                case 0: Snail(b); break;
                case 1: BellFish(b); break;
                case 2: LotusJelly(b); break;
                case 3: MillCrayfish(b); break;
                case 4: DrumCatfish(b); break;
                default:
                    if (!Creature.Build(b, species, out fromStudio)) return null;
                    break;
            }
            return Finish(b,RaidCodex.Species[species],fromStudio.MultiplyVector(Vector3.up).normalized);
        }
        static Mesh Finish(B b,string name,Vector3 vertical=default)
        {
            var m = new Mesh { name = name, indexFormat = b.v.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(b.v); m.SetNormals(b.n); m.SetColors(b.c); m.SetTriangles(b.t, 0);
            if(b.eyes.Count>0){
                if(vertical.sqrMagnitude<.1f)vertical=Vector3.up;
                var blink=new Vector3[b.v.Count];
                foreach(var eye in b.eyes){
                    float lower=float.MaxValue,upper=float.MinValue;
                    for(int i=eye.start;i<eye.end;i++){
                        float y=Vector3.Dot(b.v[i],vertical);
                        lower=Mathf.Min(lower,y);upper=Mathf.Max(upper,y);
                    }
                    float centre=(lower+upper)*.5f;
                    for(int i=eye.start;i<eye.end;i++)
                        blink[i]=vertical*((centre-Vector3.Dot(b.v[i],vertical))*.92f);
                }
                m.AddBlendShapeFrame("Blink",100,blink,null,null);
            }
            m.RecalculateBounds();
            return m;
        }

        // ---------- 꿀떡달팽이: 꿀색 몸, 정면을 향한 호박색 소용돌이 껍데기, 더듬이 눈 ----------
        static void Snail(B b)
        {
            Color honey = H(0xf4c451), honeyDeep = H(0xd9932c);
            Ellipsoid(b, new Vector3(0, .1f, -.02f), new Vector3(.2f, .11f, .42f), honey, honeyDeep);
            Ellipsoid(b, new Vector3(0, .24f, -.33f), new Vector3(.155f, .17f, .15f), honey, honeyDeep);
            foreach (float s in new[] { -1f, 1f })
            {
                Tube(b, new[] { new Vector3(s * .06f, .34f, -.35f), new Vector3(s * .09f, .45f, -.39f), new Vector3(s * .115f, .53f, -.4f) }, new[] { .032f, .027f, .024f }, honey);
                Eye(b, new Vector3(s * .12f, .56f, -.41f), .072f, new Vector3(s * .15f, -.2f, -1));
                Ellipsoid(b, new Vector3(s * .1f, .22f, -.455f), new Vector3(.035f, .02f, .012f), H(0xf59a8a), H(0xf59a8a));
            }
            Ellipsoid(b, new Vector3(0, .2f, -.475f), new Vector3(.045f, .014f, .015f), H(0x5a2a12), H(0x5a2a12));
            // 껍데기: 바깥에서 안으로 감기는 관
            var pts = new List<Vector3>(); var radii = new List<float>(); var cols = new List<Color>();
            var center = new Vector3(0, .42f, .14f);
            for (float a = 0; a < 13.5f; a += .22f)
            {
                float k = Mathf.Exp(-.16f * a);
                pts.Add(center + Quaternion.Euler(40, 0, 0) * new Vector3(Mathf.Sin(a) * .25f * k, -Mathf.Cos(a) * .25f * k, -a * .008f));
                radii.Add(.17f * k + .014f);
                cols.Add(Color.Lerp(H(0xd9792a), H(0xf7cb6a), .5f + .5f * Mathf.Sin(a * 2.2f)));
            }
            Tube(b, pts.ToArray(), radii.ToArray(), cols.ToArray());
            // 꿀 방울
            Ellipsoid(b, center + new Vector3(-.1f, .26f, -.12f), new Vector3(.05f, .035f, .05f), H(0xffe08a), H(0xf4b23a));
            Ellipsoid(b, center + new Vector3(.15f, .2f, -.1f), new Vector3(.035f, .05f, .035f), H(0xffe08a), H(0xf4b23a));
        }

        // ---------- 방울날치: 푸른 날치, 큰 가슴지느러미 날개, 턱 밑 금방울 ----------
        static void BellFish(B b)
        {
            Color blue = H(0x3f8fd6), belly = H(0xeaf6ff), fin = H(0x9fe6ff);
            Ellipsoid(b, new Vector3(0, .36f, 0), new Vector3(.17f, .19f, .36f), blue, belly);
            foreach (float s in new[] { -1f, 1f })
            {
                Eye(b, new Vector3(s * .115f, .43f, -.24f), .075f, new Vector3(s * .45f, 0, -1));
                Ellipsoid(b, new Vector3(s * .31f, .44f, -.02f), new Vector3(.27f, .025f, .14f), fin, H(0x5fb8e6), Quaternion.Euler(0, s * -12, s * 24));
                Ellipsoid(b, new Vector3(0, .36f + s * .1f, .42f), new Vector3(.025f, .13f, .07f), blue, fin, Quaternion.Euler(s * -38, 0, 0));
            }
            Ellipsoid(b, new Vector3(0, .55f, .06f), new Vector3(.022f, .08f, .13f), H(0x2c6fb0), blue);
            Ellipsoid(b, new Vector3(0, .32f, -.355f), new Vector3(.05f, .016f, .02f), H(0x1d3557), H(0x1d3557));
            // 금방울
            Ellipsoid(b, new Vector3(0, .11f, -.16f), new Vector3(.075f, .085f, .075f), H(0xffd65a), H(0xd9a520));
            Ellipsoid(b, new Vector3(0, .055f, -.16f), new Vector3(.085f, .022f, .085f), H(0xe8b52e), H(0xb8861a));
            Ellipsoid(b, new Vector3(0, .035f, -.16f), new Vector3(.025f, .025f, .025f), H(0x5a3a10), H(0x5a3a10));
            Tube(b, new[] { new Vector3(0, .19f, -.16f), new Vector3(0, .24f, -.14f) }, new[] { .015f, .015f }, H(0xd9a520));
        }

        // ---------- 연꽃씨 해파리: 연분홍 갓, 꼭대기 연밥, 꽃잎 테, 늘어진 촉수 ----------
        static void LotusJelly(B b)
        {
            Color pink = H(0xf8b4d0), pale = H(0xfde6f0);
            Ellipsoid(b, new Vector3(0, .44f, 0), new Vector3(.27f, .21f, .27f), pink, pale, Quaternion.identity, .35f);
            Cylinder(b, new Vector3(0, .63f, 0), Vector3.up, .115f, .07f, H(0xa9c556), H(0xcfe07c));
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2 / 6 + .3f;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                if (i < 5) Ellipsoid(b, new Vector3(0, .672f, 0) + d * (i == 0 ? 0 : .06f) * (i == 0 ? 0 : 1), new Vector3(.02f, .012f, .02f), H(0x5f7a2a), H(0x5f7a2a));
                Ellipsoid(b, new Vector3(0, .36f, 0) + d * .25f, new Vector3(.11f, .03f, .07f), H(0xffd1e3), H(0xf08cb8), Quaternion.LookRotation(Vector3.Cross(d, Vector3.up)) * Quaternion.Euler(0, 0, 0) * Quaternion.Euler(-20, 0, 0));
                // 촉수
                var root = new Vector3(0, .32f, 0) + d * .14f;
                var tent = new Vector3[6];
                for (int k = 0; k < 6; k++)
                {
                    float t = k / 5f;
                    tent[k] = root + d * (.04f * t) + new Vector3(Mathf.Sin(t * 5 + i) * .035f, -.3f * t, Mathf.Cos(t * 5 + i) * .035f);
                }
                Tube(b, tent, new[] { .03f, .027f, .023f, .019f, .015f, .011f }, H(0xf7a8c8));
            }
            foreach (float s in new[] { -1f, 1f })
            {
                Eye(b, new Vector3(s * .09f, .44f, -.235f), .06f, new Vector3(s * .25f, 0, -1));
                Ellipsoid(b, new Vector3(s * .16f, .4f, -.2f), new Vector3(.035f, .02f, .012f), H(0xff8fb1), H(0xff8fb1), Quaternion.Euler(0, s * -35, 0));
            }
            Ellipsoid(b, new Vector3(0, .37f, -.258f), new Vector3(.03f, .012f, .01f), H(0x7a2a4a), H(0x7a2a4a));
        }

        // ---------- 맷돌가재: 붉은 가재, 큰 집게, 등에 진 맷돌 ----------
        static void MillCrayfish(B b)
        {
            Color shell = H(0xd9542b), under = H(0xf3a06b), dark = H(0xb23f1f);
            Ellipsoid(b, new Vector3(0, .2f, -.04f), new Vector3(.2f, .15f, .26f), shell, under);
            for (int k = 0; k < 4; k++)
                Ellipsoid(b, new Vector3(0, .17f - .015f * k, .24f + .11f * k), new Vector3(.17f - .025f * k, .1f - .012f * k, .085f), shell, under);
            for (int k = -1; k <= 1; k++)
                Ellipsoid(b, new Vector3(k * .08f, .1f, .7f), new Vector3(.055f, .02f, .09f), dark, shell, Quaternion.Euler(0, k * 30, 0));
            foreach (float s in new[] { -1f, 1f })
            {
                Tube(b, new[] { new Vector3(s * .15f, .2f, -.18f), new Vector3(s * .27f, .22f, -.3f), new Vector3(s * .3f, .24f, -.38f) }, new[] { .05f, .045f, .045f }, dark);
                Ellipsoid(b, new Vector3(s * .33f, .25f, -.5f), new Vector3(.13f, .09f, .16f), shell, under);
                Ellipsoid(b, new Vector3(s * .29f, .31f, -.66f), new Vector3(.055f, .04f, .1f), dark, shell, Quaternion.Euler(-18, s * 8, 0));
                Ellipsoid(b, new Vector3(s * .37f, .22f, -.66f), new Vector3(.05f, .035f, .09f), dark, shell, Quaternion.Euler(10, s * -8, 0));
                for (int k = 0; k < 3; k++)
                {
                    float z = -.08f + k * .12f;
                    Tube(b, new[] { new Vector3(s * .16f, .14f, z), new Vector3(s * .28f, .12f, z + .02f), new Vector3(s * .33f, 0, z + .05f) }, new[] { .025f, .02f, .015f }, dark);
                }
                Tube(b, new[] { new Vector3(s * .06f, .3f, -.22f), new Vector3(s * .085f, .4f, -.26f) }, new[] { .025f, .022f }, dark);
                Eye(b, new Vector3(s * .09f, .44f, -.27f), .06f, new Vector3(s * .2f, -.1f, -1));
                Tube(b, new[] { new Vector3(s * .04f, .28f, -.3f), new Vector3(s * .15f, .45f, -.5f), new Vector3(s * .3f, .62f, -.52f), new Vector3(s * .42f, .7f, -.4f) }, new[] { .014f, .012f, .01f, .008f }, dark);
            }
            // 등의 맷돌
            Cylinder(b, new Vector3(0, .41f, .06f), Vector3.up, .21f, .1f, H(0x9c978d), H(0xbab5aa));
            Cylinder(b, new Vector3(0, .462f, .06f), Vector3.up, .045f, .012f, H(0x4a4640), H(0x4a4640));
            Tube(b, new[] { new Vector3(.14f, .46f, .06f), new Vector3(.14f, .6f, .06f) }, new[] { .022f, .02f }, H(0x7a5232));
        }

        // ---------- 북울음메기: 넓적한 메기, 긴 수염, 등에 붉은 북 ----------
        static void DrumCatfish(B b)
        {
            Color olive = H(0x5e8a8c), belly = H(0xf0e6c8);
            Ellipsoid(b, new Vector3(0, .24f, .04f), new Vector3(.27f, .22f, .42f), olive, belly);
            Ellipsoid(b, new Vector3(0, .24f, -.29f), new Vector3(.29f, .19f, .2f), olive, belly);
            Ellipsoid(b, new Vector3(0, .26f, .5f), new Vector3(.03f, .17f, .13f), olive, H(0x8c8660));
            Ellipsoid(b, new Vector3(0, .17f, -.465f), new Vector3(.18f, .035f, .04f), H(0x3a2418), H(0x3a2418));
            foreach (float s in new[] { -1f, 1f })
            {
                Eye(b, new Vector3(s * .19f, .34f, -.38f), .062f, new Vector3(s * .3f, 0, -1));
                Tube(b, new[] { new Vector3(s * .15f, .2f, -.46f), new Vector3(s * .32f, .19f, -.6f), new Vector3(s * .48f, .1f, -.6f), new Vector3(s * .55f, .02f, -.5f) }, new[] { .022f, .018f, .013f, .008f }, H(0x4a4430));
                Tube(b, new[] { new Vector3(s * .08f, .14f, -.45f), new Vector3(s * .14f, .06f, -.56f), new Vector3(s * .18f, .01f, -.6f) }, new[] { .015f, .011f, .007f }, H(0x4a4430));
                Ellipsoid(b, new Vector3(s * .29f, .14f, -.05f), new Vector3(.12f, .025f, .08f), olive, H(0x8c8660), Quaternion.Euler(0, s * -20, s * -25));
            }
            // 붉은 북 (윗면이 카메라를 살짝 향하도록 기울임)
            var axis = Vector3.right;
            var drum = new Vector3(0, .58f, .1f);
            Cylinder(b, drum, axis, .16f, .3f, H(0xd63c2f), H(0xf3e5c0));
            Cylinder(b, drum + axis * .14f, axis, .17f, .03f, H(0xe0b040), H(0xe0b040));
            Cylinder(b, drum - axis * .14f, axis, .17f, .03f, H(0xe0b040), H(0xe0b040));
        }

        // ---------- 도형 ----------
        static List<Vector3> icoV; static List<int> icoF;
        static void Ico()
        {
            if (icoV != null) return;
            float t = (1 + Mathf.Sqrt(5)) / 2;
            var v = new List<Vector3> { new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0), new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t), new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1) };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            var f = new List<int> { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            for (int d = 0; d < 3; d++)
            {
                var mid = new Dictionary<long, int>();
                int Mid(int a, int c)
                {
                    long key = a < c ? ((long)a << 32) | (uint)c : ((long)c << 32) | (uint)a;
                    if (mid.TryGetValue(key, out int i)) return i;
                    v.Add(((v[a] + v[c]) * .5f).normalized); mid[key] = v.Count - 1; return v.Count - 1;
                }
                var nf = new List<int>();
                for (int i = 0; i < f.Count; i += 3)
                {
                    int a = f[i], c = f[i + 1], e = f[i + 2], ac = Mid(a, c), ce = Mid(c, e), ea = Mid(e, a);
                    nf.AddRange(new[] { a, ac, ea, c, ce, ac, e, ea, ce, ac, ce, ea });
                }
                f = nf;
                if (d == 1)
                {
                    regionalDirections = new List<Vector3>(v);
                    regionalFaces = f;
                }
            }
            icoV = v; icoF = f;
        }
        static void Ellipsoid(B b, Vector3 c, Vector3 r, Color top, Color bottom) => Ellipsoid(b, c, r, top, bottom, Quaternion.identity);
        // squashBottom < 1 이면 아랫면을 납작하게 (해파리 갓)
        static void Ellipsoid(B b, Vector3 c, Vector3 r, Color top, Color bottom, Quaternion rot, float squashBottom = 1)
        {
            Ico();
            int s = b.v.Count;
            foreach (var u in icoV)
            {
                var q = u; if (q.y < 0) q.y *= squashBottom;
                b.v.Add(c + rot * Vector3.Scale(q, r));
                b.n.Add((rot * new Vector3(u.x / r.x, u.y / (r.y * (u.y < 0 ? squashBottom : 1)), u.z / r.z)).normalized);
                b.c.Add(Color.Lerp(bottom, top, Mathf.SmoothStep(0, 1, u.y * .9f + .55f)));
            }
            foreach (int f in icoF) b.t.Add(s + f);
        }
        // 눈: 흰자, 검은 눈동자, 반짝이는 하이라이트
        static void Eye(B b, Vector3 at, float size, Vector3 look)
        {
            int eye=b.v.Count;
            look.Normalize();
            var rot = Quaternion.LookRotation(look);
            Ellipsoid(b, at, Vector3.one * size, H(0xffffff), H(0xe6ecf2));
            Ellipsoid(b, at + look * size * .6f, new Vector3(size * .64f, size * .70f, size * .50f), H(0x1b1420), H(0x1b1420), rot);
            Ellipsoid(b, at + look * size * .98f + rot * new Vector3(-.22f, .28f, 0) * size, Vector3.one * size * .17f, H(0xffffff), H(0xffffff));
            b.eyes.Add(new RangeInt(eye,b.v.Count-eye));
        }
        static void Tube(B b, Vector3[] p, float[] r, Color col)
        {
            var cols = new Color[p.Length]; for (int i = 0; i < cols.Length; i++) cols[i] = col;
            Tube(b, p, r, cols);
        }
        static void Tube(B b, Vector3[] p, float[] r, Color[] col, Vector3? referenceUp = null)
        {
            const int sides = 10;
            int start = b.v.Count;
            for (int i = 0; i < p.Length; i++)
            {
                var tan = (p[Mathf.Min(i + 1, p.Length - 1)] - p[Mathf.Max(i - 1, 0)]).normalized;
                var refUp = referenceUp ?? (Mathf.Abs(Vector3.Dot(tan, Vector3.up)) > .9f ? Vector3.right : Vector3.up);
                var side = Vector3.Cross(tan, refUp).normalized; var up = Vector3.Cross(side, tan);
                for (int k = 0; k <= sides; k++)
                {
                    float a = k * Mathf.PI * 2 / sides;
                    var d = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                    b.v.Add(p[i] + d * r[i]); b.n.Add(d); b.c.Add(col[i]);
                }
            }
            for (int i = 0; i + 1 < p.Length; i++)
            for (int k = 0; k < sides; k++)
            {
                int a = start + i * (sides + 1) + k, c = a + 1, d = a + sides + 1, e = d + 1;
                b.t.Add(a); b.t.Add(d); b.t.Add(c); b.t.Add(c); b.t.Add(d); b.t.Add(e);
            }
            Ellipsoid(b, p[0], Vector3.one * r[0], col[0], col[0]);
            Ellipsoid(b, p[p.Length - 1], Vector3.one * r[r.Length - 1], col[col.Length - 1], col[col.Length - 1]);
        }
        static void Cylinder(B b, Vector3 c, Vector3 axis, float radius, float height, Color side, Color cap)
        {
            const int sides = 24;
            axis.Normalize();
            var refUp = Mathf.Abs(Vector3.Dot(axis, Vector3.forward)) > .9f ? Vector3.right : Vector3.forward;
            var u = Vector3.Cross(axis, refUp).normalized; var w = Vector3.Cross(u, axis);
            var top = c + axis * height * .5f; var bot = c - axis * height * .5f;
            int s = b.v.Count;
            for (int k = 0; k <= sides; k++)
            {
                float a = k * Mathf.PI * 2 / sides; var d = u * Mathf.Cos(a) + w * Mathf.Sin(a);
                b.v.Add(bot + d * radius); b.n.Add(d); b.c.Add(side * .9f);
                b.v.Add(top + d * radius); b.n.Add(d); b.c.Add(side);
            }
            for (int k = 0; k < sides; k++) { int a = s + k * 2; b.t.Add(a); b.t.Add(a + 1); b.t.Add(a + 2); b.t.Add(a + 2); b.t.Add(a + 1); b.t.Add(a + 3); }
            foreach (var (center, n) in new[] { (top, axis), (bot, -axis) })
            {
                int cs = b.v.Count;
                b.v.Add(center); b.n.Add(n); b.c.Add(cap);
                for (int k = 0; k <= sides; k++)
                {
                    float a = k * Mathf.PI * 2 / sides; var d = u * Mathf.Cos(a) + w * Mathf.Sin(a);
                    b.v.Add(center + d * radius); b.n.Add(n); b.c.Add(cap);
                }
                bool up = n == axis;
                for (int k = 0; k < sides; k++) { b.t.Add(cs); if (up) { b.t.Add(cs + 2 + k); b.t.Add(cs + 1 + k); } else { b.t.Add(cs + 1 + k); b.t.Add(cs + 2 + k); } }
            }
        }
    }
}
