using System;
using UnityEngine;

namespace SevenBells
{
    // One local identity owns the existing expedition save. This identifier is a
    // display reference only. It is never used for league authentication or sync.
    internal static class GuestSession
    {
        const string Id="SevenBells.Guest.Id", Auto="SevenBells.Guest.Auto";
        static ExpeditionProfile ready;
        static string LocalId=>PlayerPrefs.GetString(Id,"");
        internal static bool Remembered=>ExpeditionProfile.HasLocalSave && PlayerPrefs.GetInt(Auto,0)==1 &&
            Guid.TryParseExact(LocalId,"N",out _);
        internal static string ShortId=>Guid.TryParseExact(LocalId,"N",out var id)?
            id.ToString("N").Substring(0,6).ToUpperInvariant():"—";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()=>ready=null;

        internal static void SignIn()
        {
            var profile=ExpeditionProfile.Load(fromEntry:true);
            if(!Guid.TryParseExact(LocalId,"N",out _))
                PlayerPrefs.SetString(Id,Guid.NewGuid().ToString("N"));
            PlayerPrefs.SetInt(Auto,1);
            PlayerPrefs.Save();
            ready=profile;
        }

        internal static ExpeditionProfile TakeProfile()
        {
            var result=ready;
            ready=null;
            return result;
        }

        internal static void SignOut()
        {
            ready=null;
            PlayerPrefs.SetInt(Auto,0);
            PlayerPrefs.Save();
        }
    }
}
