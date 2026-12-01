using UnityEngine;

namespace SevenBells
{
    // Only a featured actor needs the articulated mesh. The bind pose is immutable and
    // Unity skins it on the render path, including portrait, depth and shadow passes.
    public sealed partial class GuardianRig : MonoBehaviour
    {
        Transform[] joints;
        Limb[] limbs;
        Mesh skin;
        float age, gait, stride, hitAge = 10, actionAge = 10, fall;
        bool special;
        float tempo;
        internal void Bind(SkinnedMeshRenderer renderer, Mesh source, int species, Matrix4x4 fromStudio, bool vaultBoss=false)
        {
            limbs = vaultBoss ? vaultStag : Parts(species);
            tempo = 1.5f + (species / 5 % 6) * .14f;
            Vector3[] vertices = source.vertices;
            bool final = species % 5 == 3;
            var toStudio = fromStudio.inverse;
            var coords = new Vector3[vertices.Length];
            var bounds = source.bounds;
            for (int i = 0; i < vertices.Length; i++)
            {
                if (final) coords[i] = toStudio.MultiplyPoint3x4(vertices[i]);
                else coords[i] = new Vector3(Mathf.InverseLerp(bounds.min.x,bounds.max.x,vertices[i].x)-.5f,0,
                    Mathf.InverseLerp(bounds.max.z,bounds.min.z,vertices[i].z));
            }
            joints = new Transform[limbs.Length + 1];
            var poses = new Matrix4x4[joints.Length];
            joints[0] = transform;
            poses[0] = Matrix4x4.identity;
            for (int j = 0; j < limbs.Length; j++)
            {
                var limb = limbs[j];
                Vector3 sum = Vector3.zero, closest = Vector3.zero;
                float weight = 0, nearest = float.MaxValue;
                for (int i = 0; !final && i < vertices.Length; i++)
                {
                    float d = (coords[i] - limb.pivot).sqrMagnitude;
                    if (d < nearest) { nearest = d; closest = vertices[i]; }
                    float influence = Mathf.Clamp01(1 - d / .0036f);
                    sum += vertices[i] * influence; weight += influence;
                }
                var bone = new GameObject(limb.type.ToString() + (j+1)).transform;
                bone.SetParent(transform,false);
                bone.localPosition = final ? fromStudio.MultiplyPoint3x4(limb.pivot) : weight > 0 ? sum / weight : closest;
                joints[j+1] = bone;
                poses[j+1] = Matrix4x4.Translate(-bone.localPosition);
            }
            var weights = new BoneWeight[vertices.Length];
            var scores = new float[joints.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                float strongest = 0;
                for (int j = 0; j < limbs.Length; j++)
                {
                    var limb = limbs[j];
                    Vector3 ray = limb.tip - limb.pivot;
                    float along = Mathf.Clamp01(Vector3.Dot(coords[i]-limb.pivot,ray)/ray.sqrMagnitude);
                    float distance = (coords[i]-limb.pivot-along*ray).magnitude;
                    float w = Mathf.SmoothStep(0,1,(1-distance/limb.radius)*1.8f)
                        * Mathf.SmoothStep(0,1,(along+.05f)*1.65f);
                    scores[j+1] = w;
                    strongest = Mathf.Max(strongest,w);
                }
                scores[0] = 1 - strongest;
                int a = Take(scores,out float wa), b = Take(scores,out float wb), c = Take(scores,out float wc), d = Take(scores,out float wd);
                float total = wa+wb+wc+wd;
                weights[i] = new BoneWeight { boneIndex0=a, boneIndex1=b, boneIndex2=c, boneIndex3=d,
                    weight0=wa/total, weight1=wb/total, weight2=wc/total, weight3=wd/total };
            }
            skin = Instantiate(source);
            skin.name = source.name + " (articulated)";
            skin.bindposes = poses;
            skin.boneWeights = weights;
            renderer.bones = joints;
            renderer.rootBone = transform;
            renderer.sharedMesh = skin;
            renderer.quality = SkinQuality.Bone4;
            bounds.Expand(bounds.size*.48f);
            renderer.localBounds = bounds;
        }
        static int Take(float[] scores, out float weight)
        {
            int best = 0;
            for (int i = 1; i < scores.Length; i++) if (scores[i]>scores[best]) best=i;
            weight = scores[best]; scores[best]=0; return best;
        }
        internal void Step(float travel) { stride = Mathf.Sin(Mathf.PI * travel); gait = travel * Mathf.PI * 2; }
        internal void Cast(bool technique) { special = technique; actionAge = 0; }
        internal void Hit() { hitAge = 0; }
        internal void Fold(float progress) { fall = progress; }
        internal void EndEntrance() { actionAge = 10; }
        void LateUpdate()
        {
            if (joints == null || Time.deltaTime <= 0) return;
            float dt=Time.deltaTime;
            age+=dt; actionAge+=dt; hitAge+=dt;
            float t=actionAge/(special?1.00f:.54f);
            // Anticipation, release, and a longer recovery read as three separate silhouettes.
            float brace=Mathf.SmoothStep(0,1,t/.27f)*(1-Mathf.SmoothStep(0,1,(t-.27f)/.15f));
            float release=Mathf.SmoothStep(0,1,(t-.26f)/.16f)*(1-Mathf.SmoothStep(0,1,(t-.52f)/.48f));
            float recoil=Mathf.Sin(Mathf.Clamp01(hitAge/.27f)*Mathf.PI);
            float collapse=Mathf.SmoothStep(0,1,fall/.78f);
            for (int j=0;j<limbs.Length;j++)
            {
                var limb=limbs[j];
                float side=limb.side, breath=Mathf.Sin(age*tempo+j*.42f);
                float walk=stride*Mathf.Sin(gait+(limb.pivot.x<0?-1:1)*1.42f+j*.65f);
                float attack=(release-brace*.62f)*(special?1f:.79f);
                Vector3 turn;
                switch(limb.type)
                {
                    case Joint.Wing:
                        turn=new Vector3(4*breath-9*attack,side*(7*walk-13*attack),side*(8*breath+12*stride+34*attack-31*collapse));break;
                    case Joint.Foot:
                        turn=new Vector3(3*breath+24*walk-24*attack+16*recoil+30*collapse,side*(5*walk+5*attack),side*(4*walk+9*brace));break;
                    case Joint.Pincer:
                        turn=new Vector3(4*breath+10*walk-18*brace+24*release,side*(6*breath+29*brace-24*release-14*collapse),side*(6*walk+15*release));break;
                    case Joint.Tail:
                        turn=new Vector3(5*breath+14*brace-18*release+14*collapse,side*(10*breath+16*walk+26*attack),9*recoil);break;
                    case Joint.Tendril:
                        turn=new Vector3(7*breath-20*attack,side*(11*breath+18*walk),side*(8*breath+26*attack-24*collapse));break;
                    case Joint.Mantle:
                        turn=new Vector3(3*breath-14*brace+12*release+15*collapse,6*breath+11*attack,side*(4*walk+12*attack));break;
                    default:
                        turn=new Vector3(3*breath+4*stride-18*brace+18*release-14*recoil+28*collapse,
                            4*breath+5*walk+10*attack,side*(3*walk+6*recoil));break;
                }
                joints[j+1].localRotation=Quaternion.Euler(turn);
            }
        }
        void OnDestroy() { if (skin) Destroy(skin); }
    }
}
