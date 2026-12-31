using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static EightGravities.EditorTools.LookKit;

namespace EightGravities.EditorTools
{
    /// <summary>The interface: night-blue panels around a free middle, designed on 1920 × 1080.</summary>
    public static partial class JourneyBuilder
    {
        const float Edge = 24f, TopHeight = 92f, DeckHeight = 132f, SideWidth = 400f, CardWidth = 470f, Gap = 14f;
        const float ButtonWidth = 104f, ButtonsWidth = 3 * ButtonWidth + 24f, UnderTop = Edge + TopHeight + Gap;

        static readonly Vector2 Middle = V(.5f, .5f), Top = V(.5f, 1), Bottom = V(.5f, 0), Left = V(0, .5f), Right = V(1, .5f),
            TopLeft = V(0, 1), TopRight = V(1, 1), BottomLeft = V(0, 0), BottomRight = V(1, 0);

        static Hud hud;

        // ------------------------------------------------------------------ helpers

        static RectTransform Rect(string name, Transform parent, Vector2 corner, float x, float y, float w, float h, Vector2? pivot = null)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = corner;
            rect.pivot = pivot ?? corner;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        static RectTransform Stretch(string name, Transform parent)
        {
            var rect = Rect(name, parent, Middle, 0, 0, 0, 0);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        /// <summary>A strip at the top that keeps its distance from both sides.</summary>
        static RectTransform Strip(string name, Transform parent, float left, float right)
        {
            var rect = Rect(name, parent, Top, 0, 0, 0, TopHeight);
            rect.anchorMin = TopLeft;
            rect.anchorMax = TopRight;
            rect.offsetMin = new Vector2(left, -Edge - TopHeight);
            rect.offsetMax = new Vector2(-right, -Edge);
            return rect;
        }

        static CanvasGroup Layer(string name, Transform parent) => Stretch(name, parent).gameObject.AddComponent<CanvasGroup>();

        static Image Paint(RectTransform rect, string sprite, Color color, float corner = 1f, bool block = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite == null ? null : Ui(sprite);
            image.type = sprite != null && image.sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            image.pixelsPerUnitMultiplier = corner;
            image.color = color;
            image.raycastTarget = block;
            return image;
        }

        static Image Fill(string name, Transform parent, string sprite, Color color, float corner = 1f, float grow = 0f)
        {
            var rect = Stretch(name, parent);
            rect.offsetMin = Vector2.one * -grow;
            rect.offsetMax = Vector2.one * grow;
            return Paint(rect, sprite, color, corner);
        }

        /// <summary>A dark panel with a soft shadow. Presses on it never reach the world behind.</summary>
        static RectTransform Plate(RectTransform rect, float corner = 1.1f)
        {
            var soft = Fill("Shadow", rect, "ui_shadow", Palette.Night.Alpha(.30f), 2.2f, 24f);
            soft.rectTransform.offsetMin += Vector2.down * 5f;
            soft.rectTransform.offsetMax += Vector2.down * 5f;
            Fill("Face", rect, "ui_round", Palette.Night, corner);
            Paint(rect, "ui_round", Palette.Night.Alpha(0f), corner, true);
            return rect;
        }

        static Image Glyph(Transform parent, string icon, Vector2 corner, float x, float y, float size, Color color)
        {
            var image = Rect("Icon", parent, corner, x, y, size, size, Middle).gameObject.AddComponent<Image>();
            image.sprite = Icon(icon);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static TextMeshProUGUI Text(string name, Transform parent, Vector2 corner, float x, float y, float w, float h, string text, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var label = Rect(name, parent, corner, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.fontSize = size;
            label.color = color;
            label.alignment = align;
            label.text = text;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return label;
        }

        static TextMeshProUGUI Wrap(TextMeshProUGUI label) { label.textWrappingMode = TextWrappingModes.Normal; return label; }

        static Button Press(RectTransform rect, Image picture, float hover = 1.03f)
        {
            picture.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = picture;
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            rect.gameObject.AddComponent<PressFeedback>().hover = hover;
            return button;
        }

        static void Line(Transform parent, float y, float width) => Paint(Rect("Line", parent, Top, 0, y, width, 2), null, Palette.Line);

        // ------------------------------------------------------------------ canvas

        static void Interface()
        {
            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.GetComponent<EventSystem>().sendNavigationEvents = false;

            var root = new GameObject("Interface", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            hud = root.AddComponent<Hud>();
            hud.mission = mission; hud.finale = finale; hud.sound = sound;
            var guide = root.AddComponent<Guide>();
            guide.mission = mission; guide.finale = finale; guide.hud = hud; guide.ring = ring;

            Labels(root.transform);
            InAWorld(root.transform, guide);
            OnTheMap(root.transform, guide);
            InTheFinale(root.transform, guide);
            Always(root.transform);
            LastPage(root.transform);
            Help(root.transform);
            Title(root.transform);

            var cover = Stretch("Shutter", root.transform).gameObject.AddComponent<Shutter>();
            cover.mission = mission; cover.cameraman = cameraman; cover.map = map;
            cover.disc = Paint(Rect("Disc", cover.transform, Middle, 0, 0, 100, 100), "ui_disc", Color.white);
        }

        // ------------------------------------------------------------------ labels that belong to places in the picture

        static void Labels(Transform root)
        {
            var layer = Stretch("Labels", root);
            var tags = layer.gameObject.AddComponent<Tags>();
            tags.mission = mission; tags.cameraman = cameraman; tags.ring = ring; tags.curves = curves; tags.map = map; tags.finale = finale; tags.hud = hud;
            CanvasGroup Own(string name)
            {
                var group = Layer(name, layer);
                group.alpha = 0f;
                group.interactable = group.blocksRaycasts = false;
                return group;
            }
            RectTransform Pill(Transform parent, string name, float width, Color back, Color ink, out TextMeshProUGUI text)
            {
                var pill = Rect(name, parent, Middle, 0, 0, width, 46);
                Paint(pill, "ui_pill", back, 2.05f);
                text = Text("Text", pill, Middle, 0, 0, width, 46, "", Bold, 27, ink, TextAlignmentOptions.Center);
                return pill;
            }

            tags.worldLayer = Own("In a world");
            tags.guess = Rect("Guess", tags.worldLayer.transform, Middle, 0, 0, 126, 72);
            Paint(tags.guess, "ui_round", Palette.Sun, 1.3f);
            Text("Whose", tags.guess, Top, 0, -6, 126, 28, "Your guess", Bold, 20, Palette.Night, TextAlignmentOptions.Center);
            tags.guessText = Text("Text", tags.guess, Bottom, 0, 5, 126, 38, "", Bold, 28, Palette.Night, TextAlignmentOptions.Center);
            tags.live = Pill(tags.worldLayer.transform, "Height now", 118, Palette.Cream, Palette.Night, out tags.liveText);
            tags.peak = Pill(tags.worldLayer.transform, "Highest point", 118, Palette.Cream, Palette.Night, out tags.peakText);
            tags.end = Pill(tags.worldLayer.transform, "Time in the air", 112, Palette.Cream, Palette.Night, out tags.endText);

            tags.mapLayer = Own("On the map");
            tags.planets = new RectTransform[8]; tags.planetNotes = new TextMeshProUGUI[8]; tags.planetTicks = new Image[8];
            tags.finaleLayer = Own("In the finale");
            tags.stands = new RectTransform[8]; tags.standHeights = new TextMeshProUGUI[8];
            for (int i = 0; i < 8; i++)
            {
                var world = Worlds.Get(i);
                var planet = tags.planets[i] = Rect(world.Name, tags.mapLayer.transform, Middle, 0, 0, 170, 56);
                var name = Text("Name", planet, Top, 0, 0, 170, 32, world.Name, Bold, 25, Palette.Cream, TextAlignmentOptions.Center);
                tags.planetTicks[i] = Glyph(planet, "check", Top, -name.GetPreferredValues().x * .5f - 18f, -16f, 24, Palette.Leaf);
                tags.planetNotes[i] = Text("Note", planet, Top, 0, -29, 170, 27, "", Body, 20, Palette.Muted, TextAlignmentOptions.Center);

                var stand = tags.stands[i] = Rect(world.Name, tags.finaleLayer.transform, Middle, 0, 0, 200, 84);
                Text("Name", stand, Top, 0, 0, 200, 34, world.Name, Bold, 24, Palette.Night, TextAlignmentOptions.Center);
                Paint(Rect("Face", stand, Top, 0, -34, 144, 50), "ui_pill", Palette.Night, 1.9f);
                tags.standHeights[i] = Text("Height", stand, Top, 0, -34, 164, 50, "– m", Bold, 29, Palette.Cream, TextAlignmentOptions.Center);
            }
        }

        // ------------------------------------------------------------------ in a world

        static Button TopButton(Transform parent, Vector2 corner, float x, float width, string icon, string caption, out Image glyph)
        {
            var rect = Plate(Rect(caption, parent, corner, x, -Edge, width, TopHeight));
            glyph = Glyph(rect, icon, Top, 0, -34, 42, Palette.Cream);
            Text("Caption", rect, Bottom, 0, 8, width, 28, caption, Bold, 20, Palette.Muted, TextAlignmentOptions.Center);
            return Press(rect, rect.GetComponent<Image>());
        }

        static TextMeshProUGUI Banner(Transform parent, float left, float right)
        {
            var strip = Plate(Strip("Banner", parent, left, right));
            var inside = Stretch("Text", strip);
            inside.offsetMin = new Vector2(26, 6);
            inside.offsetMax = new Vector2(-22, -6);
            var text = Wrap(inside.gameObject.AddComponent<TextMeshProUGUI>());
            text.font = Body;
            text.fontSize = 25;
            text.color = Palette.Cream;
            text.alignment = TextAlignmentOptions.Left;
            text.raycastTarget = false;
            text.lineSpacing = -6;
            return text;
        }

        const float MapWidth = 126f, NameWidth = 400f, AfterButtons = Edge + ButtonsWidth + 12f;

        static void InAWorld(Transform root, Guide guide)
        {
            var layer = hud.worldUi = Layer("World", root);
            var t = layer.transform;
            hud.mapButton = TopButton(t, TopLeft, Edge, MapWidth, "map", "Map", out _);

            float x = Edge + MapWidth + 12f;
            var name = Plate(Rect("Name", t, TopLeft, x, -Edge, NameWidth, TopHeight));
            hud.worldDot = Paint(Rect("Dot", name, Left, 44, 0, 44, 44, Middle), "ui_pill", Color.white, 2.15f);
            hud.worldName = Text("World", name, TopLeft, 84, -9, 306, 44, "MARS", Head, 33, Palette.Cream);
            hud.worldGravity = Text("Gravity", name, BottomLeft, 84, 8, 306, 32, "", Body, 24, Palette.Muted);
            guide.worldText = Banner(t, x + NameWidth + 12f, AfterButtons);

            Log(t);
            Deck(t, guide);
        }

        static TogglePill Pill(Transform parent, Vector2 corner, float x, float y, float w, float h, string icon, string label, Color accent, bool choice, float size = 23f)
        {
            var rect = Rect(label, parent, corner, x, y, w, h);
            var back = Paint(rect, "ui_round", Palette.Dusk, 1.5f, true);
            Press(rect, back, 1.02f);
            var pill = rect.gameObject.AddComponent<TogglePill>();
            pill.back = back;
            if (icon != null)
            {
                pill.icon = Glyph(rect, icon, Top, 0, -38, 44, Palette.Cream);
                pill.label = Text("Label", rect, Bottom, 0, 12, w, 34, label, Bold, size, Palette.Cream, TextAlignmentOptions.Center);
            }
            else pill.label = Text("Label", rect, Middle, 0, 0, w, h, label, Bold, size, Palette.Cream, TextAlignmentOptions.Center);
            pill.accent = accent;
            pill.rest = Palette.Dusk;
            pill.choice = choice;
            pill.Apply();
            return pill;
        }

        static void Log(Transform t)
        {
            const float head = 118f, row = 49f, height = head + 8 * row + 60f;
            var panel = Plate(Rect("Log", t, TopRight, -Edge, -UnderTop, SideWidth, height));
            hud.logTab = Pill(panel, TopLeft, 10, -10, 186, 46, null, "Flight log", Palette.Cream, true);
            hud.mathsTab = Pill(panel, TopRight, -10, -10, 186, 46, null, "The maths", Palette.Cream, true);
            hud.logTab.on = true;
            hud.logTab.Apply();

            hud.logPage = Layer("Flight log", panel);
            var page = hud.logPage.transform;
            var log = panel.gameObject.AddComponent<FlightLog>();
            log.mission = mission;
            float[] ends = { 206f, 290f, 366f };
            string[] names = { "Gravity", "Height", "Time" }, units = { "m/s²", "m", "s" };
            for (int i = 0; i < 3; i++)
            {
                Text(names[i], page, TopLeft, ends[i] - 72f, -64, 80, 26, names[i], Bold, 19, Palette.Muted, TextAlignmentOptions.Right);
                Text("Unit", page, TopLeft, ends[i] - 72f, -87, 80, 24, units[i], Body, 18, Palette.Muted, TextAlignmentOptions.Right);
            }
            log.rows = new FlightLog.Row[8];
            for (int i = 0; i < 8; i++)
            {
                var rect = Rect(Worlds.Get(i).Name, page, TopLeft, 10, -head - i * row, SideWidth - 20f, row - 4f);
                var line = log.rows[i] = new FlightLog.Row { back = Paint(rect, "ui_round", Palette.Dusk, 1.9f, true) };
                line.button = Press(rect, line.back, 1.015f);
                line.dot = Paint(Rect("Dot", rect, Left, 24, 0, 20, 20, Middle), "ui_pill", Color.white, 4.7f);
                line.name = Text("Name", rect, Left, 42, 0, 110, 40, Worlds.Get(i).Name, Bold, 23, Palette.Cream);
                TextMeshProUGUI Cell(int k) => Text(names[k], rect, Left, ends[k] - 82f, 0, 80, 40, "–", Bold, 23, Palette.Cream, TextAlignmentOptions.Right);
                line.gravity = Cell(0); line.height = Cell(1); line.time = Cell(2);
            }
            log.foot = Wrap(Text("Foot", page, Bottom, 0, 6, SideWidth - 40f, 52, "", Body, 19, Palette.Muted, TextAlignmentOptions.Left));

            hud.mathsPage = Layer("The maths", panel);
            page = hud.mathsPage.transform;
            const string push = "<color=#FF7B61>push-off</color>", pull = "gravity";
            Text("How high", page, TopLeft, 22, -70, 340, 32, "HOW HIGH?", Wide, 20, Palette.Muted);
            Text("Rule", page, TopLeft, 22, -102, 350, 36, push + "² ÷ (2 × " + pull + ")", Bold, 25, Palette.Cream);
            hud.heightSum = Text("Sum", page, TopLeft, 22, -140, 350, 84, "", Bold, 25, Palette.Cream, TextAlignmentOptions.TopLeft);
            Line(page, -232, SideWidth - 40f);
            Text("How long", page, TopLeft, 22, -246, 340, 32, "HOW LONG?", Wide, 20, Palette.Muted);
            Text("Rule", page, TopLeft, 22, -278, 350, 36, "2 × " + push + " ÷ " + pull, Bold, 25, Palette.Cream);
            hud.timeSum = Text("Sum", page, TopLeft, 22, -316, 350, 84, "", Bold, 25, Palette.Cream, TextAlignmentOptions.TopLeft);
            Line(page, -408, SideWidth - 40f);
            hud.mathsNote = Wrap(Text("Note", page, TopLeft, 22, -418, SideWidth - 44f, 146, "", Body, 21, Palette.Cream, TextAlignmentOptions.TopLeft));
        }

        static void Deck(Transform t, Guide guide)
        {
            var deck = Plate(Rect("Controls", t, Bottom, 0, Edge, 1872, DeckHeight));
            float x = 14f;
            Knob(deck, x, 406f, Dial.Push, "speed", "PUSH-OFF", Palette.Coral);
            x += 406f + 12f;
            guide.guess = Knob(deck, x, 406f, Dial.Guess, "ring", "YOUR GUESS", Palette.Sun);
            x += 406f + 16f;

            const float high = DeckHeight - 24f;
            var jump = Rect("Jump", deck, Left, x, 0, 426f, high);
            hud.jumpBack = Paint(jump, "ui_round", Palette.Sun, 1f, true);
            hud.jumpButton = Press(jump, hud.jumpBack, 1.02f);
            hud.jumpHighlight = Fill("Highlight", jump, "ui_outline", Palette.Cream.Alpha(0f), .9f, 0f);
            Glyph(jump, "jump", Left, 102, 0, 68, Palette.Night);
            Text("Label", jump, Left, 154, 1, 250, 80, "JUMP", Head, 58, Palette.Night);
            x += 426f + 14f;

            hud.slowPill = Pill(deck, Left, x, 0, 172, high, "slow", "Slow motion", Palette.Cream, false, 21f);
            x += 172f + 14f;

            var next = Rect("Next", deck, Left, x, 0, 1872f - x - 12f, high);
            hud.nextBack = Paint(next, "ui_round", Palette.Dusk, 1f, true);
            hud.nextButton = Press(next, hud.nextBack, 1.02f);
            hud.nextHighlight = Fill("Highlight", next, "ui_outline", Palette.Cream.Alpha(0f), .9f, 0f);
            hud.nextNote = Text("Note", next, TopLeft, 28, -16, 290, 30, "Next world", Bold, 21, Palette.Muted);
            hud.nextLabel = Text("Label", next, TopLeft, 28, -45, 290, 48, "MARS", Head, 32, Palette.Cream);
            hud.nextIcon = Glyph(next, "chevron", Right, -38, 0, 42, Palette.Cream);
        }

        static SliderControl Knob(Transform deck, float x, float width, Dial dial, string icon, string title, Color accent)
        {
            var rect = Rect(title, deck, Left, x, 0, width, DeckHeight - 18f);
            var control = rect.gameObject.AddComponent<SliderControl>();
            control.mission = mission;
            control.dial = dial;
            control.group = rect.gameObject.AddComponent<CanvasGroup>();
            Glyph(rect, icon, TopLeft, 28, -25, 34, accent);
            Text("Name", rect, TopLeft, 54, -6, 210, 38, title, Bold, 24, Palette.Cream);
            control.value = Text("Value", rect, TopRight, -14, -4, 200, 42, "0", Wide, 30, accent, TextAlignmentOptions.Right);

            const float button = 54f, track = 12f, knob = 36f, inset = 8f, gap = 22f;
            control.minus = Stepper(rect, "Less", BottomLeft, inset, button, "−");
            control.plus = Stepper(rect, "More", BottomRight, -inset, button, "+");
            var slider = Rect("Slider", rect, Bottom, 0, 6, width - inset * 2f - (button + gap) * 2f, button);
            Paint(slider, null, Color.clear, 1f, true); // the whole height can be grabbed
            var line = Rect("Track", slider, Middle, 0, 0, 0, track);
            line.anchorMin = new Vector2(0, .5f);
            line.anchorMax = new Vector2(1, .5f);
            Paint(line, "ui_pill", Palette.Line, 96f / track);
            var fill = Rect("Fill", line, Middle, 0, 0, 0, 0);
            Paint(fill, "ui_pill", accent, 96f / track);
            var area = Stretch("Handle area", slider);
            area.offsetMin = new Vector2(knob * .5f, 0);
            area.offsetMax = new Vector2(-knob * .5f, 0);
            var handle = Rect("Handle", area, Middle, 0, 0, knob, 0);
            var face = Paint(Rect("Face", handle, Middle, 0, 0, knob, knob), "ui_pill", accent, 96f / knob);
            Paint(Rect("Inside", handle, Middle, 0, 0, knob * .5f, knob * .5f), "ui_pill", Palette.Night, 96f / (knob * .5f));

            var s = slider.gameObject.AddComponent<Slider>();
            s.transition = Selectable.Transition.None;
            s.navigation = new Navigation { mode = Navigation.Mode.None };
            s.targetGraphic = face;
            s.fillRect = fill;
            s.handleRect = handle;
            control.slider = s;
            control.highlight = Fill("Highlight", rect, "ui_outline", Palette.Sun.Alpha(0f), 1f, 2f);
            return control;
        }

        static Button Stepper(Transform parent, string name, Vector2 corner, float x, float size, string sign)
        {
            var rect = Rect(name, parent, corner, x, 6, size, size);
            var button = Press(rect, Paint(rect, "ui_round", Palette.Dusk, 1.4f, true), 1.05f);
            rect.GetComponent<PressFeedback>().silent = true;
            Text("Sign", rect, Middle, 0, 1, size, size, sign, Bold, size * .62f, Palette.Cream, TextAlignmentOptions.Center);
            return button;
        }

        // ------------------------------------------------------------------ on the map

        static void OnTheMap(Transform root, Guide guide)
        {
            var layer = hud.mapUi = Layer("Map", root);
            var t = layer.transform;
            guide.mapText = Banner(t, Edge, AfterButtons);
            guide.mapText.fontSize = 29;
            var room = guide.mapText.rectTransform;
            room.offsetMin = new Vector2(96, 6);
            Glyph(room.parent, "map", Left, 52, 0, 50, Palette.Sun);
            Text("Honest note", t, BottomLeft, Edge + 4, Edge - 4, 520, 34, "Sizes and distances are not to scale.", Body, 21, Palette.Muted);

            var view = layer.gameObject.AddComponent<MapCard>();
            view.mission = mission;
            var card = view.card = Plate(Rect("Planet card", t, TopRight, -Edge, -UnderTop, CardWidth, 716), .9f);
            view.group = card.gameObject.AddComponent<CanvasGroup>();
            view.stripe = Paint(Rect("Stripe", card, TopLeft, 28, -40, 10, 100), "ui_pill", Color.white, 9.6f);
            view.title = Text("Name", card, TopLeft, 58, -32, 330, 52, "MARS", Head, 40, Palette.Cream);
            view.gravity = Text("Gravity", card, TopLeft, 58, -84, 380, 64, "", Wide, 46, Palette.Cream);
            var close = Rect("Close", card, TopRight, -14, -14, 52, 52);
            view.close = Press(close, Paint(close, "ui_pill", Palette.Dusk, 1.9f, true), 1.06f);
            Glyph(close, "close", Middle, 0, 0, 28, Palette.Cream);

            TextMeshProUGUI Fact(int i, string name)
            {
                float y = -174 - i * 56;
                Line(card, y, CardWidth - 56f);
                Text(name, card, TopLeft, 28, y - 9, 220, 40, name, Body, 23, Palette.Muted);
                return Text("Value", card, TopRight, -28, y - 9, 240, 40, "", Bold, 23, Palette.Cream, TextAlignmentOptions.Right);
            }
            view.distance = Fact(0, "From the Sun");
            view.day = Fact(1, "Sunrise to sunrise");
            view.warmth = Fact(2, "Temperature");
            view.width = Fact(3, "Width");
            Line(card, -398, CardWidth - 56f);
            view.note = Wrap(Text("Note", card, TopLeft, 28, -412, CardWidth - 56f, 160, "", Body, 25, Palette.Cream, TextAlignmentOptions.Left));

            var land = Rect("Land", card, Bottom, 0, 24, CardWidth - 48f, 104);
            view.land = Press(land, Paint(land, "ui_round", Palette.Sun, 1f, true));
            view.landLabel = Text("Label", land, Middle, 0, 0, CardWidth - 48f, 104, "LAND HERE", Head, 36, Palette.Night, TextAlignmentOptions.Center);

            var finish = Plate(Rect("Finale", t, Bottom, 0, Edge, 560, DeckHeight));
            view.finaleGroup = finish.gameObject.AddComponent<CanvasGroup>();
            var go = Rect("Go", finish, Middle, 0, 0, 536, DeckHeight - 24f);
            view.finaleButton = Press(go, Paint(go, "ui_round", Palette.Sun, 1f, true));
            Glyph(go, "trophy", Left, 74, 0, 58, Palette.Night);
            Text("Label", go, Left, 122, 0, 400, 80, "THE FINALE", Head, 40, Palette.Night);
        }

        // ------------------------------------------------------------------ in the finale

        static void InTheFinale(Transform root, Guide guide)
        {
            var layer = hud.finaleUi = Layer("Finale", root);
            var t = layer.transform;
            hud.finaleMapButton = TopButton(t, TopLeft, Edge, MapWidth, "map", "Map", out _);
            guide.finaleText = Banner(t, Edge + MapWidth + 12f, AfterButtons);
            guide.finaleText.fontSize = 29;

            const float high = DeckHeight - 24f;
            var deck = Plate(Rect("Controls", t, Bottom, 0, Edge, 850, DeckHeight));
            var all = Rect("Jump together", deck, Left, 12, 0, 640, high);
            hud.togetherBack = Paint(all, "ui_round", Palette.Sun, 1f, true);
            hud.togetherButton = Press(all, hud.togetherBack, 1.02f);
            Glyph(all, "together", Left, 72, 0, 70, Palette.Night);
            Text("Label", all, Left, 122, 1, 510, 80, "JUMP TOGETHER", Head, 40, Palette.Night);
            hud.finaleSlowPill = Pill(deck, Right, -12, 0, 172, high, "slow", "Slow motion", Palette.Cream, false, 21f);
        }

        // ------------------------------------------------------------------ the three buttons that never change

        static void Always(Transform root)
        {
            var layer = hud.commonUi = Layer("Buttons", root);
            var t = layer.transform;
            hud.resetButton = TopButton(t, TopRight, -Edge, ButtonWidth, "reset", "Restart", out _);
            hud.soundButton = TopButton(t, TopRight, -Edge - ButtonWidth - 12f, ButtonWidth, "sound", "Sound", out hud.soundIcon);
            hud.helpButton = TopButton(t, TopRight, -Edge - 2 * (ButtonWidth + 12f), ButtonWidth, "help", "Help", out _);
            hud.soundOn = Icon("sound");
            hud.soundOff = Icon("mute");
        }

        // ------------------------------------------------------------------ the last page

        static void LastPage(Transform root)
        {
            var layer = Layer("Summary", root);
            Paint((RectTransform)layer.transform, null, Palette.Night.Alpha(.66f), 1f, true);
            var view = layer.gameObject.AddComponent<Summary>();
            view.mission = mission; view.finale = finale; view.group = layer;
            const float wide = 1120f;
            var card = view.card = Plate(Rect("Card", layer.transform, Middle, 0, 0, wide, 694), .8f);

            view.badge = Rect("Badge", card, TopLeft, 118, -112, 148, 148, Middle);
            Paint(view.badge, "ui_disc", Palette.Sun);
            Glyph(view.badge, "trophy", Middle, 0, 0, 92, Palette.Night);
            Text("Title", card, TopLeft, 220, -48, 860, 64, "EIGHT WORLDS, DONE!", Head, 46, Palette.Cream);
            Wrap(Text("Lesson", card, TopLeft, 220, -114, 850, 72, "The push-off was the same everywhere. The stronger the gravity, the lower the jump and the shorter the flight.", Body, 26, Palette.Muted, TextAlignmentOptions.TopLeft));

            TextMeshProUGUI Stat(int i, string name, Color ink, out TextMeshProUGUI title)
            {
                const float w = (wide - 96f - 20f) * .5f, h = 132f;
                var box = Rect(name, card, TopLeft, 48 + (i % 2) * (w + 20f), -218 - (i / 2) * (h + 20f), w, h);
                Paint(box, "ui_round", Palette.Dusk, .9f);
                title = Text("Name", box, TopLeft, 28, -16, w - 40f, 34, name, Bold, 24, Palette.Muted);
                return Text("Value", box, BottomLeft, 28, 12, w - 40f, 64, "–", Wide, 46, ink);
            }
            view.highest = Stat(0, "Highest jump: Mercury", Worlds.Get(0).Accent, out _);
            view.lowest = Stat(1, "Lowest jump: Jupiter", Worlds.Get(4).Accent, out _);
            view.home = Stat(2, "At home on Earth", Worlds.Get(Worlds.Earth).Accent, out _);
            view.guess = Stat(3, "Best guess", Palette.Sun, out view.guessTitle);

            Button Choice(string name, float x, float w, string icon, string label, Color back, Color ink)
            {
                var rect = Rect(name, card, BottomLeft, x, 48, w, 96);
                var button = Press(rect, Paint(rect, "ui_round", back, 1f, true));
                Glyph(rect, icon, Left, 50, 0, 46, ink);
                Text("Label", rect, Left, 86, 0, w - 90f, 60, label, Bold, 28, ink);
                return button;
            }
            view.again = Choice("Again", 48, 356, "together", "Jump together", Palette.Sun, Palette.Night);
            view.explore = Choice("Explore", 424, 296, "map", "Back to map", Palette.Dusk, Palette.Cream);
            view.startOver = Choice("Start over", 740, 332, "reset", "Start again", Palette.Dusk, Palette.Cream);
        }

        // ------------------------------------------------------------------ help page

        static void Help(Transform root)
        {
            var layer = hud.help = Layer("Help", root);
            Paint((RectTransform)layer.transform, null, Palette.Night.Alpha(.66f), 1f, true);
            var panel = Plate(Rect("Panel", layer.transform, Middle, 0, 0, 1480, 880), .8f);
            Text("Title", panel, TopLeft, 56, -38, 700, 60, "HOW TO PLAY", Head, 46, Palette.Cream);

            HelpRow(panel, 0, "ring", Palette.Sun, "Make a guess", "Pull the yellow ring to a height.", "↑", "↓");
            HelpRow(panel, 1, "jump", Palette.Sun, "Jump", "The result goes into the flight log.", "Space");
            HelpRow(panel, 2, "speed", Palette.Coral, "Change the push-off", "It is the same on every world.", "←", "→");
            HelpRow(panel, 3, "map", Palette.Cream, "Travel", "Use the map, or press a line in the log.", "1", "–", "8");
            HelpRow(panel, 4, "slow", Palette.Cream, "Slow motion", "Look closely at a short jump.", "S");
            HelpRow(panel, 5, "orbit", Palette.Cream, "Look around", "Drag empty space.");
            HelpRow(panel, 6, "zoom", Palette.Cream, "Zoom", "Scroll, or pinch with two fingers.");

            Paint(Rect("Divider", panel, Top, 66, -124, 2, 620), null, Palette.Line);
            const float x = 850f;
            Text("Legend", panel, TopLeft, x, -112, 560, 40, "WHAT YOU SEE", Wide, 24, Palette.Muted);
            void Meaning(int i, string title, string text)
            {
                float y = -200 - i * 122;
                Text("Title", panel, TopLeft, x + 92, y + 40, 480, 38, title, Bold, 26, Palette.Cream);
                Wrap(Text("Text", panel, TopLeft, x + 92, y + 2, 480, 64, text, Body, 22, Palette.Muted, TextAlignmentOptions.TopLeft));
            }
            Glyph(panel, "peak", TopLeft, x + 36, -200, 58, Worlds.Get(0).Accent);
            Meaning(0, "The curve", "How high the boots are at every moment. Each world has its own colour.");
            Glyph(panel, "time", TopLeft, x + 36, -322, 54, Palette.Cream);
            Meaning(1, "The rail to the right", "The time in the air, in seconds.");
            Glyph(panel, "height", TopLeft, x + 36, -444, 56, Palette.Cream);
            Meaning(2, "The scale beside you", "The height of the boots, in metres.");
            Glyph(panel, "formula", TopLeft, x + 36, -566, 54, Palette.Coral);
            Meaning(3, "The maths", "Every jump is worked out from the real gravity of the planet. Air is left out.");

            Text("Other keys", panel, BottomLeft, 56, 56, 900, 50, "Other keys:  <b>N</b> next world    <b>F</b> maths    <b>M</b> sound    <b>R</b> restart    <b>H</b> help", Body, 23, Palette.Muted);
            var close = Rect("Close help", panel, BottomRight, -48, 40, 330, 84);
            hud.closeHelpButton = Press(close, Paint(close, "ui_round", Palette.Sun, 1f, true));
            Text("Label", close, Middle, 0, 0, 330, 84, "GOT IT", Head, 34, Palette.Night, TextAlignmentOptions.Center);
        }

        static void HelpRow(Transform panel, int index, string icon, Color accent, string title, string text, params string[] keys)
        {
            float y = -170 - index * 88;
            var chip = Rect("Chip", panel, TopLeft, 92, y, 68, 68, Middle);
            Paint(chip, "ui_round", Palette.Dusk, 1.1f);
            Glyph(chip, icon, Middle, 0, 0, 44, accent);
            Text("Title", panel, TopLeft, 146, y + 36, 400, 38, title, Bold, 27, Palette.Cream);
            Text("Text", panel, TopLeft, 146, y + 1, 450, 34, text, Body, 23, Palette.Muted);
            float edge = 776f;
            for (int i = keys.Length - 1; i >= 0; i--)
            {
                float size = keys[i].Length > 1 ? 84f : keys[i] == "–" ? 22f : 40f;
                var cap = Rect("Key " + keys[i], panel, TopLeft, edge - size * .5f, y, size, 40, Middle);
                if (size != 22f) Paint(cap, "ui_outline", Palette.Muted.Alpha(.6f), 2f);
                int arrow = "→↑←↓".IndexOf(keys[i], System.StringComparison.Ordinal);
                if (arrow >= 0) Glyph(cap, "chevron", Middle, 0, 0, 24, Palette.Cream).rectTransform.localRotation = Quaternion.Euler(0, 0, arrow * 90f);
                else Text("Letter", cap, Middle, 0, 0, size, 40, keys[i], Bold, 20, Palette.Cream, TextAlignmentOptions.Center);
                edge -= size + 8f;
            }
        }

        // ------------------------------------------------------------------ title

        static void Title(Transform root)
        {
            var layer = Stretch("Title", root);
            Paint(layer, null, Color.clear, 1f, true);
            var shade = Rect("Shade", layer, Left, 0, 0, 1150, 0);
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = new Vector2(0, 1);
            Paint(shade, "ui_fade", Palette.Night);

            var view = layer.gameObject.AddComponent<TitleScreen>();
            view.mission = mission;
            view.group = layer.gameObject.AddComponent<CanvasGroup>();
            RectTransform Item(string name, float y, float h)
            {
                var item = Rect(name, layer, Left, 104, y, 900, h);
                item.gameObject.AddComponent<CanvasGroup>();
                return item;
            }

            var word = Item("Name", 210, 270);
            Text("One", word, TopLeft, -4, 0, 900, 130, "EIGHT", Head, 112, Palette.Sun).characterSpacing = -2;
            Text("Two", word, TopLeft, -4, -126, 900, 130, "GRAVITIES", Head, 112, Palette.Cream).characterSpacing = -2;
            var line = Item("Tagline", 6, 100);
            Text("Text", line, Left, 0, 0, 800, 100, "One astronaut, eight planets, the same push-off.\nHow high will you jump?", Body, 33, Palette.Cream);
            var go = Item("Start", -124, 108);
            var button = Rect("Start button", go, Left, 0, 0, 340, 104);
            view.start = Press(button, Paint(button, "ui_round", Palette.Sun, 1f, true));
            Glyph(button, "play", Left, 72, 0, 44, Palette.Night);
            Text("Label", button, Left, 112, 0, 220, 100, "START", Head, 42, Palette.Night);

            var how = Item("How to", -312, 172);
            void Hint(int index, string icon, string text)
            {
                float y = -28 - index * 56;
                Glyph(how, icon, TopLeft, 22, y, 42, Palette.Sun);
                Text("Text", how, TopLeft, 62, y + 25, 800, 50, text, Bold, 27, Palette.Cream);
            }
            Hint(0, "ring", "Guess how high you will get");
            Hint(1, "jump", "Jump, and check it on the scale");
            Hint(2, "world", "Visit all eight planets");
            view.entrance = new[] { word, line, go, how };
        }
    }
}
