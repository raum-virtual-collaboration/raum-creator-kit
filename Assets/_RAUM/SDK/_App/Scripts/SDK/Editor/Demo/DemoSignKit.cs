using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace RaumSdkTest.Demo
{
    /// <summary>
    /// The station signs (DESIGN §4.4, §4.7): front Title · WHAT · DO · SEE, back How it is built · Built with ·
    /// Needed to operate · Also works in · Check by hand; a compact post sign (front only). Each face is ONE TextMesh with
    /// rich text (coloured labels), so a sign costs two text objects; baking the faces to textures is a follow-up (PLAN C0).
    /// Also the STE counters the build enforces: front ≤ 90 words (warning at 80; posts: warning above 45), every
    /// sentence ≤ 20 words.
    /// </summary>
    public static class DemoSignKit
    {
        public const int FrontWordLimit = 90;
        public const int FrontWordWarning = 80;
        public const int PostWordWarning = 45;
        public const int SentenceWordLimit = 20;

        public const float SignMinWidth = 1.3f;
        public const float SignMaxWidth = 2.6f;
        public const float PostSignWidth = 0.9f;
        public const float TitleSize = 0.0085f;
        public const float BodySize = 0.0055f;
        public const float HowSize = 0.0036f;
        public const float BackSize = 0.0042f;
        // TextMesh line height per unit of characterSize at fontSize 64 (measured in a render)
        private const float LineFactor = 8f;
        // Character width per unit of characterSize (proportional font, average)
        private const float CharFactor = 3.05f;

        public static readonly Color WhatColor = new Color(0.78f, 0.86f, 1f);
        public static readonly Color DoColor = new Color(1f, 0.8f, 0.3f);
        public static readonly Color SeeColor = new Color(0.45f, 0.9f, 0.55f);
        public static readonly Color BoardColor = new Color(0.13f, 0.16f, 0.22f);
        public static readonly Color FrameColor = new Color(0.42f, 0.43f, 0.46f);

        #region Counters

        // A step number written into DO ("1. Press") at the start or after a sentence end: not a word, not a sentence
        private static readonly Regex StepNumber = new Regex(@"(?:^|(?<=[.!?]\s))\s*\d+\.\s+");
        private static readonly Regex SentenceEnd = new Regex(@"(?<=[.!?])\s+(?=[A-Z0-9'""(*`])");

        /// <summary>Words of a text: tokens with a letter or a digit (step numbers "1." do not count).</summary>
        public static int Words(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return 0;
            return StepNumber.Replace(text, " ").Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries)
                .Count(token => token.Any(char.IsLetterOrDigit));
        }

        /// <summary>The sentences of a text (DO: one per step), step numbers removed.</summary>
        public static List<string> Sentences(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return new List<string>();
            return SentenceEnd.Split(StepNumber.Replace(text.Trim(), "\n").Replace('\n', ' ').Trim())
                .Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
        }

        /// <summary>The longest sentence and its word count.</summary>
        public static (int words, string sentence) LongestSentence(string text)
        {
            var best = (0, "");
            foreach (var sentence in Sentences(text))
            {
                var words = Words(sentence);
                if (words > best.Item1) best = (words, sentence);
            }

            return best;
        }

        /// <summary>Front words: Title + WHAT + DO + SEE.</summary>
        public static int FrontWords(DemoSpec spec) => Words(spec.Title) + Words(spec.WhatItDoes) + Words(spec.Try) + Words(spec.Expect);

        /// <summary>STE limits of one station's front: errors fail the build, warnings are printed.</summary>
        public static void Validate(DemoSpec spec, List<string> errors, List<string> warnings)
        {
            var words = FrontWords(spec);
            if (words > FrontWordLimit) errors.Add($"'{spec.Id}': front has {words} words (limit {FrontWordLimit})");
            else if (spec.Footprint == Footprint.Post && words > PostWordWarning) warnings.Add($"'{spec.Id}': post sign has {words} words (aim ≤ {PostWordWarning})");
            else if (words >= FrontWordWarning) warnings.Add($"'{spec.Id}': front has {words} words (warning at {FrontWordWarning})");

            foreach (var (label, text) in new[] { ("WHAT", spec.WhatItDoes), ("DO", spec.Try), ("SEE", spec.Expect) })
            {
                var (count, sentence) = LongestSentence(text);
                if (count > SentenceWordLimit) errors.Add($"'{spec.Id}': {label} sentence has {count} words (limit {SentenceWordLimit}): \"{sentence}\"");
            }

            if (string.IsNullOrEmpty(spec.Title)) errors.Add($"'{spec.Id}': no Title / Feature");
        }

        #endregion

        #region Signs

        /// <summary>
        /// The station's signs, in its dressing: the big sign behind the plinth (front + back), and for a Floor station
        /// whose sign stands far from its control post a post sign right behind the buttons. Post footprint: only the
        /// post sign, at the root.
        /// </summary>
        public static void Build(DemoStationBuilder ctx, Color areaColor)
        {
            var spec = ctx.Spec;
            if (spec.Footprint == Footprint.Post)
            {
                PostSign(ctx.Dressing, "Sign", spec, new Vector3(0f, 1.9f, 0f), PostSignWidth, 1.9f, areaColor);
                return;
            }

            // Capped: on a very wide sign (rooms, rides) the lines get too long to read
            var width = Mathf.Clamp(ctx.Width, SignMinWidth, SignMaxWidth);
            var signPosition = new Vector3(0f, spec.SignTop, ctx.Depth + 0.12f);
            var sign = Face(ctx.Dressing, "Sign", signPosition);
            var height = FrontText(sign, spec, width, withBackHint: true);
            height = Mathf.Max(height, BackText(sign, spec, width));
            Board(sign, width, height);
            Frame(sign, width, spec.SignTop, areaColor);
            if (spec.SignTop - height < DemoStationBuilder.TopHeight + 0.05f && spec.Footprint != Footprint.Floor)
                Debug.LogWarning($"[Demo] station '{spec.Id}': the sign reaches down to the plinth — raise SignTop or shorten its texts.");

            // A large Floor station's sign stands at its far end, metres from the control post: the post gets its own,
            // without the back, right behind its buttons
            if (ctx.Post != null && Vector2.Distance(new Vector2(signPosition.x, signPosition.z),
                    new Vector2(ctx.Post.localPosition.x, ctx.Post.localPosition.z)) > 2.5f)
                PostSign(ctx.Post, "Post sign", spec, new Vector3(0f, 0.95f, 0.19f), 1.1f, 0.95f, areaColor);
        }

        /// <summary>A compact sign (front only): title + WHAT + DO + SEE on a board, legs <paramref name="legHeight"/> down.</summary>
        public static Transform PostSign(Transform parent, string name, DemoSpec spec, Vector3 localPosition, float width, float legHeight, Color areaColor)
        {
            var sign = Face(parent, name, localPosition);
            var height = FrontText(sign, spec, width, withBackHint: false);
            Board(sign, width, height);
            Frame(sign, width, legHeight, areaColor);
            return sign;
        }

        /// <summary>
        /// A header board on a leg (group, theme and area headers, hub posts): a bold title and an optional line below,
        /// one TextMesh, the area colour as the board. Origin on the floor; the board's middle at <paramref name="height"/>.
        /// </summary>
        public static Transform Header(Transform parent, string name, Vector3 position, Quaternion rotation, string title, string line, Color color, float width = 1.4f, float height = 1.6f)
        {
            var header = new GameObject(name).transform;
            header.SetParent(parent, false);
            header.SetPositionAndRotation(position, rotation);
            var chars = Mathf.FloorToInt((width - 0.1f) / (0.0045f * CharFactor));
            var text = new StringBuilder("<size=110><b>" + Escape(DemoKit.Wrap(title, Mathf.FloorToInt((width - 0.1f) / (0.0045f * 1.7f * 3.3f)))) + "</b></size>");
            if (!string.IsNullOrEmpty(line)) text.Append('\n').Append(Escape(DemoKit.Wrap(line, chars)));
            var mesh = DemoKit.Text(header, "Title", new Vector3(0f, height, -0.015f), 0.0045f);
            mesh.text = text.ToString();
            var lines = text.ToString().Split('\n').Length + 0.7f;
            var boardHeight = lines * 0.0045f * LineFactor + 0.08f;
            DemoKit.Cube("Board", header, new Vector3(0f, height, 0f), new Vector3(width, boardHeight, 0.02f), color * 0.55f);
            DemoKit.Cube("Leg", header, new Vector3(0f, (height - boardHeight * 0.5f) * 0.5f, 0.02f), new Vector3(0.05f, height - boardHeight * 0.5f, 0.05f), FrameColor);
            DemoKit.MarkStatic(header.gameObject);
            return header;
        }

        /// <summary>The front text; returns the height it needs below the sign's top edge.</summary>
        private static float FrontText(Transform sign, DemoSpec spec, float width, bool withBackHint)
        {
            var left = -width * 0.5f + 0.06f;
            var chars = Mathf.FloorToInt((width - 0.12f) / (BodySize * CharFactor));
            var titleChars = Mathf.FloorToInt((width - 0.12f) / (TitleSize * 3.3f));
            var titleScale = Mathf.RoundToInt(64f * TitleSize / BodySize);

            var text = new StringBuilder();
            var lines = 0f;
            var title = DemoKit.Wrap(spec.Title, titleChars);
            text.Append($"<size={titleScale}><b>{Escape(title)}</b></size>\n");
            lines += title.Split('\n').Length * TitleSize / BodySize;

            void Row(string label, Color color, string body)
            {
                if (string.IsNullOrWhiteSpace(body)) return;
                var wrapped = DemoKit.Wrap(label + "  " + body.Trim(), chars);
                // The label (plain while wrapping, so the line widths stay right) gets its colour afterwards
                text.Append(Label(label, color)).Append(Escape(wrapped.Substring(label.Length))).Append('\n');
                lines += wrapped.Split('\n').Length;
            }

            Row("WHAT", WhatColor, spec.WhatItDoes);
            var steps = Steps(spec.Try, chars);
            if (steps.Length > 0)
            {
                text.Append(Label("DO", DoColor)).Append("  ").Append(Escape(steps)).Append('\n');
                lines += steps.Split('\n').Length;
            }

            Row("SEE", SeeColor, spec.Expect);
            if (withBackHint)
            {
                var hintScale = Mathf.RoundToInt(64f * HowSize / BodySize);
                text.Append($"<size={hintScale}><color=#8C99AD>How it is built: on the back of this sign</color></size>");
                lines += HowSize / BodySize;
            }

            var mesh = DemoKit.Text(sign, "Front", new Vector3(left, -0.05f, 0f), BodySize, TextAnchor.UpperLeft);
            mesh.text = text.ToString().TrimEnd('\n');
            return 0.05f + lines * BodySize * LineFactor + 0.05f;
        }

        /// <summary>How it is built, on the back of the board (read from behind); returns the height it needs.</summary>
        private static float BackText(Transform sign, DemoSpec spec, float width)
        {
            // Read from behind: its own frame turned 180 degrees, so its -X is the reader's left
            var back = new GameObject("Back").transform;
            back.SetParent(sign, false);
            back.localPosition = new Vector3(0f, 0f, 0.06f);
            back.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var left = -width * 0.5f + 0.06f;
            var chars = Mathf.FloorToInt((width - 0.12f) / (BackSize * CharFactor));

            var text = new StringBuilder($"<b>How it is built: {Escape(spec.Feature ?? spec.Title)}</b>\n");
            var lines = 1;
            foreach (var (label, body) in new[]
                     {
                         ("Built with:", spec.BuiltWith), ("Needed to operate:", spec.Needed),
                         ("Also works in:", spec.AlsoIn), ("Source:", spec.Source), ("Check by hand:", spec.ManualCheck),
                     })
            {
                if (string.IsNullOrWhiteSpace(body)) continue;
                var wrapped = DemoKit.Wrap(label + "  " + body.Trim(), chars);
                text.Append("<b>").Append(label).Append("</b>").Append(Escape(wrapped.Substring(label.Length))).Append('\n');
                lines += wrapped.Split('\n').Length;
            }

            var mesh = DemoKit.Text(back, "Back text", new Vector3(left, -0.05f, 0f), BackSize, TextAnchor.UpperLeft);
            mesh.text = text.ToString().TrimEnd('\n');
            mesh.color = new Color(0.78f, 0.82f, 0.88f);
            return 0.05f + lines * BackSize * LineFactor + 0.05f;
        }

        /// <summary>
        /// The DO text as steps: one sentence per step, numbered when there are several, wrapped with a hanging indent.
        /// Numbers already written into the text ("1. Press …") are replaced by the sign's own.
        /// </summary>
        public static string Steps(string text, int chars)
        {
            var sentences = Sentences(text);
            if (sentences.Count == 0) return "";
            if (sentences.Count == 1) return DemoKit.Wrap(sentences[0], chars - 4).Replace("\n", "\n      ");

            var result = new StringBuilder();
            for (var i = 0; i < sentences.Count; i++)
            {
                var number = (i + 1) + ". ";
                var lines = DemoKit.Wrap(sentences[i], chars - 4 - number.Length).Split('\n');
                for (var l = 0; l < lines.Length; l++)
                    result.Append(i == 0 && l == 0 ? "" : "      ").Append(l == 0 ? number : "    ").Append(lines[l]).Append('\n');
            }

            return result.ToString().TrimEnd('\n');
        }

        private static string Label(string label, Color color) => $"<color=#{ColorUtility.ToHtmlStringRGB(color)}><b>{label}</b></color>";

        // A text that itself contains "<" would be read as a rich-text tag
        private static string Escape(string text) => text.Replace("<", "‹").Replace(">", "›");

        /// <summary>The sign's origin is the board's top edge; the board grows downward with the text.</summary>
        private static Transform Face(Transform parent, string name, Vector3 localPosition)
        {
            var sign = new GameObject(name).transform;
            sign.SetParent(parent, false);
            sign.localPosition = localPosition;
            return sign;
        }

        /// <summary>A dark sign board below the sign's top edge, <paramref name="height"/> high.</summary>
        private static void Board(Transform sign, float width, float height)
        {
            var board = DemoKit.Cube("Board", sign, new Vector3(0f, -height * 0.5f, 0.02f), new Vector3(width, height, 0.02f), BoardColor);
            board.GetComponent<Renderer>().sharedMaterial = DemoKit.Material("Paint_Sign", BoardColor);
        }

        /// <summary>The area stripe on top and two legs <paramref name="legHeight"/> down to the floor.</summary>
        private static void Frame(Transform sign, float width, float legHeight, Color areaColor)
        {
            DemoKit.Cube("Area stripe", sign, new Vector3(0f, -0.012f, 0.005f), new Vector3(width, 0.024f, 0.01f), areaColor);
            foreach (var x in new[] { -width * 0.5f + 0.03f, width * 0.5f - 0.03f })
            {
                var leg = DemoKit.Cube("Leg", sign, new Vector3(x, -legHeight * 0.5f, 0.04f), new Vector3(0.03f, legHeight, 0.03f), FrameColor);
                leg.GetComponent<Renderer>().sharedMaterial = DemoKit.Material("Paint_Post", FrameColor);
            }

            DemoKit.MarkStatic(sign.gameObject);
        }

        #endregion
    }
}
