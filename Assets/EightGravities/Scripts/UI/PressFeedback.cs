using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EightGravities
{
    /// <summary>Small scale change and click sound for every button. Resting buttons are drawn faint.</summary>
    public sealed class PressFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] internal float hover = 1.03f;
        [SerializeField] internal bool silent;

        Selectable selectable;
        bool over, down;
        float scale = 1f;

        void Awake() => selectable = GetComponent<Selectable>();
        void OnDisable() { over = down = false; scale = 1f; transform.localScale = Vector3.one; }

        public void OnPointerEnter(PointerEventData _) => over = true;
        public void OnPointerExit(PointerEventData _) => over = down = false;
        public void OnPointerUp(PointerEventData _) => down = false;

        public void OnPointerDown(PointerEventData _)
        {
            if (selectable != null && !selectable.IsInteractable()) return;
            down = true;
            if (!silent) Sound.Click();
        }

        void Update()
        {
            bool usable = selectable == null || selectable.IsInteractable();
            float wanted = !usable ? 1f : down ? 0.95f : over ? hover : 1f;
            if (Mathf.Approximately(scale, wanted)) return;
            scale = Mathf.MoveTowards(scale, wanted, Time.unscaledDeltaTime * 1.4f);
            transform.localScale = Vector3.one * scale;
        }
    }
}
