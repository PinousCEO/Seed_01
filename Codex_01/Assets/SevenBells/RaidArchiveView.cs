using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed class RaidArchiveView : MonoBehaviour
    {
        SevenBellsGame game;
        EnemyJournal journal;
        readonly Queue<int> fresh=new Queue<int>();
        int[] rooms = new int[RaidCodex.Species.Length];
        FieldGuide book;
        [SerializeField] GameObject threatPanel;
        [SerializeField] Text threat;
        [SerializeField] Button encounter;
        [SerializeField] Text encounterName;
        [SerializeField] RawImage encounterPortrait;
        int shown=-1;
        float noticeTime;
        Vector2 badgeHome;
        public bool IsOpen => book != null;
        public bool HasEntry(int species) => rooms[species] > 0;
        public void Initialize(SevenBellsGame owner)
        {
            game=owner;
            badgeHome=encounter.GetComponent<RectTransform>().anchoredPosition;
            encounter.gameObject.SetActive(false);
            encounter.onClick.AddListener(OpenEncounter);
            try{OpenJournal();}catch(Exception e){Debug.LogError("도감 DB 열기 실패: "+e.Message);}
        }
        void OpenJournal()
        {
            if(journal!=null)return;
            journal=EnemyJournal.Open();
            try{rooms=journal.FirstRooms();}catch{journal.Dispose();journal=null;throw;}
        }
        public void Record(BellBattle battle)
        {
            if(battle.sightings.Count==0)return;
            try{
                OpenJournal();
                var entries=journal.Discover(battle.sightings,battle.room,battle.hero);
                foreach(int id in entries){rooms[id]=battle.room;fresh.Enqueue(id);}
                battle.sightings.Clear();
            }catch(Exception e){Debug.LogError("도감 기록 실패: "+e.Message);game.message.text="도감 기록을 다시 시도합니다.";}
        }
        public void Present()
        {
            if(shown>=0 || fresh.Count==0 || !CanShowEncounter())return;
            shown=fresh.Dequeue();noticeTime=0;
            game.gemFx.PlayCue(CombatCue.Discover);
            encounterName.text=RaidCodex.Species[shown];
            var tex=WatermillArt.Specimen(shown,game.court.chapterArt.monsterRosters[shown/5].roles[shown%5].material.mainTexture);
            encounterPortrait.texture=tex;
            float ratio=(float)tex.width/tex.height;
            encounterPortrait.rectTransform.sizeDelta=new Vector2(Mathf.Min(38,38*ratio),Mathf.Min(38,38/ratio));
            encounter.gameObject.SetActive(true);
        }
        bool CanShowEncounter() => game.Battle!=null && game.CanTouchBoard;
        void LateUpdate()
        {
            if(shown<0){Present();return;}
            bool visible=CanShowEncounter();
            if(encounter.gameObject.activeSelf!=visible)encounter.gameObject.SetActive(visible);
            if(!visible)return;
            noticeTime+=Time.deltaTime;
            float slide=1-Mathf.SmoothStep(0,1,noticeTime/.17f)+Mathf.SmoothStep(0,1,(noticeTime-3.05f)/.20f);
            encounter.GetComponent<RectTransform>().anchoredPosition=badgeHome+Vector2.right*(slide*185);
            if(noticeTime<3.25f)return;
            encounter.gameObject.SetActive(false);shown=-1;Present();
        }
        void OpenEncounter()
        {
            if(shown<0 || !CanShowEncounter())return;
            int id=shown;shown=-1;encounter.gameObject.SetActive(false);
            OpenBook(0,id);
        }
        public void Threat(BellBattle battle)
        {
            var front=battle.foes.Where(f=>f.y==0).ToArray();
            threatPanel.SetActive(front.Length>0);
            if(front.Length>0)threat.text=$"돌파 임박  {front.Length}마리 · 최대 {front.Sum(f=>RaidCodex.Breach(f.species))} 피해";
        }
        public void Open(int section)=>OpenBook(section,-1);
        void OpenBook(int section,int id)
        {
            if(book || game.Battle==null)return;
            game.hud.CancelBoardInput();
            var battle=game.Battle;
            book=FieldGuide.Show(game.hud.safeContent,game.roomTitle.font,rooms,
                species=>game.court.chapterArt.monsterRosters[species/5].roles[species%5].material.mainTexture,
                battle.cards.OrderBy(card=>card).ToArray(), game.progression.IconFor, battle.Region,section,id,Close,currentRun:true);
        }
        public void Close()
        {
            if(!book)return;
            book.gameObject.SetActive(false);Destroy(book.gameObject);book=null;
        }
        void OnDestroy(){journal?.Dispose();}
    }
}
