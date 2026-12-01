using System.Collections.Generic;
using UnityEngine;

namespace SevenBells
{
    [DisallowMultipleComponent]
    internal sealed class ImpactPool : MonoBehaviour
    {
        readonly Stack<MangaImpact> spare = new Stack<MangaImpact>();
        internal MangaImpact Take()
        {
            if (spare.Count > 0) return spare.Pop();
            var rect = UiKit.Rect("ImpactBrush", transform);
            var effect = rect.gameObject.AddComponent<MangaImpact>();
            effect.raycastTarget = false;
            return effect;
        }

        internal void Return(MangaImpact effect)
        {
            effect.gameObject.SetActive(false);
            spare.Push(effect);
        }
    }
}
