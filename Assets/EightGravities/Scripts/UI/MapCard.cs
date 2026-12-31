using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EightGravities
{
    /// <summary>What is known about the picked planet, with the button that lands there; and the finale button when all are done.</summary>
    public sealed class MapCard : MonoBehaviour
    {
        [SerializeField] internal Mission mission;
        [SerializeField] internal CanvasGroup group, finaleGroup;
        [SerializeField] internal RectTransform card;
        [SerializeField] internal TextMeshProUGUI title, gravity, distance, day, warmth, width, note, landLabel;
        [SerializeField] internal Image stripe;
        [SerializeField] internal Button land, close, finaleButton;

        void Awake()
        {
            Hud.Hide(group);
            Hud.Hide(finaleGroup);
            land.onClick.AddListener(() => { if (mission.Chosen >= 0) mission.Travel(mission.Chosen); });
            close.onClick.AddListener(() => mission.Choose(-1));
            finaleButton.onClick.AddListener(mission.OpenFinale);
        }

        void OnEnable() => mission.ChosenChanged += Write;
        void OnDisable() => mission.ChosenChanged -= Write;

        void Write()
        {
            int i = mission.Chosen;
            Hud.Show(group, i >= 0);
            Hud.Show(finaleGroup, i < 0 && mission.Complete);
            if (i < 0) return;
            var world = Worlds.Get(i);
            title.text = world.Name.ToUpperInvariant();
            title.color = stripe.color = world.Accent;
            gravity.text = $"{world.Gravity:0.00}<size=50%> m/s²";
            distance.text = world.Distance;
            day.text = world.Day;
            warmth.text = world.Warmth;
            width.text = world.Width;
            note.text = world.Note;
            landLabel.text = world.Ground ? "LAND HERE" : "FLY THERE";
            card.DOKill();
            card.localScale = Vector3.one * 0.97f;
            card.DOScale(1f, 0.28f).SetEase(Ease.OutBack).SetLink(gameObject);
        }
    }
}
