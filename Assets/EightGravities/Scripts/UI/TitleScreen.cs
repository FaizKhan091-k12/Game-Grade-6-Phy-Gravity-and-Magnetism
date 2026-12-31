using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace EightGravities
{
    /// <summary>The words of the opening picture. Start, Enter or Space begins.</summary>
    public sealed class TitleScreen : MonoBehaviour
    {
        [SerializeField] internal Mission mission;
        [SerializeField] internal CanvasGroup group;
        [SerializeField] internal Button start;
        [SerializeField] internal RectTransform[] entrance;

        void Awake() => start.onClick.AddListener(mission.Begin);
        void OnEnable() => mission.Arrived += OnArrived;
        void OnDisable() => mission.Arrived -= OnArrived;
        void OnArrived() => gameObject.SetActive(false);

        void Start()
        {
            for (int i = 0; i < entrance.Length; i++)
            {
                var item = entrance[i];
                var fade = item.GetComponent<CanvasGroup>();
                Vector2 home = item.anchoredPosition;
                item.anchoredPosition = home + Vector2.down * 50f;
                fade.alpha = 0f;
                item.DOAnchorPos(home, 0.7f).SetDelay(0.25f + i * 0.12f).SetEase(Ease.OutCubic).SetLink(gameObject);
                fade.DOFade(1f, 0.5f).SetDelay(0.25f + i * 0.12f).SetLink(gameObject);
            }
        }
    }
}
