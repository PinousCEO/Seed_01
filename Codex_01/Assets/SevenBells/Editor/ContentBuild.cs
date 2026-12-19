using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SevenBells.Editor
{
    // Only assets inside Content/Library and our generated indexes are managed here.
    // A logical key never includes a file extension or depends on a platform path.
    public static class ContentBuild
    {
        const string Packs="Assets/SevenBells/Content/Packs";
        const string Prefix="SevenBells ";
        const string ScopePrefix="sevenbells-";
        static string Address(string path)=>Path.ChangeExtension(path.Substring(GameContent.Library.Length),null);
        static string Category(string key)
        {
            if(key.StartsWith(GameContent.Gear))return "Weapons";
            if(key.StartsWith(GameContent.Regions) && (key.EndsWith("-court") || key.EndsWith("-bed")))return "Terrain";
            if(key.StartsWith("Audio/SFX/"))return key.Split('/')[2] switch {
                "Guild" or "Interface"=>"MenuAudio", "Spells"=>"SpellAudio",
                "Augments"=>"AugmentAudio", _=>"BattleAudio"
            };
            if(key.StartsWith("TabTransitions/"))return "Transitions";
            if(key.StartsWith("Expedition/"))return "Battlefield";
            if(!key.StartsWith("Watermill/"))return "Guild";
            return key.Split('/')[1] switch {
                "GuildItems"=>"Inventory",
                "AugmentIcons" or "GuardianPortraits"=>"Guide",
                "Regions" or "Dungeons" or "Workshops" or "reliefs" or "VaultGuard0" or "VaultGuard1"
                    or "VaultGuard2" or "VaultGuard3" or "VaultGuard4"=>"Battlefield",
                "GearUI"=>"Cast",
                "Summons" when key is not ("Watermill/Summons/Smithy" or "Watermill/Summons/Bench" or "Watermill/Summons/Nest")=>"Cast",
                "Atelier" when key!="Watermill/Atelier/SparkPanel"=>"Cast",
                _=>"Guild"
            };
        }

        static string[] Sources()
        {
            var files=Directory.GetFiles(GameContent.Library,"*",SearchOption.AllDirectories)
                .Where(f=>!f.EndsWith(".meta") && !Path.GetFileName(f).StartsWith("."))
                .Select(f=>f.Replace('\\','/')).OrderBy(f=>f,StringComparer.Ordinal).ToArray();
            var keys=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(var file in files)
            {
                var key=Address(file);
                if(!keys.Add(key) || key.IndexOfAny(new[]{'[',']'})>=0)throw new InvalidOperationException("Ambiguous content key "+key);
                if(!AssetDatabase.LoadMainAssetAtPath(file))throw new InvalidOperationException("Unimported "+file);
            }
            if(files.Length==0)throw new InvalidOperationException("Empty "+GameContent.Library);
            return files;
        }

        // Sprite importers can expose an entire inventory sheet. Preserve each named
        // subasset rather than copying pixels or relying on the importer order.
        static IEnumerable<(string key,Object value)> Contents(IEnumerable<string> files)
        {
            foreach(string file in files)
            {
                var key=Address(file);
                var obj=AssetDatabase.LoadMainAssetAtPath(file);
                if(obj is Texture2D && AssetImporter.GetAtPath(file) is TextureImporter ti && ti.textureType==TextureImporterType.Sprite)
                {
                    var sprites=AssetDatabase.LoadAllAssetsAtPath(file).OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).ToArray();
                    if(sprites.Length==0)throw new InvalidOperationException("No sprites in "+file);
                    foreach(var s in sprites)yield return (ti.spriteImportMode==SpriteImportMode.Multiple?key+"["+s.name+"]":key,s);
                }
                else if(obj is Texture2D or AudioClip or TextAsset)yield return (key,obj);
                else throw new InvalidOperationException("Unsupported content "+file);
            }
        }

        static void Index(string category,IEnumerable<string> files,bool write)
        {
            string path=Packs+"/"+category+".asset";
            var pack=AssetDatabase.LoadAssetAtPath<ContentPack>(path);
            var rows=Contents(files).ToArray();
            var paths=rows.Select(row=>row.key).ToArray();
            var objects=rows.Select(row=>row.value).ToArray();
            if(paths.Distinct().Count()!=paths.Length)throw new InvalidOperationException("Duplicate key in "+category);
            if(category=="Inventory")
            {
                var icons=paths.ToHashSet();
                for(int i=0;i<EquipmentCodex.Count;i++)
                    if(!icons.Contains($"Watermill/GuildItems/items_{i/20:D2}[item_{i:D3}]"))
                        throw new InvalidOperationException("Missing inventory sprite "+i);
            }
            if(pack && pack.paths.SequenceEqual(paths) && pack.objects.SequenceEqual(objects))return;
            if(!write)throw new InvalidOperationException("Out of date content index "+path);
            if(!pack){pack=ScriptableObject.CreateInstance<ContentPack>();AssetDatabase.CreateAsset(pack,path);}
            pack.paths=paths;pack.objects=objects;
            EditorUtility.SetDirty(pack);
        }

        internal static void Sync(AddressableAssetSettings settings,bool write)
        {
            if(write && !AssetDatabase.IsValidFolder(Packs))AssetDatabase.CreateFolder("Assets/SevenBells/Content","Packs");
            var files=Sources();
            foreach(var pack in files.GroupBy(f=>Category(Address(f))))
            {
                string category=pack.Key,scope=GameContent.Scope(category);
                var entries=pack.ToDictionary(f=>f,Address);
                if(scope!=GameContent.Loadout)
                {
                    Index(category,pack,write);
                    entries.Add(Packs+"/"+category+".asset",GameContent.PackKey(category));
                }
                string tag=ScopePrefix+scope;
                var group=settings.FindGroup(Prefix+category);
                if(write)
                {
                    settings.AddLabel(tag,false);
                    group??=settings.CreateGroup(Prefix+category,false,false,false,null,
                        typeof(BundledAssetGroupSchema),typeof(ContentUpdateGroupSchema));
                }
                if(!group)throw new InvalidOperationException("Missing group "+category);
                var schema=group.GetSchema<BundledAssetGroupSchema>();
                if(!schema)throw new InvalidOperationException("Missing bundle schema "+category);
                if(write)ContentDelivery.Configure(settings,schema);
                if(!schema.IncludeAddressInCatalog || !schema.IncludeLabelsInCatalog || !schema.IncludeInBuild)
                    throw new InvalidOperationException("Disabled content group "+category);
                foreach(var item in entries)
                {
                    string guid=AssetDatabase.AssetPathToGUID(item.Key);
                    if(string.IsNullOrEmpty(guid))throw new InvalidOperationException("Missing GUID "+item.Key);
                    var entry=write?settings.CreateOrMoveEntry(guid,group,false,false):settings.FindAssetEntry(guid);
                    bool required=scope==GameContent.Shared;
                    if(write)
                    {
                        entry.address=item.Value;
                        foreach(string old in entry.labels.Where(x=>x.StartsWith(ScopePrefix) && x!=tag).ToArray())entry.SetLabel(old,false,false,false);
                        entry.SetLabel(tag,true,false,false);
                        entry.SetLabel(EntryContent.Required,required,false,false);
                    }
                    if(entry==null || entry.parentGroup!=group || entry.address!=item.Value ||
                       !entry.labels.Contains(tag) || entry.labels.Contains(EntryContent.Required)!=required)
                        throw new InvalidOperationException("Wrong group, address or labels "+item.Key);
                }
                if(write)
                {
                    foreach(var old in group.entries.ToArray())
                        if(old.labels.Contains(tag) && string.IsNullOrEmpty(old.AssetPath))settings.RemoveAssetEntry(old.guid,false);
                    EditorUtility.SetDirty(group);
                }
            }
        }

        [MenuItem("Seven Bells/Addressables/Validate content")]
        public static void Validate()
        {
            var settings=AddressableAssetSettingsDefaultObject.GetSettings(false);
            if(!settings)throw new InvalidOperationException("No Addressables settings.");
            Sync(settings,false);
            ContentDelivery.Check(settings);
            var addresses=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(var group in settings.groups.Where(g=>g))
            foreach(var entry in group.entries)
                if(!addresses.Add(entry.address))throw new InvalidOperationException("Duplicate address "+entry.address);
            foreach(var key in EntryContent.Plaza.Select(x=>"plaza/"+x).Concat(EntryContent.Combat.Select(x=>"combat/"+x)))
                if(!addresses.Contains(key))throw new InvalidOperationException("Missing "+key);
            foreach(string key in new[]{"Guild","Inventory","Guide","MenuAudio","Transitions","Battlefield","Cast","BattleAudio","SpellAudio","AugmentAudio"})
                if(!addresses.Contains(GameContent.PackKey(key)))throw new InvalidOperationException("Missing pack "+key);
            for(int i=0;i<EquipmentCodex.Count;i++)
                if(!addresses.Contains(GameContent.Gear+$"gear_{i:D3}"))throw new InvalidOperationException("Missing gear "+i);
            for(int i=1;i<RaidCodex.Routes.Length;i++)
                foreach(string part in new[]{"-bed","-court"})
                    if(!addresses.Contains(GameContent.Regions+RaidCodex.RouteKey(i)+part))throw new InvalidOperationException("Missing terrain "+i+part);
            Debug.Log($"CONTENT validated {addresses.Count} addresses in {settings.groups.Count(g=>g && g.entries.Count>0)} groups");
        }

        [MenuItem("Seven Bells/Addressables/Build local content")]
        public static void BuildLocal()=>Build(false);

        [MenuItem("Seven Bells/Addressables/Build remote content")]
        public static void BuildRemote()=>Build(true);

        [MenuItem("Seven Bells/Addressables/Build loopback preview")]
        public static void BuildPreview()=>Build(true,true);

        static void Build(bool remote,bool preview=false)
        {
            ContentDelivery.Select(remote,preview);
            BuildCurrent();
        }

        public static void BuildCurrent()
        {
            EntrySetup.Configure();
            Validate();
            AddressableAssetSettings.BuildPlayerContent(out var result);
            if(result==null || !string.IsNullOrEmpty(result.Error))
                throw new InvalidOperationException(result?.Error??"Content build returned no result.");
            var settings=AddressableAssetSettingsDefaultObject.Settings;
            if(settings.BuildRemoteCatalog)ContentDelivery.WriteManifest(settings,result);
            Debug.Log("CONTENT built "+result.OutputPath);
        }
    }
}
