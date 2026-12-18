using System.Collections.Generic;
using System.Linq;
using System.Text;
using _App.AppAssets.Tools.ToolFactory;
using UnityEngine;

namespace RaumSdkTest.Demo
{
    /// <summary>
    /// The Quest budget (DESIGN §4.6): counts per station root after its Build, compares with the soft / hard limits of
    /// a pure station or a demo, and the scene totals; writes Generated/SdkDemo/Budget.md. A soft limit warns, a hard
    /// limit fails the batch build (after the report is written).
    /// </summary>
    public static class DemoBudget
    {
        public sealed class Count
        {
            public string Id;
            public bool IsDemo;
            /// <summary>TextMesh outside the dressing that are not captions: readouts, boards, texts events write.</summary>
            public int LiveText;
            /// <summary>Sign faces and captions: static texts (to be baked; not in the live limit).</summary>
            public int StaticText;
            public int BakedQuads;
            public int Materials;
            /// <summary>Mesh renderers (primitives, models, lamps); TextMesh not included.</summary>
            public int Primitives;
            /// <summary>Components with a syncId + placeholder spawners, without the station's own Reset pair.</summary>
            public int Synced;
            public int SyncedBudget;
            public int AudioBudget;
            public int Lights;
            public int AudioSources;
            public int Particles;
        }

        private struct Limit
        {
            public int Soft, Hard;
            public Limit(int soft, int hard) { Soft = soft; Hard = hard; }
        }

        // DESIGN §4.6 per station: pure station / demo
        private static readonly Limit LiveTextStation = new Limit(3, 5), LiveTextDemo = new Limit(6, 10);
        private static readonly Limit PrimitivesStation = new Limit(40, 60), PrimitivesDemo = new Limit(80, 120);
        private static readonly Limit SyncedStation = new Limit(6, 10), SyncedDemo = new Limit(14, 24);
        private static readonly Limit AudioStation = new Limit(1, 2), AudioDemo = new Limit(3, 4);
        private static readonly Limit ParticlesStation = new Limit(0, 1), ParticlesDemo = new Limit(1, 2);

        // DESIGN §4.6 scene totals
        public const int TotalSynced = 900;
        public const int TotalLiveText = 300;
        public const int TotalPrimitives = 5000;
        public const int TotalBakedQuads = 350;

        /// <summary>Counts below one station root (its Dressing child holds the static parts).</summary>
        public static Count Measure(DemoSpec spec, Transform root)
        {
            var count = new Count { Id = spec.Id, IsDemo = spec.IsDemo, SyncedBudget = spec.SyncedBudget, AudioBudget = spec.AudioBudget };
            var dressing = root.Find("Dressing");
            foreach (var text in root.GetComponentsInChildren<TextMesh>(true))
            {
                var isStatic = IsStaticText(text) || (dressing != null && text.transform.IsChildOf(dressing));
                if (isStatic) count.StaticText++;
                else count.LiveText++;
            }

            count.BakedQuads = root.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("Baked "));
            count.Primitives = root.GetComponentsInChildren<MeshFilter>(true).Length;
            count.Materials = root.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct().Count();
            count.Synced = Synced(root);
            // The station's own Reset Area + Reset button are not part of the design's "Synced: n"
            var reset = root.Find("Reset");
            var resetButton = reset != null ? reset.GetComponent<Raum.Sdk.InteractiveButton>() : null;
            if (spec.HasReset && resetButton != null && DemoKit.HasSyncId(resetButton)) count.Synced--;
            var resetArea = root.GetComponent<Raum.Sdk.ResetArea>();
            if (spec.HasReset && resetArea != null && DemoKit.HasSyncId(resetArea)) count.Synced--;
            count.Lights = root.GetComponentsInChildren<Light>(true).Length;
            count.AudioSources = root.GetComponentsInChildren<AudioSource>(true).Length;
            count.Particles = root.GetComponentsInChildren<ParticleSystem>(true).Length;
            return count;
        }

        /// <summary>A text that never changes: marked static (signs, headers, labels), a caption or a place label.</summary>
        public static bool IsStaticText(TextMesh text) => text.gameObject.isStatic || text.name.EndsWith(" caption") || text.name == "Label";

        /// <summary>Synced components below a transform: anything with a syncId, and every placeholder spawner.</summary>
        public static int Synced(Transform root)
        {
            var n = 0;
            foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (component == null) continue;
                if (DemoKit.HasSyncId(component) || component is ToolSpawnerBase) n++;
            }

