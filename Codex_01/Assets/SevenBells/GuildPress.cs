using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SevenBells
{
    // Only observe presses. Leave click delivery, dragging, repeat guards and navigation to uGUI.
    [DisallowMultipleComponent]
    internal sealed class GuildPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IPointerExitHandler, ISubmitHandler
    {
        Button source;
        RectTransform visual;
        Graphic zone;
        int? pointer;
        static int lastFrame=-1;
        static Vector3 lastPoint;
        internal static Vector2 Origin(RectTransform root)=>lastFrame==Time.frameCount
            ? (Vector2)root.InverseTransformPoint(lastPoint):Vector2.down*145;
        void Remember()
        {
            lastFrame=Time.frameCount;
            lastPoint=visual.TransformPoint(visual.rect.center);
        }

        internal static void Bind(Button button,RectTransform visual=null)
        {
            if(!button || button.TryGetComponent<GuildPress>(out _))return;
            var press=button.gameObject.AddComponent<GuildPress>();
            press.source=button;
            press.visual=visual?visual:(RectTransform)button.transform;
            press.zone=button.GetComponent<Graphic>();
            if(!press.zone && button.targetGraphic && button.targetGraphic.transform.IsChildOf(button.transform))
                press.zone=button.targetGraphic;
        }

        public void OnPointerDown(PointerEventData data)
        {
            if(pointer.HasValue || data.button!=PointerEventData.InputButton.Left || !source.IsInteractable())return;
            pointer=data.pointerId;
            GuildMotion.Touch(visual,true,zone);
        }

        void Release(int id)
        {
            if(pointer!=id)return;
            pointer=null;
            GuildMotion.Touch(visual,false,zone);
        }

        public void OnPointerUp(PointerEventData data)
        {
            if(pointer==data.pointerId)Remember();
            Release(data.pointerId);
        }
        public void OnPointerExit(PointerEventData data)=>Release(data.pointerId);
        public void OnSubmit(BaseEventData data)
        {
            if(source && source.IsInteractable()){Remember();GuildMotion.Touch(visual,false,zone);}
        }
        void OnDisable()
        {
            if(pointer.HasValue)GuildMotion.Stop(visual);
            pointer=null;
        }
    }
}
