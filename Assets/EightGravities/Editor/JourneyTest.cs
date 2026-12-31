using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace EightGravities.EditorTools
{
    /// <summary>
    /// Plays the game with a virtual mouse or finger and a virtual keyboard, the way a player would, and writes what
    /// worked to a file. Start play mode on the title screen first.
    /// </summary>
    public static class JourneyTest
    {
        public enum Part { Journey, Controls, Keys }

        static StringBuilder log;
        static Mouse mouse;
        static Touchscreen touch;
        static Keyboard keys;
        static Mission mission;
        static Hud hud;
        static Cameraman cameraman;
        static GuessRing ring;
        static StarMap map;
        static Finale finale;
        static MapCard card;
        static Summary summary;
        static FlightLog list;
        static Sound sound;
        static int failures;
        static bool finger;
        static Action cleanUp;

        // Play mode can be stopped in the middle of a run, and then the coroutine never gets to its end.
        [InitializeOnLoadMethod]
        static void Watch() => EditorApplication.playModeStateChanged += state => { if (state == PlayModeStateChange.ExitingPlayMode) CleanUp(); };

        static void CleanUp() { cleanUp?.Invoke(); cleanUp = null; }

        public static void Run(string file, bool withFinger, Part part)
        {
            if (!Application.isPlaying) { File.WriteAllText(file, "END not playing"); return; }
            finger = withFinger;
            log = new StringBuilder();
            failures = 0;
            CleanUp();
            mission = Find<Mission>(); hud = Find<Hud>(); cameraman = Find<Cameraman>(); ring = Find<GuessRing>(); map = Find<StarMap>(); finale = Find<Finale>();
            card = Find<MapCard>(); summary = Find<Summary>(); list = Find<FlightLog>(); sound = Find<Sound>();
            mission.StartCoroutine(Guard(part == Part.Journey ? TheJourney() : part == Part.Controls ? Controls() : Keyboard_(), file));
        }

        static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);

        static IEnumerator Guard(IEnumerator run, string file)
        {
            var settings = InputSystem.settings;
            var editor = settings.editorInputBehaviorInPlayMode;
            var background = settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            // The real mouse and keyboard of the person at the computer must not get in between.
            var resting = new List<InputDevice>();
            foreach (var device in InputSystem.devices) if ((device is Pointer || device is Keyboard) && device.enabled && !device.name.StartsWith("Simulated")) resting.Add(device);
            foreach (var device in resting) if (device.added) InputSystem.DisableDevice(device);
            keys = InputSystem.AddDevice<Keyboard>("JourneyTestKeys");
            if (finger) touch = InputSystem.AddDevice<Touchscreen>("JourneyTestTouch"); else mouse = InputSystem.AddDevice<Mouse>("JourneyTestMouse");
            InputDevice pointer = finger ? (InputDevice)touch : mouse;
            Background(keys);
            Background(pointer);
            // When the window loses or gets the focus, Unity switches the real devices on again. Then their events are dropped.
            Action<InputEventPtr, InputDevice> onlyOurs = (e, device) => { if (device != keys && device != pointer) e.handled = true; };
            InputSystem.onEvent += onlyOurs;
            cleanUp = () =>
            {
                InputSystem.onEvent -= onlyOurs;
                InputSystem.RemoveDevice(keys);
                InputSystem.RemoveDevice(pointer);
                foreach (var device in resting) if (device.added) InputSystem.EnableDevice(device);
                settings.editorInputBehaviorInPlayMode = editor;
                settings.backgroundBehavior = background;
            };
            var stack = new Stack<IEnumerator>();
            stack.Push(run);
            while (stack.Count > 0)
            {
                object step = null;
                try { if (!stack.Peek().MoveNext()) { stack.Pop(); continue; } step = stack.Peek().Current; }
                catch (Exception e) { log.AppendLine("FAIL  exception " + e); failures++; break; }
                if (step is IEnumerator inner) { stack.Push(inner); continue; }
                yield return step;
            }
            CleanUp();
            log.AppendLine(failures == 0 ? "END all passed" : "END " + failures + " failed");
            File.WriteAllText(file, log.ToString());
        }

        /// <summary>Unity switches devices off while its window has no focus, unless they say that they work in the background.</summary>
        static void Background(InputDevice device)
        {
            var field = typeof(InputDevice).GetField("m_DeviceFlags", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            int flags = Convert.ToInt32(field.GetValue(device));
            foreach (string name in new[] { "CanRunInBackground", "CanRunInBackgroundHasBeenQueried" }) flags |= Convert.ToInt32(Enum.Parse(field.FieldType, name));
            field.SetValue(device, Enum.ToObject(field.FieldType, flags));
            InputSystem.EnableDevice(device);
        }

        static void Check(string what, bool ok, string detail = "")
        {
            log.AppendLine((ok ? "ok    " : "FAIL  ") + what + (detail == "" ? "" : "  [" + detail + "]"));
            if (!ok && failures++ == 0) log.AppendLine("      " + Situation());
        }

        static string Situation()
        {
            var events = EventSystem.current;
            Vector2 at = Pointer.current != null ? Pointer.current.position.ReadValue() : default;
            var hits = new List<RaycastResult>();
            events?.RaycastAll(new PointerEventData(events) { position = at }, hits);
            return $"place {mission.Place} {mission.World}, chosen {mission.Chosen}, travelling {mission.Travelling}, leap {mission.Leap.Now}, help {hud.HelpOpen}, ring {mission.Ring}, push {mission.Push}, pointer {Pointer.current?.name} at {at} over [{string.Join(", ", hits.ConvertAll(h => h.gameObject.name))}]";
        }

        // ------------------------------------------------------------------ devices

        static void Point(Vector2 at, bool down, Vector2 scroll = default) =>
            InputSystem.QueueStateEvent(mouse, new MouseState { position = at, scroll = scroll }.WithButton(MouseButton.Left, down));

        static void Finger(int id, Vector2 at, TouchPhase phase) => InputSystem.QueueStateEvent(touch, new TouchState { touchId = id, position = at, phase = phase });

        static IEnumerator Down(Vector2 at)
        {
            if (finger) { Finger(1, at, TouchPhase.Began); yield return null; yield return null; yield break; }
            Point(at, false); yield return null; yield return null;
            Point(at, true); yield return null; yield return null;
        }

        static IEnumerator Up(Vector2 at)
        {
            if (finger) Finger(1, at, TouchPhase.Ended); else Point(at, false);
            yield return null; yield return null;
        }

        static IEnumerator Click(Vector2 at) { yield return Down(at); yield return Up(at); yield return new WaitForSeconds(.1f); }
        static IEnumerator Click(Component c) => Click(At(c));

        static IEnumerator Drag(Vector2 from, Vector2 to, int steps = 14)
        {
            yield return Down(from);
            for (int i = 1; i <= steps; i++)
            {
                Vector2 at = Vector2.Lerp(from, to, i / (float)steps);
                if (finger) Finger(1, at, TouchPhase.Moved); else Point(at, true);
                yield return null;
            }
            yield return null;
            yield return Up(to);
        }

        static IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keys, new KeyboardState(key)); yield return null; yield return null;
            InputSystem.QueueStateEvent(keys, new KeyboardState()); yield return null; yield return null;
        }

        static Vector2 At(Component c) => ((RectTransform)c.transform).TransformPoint(((RectTransform)c.transform).rect.center);
        static Vector2 On(Vector3 world) => cameraman.Camera.WorldToScreenPoint(world);
        static IEnumerator WaitFor(Func<bool> condition, float limit) { float end = Time.time + limit; while (!condition() && Time.time < end) yield return null; }
        static IEnumerator Settled() { yield return WaitFor(() => !mission.Travelling, 8f); yield return new WaitForSeconds(1.2f); }
        static SliderControl Dialled(Dial d) => Array.Find(UnityEngine.Object.FindObjectsByType<SliderControl>(FindObjectsInactive.Include, FindObjectsSortMode.None), c => c.dial == d);
        static bool Near(float a, float b, float by = .006f) => Mathf.Abs(a - b) < by;

        static IEnumerator Start_()
        {
            var title = Find<TitleScreen>();
            Check("title screen is there", title.gameObject.activeInHierarchy && mission.Place == Place.Title);
            // On purpose while the astronaut is in the air: START has to work at every moment.
            yield return WaitFor(() => mission.Leap.Now == Leap.Stage.Air, 6f);
            yield return Click(title.start);
            yield return Settled();
            Check("START leads to the map", mission.Place == Place.Map && !title.gameObject.activeInHierarchy);
        }

        static IEnumerator JumpAndLand()
        {
            yield return Click(hud.jumpButton);
            Check("JUMP starts a jump", mission.Leap.Busy);
            yield return WaitFor(() => !mission.Leap.Busy, 15f);
            yield return null; yield return null;
        }

        // ------------------------------------------------------------------ the whole journey, twice

        static IEnumerator TheJourney()
        {
            yield return Start_();
            for (int round = 1; round <= 2; round++)
            {
                Check($"round {round}: nothing measured at the start", mission.MeasuredCount == 0 && Near(mission.Push, 3f) && Near(mission.Ring, .5f) && list.rows[0].height.text == "–", list.rows[0].height.text);
                yield return Click(On(map.PlaceOf(4)));
                yield return new WaitForSeconds(.8f);
                Check("a press on Jupiter opens its card", mission.Chosen == 4 && card.group.alpha > .9f && card.title.text == "JUPITER", "chosen " + mission.Chosen);
                yield return Click(card.close);
                yield return new WaitForSeconds(1.2f);
                Check("the cross closes the card", mission.Chosen == -1 && card.group.alpha < .1f);
                yield return Click(On(map.PlaceOf(0)));
                yield return new WaitForSeconds(1f);
                yield return Click(card.land);
                yield return Settled();
                Check("LAND HERE leads to Mercury", mission.Place == Place.World && mission.World == 0 && hud.worldName.text == "MERCURY");

                Vector2 from = On(ring.Grip), to = On(ring.Grip + Vector3.up * .74f);
                yield return Drag(from, to);
                Check("the grip pulls the ring", Near(mission.Ring, 1.24f, .05f) && mission.Guessed, "ring " + mission.Ring);
                for (int i = 0; i < 30 && !Near(mission.Ring, 1.22f, .004f); i++) yield return Click(mission.Ring < 1.22f ? Dialled(Dial.Guess).plus : Dialled(Dial.Guess).minus);
                Check("− and + set the guess to 1.22 m", Near(mission.Ring, 1.22f), "ring " + mission.Ring);
                yield return JumpAndLand();
                Check("the log has 3.70, 1.22 and 1.62", list.rows[0].gravity.text == "3.70" && list.rows[0].height.text == "1.22" && list.rows[0].time.text == "1.62", list.rows[0].gravity.text + " " + list.rows[0].height.text + " " + list.rows[0].time.text);
                Check("the guess was spot on", Mathf.Abs(mission.Miss(0)) <= Mission.SpotOn, "miss " + mission.Miss(0));

                string[] height = { "1.22", "0.51", "0.46", "1.21", "0.18", "0.43", "0.51", "0.40" }, time = { "1.62", "0.68", "0.61", "1.62", "0.24", "0.57", "0.68", "0.54" };
                for (int w = 1; w < 8; w++)
                {
                    yield return Click(hud.nextButton);
                    yield return Settled();
                    yield return JumpAndLand();
                    Check($"{Worlds.Get(w).Name}: {height[w]} m and {time[w]} s", mission.World == w && list.rows[w].height.text == height[w] && list.rows[w].time.text == time[w], list.rows[w].height.text + " " + list.rows[w].time.text);
                }
                Check("all eight are measured", mission.Complete && hud.nextLabel.text == "FINALE");
                yield return Click(hud.nextButton);
                yield return Settled();
                Check("the button leads to the finale", mission.Place == Place.Finale);
                var order = new List<int>();
                Action<int> note = i => order.Add(i);
                finale.Landed += note;
                yield return Click(hud.togetherButton);
                Check("JUMP TOGETHER starts all eight", finale.Running);
                yield return WaitFor(() => summary.Open, 12f);
                finale.Landed -= note;
                yield return new WaitForSeconds(1f);
                Check("strong gravity lands first", order.Count == 8 && order[0] == 4 && order[7] <= 3 && order.IndexOf(7) == 1, string.Join(" ", order));
                Check("the last page opens with the results", summary.Open && summary.highest.text == "1.22 m" && summary.lowest.text == "0.18 m" && summary.home.text == "0.46 m" && summary.guess.text == "Spot on", $"{summary.highest.text}, {summary.lowest.text}, {summary.home.text}, {summary.guessTitle.text}: {summary.guess.text}");
                yield return Click(summary.again);
                yield return WaitFor(() => !finale.Running && summary.Open, 14f);
                Check("Jump together works again from the last page", summary.Open);
                yield return new WaitForSeconds(1f);
                if (round == 1) { yield return Click(summary.startOver); yield return Settled(); Check("Start again leads back to the map", mission.Place == Place.Map && !summary.Open); continue; }
                yield return Click(summary.explore);
                yield return Settled();
                Check("Back to map keeps the results and offers the finale", mission.Place == Place.Map && mission.MeasuredCount == 8 && card.finaleGroup.alpha > .9f);
                yield return Click(card.finaleButton);
                yield return Settled();
                Check("the map's button leads to the finale", mission.Place == Place.Finale && !finale.Done && !finale.Running);
            }
        }

        // ------------------------------------------------------------------ every other control

        static IEnumerator Controls()
        {
            yield return Start_();
            yield return Click(On(map.PlaceOf(5)));
            yield return new WaitForSeconds(1f);
            yield return Click(card.land);
            yield return Settled();
            Check("landed on Saturn", mission.World == 5);

            yield return Click(hud.mathsTab);
            yield return new WaitForSeconds(.4f);
            Check("The maths opens", hud.MathsOpen && hud.mathsPage.alpha > .9f && hud.logPage.alpha < .1f && hud.heightSum.text.Contains("0.43 m"), hud.heightSum.text.Replace("\n", " / "));
            var push = Dialled(Dial.Push);
            var area = (RectTransform)push.slider.handleRect.parent;
            Vector2 knob = At(push.slider.handleRect), end = area.TransformPoint(new Vector2(area.rect.xMax, 0));
            yield return Drag(knob, new Vector2(end.x + 6f, knob.y), 10);
            Check("the push-off slider goes up to 3.8 m/s", Near(mission.Push, 3.8f), "push " + mission.Push);
            Check("the maths follows", hud.heightSum.text.Contains("0.69 m") && hud.timeSum.text.Contains("0.73 s"), (hud.heightSum.text + " " + hud.timeSum.text).Replace("\n", " / "));
            yield return Click(push.minus);
            Check("− takes one step", Near(mission.Push, 3.7f), "push " + mission.Push);
            Vector2 at = At(push.minus);
            yield return Down(at);
            yield return new WaitForSeconds(1f);
            yield return Up(at);
            Check("holding − keeps going", mission.Push < 3.3f, "push " + mission.Push);
            float stopped = mission.Push;
            yield return new WaitForSeconds(.4f);
            Check("and stops with the release", Near(mission.Push, stopped));
            yield return Click(hud.logTab);
            yield return new WaitForSeconds(.4f);
            Check("Flight log opens again", !hud.MathsOpen && hud.logPage.alpha > .9f);

            yield return Click(hud.slowPill);
            Check("slow motion on", Near(mission.Pace, Mission.SlowPace));
            float began = Time.time;
            yield return JumpAndLand();
            Check("a slow jump takes four times as long", Time.time - began > mission.Leap.Jump.Duration * 3.6f, $"{Time.time - began:0.0} s for {mission.Leap.Jump.Duration:0.00} s");
            yield return Click(hud.slowPill);
            Check("slow motion off", Near(mission.Pace, 1f));

            // During a jump nothing else may happen.
            yield return Click(hud.jumpButton);
            float before = mission.Ring;
            yield return Click(hud.nextButton);
            yield return Click(Dialled(Dial.Guess).plus);
            Check("the other controls rest during a jump", mission.World == 5 && !mission.Travelling && Near(mission.Ring, before));
            yield return WaitFor(() => !mission.Leap.Busy, 8f);

            Vector3 eye = cameraman.transform.position;
            Vector2 empty = new Vector2(Screen.width * .55f, Screen.height * .72f);
            yield return Drag(empty, empty + Vector2.left * Screen.width * .2f);
            yield return new WaitForSeconds(.6f);
            Check("a drag on empty space turns the view", (cameraman.transform.position - eye).magnitude > 1.5f, $"{(cameraman.transform.position - eye).magnitude:0.0} m");
            yield return Drag(empty, empty + Vector2.right * Screen.width * .2f);
            yield return new WaitForSeconds(.6f);
            float away = cameraman.transform.position.magnitude;
            if (finger)
            {
                Vector2 a = empty + Vector2.left * 60f, b = empty + Vector2.right * 60f;
                Finger(1, a, TouchPhase.Began); Finger(2, b, TouchPhase.Began); yield return null; yield return null;
                for (int i = 1; i <= 12; i++) { Finger(1, a + Vector2.left * i * 10f, TouchPhase.Moved); Finger(2, b + Vector2.right * i * 10f, TouchPhase.Moved); yield return null; }
                Finger(1, a + Vector2.left * 120f, TouchPhase.Ended); Finger(2, b + Vector2.right * 120f, TouchPhase.Ended); yield return null; yield return null;
            }
            else for (int i = 0; i < 5; i++) { Point(empty, false, new Vector2(0, 120)); yield return null; Point(empty, false); yield return null; }
            yield return new WaitForSeconds(.8f);
            Check(finger ? "two fingers zoom in" : "the wheel zooms in", cameraman.transform.position.magnitude < away - .8f, $"{away:0.0} to {cameraman.transform.position.magnitude:0.0} m");

            yield return Click(list.rows[3].button);
            yield return Settled();
            Check("a line in the log travels there", mission.World == 3 && mission.Place == Place.World);
            yield return Click(hud.helpButton);
            yield return new WaitForSeconds(.4f);
            Check("Help opens", hud.HelpOpen && hud.help.alpha > .9f);
            yield return Click(hud.jumpButton);
            Check("nothing behind the help page can be pressed", !mission.Leap.Busy);
            yield return Click(hud.closeHelpButton);
            yield return new WaitForSeconds(.4f);
            Check("GOT IT closes it", !hud.HelpOpen && hud.help.alpha < .1f);
            yield return Click(hud.soundButton);
            Check("Sound switches off", sound.Muted && AudioListener.volume < .01f && hud.soundIcon.sprite == hud.soundOff);
            yield return Click(hud.soundButton);
            Check("and on", !sound.Muted && AudioListener.volume > .8f && hud.soundIcon.sprite == hud.soundOn);
            yield return Click(hud.mapButton);
            yield return Settled();
            Check("Map leads to the map", mission.Place == Place.Map);
            yield return Click(On(map.PlaceOf(3)));
            yield return new WaitForSeconds(1f);
            yield return Click(card.land);
            yield return Settled();
            yield return Click(hud.jumpButton);
            yield return Click(hud.resetButton);
            yield return Settled();
            Check("Restart during a jump clears everything", mission.Place == Place.Map && mission.MeasuredCount == 0 && Near(mission.Push, 3f) && Near(mission.Ring, .5f) && !mission.Leap.Busy);
        }

        // ------------------------------------------------------------------ keyboard

        static IEnumerator Keyboard_()
        {
            yield return WaitFor(() => mission.Leap.Now == Leap.Stage.Air, 6f);
            yield return Press(Key.Space);
            yield return Settled();
            Check("Space starts", mission.Place == Place.Map);
            yield return Press(Key.RightArrow); yield return Press(Key.RightArrow);
            Check("the arrows pick planets", mission.Chosen == 1, "chosen " + mission.Chosen);
            yield return Press(Key.Escape);
            Check("Escape lets go", mission.Chosen == -1);
            yield return Press(Key.Digit7);
            yield return Settled();
            Check("7 travels to Uranus", mission.Place == Place.World && mission.World == 6);
            yield return Press(Key.UpArrow);
            Check("up lifts the ring", Near(mission.Ring, .51f), "ring " + mission.Ring);
            yield return Press(Key.RightArrow);
            Check("right adds to the push", Near(mission.Push, 3.1f), "push " + mission.Push);
            yield return Press(Key.F);
            Check("F shows the maths", hud.MathsOpen);
            yield return Press(Key.S);
            Check("S is slow motion", mission.Pace < 1f);
            yield return Press(Key.S);
            yield return Press(Key.Space);
            Check("Space jumps", mission.Leap.Busy);
            yield return WaitFor(() => !mission.Leap.Busy, 8f);
            yield return Press(Key.N);
            yield return Settled();
            Check("N goes on to the next world", mission.World == 7, "world " + mission.World);
            yield return Press(Key.H);
            Check("H opens help", hud.HelpOpen);
            yield return Press(Key.Space);
            Check("Space does not jump behind the help page", !mission.Leap.Busy);
            yield return Press(Key.Escape);
            Check("Escape closes help", !hud.HelpOpen && mission.Place == Place.World && !mission.Travelling);
            yield return Press(Key.M);
            Check("M is sound", sound.Muted);
            yield return Press(Key.M);
            yield return Press(Key.Escape);
            yield return Settled();
            Check("Escape opens the map", mission.Place == Place.Map);
            yield return Press(Key.Digit1);
            yield return Settled();
            yield return Press(Key.R);
            yield return Settled();
            Check("R restarts", mission.Place == Place.Map && mission.MeasuredCount == 0);
        }
    }
}
