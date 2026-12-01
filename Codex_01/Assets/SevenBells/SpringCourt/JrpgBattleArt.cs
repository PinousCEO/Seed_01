using System;
using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // Each party member has a complete chapter presentation, including the field and rune set.
    public sealed class JrpgBattleArt : MonoBehaviour
    {
        [Serializable]
        public class Chapter
        {
            public string title;
            public Material scenery;
            public Material[] foes;
            public Sprite socket;
            public Sprite[] runes;
        }

        [Serializable]
        public class MonsterArt
        {
            public string name;
            public Material material;
        }

        [Serializable]
        public class MonsterRoster
        {
            public string title;
            public MonsterArt[] roles;
        }

        public Chapter[] chapters;
        public MonsterRoster[] monsterRosters;
        public GladeBattlefield court;
        public Image tray;
        public Material[] paving;
        Chapter chapter;
        int rosterIndex;
        public int RosterIndex => rosterIndex;

        public MonsterRoster CurrentRoster =>
            monsterRosters != null && monsterRosters.Length > 0 ? monsterRosters[rosterIndex] : null;

        public void SetRoster(int index) { rosterIndex = Mathf.Clamp(index, 0, monsterRosters.Length-1); }

        public void Select(int index)
        {
            chapter = chapters[index%chapters.Length];
            var game = court.game;
            court.garden.GetComponent<MeshRenderer>().sharedMaterial = chapter.scenery;
            game.runeArt = chapter.runes;
            foreach (var tile in game.tiles) tile.sprite = chapter.socket;
            for (int i = 0; i < court.groundCells.Length; i++)
            {
                int row = i / BellBattle.Columns;
                int col = i % BellBattle.Columns;
                court.groundCells[i].sharedMaterial = paving[(col + row) % 2];
            }
        }

        public void DressEnemy(Transform root, int kind,int region=-1)
        {
            bool elite = kind == 3 || kind == 4;
            // Earlier chapters share their vanguard and caster art with the two elites.
            var roster=region>=0?monsterRosters[region]:CurrentRoster;
            var material = roster != null ? roster.roles[kind].material :
                kind < chapter.foes.Length ? chapter.foes[kind] : null;
            if (!material) material = chapter.foes[kind == 3 ? 0 : 2];
            SetFigure(root, material, elite ? 1.12f : .93f, elite ? 1.16f : 1.02f, -.20f);
        }

        void SetFigure(Transform root, Material material, float height, float maxWidth, float foot)
        {
            var renderer = root.GetChild(0).GetComponentInChildren<MeshRenderer>(true);
            renderer.sharedMaterial = material;
            float ratio = (float)material.mainTexture.width / material.mainTexture.height;
            float width = Mathf.Min(maxWidth, height * ratio);
            height = width / ratio;
            var figure = renderer.transform;
            figure.localScale = new Vector3(width, height, 1f);
            figure.localPosition = court.lens.transform.up * (foot + height * .5f);
        }
    }
}
