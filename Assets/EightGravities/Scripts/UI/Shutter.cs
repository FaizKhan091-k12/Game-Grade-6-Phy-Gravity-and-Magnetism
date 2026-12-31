using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace EightGravities
{
    /// <summary>The way from one place to the next: a disc in the colour of the planet grows over the picture and fades away.</summary>
    public sealed class Shutter : MonoBehaviour
    {
        [SerializeField] internal Mission mission;
        [SerializeField] internal Cameraman cameraman;
        [SerializeField] internal StarMap map;
        [SerializeField] internal Image disc;

        RectTransform canvas;

        void Awake()
        {
            canvas = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
            disc.enabled = false;
        }

        void OnEnable() => mission.Departing += Cover;
        void OnDisable() => mission.Departing -= Cover;

        void Cover()
        {
            var (place, world) = mission.Next;
            Color ink = place == Place.World ? Worlds.Get(world).Accent : mission.Place == Place.World ? Worlds.Get(mission.World).Accent : Palette.Dusk;
            Vector2 from = Vector2.zero;
            // From the map the disc starts as the planet itself.
            if (mission.Place == Place.Map && place == Place.World)
            {
                Vector3 view = cameraman.Camera.WorldToViewportPoint(map.PlaceOf(world));
                from = new Vector2((view.x - 0.5f) * canvas.rect.width, (view.y - 0.5f) * canvas.rect.height);
            }
            float whole = 2f * (canvas.rect.size.magnitude * 0.5f + from.magnitude) * 1.05f;
            var rect = disc.rectTransform;
            rect.anchoredPosition = from;
            rect.sizeDelta = Vector2.one * whole;
            rect.localScale = Vector3.zero;
            disc.color = ink;
            disc.raycastTarget = true;
            disc.enabled = true;
            DOTween.Sequence().SetUpdate(true).SetLink(gameObject)
                .Append(rect.DOScale(1f, 0.5f).SetEase(Ease.InCubic))
                .AppendCallback(mission.Arrive)
                .AppendInterval(0.1f)
                .Append(disc.DOFade(0f, 0.5f).SetEase(Ease.InOutSine))
                .OnComplete(() => { disc.enabled = disc.raycastTarget = false; mission.Settle(); });
        }
    }
}
