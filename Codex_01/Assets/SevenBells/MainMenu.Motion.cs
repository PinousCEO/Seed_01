using UnityEngine;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        // A tab is built under the paper wipe. Start the new content as the picture lifts.
        bool enteringPage;
        float PageDelay=>enteringPage && MenuTileWipe.Playing?.18f:0;
        RectTransform closingSheet;
        int lastCloseFrame=-1;

        void BeginTabTransition()
        {
            var icon=tabIcons[(int)tab].rectTransform;
            GuildMotion.Stop(icon);
            icon.anchoredPosition=Vector2.up*(EmblemHeight+SelectedLift);
            GuildMotion.Enter(icon,Vector2.down*SelectedLift,.84f,PageDelay,.27f);
            GuildMotion.Enter(tabMarks[(int)tab],Vector2.zero,.7f,PageDelay,.21f,true);
            GuildMotion.Enter(currentLocation.rectTransform,Vector2.left*12,1,PageDelay,.18f,true);
        }

        void ClearExit()
        {
            if(!closingSheet)return;
            closingSheet.gameObject.SetActive(false);
            Destroy(closingSheet.gameObject);
            closingSheet=null;
        }

        void DismissPlaza()
        {
            if(!overlay)return;
            ClearExit();
            closingSheet=overlay;
            closingSheet.name="ClosingDialog";
            GuildMotion.Dismiss(closingSheet);
            ReleaseDialog();
        }

        void WalletFeedback(int slot,bool gained=true,float wait=0)
        {
            var image=wallet[slot].icon;
            GuildMotion.Pulse(image,gained?.25f:-.15f,wait,gained?.32f:.21f);
            if(gained)GuildGlint.Scatter(image,wait+.04f);
        }
    }
}
