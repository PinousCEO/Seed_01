using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SevenBells
{
    // The pool and quantity buttons own selection. This surface only dispatches a letter.
    public sealed class WindMailGesture : Selectable, IDragHandler, IBeginDragHandler, IEndDragHandler, ISubmitHandler, ICancelHandler
    {
        public Action<Vector2> aim;
        public Action launch;
        int? pointer;
        Vector2 origin, offset, velocity, downOffset;
        bool returning;
        void Update()
        {
            if(!returning)return;
            offset=Vector2.SmoothDamp(offset,Vector2.zero,ref velocity,.075f,Mathf.Infinity,Time.unscaledDeltaTime);
            if(offset.sqrMagnitude<.04f){returning=false;offset=Vector2.zero;}
            aim?.Invoke(offset);
        }

        bool Local(PointerEventData e, out Vector2 p) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,e.position,e.pressEventCamera,out p);

        public override void OnPointerDown(PointerEventData e)
        {
            if(pointer.HasValue || !IsInteractable() || e.button!=PointerEventData.InputButton.Left || !Local(e,out origin))return;
            base.OnPointerDown(e);
            downOffset=offset;returning=false;velocity=Vector2.zero;
            pointer=e.pointerId;
        }
        public void OnBeginDrag(PointerEventData e) => OnDrag(e);
        public void OnDrag(PointerEventData e)
        {
            if(pointer==e.pointerId && Local(e,out var point)){
                offset=Vector2.ClampMagnitude(point-origin+downOffset,140);aim?.Invoke(offset);
            }
        }
        public override void OnPointerUp(PointerEventData e)
        {
            if(pointer!=e.pointerId)return;
            base.OnPointerUp(e);
            pointer=null;
            if(IsInteractable() && Local(e,out var p)){
                var d=p-origin;
                if(d.y>=74 && d.y>Mathf.Abs(d.x)*.9f){launch?.Invoke();return;}
            }
            Cancel();
        }
        public void OnEndDrag(PointerEventData e) { if(pointer==e.pointerId)Cancel(); }
        public void OnSubmit(BaseEventData e){if(IsInteractable()){Cancel();launch?.Invoke();}}
        public void OnCancel(BaseEventData e)=>Cancel();
        void OnApplicationFocus(bool focused){if(!focused)Cancel();}
        void OnApplicationPause(bool paused){if(paused)Cancel();}
        void Cancel(){pointer=null;returning=offset.sqrMagnitude>0;}
        protected override void OnDisable(){pointer=null;returning=false;offset=velocity=Vector2.zero;aim?.Invoke(offset);base.OnDisable();}
    }
}
