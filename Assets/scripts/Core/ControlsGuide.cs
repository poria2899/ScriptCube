using System.Collections.Generic;

namespace ScriptCube.Core
{
    public sealed class GuideEntry
    {
        public string Keys { get; }
        public string Description { get; }

        public GuideEntry(string keys, string description)
        {
            Keys = keys;
            Description = description;
        }
    }

    public sealed class GuideSection
    {
        public string Title { get; }
        public List<GuideEntry> Entries { get; } = new List<GuideEntry>();

        public GuideSection(string title)
        {
            Title = title;
        }
    }

    /// <summary>
    /// The controls help text for a given cube size. Engine-free so it can be
    /// tested, and so the UI only has to draw it. Entries that do not apply
    /// (middle slices on even cubes, wide turns on a 2x2) are left out rather
    /// than shown and then refused.
    /// </summary>
    public static class ControlsGuide
    {
        public static string Title(int size)
        {
            return "Controls  -  " + size + "x" + size + "x" + size;
        }

        public static List<GuideSection> Build(int size)
        {
            var sections = new List<GuideSection>();

            var mouse = new GuideSection("Mouse / touch");
            mouse.Entries.Add(new GuideEntry("Drag a sticker", "Turn that layer"));
            mouse.Entries.Add(new GuideEntry("Drag background", "Orbit the camera (or right-drag)"));
            mouse.Entries.Add(new GuideEntry("Scroll / pinch", "Zoom"));
            sections.Add(mouse);

            var keys = new GuideSection("Keyboard");
            keys.Entries.Add(new GuideEntry("R L U D F B", "Turn a face"));
            keys.Entries.Add(new GuideEntry("Shift + key", "Reverse direction"));

            if (size >= 2)
            {
                string range = "1-" + size;
                string example = size >= 3
                    ? "Only that layer, e.g. 3 + R = 3rd from the right"
                    : "Only that layer, e.g. 2 + R = 2nd from the right";
                keys.Entries.Add(new GuideEntry(range + " + face", example));
            }

            if (size >= 3)
            {
                keys.Entries.Add(new GuideEntry("W + face", "Wide turn: two layers"));
                keys.Entries.Add(new GuideEntry("1-" + size + " + W + face", "Wide turn of that many layers"));
            }

            if (CubeMoves.SupportsSlices(size))
            {
                keys.Entries.Add(new GuideEntry("M E S", "Middle slice"));
            }

            keys.Entries.Add(new GuideEntry("X Y Z", "Rotate the whole cube"));
            keys.Entries.Add(new GuideEntry("Ctrl + Z / Ctrl + Y", "Undo / redo"));
            keys.Entries.Add(new GuideEntry("H", "Show or hide this guide"));
            sections.Add(keys);

            return sections;
        }
    }
}
