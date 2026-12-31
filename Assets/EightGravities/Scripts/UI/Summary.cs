using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EightGravities
{
    /// <summary>The last page: what the eight jumps have shown.</summary>
    public sealed class Summary : MonoBehaviour
    {
        [SerializeField] internal Mission mission;
        [SerializeField] internal Finale finale;
        [SerializeField] internal CanvasGroup group;
        [SerializeField] internal RectTransform card, badge;
        [SerializeField] internal TextMeshProUGUI highest, lowest, home, guess, guessTitle;
        [SerializeField] internal Button again, explore, startOver;

        Tween waiting;

        public bool Open { get; private set; }

        void Awake()
        {
            Hud.Hide(group);
            again.onClick.AddListener(() => { Close(); finale.JumpTogether(); });
            explore.onClick.AddListener(() => { Close(); mission.OpenMap(); });
            startOver.onClick.AddListener(() => { Close(); mission.Restart(); });
        }

        void OnEnable() { finale.Finished += OnFinished; finale.Began += Close; mission.Departing += Close; }
        void OnDisable() { finale.Finished -= OnFinished; finale.Began -= Close; mission.Departing -= Close; }

        // The picture of the eight results stays for a moment before the page covers it.
        void OnFinished() => waiting = DOVirtual.DelayedCall(2.4f, Show).SetLink(gameObject);

        void Show()
        {
            Open = true;
            highest.text = $"{mission.JumpOn(0).Peak:0.00} m";
            lowest.text = $"{mission.JumpOn(4).Peak:0.00} m";
            home.text = $"{mission.JumpOn(Worlds.Earth).Peak:0.00} m";
            int best = -1;
            for (int i = 0; i < Worlds.Count; i++) if (!float.IsNaN(mission.Miss(i)) && (best < 0 || Mathf.Abs(mission.Miss(i)) < Mathf.Abs(mission.Miss(best)))) best = i;
            guessTitle.text = best < 0 ? "No guesses" : $"Best guess: {Worlds.Get(best).Name}";
            guess.text = best < 0 ? "–" : Mathf.Abs(mission.Miss(best)) <= Mission.SpotOn ? "Spot on" : $"{Mathf.Abs(mission.Miss(best)):0.00} m off";
            Hud.Show(group, true);
            card.localScale = Vector3.one * 0.94f;
            card.DOScale(1f, 0.4f).SetEase(Ease.OutBack).SetLink(gameObject);
            badge.localScale = Vector3.zero;
            badge.localRotation = Quaternion.Euler(0f, 0f, -40f);
            badge.DOScale(1f, 0.55f).SetDelay(0.2f).SetEase(Ease.OutBack).SetLink(gameObject);
            badge.DOLocalRotate(new Vector3(0f, 0f, 8f), 0.55f).SetDelay(0.2f).SetEase(Ease.OutBack).SetLink(gameObject);
        }

        void Close()
        {
            waiting?.Kill();
            if (!Open) return;
            Open = false;
            Hud.Show(group, false);
        }
    }
}
