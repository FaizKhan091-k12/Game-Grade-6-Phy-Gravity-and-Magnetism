using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace EightGravities
{
    /// <summary>
    /// Mouse, touch and keyboard. A press belongs to whatever it started on: the interface, the yellow ring, a planet,
    /// or empty space (which turns the camera). Two fingers or the wheel zoom.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public sealed class JourneyInput : MonoBehaviour
    {
        enum Grab { None, Interface, Ring, View }

        [SerializeField] internal Mission mission;
        [SerializeField] internal Cameraman cameraman;
        [SerializeField] internal GuessRing ring;
        [SerializeField] internal StarMap map;
        [SerializeField] internal Finale finale;
        [SerializeField] internal Hud hud;

        const float KeyDelay = 0.35f, KeyInterval = 0.05f, TapSize = 0.012f;

        readonly List<RaycastResult> hits = new List<RaycastResult>();
        PointerEventData probe;
        Grab grab;
        Vector2 last, pressedAt;
        float pinch, nextKey;
        bool moved;

#if UNITY_EDITOR
        // The Editor has a setting that turns the mouse into a finger. That would swallow the wheel and the hover effect.
        bool simulated;

        void KeepRealMouse()
        {
            var simulation = UnityEngine.InputSystem.EnhancedTouch.TouchSimulation.instance;
            if (simulation == null || !simulation.enabled) return;
            UnityEngine.InputSystem.EnhancedTouch.TouchSimulation.Disable();
            simulated = true;
        }

        void OnDisable() { if (simulated) UnityEngine.InputSystem.EnhancedTouch.TouchSimulation.Enable(); }
#endif

        void Update()
        {
#if UNITY_EDITOR
            KeepRealMouse();
#endif
            Keys();
            var pointer = Pointer.current;
            if (pointer == null || mission.Place == Place.Title || Pinching()) return;

            Vector2 position = pointer.position.ReadValue();
            if (pointer.press.wasPressedThisFrame) Press(position);
            else if (pointer.press.isPressed) Drag(position);
            else if (grab != Grab.None) Release(position);
            else Hover(position);

            float wheel = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
            if (Mathf.Abs(wheel) > 0.01f && !OverInterface(position)) cameraman.Zoom(wheel > 0f ? 0.92f : 1.09f);
        }

        void Press(Vector2 position)
        {
            last = pressedAt = position;
            moved = false;
            if (OverInterface(position)) grab = Grab.Interface;
            else if (mission.Place == Place.World && ring.Hit(position, cameraman.Camera)) { grab = Grab.Ring; ring.BeginDrag(position, cameraman.Camera); }
            else grab = Grab.View;
        }

        void Drag(Vector2 position)
        {
            if ((position - pressedAt).magnitude > Screen.height * TapSize) moved = true;
            if (grab == Grab.Ring) ring.Drag(position, cameraman.Camera);
            if (grab == Grab.View && moved) cameraman.Orbit((position - last) / Screen.height);
            last = position;
        }

        void Release(Vector2 position)
        {
            if (grab == Grab.Ring) ring.EndDrag();
            if (grab == Grab.View && !moved && mission.Place == Place.Map) mission.Choose(map.Hit(pressedAt, cameraman.Camera));
            grab = Grab.None;
        }

        void Hover(Vector2 position)
        {
            // A finger does not hover, so only a mouse can light things up.
            bool mouse = Mouse.current != null && Pointer.current == Mouse.current && !OverInterface(position);
            ring.Hovered = mouse && mission.Place == Place.World && ring.Hit(position, cameraman.Camera);
            map.Hovered = mouse && mission.Place == Place.Map ? map.Hit(position, cameraman.Camera) : -1;
        }

        bool Pinching()
        {
            var screen = Touchscreen.current;
            if (screen == null) return false;
            TouchControl a = null, b = null;
            foreach (var touch in screen.touches)
            {
                if (!touch.press.isPressed) continue;
                if (a == null) a = touch; else { b = touch; break; }
            }
            if (b == null) { pinch = 0f; return false; }
            if (grab == Grab.Ring) ring.EndDrag();
            grab = Grab.Interface; // the finger that stays down must not jerk the view
            float distance = Vector2.Distance(a.position.ReadValue(), b.position.ReadValue());
            if (pinch > 0f && distance > 1f) cameraman.Zoom(pinch / distance);
            pinch = distance;
            return true;
        }

        bool OverInterface(Vector2 position)
        {
            var events = EventSystem.current;
            if (events == null) return false;
            hits.Clear();
            probe ??= new PointerEventData(events);
            probe.position = position;
            events.RaycastAll(probe, hits);
            return hits.Count > 0;
        }

        // ------------------------------------------------------------------ keyboard

        void Keys()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.mKey.wasPressedThisFrame) hud.ToggleSound();
            if (mission.Place == Place.Title) { if (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame) mission.Begin(); return; }
            if (keys.hKey.wasPressedThisFrame || hud.HelpOpen && keys.escapeKey.wasPressedThisFrame) { hud.ToggleHelp(); return; }
            if (hud.HelpOpen) return;

            if (keys.rKey.wasPressedThisFrame) mission.Restart();
            for (int i = 0; i < Worlds.Count; i++)
                if (keys[Key.Digit1 + i].wasPressedThisFrame || keys[Key.Numpad1 + i].wasPressedThisFrame) mission.Travel(i);

            bool go = keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame;
            switch (mission.Place)
            {
                case Place.Map:
                    if (go && mission.Chosen >= 0) mission.Travel(mission.Chosen);
                    if (keys.escapeKey.wasPressedThisFrame) mission.Choose(-1);
                    if (keys.rightArrowKey.wasPressedThisFrame) mission.Choose((mission.Chosen + 1) % Worlds.Count);
                    if (keys.leftArrowKey.wasPressedThisFrame) mission.Choose((Mathf.Max(mission.Chosen, 0) + Worlds.Count - 1) % Worlds.Count);
                    break;
                case Place.World:
                    if (go) hud.PressJump();
                    if (keys.escapeKey.wasPressedThisFrame) mission.OpenMap();
                    if (keys.nKey.wasPressedThisFrame) hud.GoOn();
                    if (keys.sKey.wasPressedThisFrame) hud.slowPill.Toggle();
                    if (keys.fKey.wasPressedThisFrame) hud.ToggleMaths();
                    if (Held(keys.upArrowKey)) mission.SetRing(mission.Ring + 0.01f);
                    if (Held(keys.downArrowKey)) mission.SetRing(mission.Ring - 0.01f);
                    if (Held(keys.rightArrowKey)) mission.SetPush(mission.Push + Mission.PushStep);
                    if (Held(keys.leftArrowKey)) mission.SetPush(mission.Push - Mission.PushStep);
                    break;
                case Place.Finale:
                    if (go) finale.JumpTogether();
                    if (keys.escapeKey.wasPressedThisFrame) mission.OpenMap();
                    if (keys.sKey.wasPressedThisFrame) hud.slowPill.Toggle();
                    break;
            }
        }

        bool Held(KeyControl key)
        {
            if (key.wasPressedThisFrame) { nextKey = Time.unscaledTime + KeyDelay; return true; }
            if (!key.isPressed || Time.unscaledTime < nextKey) return false;
            nextKey = Time.unscaledTime + KeyInterval;
            return true;
        }
    }
}
