using UnityEngine;
using UnityEngine.EventSystems;

namespace Arman.PrototypeKit
{
    /// <summary>
    /// Button feedback: grows a little on hover, squashes on press and eases back. It runs on unscaled
    /// time, so it works while the game is paused.
    /// </summary>
    public class ButtonFx
        : MonoBehaviour,
            IPointerEnterHandler,
            IPointerExitHandler,
            IPointerDownHandler,
            IPointerUpHandler
    {
        public const float Hover = 1.06f;
        public const float Press = 0.94f;

        private bool _over;
        private bool _down;

        public void OnPointerEnter(PointerEventData eventData) => _over = true;

        public void OnPointerExit(PointerEventData eventData) => _over = _down = false;

        public void OnPointerDown(PointerEventData eventData) => _down = true;

        public void OnPointerUp(PointerEventData eventData) => _down = false;

        private void OnDisable()
        {
            _over = _down = false;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            var target =
                _down ? Press
                : _over ? Hover
                : 1f;
            var scale = Mathf.Lerp(
                transform.localScale.x,
                target,
                1 - Mathf.Exp(-25 * Time.unscaledDeltaTime)
            );
            if (Mathf.Abs(scale - target) < 0.002f)
            {
                scale = target;
            }

            transform.localScale = new Vector3(scale, scale, 1);
        }
    }
}
