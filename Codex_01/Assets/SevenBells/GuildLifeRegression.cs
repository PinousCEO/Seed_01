#if UNITY_EDITOR
using System;
using UnityEngine;

namespace SevenBells
{
    internal static class GuildLifeRegression
    {
        [UnityEditor.MenuItem("Seven Bells/검증/복원과 주말 기록")]
        internal static void Run()
        {
            void Check(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
            var monday=new DateTime(2026,12,28);
            var saturday=monday.AddDays(5);
            var sunday=saturday.AddDays(1);
            var next=sunday.AddDays(1);
            var village=new GuildLife();
            village.RecordRoom(0,10,monday);
            village.RecordRoom(1,3,monday);
            village.RecordRoom(0,19,monday);
            Check(village.Yesterday(monday.AddDays(1))==203,"Best route yesterday");
            village.RecordRoom(1,8,monday.AddDays(1));
            Check(village.Yesterday(monday.AddDays(1))==203 && village.Yesterday(sunday)==0,"Stale recap");
            village.Sync(monday);
            Check(village.Current(sunday) && !village.Current(next),"Week boundary at new year");
            Check(!village.Wear(3) && !village.Wear(6),"Premature trim");
            for(int i=0;i<GuildLife.CanalGoal;i++)Check(village.Contribute(monday),"Lost water");
            Check(village.Wear(3) && village.FinishedWeeks==1 && !village.Contribute(sunday),"Duplicated completion");
            foreach(int mode in FestivalRun.Modes){
                var practice=new FestivalRun(mode,monday);
                var scored=new FestivalRun(mode,saturday);
                Check(!practice.Ranked && scored.Ranked && practice.Stage==scored.Stage && practice.Seed==scored.Seed,"Mismatched course");
                Check(!village.Record(practice,5,saturday) && !village.Record(scored,0,saturday),"Ineligible score");
                Check(!village.Record(scored,5,monday),"Clock rollback into practice");
                Check(village.Record(scored,40,saturday) && !village.Record(scored,41,saturday),"Record increased");
                Check(village.Record(scored,35,sunday) && village.Score(mode)==35,"Personal best not saved");
            }
            var saved=JsonUtility.FromJson<GuildLife>(JsonUtility.ToJson(village));
            Check(saved.WonAll && saved.Wear(4) && saved.Water==12,"Serialization");
            saved.Sync(next);
            Check(!saved.WonAll && saved.Trim==4 && saved.Owned(3) && saved.Water==0 && saved.FinishedWeeks==1,"Monday reset");
            Check(!saved.Contribute(sunday) && !saved.Record(new FestivalRun(1,sunday),1,next),"Stale score");
            var old=ExpeditionProfile.FromJson("");
            Check(old.Village.Trim==0 && old.Village.Owned(0) && !old.Village.Owned(5),"Save defaults");
            var shortCatalog=ExpeditionProfile.FromJson("{\"revision\":5,\"silver\":478,\"unlocked\":1,\"town\":{\"history\":[1,0,1]}}");
            int gift=ExpeditionProfile.FirstClearAccessory(0);
            Check(shortCatalog.Gold==478 && shortCatalog.Owns(gift) && shortCatalog.Town.history[gift]==1 &&
                shortCatalog.Town.history[2]==1,"Restore catalog and retroactive accessory");
            Debug.Log("PASS village, weekend, new year, clock rollback and serialization");
        }
    }
}
#endif
