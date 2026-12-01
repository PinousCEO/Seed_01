using System;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed class SettingsVolumeSlider : Slider
    {
        internal Action Finished;
        public override void OnPointerUp(PointerEventData e)
        {
            base.OnPointerUp(e);
            if (e.button == PointerEventData.InputButton.Left) Finished?.Invoke();
        }
        public override void OnMove(AxisEventData e)
        {
            float before = value;
            base.OnMove(e);
            if (value != before) Finished?.Invoke();
        }
    }
}
