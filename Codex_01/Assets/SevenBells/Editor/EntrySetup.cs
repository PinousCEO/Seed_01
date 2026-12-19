using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SevenBells.Editor
{
    // The scene, settings and group assets are checked in. This command also
    // registers additions to the shared content lists without replacing other groups.
    public static class EntrySetup
    {
        const string Root="Assets/SevenBells/";
        const string Entry=Root+"Entry.unity";

        [MenuItem("Seven Bells/Configure startup content")]
        public static void Configure()
        {
            var settings=AddressableAssetSettingsDefaultObject.GetSettings(true);
            if(!settings)throw new InvalidOperationException("Unable to create Addressables settings.");
            settings.BuildAddressablesWithPlayerBuild=AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;
            settings.AddLabel(EntryContent.Required);
            Pack(settings,"Plaza",EntryContent.Plaza,".png");
            Pack(settings,"Combat",EntryContent.Combat,".bytes");
            ContentBuild.Sync(settings,true);
            EditorUtility.SetDirty(settings);
            if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(Entry))CreateEntry();
            var scenes=EditorBuildSettings.scenes.Where(s=>s.path!=Entry).ToList();
            scenes.Insert(0,new EditorBuildSettingsScene(Entry,true));
            EditorBuildSettings.scenes=scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("ENTRY configuration saved");
        }

        static void Pack(AddressableAssetSettings settings,string section,IReadOnlyList<string> names,string extension)
        {
            string label="SevenBells "+section;
            var group=settings.FindGroup(label)??settings.CreateGroup(label,false,false,true,null,
                typeof(BundledAssetGroupSchema),typeof(ContentUpdateGroupSchema));
            var schema=group.GetSchema<BundledAssetGroupSchema>();
            ContentDelivery.Configure(settings,schema);
            foreach(string name in names)
            {
                string path=Root+"Content/"+section+"/"+name+extension;
                string guid=AssetDatabase.AssetPathToGUID(path);
                if(string.IsNullOrEmpty(guid))throw new InvalidOperationException("Missing content "+path);
                var entry=settings.CreateOrMoveEntry(guid,group);
                entry.address=section.ToLowerInvariant()+"/"+name;
                entry.SetLabel(EntryContent.Required,true);
            }
            EditorUtility.SetDirty(group);
            EditorUtility.SetDirty(schema);
        }

        static void CreateEntry()
        {
            var illustration=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"Startup/Dawn.png");
            if(!illustration)throw new InvalidOperationException("Missing title illustration.");
            // A fresh batch build starts with an unsaved scene. Never discard an artist's open scene.
            bool batch=Application.isBatchMode && string.IsNullOrEmpty(SceneManager.GetActiveScene().path);
            if(!batch && string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
                throw new InvalidOperationException("Save the open scene before creating Entry.");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,batch?NewSceneMode.Single:NewSceneMode.Additive);
            try
            {
                var go=new GameObject("Entry");
                SceneManager.MoveGameObjectToScene(go,scene);
                var camera=go.AddComponent<Camera>();
                camera.orthographic=true;
                camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=new Color32(9,21,46,255);
                camera.cullingMask=0;
                var component=go.AddComponent<EntryScreen>();
                var data=new SerializedObject(component);
                data.FindProperty("dawn").objectReferenceValue=illustration;
                data.ApplyModifiedPropertiesWithoutUndo();
                if(!EditorSceneManager.SaveScene(scene,Entry))throw new InvalidOperationException("Could not save Entry.");
            }
            finally { if(!batch)EditorSceneManager.CloseScene(scene,true); }
        }
    }
}
