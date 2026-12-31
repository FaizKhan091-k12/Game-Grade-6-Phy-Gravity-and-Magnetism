using System.Collections;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace EightGravities.EditorTools
{
    /// <summary>
    /// Visits places by itself in play mode, takes a picture of each and measures whether panels touch each other.
    /// Stops: map, map:3, w3, w3:air, w3:done, maths, log, help, finale, finale:air, finale:done, summary, wait:2, size:1280x720.
    /// </summary>
    public static class JourneyTour
    {
        static StringBuilder report;
        static string folder, prefix;

        public static void Begin(string file, string shots, string name, string stops)
        {
            if (!Application.isPlaying) { File.WriteAllText(file, "END not playing"); return; }
            report = new StringBuilder();
            folder = shots; prefix = name;
            Object.FindFirstObjectByType<Mission>().StartCoroutine(Run(file, stops.Split(',')));
        }

        static IEnumerator Run(string file, string[] stops)
        {
            var mission = Object.FindFirstObjectByType<Mission>();
            var hud = Object.FindFirstObjectByType<Hud>();
            foreach (string stop in stops)
            {
                string[] part = stop.Split(':');
                string what = part[0], how = part.Length > 1 ? part[1] : "";
                float limit = Time.unscaledTime + 12f;
                IEnumerator Settled() { while ((mission.Travelling || mission.Leap.Busy) && Time.unscaledTime < limit) yield return null; }
                if (what == "size")
                {
                    int w = int.Parse(how.Split('x')[0]), h = int.Parse(how.Split('x')[1]);
                    GameDevTools.SetGameViewSize(w, h);
                    while ((Screen.width != w || Screen.height != h) && Time.unscaledTime < limit) yield return null;
                    yield return new WaitForSeconds(.3f);
                    continue;
                }
                if (what == "wait") { yield return new WaitForSeconds(float.Parse(how, System.Globalization.CultureInfo.InvariantCulture)); continue; }
                if (what == "all") // everything measured, without playing
                {
                    var f = typeof(Mission).GetField("measured", BindingFlags.NonPublic | BindingFlags.Instance);
                    var m = (bool[])f.GetValue(mission);
                    for (int i = 0; i < 8; i++) m[i] = true;
                    typeof(Mission).GetProperty("MeasuredCount").SetValue(mission, 8);
                    continue;
                }
                if (what == "ring") { mission.SetRing(float.Parse(how, System.Globalization.CultureInfo.InvariantCulture)); continue; }
                if (what == "push") { mission.SetPush(float.Parse(how, System.Globalization.CultureInfo.InvariantCulture)); continue; }

                bool still = false;
                if (what == "map")
                {
                    if (mission.Place == Place.Title) mission.Begin(); else mission.OpenMap();
                    yield return Settled();
                    mission.Choose(how == "" ? -1 : int.Parse(how));
                }
                else if (what[0] == 'w')
                {
                    int world = what[1] - '0';
                    mission.Travel(world);
                    yield return Settled();
                    if (how != "") { yield return null; hud.PressJump(); }
                    if (how == "air") { while (!(mission.Leap.Now == Leap.Stage.Air && mission.Leap.Time > mission.Leap.Jump.Duration * .45f) && Time.unscaledTime < limit) yield return null; still = true; }
                    if (how == "done") yield return Settled();
                }
                else if (what == "maths" && !hud.MathsOpen || what == "log" && hud.MathsOpen) hud.ToggleMaths();
                else if (what == "help") hud.ToggleHelp();
                else if (what == "finale" || what == "summary")
                {
                    mission.OpenFinale();
                    yield return Settled();
                    var finale = Object.FindFirstObjectByType<Finale>();
                    if (how != "" || what == "summary") finale.JumpTogether();
                    if (how == "air") { yield return new WaitForSeconds(.62f); still = true; }
                    if (how == "done" || what == "summary") { while (finale.Running) yield return null; if (what == "summary") yield return new WaitForSeconds(3.2f); }
                }
                if (!still) yield return new WaitForSeconds(1.5f);
                string shot = $"{prefix}_{Screen.width}x{Screen.height}_{stop.Replace(':', '-')}";
                string measured = GameDevTools.LayerReport(hud.transform, new[] { "Title", "Help", "Summary" }, new[] { "In a world", "On the map", "In the finale" });
                report.AppendLine(shot + "  " + measured.TrimEnd());
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(folder + "/" + shot + ".png");
                yield return null; yield return null; yield return null;

                if (what == "help") hud.ToggleHelp();
            }
            report.AppendLine("END");
            File.WriteAllText(file, report.ToString());
        }
    }
}
