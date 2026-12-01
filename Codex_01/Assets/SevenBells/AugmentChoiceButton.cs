using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed class AugmentChoiceButton : Button
    {
        readonly HashSet<int> activePresses = new HashSet<int>();
        int? releasedPointer;

        // A queued reward can reuse this button while another finger is still held.
        public void ResetPresses()
        {
            activePresses.Clear();
            releasedPointer = null;
        }

        protected override void OnDisable()
        {
            ResetPresses();
            base.OnDisable();
        }

        public override void OnPointerDown(PointerEventData eventData)
        {
            base.OnPointerDown(eventData);
            if (eventData.button == PointerEventData.InputButton.Left && IsActive() && IsInteractable())
                activePresses.Add(eventData.pointerId);
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            base.OnPointerUp(eventData);
            if (eventData.button == PointerEventData.InputButton.Left)
                releasedPointer = activePresses.Remove(eventData.pointerId) ? eventData.pointerId : (int?)null;
        }

        public override void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || releasedPointer != eventData.pointerId)
                return;

            releasedPointer = null;
            base.OnPointerClick(eventData);
        }
    }
}
