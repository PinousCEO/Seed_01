using UnityEngine;

namespace SevenBells
{
    [ExecuteAlways]
    public sealed class RegionalCourtFloor : MonoBehaviour
    {
        public GladeBattlefield court;
        public MeshRenderer shoulder;
        static readonly int Tile = Shader.PropertyToID("_Tile");
        static readonly int Apron = Shader.PropertyToID("_Apron");
        MaterialPropertyBlock properties;

        void OnEnable()
        {
            if (!Application.isPlaying && court && shoulder) Show(0);
        }

        public void Show(int region)
        {
            if (properties == null) properties = new MaterialPropertyBlock();
            properties.Clear();
            var coordinates = new Vector4(0, 0, region % 4, 4 - region / 4);
            for (int i = 0; i < court.groundCells.Length; i++)
            {
                coordinates.x = i % BellBattle.Columns;
                coordinates.y = i / BellBattle.Columns;
                properties.SetVector(Tile, coordinates);
                court.groundCells[i].SetPropertyBlock(properties);
            }
            properties.SetFloat(Apron, 1);
            shoulder.SetPropertyBlock(properties);
        }
    }
}
