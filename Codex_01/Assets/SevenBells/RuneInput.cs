using UnityEngine;
using UnityEngine.EventSystems;

namespace SevenBells
{
    public sealed class RuneInput : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IInitializePotentialDragHandler
    {
        public SevenBellsGame game;
        public int index;
        const float DirectionThreshold=.14f, SwapThreshold=.44f;
        int pointer, version=-1, neighbour;
        Vector2 press, direction;
        float progress;
        RectTransform Board => (RectTransform)transform.parent;

        public void OnInitializePotentialDrag(PointerEventData e){e.useDragThreshold=false;}
        public void OnPointerDown(PointerEventData e){
            if(e.button!=PointerEventData.InputButton.Left ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(Board,e.position,e.pressEventCamera,out var local) ||
                !game.BeginBoardGesture(e.pointerId))return;
            press=local;pointer=e.pointerId;version=game.hud.InputVersion;
            direction=Vector2.zero;neighbour=-1;progress=0;
        }
        bool Owns(PointerEventData e)=>version>=0 && version==game.hud.InputVersion && pointer==e.pointerId;
        void Track(PointerEventData e){
            if(!game.ReadyForMove || !RectTransformUtility.ScreenPointToLocalPointInRectangle(Board,e.position,e.pressEventCamera,out var pos))return;
            var tiles=game.tiles;
            Vector2 start=tiles[0].rectTransform.anchoredPosition;
            float dx=tiles[1].rectTransform.anchoredPosition.x-start.x;
            float dy=tiles[RuneBoard.Width].rectTransform.anchoredPosition.y-start.y;
            Vector2 delta=new Vector2((pos.x-press.x)/dx,(pos.y-press.y)/dy);
            if(direction==Vector2.zero){
                float x=Mathf.Abs(delta.x),y=Mathf.Abs(delta.y);
                if(Mathf.Max(x,y)<DirectionThreshold || (Mathf.Abs(x-y)<.04f && Mathf.Max(x,y)<.36f))return;
                direction=x>=y?new Vector2(Mathf.Sign(delta.x),0):new Vector2(0,Mathf.Sign(delta.y));
                int candidate=index+(int)direction.x+(int)direction.y*RuneBoard.Width;
                if(RuneBoard.Adjacent(index,candidate))neighbour=candidate;
            }
            progress=Mathf.Clamp01(Vector2.Dot(delta,direction));
            if(neighbour>=0)game.Drag(index,neighbour,progress);
        }
        public void OnDrag(PointerEventData e){if(Owns(e))Track(e);}
        public void OnPointerUp(PointerEventData e){
            if(!Owns(e))return;
            Track(e);version=-1;game.EndBoardGesture(pointer);
            if(direction==Vector2.zero)game.Release(index,-1);
            else if(neighbour>=0 && progress>=SwapThreshold)game.TryMove(index,neighbour);
            else game.RetractDrag();
        }
        void OnDisable(){
            if(version>=0 && game && game.hud && version==game.hud.InputVersion)game.hud.CancelBoardInput();
            version=-1;
        }
    }
}
