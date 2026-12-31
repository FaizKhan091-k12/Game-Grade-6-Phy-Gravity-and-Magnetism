using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EightGravities
{
    /// <summary>A button that stays pressed: slow motion and the two tabs.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class TogglePill : MonoBehaviour
    {
        [SerializeField] internal Image back, icon;
        [SerializeField] internal TextMeshProUGUI label;
        [SerializeField] internal Color accent = Color.white, rest = Color.black;
        [SerializeField] internal bool on;

        /// <summary>Set for one of several choices: a press can switch it on but not off.</summary>
        [SerializeField] internal bool choice;

        public event Action<bool> Changed;
        public bool On => on;

        void Awake() => GetComponent<Button>().onClick.AddListener(Toggle);
        void Start() => Apply();

        public void Toggle() { Show(choice || !on); Changed?.Invoke(on); }

        /// <summary>Changes only the picture.</summary>
        public void Show(bool value) { on = value; Apply(); }

        internal void Apply()
        {
            back.color = on ? accent : rest;
            Color ink = on ? Palette.Night : Palette.Cream;
            if (icon != null) icon.color = ink;
            if (label != null) label.color = ink;
        }
    }
}
