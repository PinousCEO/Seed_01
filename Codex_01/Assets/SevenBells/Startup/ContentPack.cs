using System;
using System.Collections.Generic;
using UnityEngine;

namespace SevenBells
{
    // Each pack and all its objects live in the same bundle. One handle keeps the entire
    // pack alive. Individual addresses still allow inspection and independent loads.
    public sealed class ContentPack : ScriptableObject
    {
        public string[] paths;
        public UnityEngine.Object[] objects;

        internal void Register(Dictionary<string,UnityEngine.Object> cache)
        {
            if(paths==null || objects==null || paths.Length!=objects.Length || paths.Length==0)
                throw new InvalidOperationException("Invalid content pack "+name);
            for(int i=0;i<paths.Length;i++)
            {
                if(!objects[i])throw new InvalidOperationException("Empty object "+paths[i]);
                cache.Add(paths[i],objects[i]);
                // Multi-sprite importers also have callers that sample the unsliced sheet,
                // e.g. guardian portraits and workshop enemies in the damage report.
                int sub=paths[i].IndexOf('[');
                if(sub>0 && objects[i] is Sprite sprite)
                    cache.TryAdd(paths[i].Substring(0,sub),sprite.texture);
            }
        }
    }
}
