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
        bool roomsLoaded;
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
        public bool HasEntry(int species)
        {
            if(!roomsLoaded)ReadRooms();
            return rooms[species]>0;
        }
        public void Initialize(SevenBellsGame owner)
        {
            game=owner;
            var badge=(RectTransform)encounter.transform;
            badgeHome=badge.anchoredPosition+Vector2.down*game.hud.HeaderDepth;
            badge.anchoredPosition=badgeHome;
            encounter.gameObject.SetActive(false);
            encounter.onClick.AddListener(OpenEncounter);
        }
        void ReadRooms()
        {
            try
            {
                using var journal=EnemyJournal.Open();
                rooms=journal.FirstRooms();
                roomsLoaded=true;
            }
            catch(Exception e){Debug.LogError("도감 DB 열기 실패: "+e.Message);}
        }
        public void Record(BellBattle battle)
        {
            if(battle.sightings.Count==0)return;
            try{
                using var journal=EnemyJournal.Open();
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
        // The old scene includes a full-width toast over the front row.
        internal void HideThreatBar()
        {
            // Both references are serialized in the battle scene shipped with the client.
            if(threat)threat.enabled=false;
            threatPanel.SetActive(false);
        }
        public void Open(int section)=>OpenBook(section,-1);
        void OpenBook(int section,int id)
        {
            if(book || game.Battle==null)return;
            game.hud.CancelBoardInput();
            var battle=game.Battle;
            ReadRooms();
            book=FieldGuide.Show(game.hud.safeContent,game.roomTitle.font,rooms,
                species=>game.court.chapterArt.monsterRosters[species/5].roles[species%5].material.mainTexture,
                battle.cards.OrderBy(card=>card).ToArray(),game.progression.IconFor,battle.Region,section,id,Close,
                currentRun:true,augmentProgress:battle.AugmentProgress,run:battle,weaponIcon:SpellIllustration.Get);
        }
        public void Close()
        {
            if(!book)return;
            book.gameObject.SetActive(false);Destroy(book.gameObject);book=null;
        }
    }
}
