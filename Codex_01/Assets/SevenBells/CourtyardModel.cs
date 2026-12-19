using UnityEngine;

namespace SevenBells
{
    [PreferBinarySerialization]
    public sealed class CourtyardModel : ScriptableObject
    {
        public Mesh[] scenery;
        public Mesh wheel, river, headwater, cascade;
        public Vector3 axle;
        public float channelYaw;
    }
}
