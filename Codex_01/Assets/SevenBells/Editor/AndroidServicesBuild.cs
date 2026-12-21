#if UNITY_EDITOR && UNITY_ANDROID
using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Xml;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace SevenBells.Editor
{
    // The launcher and UnityPlayerGameActivity stay under Unity's control.
    // Only generated Gradle files are edited. Reconcile incremental exports as well as clean builds.
    internal sealed class AndroidServicesBuild : IPostGenerateGradleAndroidProject
    {
        const string Package="com.pinous.sevenbells.mobile.";
        const string Android="http://schemas.android.com/apk/res/android";
        public int callbackOrder=>50;

        static void Block(string path,string body,string prefix="//",string anchor=null)
        {
            string begin=prefix+" SevenBells Android services",end=prefix+" End SevenBells Android services";
            string text=File.Exists(path)?File.ReadAllText(path):"";
            text=Regex.Replace(text,Regex.Escape(begin)+@".*?"+Regex.Escape(end)+@"\r?\n?","",RegexOptions.Singleline);
            if(body!=null)
            {
                int at=anchor==null?text.Length:text.IndexOf(anchor,StringComparison.Ordinal);
                if(at<0)throw new BuildFailedException("Missing Gradle plugins block in "+path);
                if(anchor!=null)
                {
                    at+=anchor.Length;
                    if(at<text.Length && text[at]=='\r')at++;
                    if(at<text.Length && text[at]=='\n')at++;
                }
                string block=begin+"\n"+body+"\n"+end+"\n";
                text=text.Insert(at,(at>0 && text[at-1]!='\n'?"\n":"")+block);
            }
            File.WriteAllText(path,text);
        }

        static void Manifest(string path,bool remote)
        {
            var xml=new XmlDocument();
            xml.Load(path);
            XmlElement root=xml.DocumentElement,app=(XmlElement)root.SelectSingleNode("application");
            void Remove(XmlElement parent,string tag,string name)
            {
                foreach(XmlElement child in parent.SelectNodes(tag))
                    if(child.GetAttribute("name",Android)==name)parent.RemoveChild(child);
            }
            XmlElement Add(XmlElement parent,string tag,string name=null)
            {
                var item=xml.CreateElement(tag);
                if(name!=null)item.SetAttribute("name",Android,name);
                parent.AppendChild(item);
                return item;
            }
            foreach(string permission in new[]{"android.permission.POST_NOTIFICATIONS","android.permission.RECEIVE_BOOT_COMPLETED"})
            {
                Remove(root,"uses-permission",permission);
                Add(root,"uses-permission",permission);
            }
            Remove(app,"receiver",Package+"TownNotifications");
            var receiver=Add(app,"receiver",Package+"TownNotifications");
            receiver.SetAttribute("exported",Android,"false");
            var boot=Add(receiver,"intent-filter");
            Add(boot,"action","android.intent.action.BOOT_COMPLETED");
            Add(boot,"action","android.intent.action.MY_PACKAGE_REPLACED");
            Remove(app,"service",Package+"RemoteNotices");
            foreach(string flag in new[]{"firebase_messaging_auto_init_enabled","firebase_analytics_collection_enabled"})
            {
                Remove(app,"meta-data",flag);
                if(remote)Add(app,"meta-data",flag).SetAttribute("value",Android,"false");
            }
            if(remote)
            {
                var service=Add(app,"service",Package+"RemoteNotices");
                service.SetAttribute("exported",Android,"false");
                Add(Add(service,"intent-filter"),"action","com.google.firebase.MESSAGING_EVENT");
            }
            xml.Save(path);
        }

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string root=Directory.GetParent(path).FullName;
            string app=Path.Combine(root,"launcher");
            string src=Path.Combine(path,"src","main");
            string android=Path.Combine(Application.dataPath,"SevenBells/Editor/Android~");
            string id=PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            string config=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Firebase",id,"google-services.json");
            bool remote=File.Exists(config);
            if(remote)
            {
                string text=File.ReadAllText(config);
                if(Regex.IsMatch(text,"\"(private_key|private_key_id|client_secret|service_account)\"") ||
                   !Regex.IsMatch(text,"\"package_name\"\\s*:\\s*\""+Regex.Escape(id)+"\"") ||
                   !Regex.IsMatch(text,"\"client_type\"\\s*:\\s*3\\b"))
                    throw new BuildFailedException("Check Android Firebase config and Google sign-in with Tools/Startup/check_firebase.py.");
            }

            string java=Path.Combine(src,"java/com/pinous/sevenbells/mobile");
            Directory.CreateDirectory(java);
            foreach(string file in new[]{"TownNotifications.java","RemoteNotices.java","GoogleAccount.java"})
            {
                string target=Path.Combine(java,file);
                if(remote || file=="TownNotifications.java")File.Copy(Path.Combine(android,file),target,true);
                else if(File.Exists(target))File.Delete(target);
            }
            string icon=Path.Combine(src,"res/drawable/sb_notification_bell.xml");
            Directory.CreateDirectory(Path.GetDirectoryName(icon));
            File.Copy(Path.Combine(android,Path.GetFileName(icon)),icon,true);
            Manifest(Path.Combine(src,"AndroidManifest.xml"),remote);

            // Keep the managed config out of Assets and out of the offline test application.
            string copy=Path.Combine(app,"google-services.json");
            string marker=Path.Combine(app,".sevenbells-firebase");
            if(File.Exists(copy) && !File.Exists(marker))
                throw new BuildFailedException("Existing launcher Firebase config. Use a clean export folder.");
            if(remote)
            {
                File.WriteAllText(marker,id);
                File.Copy(config,copy,true);
            }
            else if(File.Exists(marker)){ File.Delete(copy); File.Delete(marker); }
            Block(Path.Combine(root,"build.gradle"),remote?"    id 'com.google.gms.google-services' version '4.6.0' apply false":null,"//","plugins {");
            Block(Path.Combine(app,"build.gradle"),remote?"apply plugin: 'com.google.gms.google-services'":null);
            Block(Path.Combine(root,"gradle.properties"),remote?"android.useAndroidX=true":null,"#");
            Block(Path.Combine(path,"build.gradle"),remote?
@"dependencies {
    implementation platform('com.google.firebase:firebase-bom:35.3.0')
    implementation 'com.google.firebase:firebase-messaging'
    implementation 'com.google.firebase:firebase-auth'
    implementation 'androidx.credentials:credentials:1.5.0'
    implementation 'androidx.credentials:credentials-play-services-auth:1.5.0'
    implementation 'com.google.android.libraries.identity.googleid:googleid:1.1.1'
}":null);
            Block(Path.Combine(path,"proguard-unity.txt"),"-keep class com.pinous.sevenbells.mobile.** { *; }","#");
        }
    }
}
#endif