            return n;
        }

        /// <summary>Soft-limit warnings and hard-limit errors of one station.</summary>
        public static void Check(Count c, List<string> errors, List<string> warnings)
        {
            void Compare(string item, int value, Limit limit, int declared = 0, bool raisesHard = false)
            {
                var soft = Mathf.Max(limit.Soft, declared);
                var hard = raisesHard ? Mathf.Max(limit.Hard, declared) : limit.Hard;
                if (value > hard) errors.Add($"'{c.Id}': {item} {value} above the hard limit {hard}");
                else if (value > soft) warnings.Add($"'{c.Id}': {item} {value} above the soft limit {soft}");
            }

            Compare("live texts", c.LiveText, c.IsDemo ? LiveTextDemo : LiveTextStation);
            Compare("primitives", c.Primitives, c.IsDemo ? PrimitivesDemo : PrimitivesStation);
            Compare("synced components", c.Synced, c.IsDemo ? SyncedDemo : SyncedStation, c.SyncedBudget);
            Compare("audio sources", c.AudioSources, c.IsDemo ? AudioDemo : AudioStation, c.AudioBudget, raisesHard: true);
            Compare("particle systems", c.Particles, c.IsDemo ? ParticlesDemo : ParticlesStation);
            if (c.Lights > 0) errors.Add($"'{c.Id}': {c.Lights} realtime light(s) — lamps are emissive spheres (§4.6)");
            if (c.SyncedBudget > 0 && c.Synced > c.SyncedBudget) warnings.Add($"'{c.Id}': synced {c.Synced}, the design says {c.SyncedBudget}");
        }

        /// <summary>
        /// Budget.md: one row per station, the scene totals (everything in the scene, hub and street included) against
        /// the totals of §4.6, and the warnings / errors. Returns the text.
        /// </summary>
        public static string Report(List<Count> stations, IEnumerable<GameObject> sceneRoots, List<string> errors, List<string> warnings)
        {
            var roots = sceneRoots.ToList();
            var liveText = 0;
            var staticText = 0;
            foreach (var text in roots.SelectMany(r => r.GetComponentsInChildren<TextMesh>(true)))
            {
                var inDressing = false;
                for (var t = text.transform; t != null && !inDressing; t = t.parent) inDressing = t.name == "Dressing";
                if (inDressing || IsStaticText(text)) staticText++;
                else liveText++;
            }

            var primitives = roots.Sum(r => r.GetComponentsInChildren<MeshFilter>(true).Length);
            var synced = roots.Sum(r => Synced(r.transform));
            var lights = roots.Sum(r => r.GetComponentsInChildren<Light>(true).Length);
            var baked = roots.Sum(r => r.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("Baked ")));

            if (synced > TotalSynced) errors.Add($"scene: {synced} synced components above {TotalSynced}");
            if (liveText > TotalLiveText) errors.Add($"scene: {liveText} live texts above {TotalLiveText}");
            if (primitives > TotalPrimitives) errors.Add($"scene: {primitives} primitives above {TotalPrimitives}");
            if (lights > 1) errors.Add($"scene: {lights} lights — one directional only");

            var sb = new StringBuilder();
            sb.Append("# SdkDemo budget (generated by Build Demo Scene — do not edit)\n\n");
            sb.Append("Limits: DESIGN §4.6. Station soft / hard — live texts 3/5, primitives 40/60, synced 6/10 (or the design's \"Synced: n\"), ");
            sb.Append("audio 1/2, particles 0/1, realtime lights 0. Demo — 6/10, 80/120, 14/24, 3/4, 1/2, 0. Synced excludes the station's Reset pair. ");
            sb.Append("Static texts = sign faces and captions (to be baked).\n\n");
            sb.Append("| Station | Kind | Live texts | Static texts | Baked quads | Materials | Primitives | Synced (design) | Lights | Audio | Particles |\n");
            sb.Append("|---|---|---|---|---|---|---|---|---|---|---|\n");
            foreach (var c in stations)
                sb.Append($"| {c.Id} | {(c.IsDemo ? "demo" : "station")} | {c.LiveText} | {c.StaticText} | {c.BakedQuads} | {c.Materials} | {c.Primitives} | {c.Synced} ({c.SyncedBudget}) | {c.Lights} | {c.AudioSources} | {c.Particles} |\n");
            sb.Append("\n## Scene totals\n\n| Item | Count | Budget |\n|---|---|---|\n");
            sb.Append($"| Stations | {stations.Count} | — |\n");
            sb.Append($"| Live TextMesh | {liveText} | ≤ {TotalLiveText} |\n");
            sb.Append($"| Static TextMesh (signs, captions, labels) | {staticText} | baked later |\n");
            sb.Append($"| Baked text quads | {baked} | ≤ {TotalBakedQuads} |\n");
            sb.Append($"| Primitives (mesh renderers) | {primitives} | ≤ {TotalPrimitives} |\n");
            sb.Append($"| Synced components | {synced} | ≤ {TotalSynced} |\n");
            sb.Append($"| Lights | {lights} | 1 directional |\n");
            sb.Append("\n## Errors\n\n").Append(errors.Count == 0 ? "none\n" : string.Join("\n", errors.Select(e => "- " + e)) + "\n");
            sb.Append("\n## Warnings\n\n").Append(warnings.Count == 0 ? "none\n" : string.Join("\n", warnings.Select(w => "- " + w)) + "\n");

            System.IO.Directory.CreateDirectory(DemoKit.GeneratedDir);
            System.IO.File.WriteAllText(DemoKit.GeneratedDir + "/Budget.md", sb.ToString());
            return sb.ToString();
        }
    }
}
