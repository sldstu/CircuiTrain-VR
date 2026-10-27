namespace CircuiTrain.Training
{
    /// <summary>
    /// Who speaks a line: the name on the dialogue box, or the "NAME:" a cinematic caption starts with.
    /// Anything else is the narrator: Ohmar in his own workshop (Location 1), the guide everywhere
    /// else. The voices themselves are set in Tools/Generate_Voice_Lines.py. The bosses' taunts are
    /// here too; they are only heard, never shown.
    /// </summary>
    public static class VoiceCast
    {
        public const string Ohmar = "ohmar", Guide = "guide", Madame = "madame", Revvy = "revvy", Floater = "floater",
            Overload = "overload", Archibald = "archibald";

        static readonly (string name, string voice)[] Names =
        {
            ("MANONG OHMAR", Ohmar), ("WATCH OHMAR", Ohmar), ("OHMAR", Ohmar), ("GUIDE", Guide),
            ("ALING KURYENTA", "kuryenta"), ("MA'AM AMPARO", "amparo"), ("KUYA JOUEL", "jouel"), ("ENGR. VOLT", "volt"),
            ("MADAME SHORT", Madame), ("REVVY", Revvy), ("THE FLOATER", Floater), ("LORD OVERLOAD", Overload), ("ARCHIBALD", Archibald),
        };

        public static string Narrator(bool locationOne) => locationOne ? Ohmar : Guide;

        /// <summary>The voice for the dialogue box's speaker label ("GUIDE · NOW REMEMBER", "KUYA JOUEL", "YOUR TURN · ...").</summary>
        public static string ForLabel(string label, bool locationOne)
        {
            label = (label ?? "").ToUpperInvariant();
            foreach (var (name, voice) in Names)
                if (label.StartsWith(name, System.StringComparison.Ordinal)) return voice;
            return Narrator(locationOne);
        }

        /// <summary>The voice and spoken words of a cinematic caption: "OHMAR: ..." is Ohmar without his name.</summary>
        public static (string voice, string text) ForCaption(string caption, bool locationOne)
        {
            caption = caption ?? "";
            int colon = caption.IndexOf(": ", System.StringComparison.Ordinal);
            if (colon > 0)
            {
                string name = caption.Substring(0, colon);
                foreach (var (known, voice) in Names)
                    if (name == known) return (voice, caption.Substring(colon + 2));
            }
            return (Narrator(locationOne), caption);
        }

        // ---------------------------------------------------------------- the bosses' taunts (heard only)

        public static string[] Entrance(string boss, bool revenge = false) => boss switch
        {
            Madame => revenge
                ? new[] { "I'm back! Hehe... and this time I hid more than one." }
                : new[] { "Hehe... hi! I live in loose wires. Will you make one for me?" },
            Revvy => new[] { "Left is right, right is left! Let's swap everything!" },
            Floater => new[] { "You cannot touch what floats..." },
            Overload => new[] { "MORE! Plug in more! I am never full!" },
            Archibald => new[] { "Ah. You came back. How... delightful. Leave it live. Just this once." },
            _ => null,
        };

        public static string[] Mistake(string boss) => boss switch
        {
            Madame => new[] { "Oops! Hehe... I love that one.", "Ooh, bare copper! For me?", "Hehe... closer... just a little closer..." },
            Revvy => new[] { "Hehehe! Backwards again!", "Ooh, wrong screw! My favourite!", "Swap, swap, swap!" },
            Floater => new[] { "Loose... I drift away...", "Nothing holds me here...", "Floating... always floating..." },
            Overload => new[] { "Yes! Feed me more current!", "Heavier! Hotter!", "That breaker can't stop ME!" },
            Archibald => new[] { "Heh heh. Careless. I do so enjoy careless.", "Nobody will ever know...", "Closer to the arc. Yes... closer." },
            _ => null,
        };
    }
}
