using System;
using System.Linq;

namespace SevenBells
{
    [Serializable] internal sealed class LeagueReply
    {
        public int week,progress,users,received,guest,raid,rank;
        public int[] leaders,weekend;
        public bool sent;
    }
    public sealed partial class ExpeditionProfile
    {
        internal void ReceivePost(LeagueReply reply)
        {
            var t=Town;
            if(reply.week!=t.week || reply.received<0 || !t.Current)return;
            int due=Math.Max(0,reply.received-t.giftSerial);
            if(seals<=int.MaxValue-due){seals+=due;t.giftSerial+=due;}
            if(reply.guest>0 && reply.guest<=GuildCollection.Data.pets.Length && !GuildCollection.Data.pets[reply.guest-1].reserve){
                t.guest=reply.guest;t.guestDay=t.day;
            }
            if(reply.progress>=12 && t.giftWeek<reply.week && tickets<int.MaxValue){
                tickets++;t.giftWeek=reply.week;
            }
            Save();
        }
        internal GuildPet[] TravelTeam(int mode)
        {
            if(!HasAccess(JourneyFeature.Pets))return Array.Empty<GuildPet>();
            var active=PartyPets(mode).Select((id,i)=>Companion(id,i==0)).ToList();
            if(mode==0 && town.guest>0 && town.guestDay==town.day && town.Current && town.guest<=GuildCollection.Data.pets.Length &&
                active.Count<3 && active.All(x=>x.id!=town.guest-1))active.Add(GuildCollection.Data.pets[town.guest-1].Copy());
            return active.ToArray();
        }
    }
}
