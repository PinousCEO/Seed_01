using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Schema = UnityEditor.AddressableAssets.Settings.GroupSchemas.BundledAssetGroupSchema;

namespace SevenBells.Editor
{
    // One origin per catalog. An installed client always looks in its own platform directory.
    internal sealed class ContentDelivery : IPreprocessBuildWithReport
    {
        const string RemoteProfile="SevenBells Remote";
        const string Suffix="/sevenbells/v1/[BuildTarget]";
        const string RemoteFolder="ServerData"+Suffix;
        internal const string Preview="http://127.0.0.1:18719";
        const string Variable="SB_CONTENT_ORIGIN";

        static bool ValidOrigin(string value,bool preview)
        {
            if(preview && value==Preview)return true;
            if(!Uri.TryCreate(value,UriKind.Absolute,out var url) || url.Scheme!=Uri.UriSchemeHttps ||
               url.IsLoopback || string.IsNullOrEmpty(url.Host) || !string.IsNullOrEmpty(url.UserInfo) ||
               !string.IsNullOrEmpty(url.Query) || !string.IsNullOrEmpty(url.Fragment))return false;
            return value==url.GetLeftPart(UriPartial.Path).TrimEnd('/') &&
                   value.IndexOfAny(new[]{'[',']','{','}','\\',' ','?','#'})<0;
        }

        internal static void Select(bool remote,bool preview=false)
        {
            var settings=AddressableAssetSettingsDefaultObject.GetSettings(true);
            var profiles=settings.profileSettings;
            if(remote)
            {
                string origin=preview?Preview:Environment.GetEnvironmentVariable(Variable)?.Trim().TrimEnd('/');
                if(!ValidOrigin(origin,preview))
                    throw new BuildFailedException("Set SB_CONTENT_ORIGIN to the public HTTPS prefix without tokens, or use Build loopback preview.");
                var id=profiles.GetProfileId(RemoteProfile);
                if(string.IsNullOrEmpty(id))id=profiles.AddProfile(RemoteProfile,settings.activeProfileId);
                settings.activeProfileId=id;
                profiles.SetValue(id,AddressableAssetSettings.kRemoteBuildPath,RemoteFolder);
                profiles.SetValue(id,AddressableAssetSettings.kRemoteLoadPath,origin+Suffix);
                if(!settings.RemoteCatalogBuildPath.SetVariableByName(settings,AddressableAssetSettings.kRemoteBuildPath) ||
                   !settings.RemoteCatalogLoadPath.SetVariableByName(settings,AddressableAssetSettings.kRemoteLoadPath))
                    throw new BuildFailedException("Missing remote Addressables profile variables.");
            }
            else if(profiles.GetProfileName(settings.activeProfileId)==RemoteProfile)
                settings.activeProfileId=profiles.GetProfileId("Default");
            settings.BuildRemoteCatalog=remote;
            settings.DisableCatalogUpdateOnStartup=false;
            settings.CatalogRequestsTimeout=remote?8:0;
            EditorUtility.SetDirty(settings);
        }

        static bool Individual(string name)=>name is "SevenBells Weapons" or "SevenBells Terrain";

        internal static void Configure(AddressableAssetSettings settings,Schema schema)
        {
            bool remote=settings.BuildRemoteCatalog;
            schema.UseDefaultSchemaSettings=false;
            schema.IncludeAddressInCatalog=true;
            schema.IncludeLabelsInCatalog=true;
            schema.IncludeInBuild=true;
            schema.BundleMode=Individual(schema.Group.Name)?Schema.BundlePackingMode.PackSeparately:Schema.BundlePackingMode.PackTogether;
            schema.BundleNaming=Schema.BundleNamingStyle.AppendHash;
            schema.Compression=remote?Schema.BundleCompressionMode.LZMA:Schema.BundleCompressionMode.LZ4;
            schema.StripDownloadOptions=false;
            schema.UseAssetBundleCache=true;
            schema.UseAssetBundleCrc=true;
            schema.UseAssetBundleCrcForCachedBundles=!remote;
            schema.Timeout=remote?25:0;
            schema.RetryCount=remote?2:0;
            schema.SelectedPathPairIndex=remote?1:0;
            if(!schema.BuildPath.SetVariableByName(settings,remote?AddressableAssetSettings.kRemoteBuildPath:AddressableAssetSettings.kLocalBuildPath) ||
               !schema.LoadPath.SetVariableByName(settings,remote?AddressableAssetSettings.kRemoteLoadPath:AddressableAssetSettings.kLocalLoadPath))
                throw new BuildFailedException("Missing content paths for "+schema.Group.Name);
            EditorUtility.SetDirty(schema);
        }

