using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // One clock per moving transform. A new cue takes over from the current pose.
    // Nothing runs on stationary UI, including buttons that have never been pressed.
    [DisallowMultipleComponent]
    internal sealed class GuildMotion : MonoBehaviour
    {
        enum Cue { Arrival, Pop, Down, Release, Exit, Attention, Fill, Point, Warning }
        Cue cue;
        RectTransform rect;
        Vector2 origin, writtenPosition, offset;
        Vector3 scale, writtenScale;
        float from, strength, begin, seconds, interval, previousTime;
        float opacity, exitOpacity;
        CanvasGroup fade;
        bool posed;
        Graphic hit;
        Vector4 padding;

        static GuildMotion On(RectTransform target)
        {
            if(!target.TryGetComponent(out GuildMotion motion))
                motion=target.gameObject.AddComponent<GuildMotion>();
            motion.Restore();
            motion.rect=target;
            motion.origin=motion.writtenPosition=target.anchoredPosition;
            motion.scale=motion.writtenScale=target.localScale;
            motion.posed=true;
            motion.enabled=true;
            return motion;
        }

        internal static void Enter(RectTransform target,Vector2 start,float size=.97f,float wait=0,
            float duration=.24f,bool soften=false)
        {
            if(!GuildSettings.Motion || !target || !target.gameObject.activeInHierarchy)return;
            var m=On(target);
            if(soften)m.FadeGroup();
            m.StartCue(Cue.Arrival,start,size,wait,duration);
        }

        internal static void Row(RectTransform row,int index,float wait=0)
        {
            Enter(row,Vector2.down*12,.988f,wait+Mathf.Min(6,index)*.031f,.215f,true);
        }

        // Reveal a bar from its left edge without changing its value or taking over the layout.
        internal static void Fill(RectTransform bar,float wait=.09f)
        {
            if(!GuildSettings.Motion || !bar || !bar.gameObject.activeInHierarchy)return;
            On(bar).StartCue(Cue.Fill,Vector2.zero,0,wait,.31f);
        }

        internal static void Open(RectTransform layer,RectTransform sheet,bool swap=false)
        {
            if(!GuildSettings.Motion)return;
            // When only the content changes, retain the dimmer so the background does not flash.
            if(!swap)Enter(layer,Vector2.zero,1,0,.16f,true);
            Enter(sheet,swap?Vector2.right*12:Vector2.down*25,swap?.992f:.918f,0,swap?.155f:.265f);
        }

        internal static void Dismiss(RectTransform layer)
        {
            if(!GuildSettings.Motion || !layer.gameObject.activeInHierarchy){
                layer.gameObject.SetActive(false);
                Destroy(layer.gameObject);
                return;
            }
            float current=layer.TryGetComponent(out CanvasGroup group)?group.alpha:1;
            var m=On(layer);
            m.FadeGroup();
            m.exitOpacity=current;
            m.fade.interactable=false;
            m.fade.blocksRaycasts=false;
            m.StartCue(Cue.Exit,Vector2.down*10,1,0,.105f);
        }

        internal static void Pulse(RectTransform target,float size=.1f,float wait=0,float duration=.28f)
        {
            if(!GuildSettings.Motion || !target || !target.gameObject.activeInHierarchy)return;
            On(target).StartCue(Cue.Pop,Vector2.zero,size,wait,duration);
        }

        // The arrow follows the payment and stops before the reward. Leave the value labels still.
        internal static void Point(RectTransform arrow,float wait)
        {
            if(!GuildSettings.Motion || !arrow || !arrow.gameObject.activeInHierarchy)return;
            On(arrow).StartCue(Cue.Point,Vector2.right*Mathf.Min(5,arrow.rect.width*.09f),0,wait,.42f);
        }

        internal static void Warn(RectTransform feedback)
        {
            if(!GuildSettings.Motion || !feedback || !feedback.gameObject.activeInHierarchy)return;
            On(feedback).StartCue(Cue.Warning,Vector2.right*6,0,.12f,.38f);
        }

        internal static void Seal(RectTransform stamp,bool fresh)
        {
            if(!fresh){
                Enter(stamp,Vector2.up*3,.83f,.1f,.24f,true);
                return;
            }
            Enter(stamp,Vector2.up*11,1.38f,.09f,.29f,true);
            GuildGlint.Scatter(stamp,.18f);
        }

        internal static void Attention(RectTransform target,float wait,float interval)
        {
            if(!target)return;
            var m=On(target);
            m.interval=interval;
            m.StartCue(Cue.Attention,Vector2.zero,.112f,wait,.48f);
        }

        internal static void Stop(RectTransform target)
        {
            if(target && target.TryGetComponent(out GuildMotion m))m.enabled=false;
        }

        internal static void Touch(RectTransform target,bool down,Graphic zone)
        {
            if(!GuildSettings.Motion || !target || !target.gameObject.activeInHierarchy)return;
            float current=1;
            if(target.TryGetComponent(out GuildMotion old) && old.posed){
                if(old.cue==Cue.Exit)return;
                if(old.scale.x>0)current=target.localScale.x/old.scale.x;
            }
            var m=On(target);
            // Keep the original edge tappable for a down/up pair, even as the face compresses.
            if(zone && zone.raycastTarget && zone.transform.IsChildOf(target)){
                m.hit=zone;
                m.padding=zone.raycastPadding;
            }
            m.strength=Mathf.Clamp(16/Mathf.Max(1,target.rect.width),.018f,.063f);
            if(!down)current=Mathf.Min(current,1-m.strength*.72f);
            m.StartCue(down?Cue.Down:Cue.Release,Vector2.zero,current,0,down?.078f:.19f);
        }

        void FadeGroup()
        {
            if(!TryGetComponent(out fade))fade=gameObject.AddComponent<CanvasGroup>();
            opacity=fade.alpha;
        }

        void StartCue(Cue type,Vector2 shift,float amount,float wait,float duration)
        {
            cue=type;
            offset=shift;
            from=amount;
            previousTime=Time.unscaledTime;
            begin=previousTime+wait;
            seconds=duration;
            Sample(0);
        }

        void LateUpdate()
        {
            if(!posed){enabled=false;return;}
            float now=Time.unscaledTime;
            if(!GuildSettings.Motion){
                if(cue!=Cue.Attention){Finish();return;}
                if(now>=begin){Sample(0);begin=now+interval;}
                return;
            }
            // Building the page and loading first-use artwork can take a whole animation frame.
            // Keep the arrival sequence visible. Input, exits and battle logic stay on real time.
            if(cue is Cue.Arrival or Cue.Pop or Cue.Fill or Cue.Point or Cue.Warning){
                begin+=Mathf.Max(0,now-previousTime-.055f);
                previousTime=now;
            }
            float age=now-begin;
            if(age<0)return;
            if(age>=seconds){
                if(cue==Cue.Down){Sample(1);return;}
                if(cue==Cue.Attention){Sample(1);begin=Time.unscaledTime+interval;return;}
                Finish();
                return;
            }
            Sample(age/seconds);
        }

        void Finish()
        {
            enabled=false;
            if(cue!=Cue.Exit)return;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        static float Settle(float t,float spring)
        {
            float u=1-t;
            return u*u*((1+spring)*u-spring);
        }

        void Sample(float t)
        {
            float s=1;
            Vector2 shift=Vector2.zero;
            switch(cue){
                case Cue.Arrival:
                    s=1+(from-1)*Settle(t,1.15f);
                    shift=offset*Settle(t,.48f);
                    if(fade)fade.alpha=opacity*(1-.8f*Settle(t,0));
                    break;
                case Cue.Exit:
                    fade.alpha=exitOpacity*(1-t*t);
                    shift=offset*t*t;
                    break;
                case Cue.Fill:
                    s=Mathf.Lerp(.001f,1,1-Settle(t,0));
                    break;
                case Cue.Point:
                    float reach=Mathf.Sin(Mathf.PI*t);
                    shift=offset*(reach*reach);
                    break;
                case Cue.Warning:
                    shift=offset*(Mathf.Sin(t*4*Mathf.PI)*(1-t)*(1-t));
                    break;
                case Cue.Down:
                    s=Mathf.Lerp(1-strength,from,(1-t)*(1-t));
                    break;
                case Cue.Release:
                    s=1+(from-1)*Settle(t,1.82f);
                    break;
                default:
                    float wave=Mathf.Sin(Mathf.PI*t);
                    s=1+from*wave*wave;
                    if(cue==Cue.Attention)shift.y=wave*wave*2;
                    break;
            }
            // Refresh the rest pose when fitting a safe area, recycling a control or reflowing a list.
            if(PositionChanged())origin=rect.anchoredPosition;
            if(rect.localScale!=writtenScale)scale=rect.localScale;
            writtenScale=scale*s;
            if(cue==Cue.Fill){
                writtenScale.y=scale.y;writtenScale.z=scale.z;
                writtenPosition=origin+Vector2.right*(rect.rect.xMin*scale.x*(1-s));
            }
            else writtenPosition=origin+shift+(Vector2)Vector3.Scale(rect.rect.center,scale)*(1-s);
            rect.localScale=writtenScale;
            rect.anchoredPosition=writtenPosition;
            writtenPosition=rect.anchoredPosition;
            if(hit){
                Vector2 d=hit.rectTransform.rect.size*(.5f*(1-1/s));
                hit.raycastPadding=padding+new Vector4(d.x,d.y,d.x,d.y);
            }
        }

        // Unity converts through local coordinates when the anchors are off-centre.
        // Sub-pixel rounding is not a layout change and must never accumulate as new motion.
        bool PositionChanged()=>(rect.anchoredPosition-writtenPosition).sqrMagnitude>.0001f;

        void Restore()
        {
            if(!posed)return;
            if(rect && !PositionChanged())rect.anchoredPosition=origin;
            if(rect && rect.localScale==writtenScale)rect.localScale=scale;
            if(hit)hit.raycastPadding=padding;
            hit=null;
            if(fade)fade.alpha=opacity;
            fade=null;
            posed=false;
        }

        void OnDisable()=>Restore();
    }
}
