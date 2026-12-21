using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.UI;
using static SevenBells.GuildSettings;

namespace SevenBells
{
    // The confirmation sheet uses only the built-in font and procedural stationery.
    // It must be usable before the very first bundle arrives.
    internal static class ContentTransfer
    {
        // Keep Back on the download sheet until its canvas is gone.
        static GameObject prompt;
        internal static bool Showing=>prompt;

        static string Size(long bytes)=>bytes<100000?$"{Mathf.CeilToInt(bytes/1000f)} KB":$"{bytes/1000000d:F1} MB";

        internal static async Task Ensure(IEnumerable<string> keys,string title,CancellationToken token,
            Action<float,string> entryProgress=null)
        {
            var size=Addressables.GetDownloadSizeAsync(keys);
            long bytes;
            try { await EntryContent.Wait(size,token);bytes=size.Result; }
            finally { if(size.IsValid())Addressables.Release(size); }
            if(bytes<=0)return;

            var screen=new GameObject("DownloadCanvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            prompt=screen;
            try
            {
                var canvas=screen.GetComponent<Canvas>();
                canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder=32000;
                var scaler=screen.GetComponent<CanvasScaler>();
                scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution=new Vector2(720,1280);
                scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
                var card=GuildPostcard.Open(screen.transform,UiKit.SemiBold,"DownloadPrompt","Paper");
                card.Space(21);
                card.Section("Heading",title);
                var amount=card.Words("Size",card.Row("Amount",88),Size(bytes),45,GuildTheme.Sea,TextAnchor.MiddleCenter);
                var info=card.Words("Info",card.Row("Notice",66),
                    Copy("처음 사용하는 자료를 기기에 저장합니다.\n모바일 데이터 사용 시 요금이 발생할 수 있어요.",
                         "Save the missing files to this device.\nMobile data charges may apply."),
                    22,GuildPostcard.Muted,TextAnchor.MiddleCenter);
                card.Space(18);
                card.TearLine();
                card.Space(18);
                var row=card.Row("Actions",80);
                var left=UiKit.Rect("Left",row);
                UiKit.Place(left,Vector2.zero,new Vector2(.4f,1),Vector2.zero,new Vector2(-6,0));
                var right=UiKit.Rect("Right",row);
                UiKit.Place(right,new Vector2(.4f,0),Vector2.one,new Vector2(6,0),Vector2.zero);
                var later=card.Button(left,"DownloadLater",Copy("나중에","Later"),false);
                var accept=card.Button(right,"DownloadContent",Copy("다운로드","Download"),true);
                bool? answer=null;
                later.onClick.AddListener(()=>answer=false);
                accept.onClick.AddListener(()=>answer=true);
                card.Finish(accept);
                while(answer==null)
                {
                    await Awaitable.NextFrameAsync(token);
                    if(answer==null && UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame==true)
                        answer=false;
                }
                if(answer==false)throw new OperationCanceledException();
                left.gameObject.SetActive(false);
                right.gameObject.SetActive(false);
                if(entryProgress!=null)screen.SetActive(false);
                var track=UiKit.Panel("Track",row,new Color32(222,202,165,255),10);
                UiKit.Place(track.rectTransform,Vector2.zero,Vector2.one,new Vector2(12,29),new Vector2(-12,-29));
                var fill=UiKit.Panel("Progress",track.transform,GuildTheme.Sea,10);
                string downloading=Copy("다운로드 중","Downloading");
                string total=Size(bytes);
                int last=-1;
                var download=Addressables.DownloadDependenciesAsync(keys,Addressables.MergeMode.Union,false);
                try
                {
                    await EntryContent.Wait(download,token,_=>{
                        var status=download.GetDownloadStatus();
                        long received=Math.Min(status.DownloadedBytes,bytes);
                        float ratio=Mathf.Clamp01((float)received/bytes);
                        int percent=Mathf.FloorToInt(100*ratio);
                        if(percent==last)return;
                        last=percent;
                        var counts=Size(received)+" / "+total;
                        if(entryProgress!=null)entryProgress(ratio,downloading+"  "+counts);
                        else
                        {
                            info.text=downloading+"   "+percent+"%";
                            amount.text=counts;
                            UiKit.Place(fill.rectTransform,Vector2.zero,new Vector2(ratio,1),Vector2.zero,Vector2.zero);
                        }
                    });
                }
                finally { if(download.IsValid())Addressables.Release(download); }
            }
            finally { if(screen)UnityEngine.Object.Destroy(screen); }
        }
    }
}