        internal static void Check(AddressableAssetSettings settings,bool player=false)
        {
            bool remote=settings.BuildRemoteCatalog;
            if(remote)
            {
                var profiles=settings.profileSettings;
                var url=profiles.GetValueByName(settings.activeProfileId,AddressableAssetSettings.kRemoteLoadPath);
                if(string.IsNullOrEmpty(url) || !url.EndsWith(Suffix,StringComparison.Ordinal) ||
                   !ValidOrigin(url.Substring(0,url.Length-Suffix.Length),!player) ||
                   profiles.GetValueByName(settings.activeProfileId,AddressableAssetSettings.kRemoteBuildPath)!=RemoteFolder ||
                   settings.RemoteCatalogBuildPath.GetName(settings)!=AddressableAssetSettings.kRemoteBuildPath ||
                   settings.RemoteCatalogLoadPath.GetName(settings)!=AddressableAssetSettings.kRemoteLoadPath ||
                   settings.DisableCatalogUpdateOnStartup || settings.CatalogRequestsTimeout<=0)
                    throw new BuildFailedException("Invalid remote catalog. Before a player build use Build remote content with SB_CONTENT_ORIGIN (HTTPS) or Build local content.");
            }
            foreach(var group in settings.groups.Where(g=>g && g.Name.StartsWith("SevenBells ",StringComparison.Ordinal)))
            {
                var schema=group.GetSchema<Schema>();
                if(!schema || !schema.IncludeInBuild || !schema.IncludeLabelsInCatalog || !schema.IncludeAddressInCatalog ||
                   schema.BuildPath.GetName(settings)!=(remote?AddressableAssetSettings.kRemoteBuildPath:AddressableAssetSettings.kLocalBuildPath) ||
                   schema.LoadPath.GetName(settings)!=(remote?AddressableAssetSettings.kRemoteLoadPath:AddressableAssetSettings.kLocalLoadPath) ||
                   schema.BundleMode!=(Individual(group.Name)?Schema.BundlePackingMode.PackSeparately:Schema.BundlePackingMode.PackTogether) ||
                   (remote && (!schema.UseAssetBundleCache || !schema.UseAssetBundleCrc || schema.StripDownloadOptions ||
                   schema.Timeout<=0 || schema.RetryCount<=0 || schema.BundleNaming!=Schema.BundleNamingStyle.AppendHash)))
                    throw new BuildFailedException("Invalid delivery settings for "+group.Name+". Run Configure startup content.");
            }
        }

        // Only files from this build are publishable. ServerData may also contain old
        // hashes still needed by previous clients. Keep the inventory outside the web root.
        internal static void WriteManifest(AddressableAssetSettings settings,AddressablesPlayerBuildResult result)
        {
            string folder=Path.GetFullPath(settings.RemoteCatalogBuildPath.GetValue(settings));
            string url=settings.RemoteCatalogLoadPath.GetValue(settings);
            var lines=new List<string>{url};
            var files=result.FileRegistry.GetFilePaths().Select(p=>Path.GetFullPath(p))
                .Where(p=>Path.GetDirectoryName(p)==folder)
                .Where(p=>p.EndsWith(".bundle") || Path.GetFileName(p).StartsWith("catalog_"))
                .Distinct().OrderBy(p=>p,StringComparer.Ordinal).ToArray();
            if(!files.Any(p=>p.EndsWith(".bundle")) || files.Count(p=>p.EndsWith(".hash"))!=1 ||
                files.Count(p=>p.EndsWith(".bin"))!=1)throw new BuildFailedException("Incomplete remote output in "+folder);
            long bytes=0;
            using var hash=SHA256.Create();
            foreach(var path in files)
            {
                using var stream=File.OpenRead(path);
                var digest=BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
                lines.Add(digest+"  "+Path.GetFileName(path));
                bytes+=stream.Length;
            }
            Directory.CreateDirectory("Library/SevenBells");
            var manifest="Library/SevenBells/"+EditorUserBuildSettings.activeBuildTarget+".sha256";
            File.WriteAllLines(manifest,lines);
            Debug.Log($"CONTENT remote {files.Length} files, {bytes} bytes, {manifest}");
        }

        public int callbackOrder=>-1000;
        public void OnPreprocessBuild(BuildReport report)=>Check(AddressableAssetSettingsDefaultObject.Settings,true);
    }
}
