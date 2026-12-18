using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Raum.Sdk;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Raum.Sdk.Editor
{
    /// <summary>The kebab-case form of a type or field name ("HitTarget" → "hit-target"): README anchors, generated check codes.</summary>
    internal static class SdkKebab
    {
        private static readonly Regex Boundary = new Regex("(?<=[a-z0-9])(?=[A-Z])");

        public static string Of(string name) => Boundary.Replace(name ?? "", "-").ToLowerInvariant();
    }

    internal static partial class SdkDoctor
    {
        // ------------------------------------------------------------------------------------------------------
        // The findings of one component, for its inspector (SDK-164): the inspector shows what the Check says
        // instead of restating the rule in its own words.
        // ------------------------------------------------------------------------------------------------------

        // Components whose findings come from a subset of the rules. Anything else falls back to the whole Run(),
        // filtered by Target. A rule here must find the component's findings exactly as the Check tab does, except
        // where a comment says otherwise.
        private static readonly Dictionary<Type, Action<Component, List<SdkFinding>>> FindingRules =
            new Dictionary<Type, Action<Component, List<SdkFinding>>>
            {
                { typeof(GroupValue), (c, f) => CheckGroupValue(f) },
                { typeof(GroupRanking), (c, f) => CheckGroupRanking(f) },
                { typeof(HitSource), (c, f) => CheckHitTarget(f) },
                { typeof(HitTarget), (c, f) => CheckHitTarget(f) },
                { typeof(PositionValue), (c, f) => CheckPositionValue(f) },
                { typeof(AttachToPlayer), (c, f) => CheckAttachToPlayer(f) },
                { typeof(StepSequence), (c, f) => CheckStepSequence(f) },
                { typeof(GrabEvents), (c, f) => CheckGrabEvents(f) },
                { typeof(GrabbableSpawner), (c, f) => CheckGrabbablePhysics(f) },
                { typeof(InteractiveHinge), (c, f) => { CheckHingeButton(f); CheckHingeLimits(f); } },
                { typeof(ValueDisplay), (c, f) => CheckRequiredFields(f) },
                { typeof(TimerDisplay), (c, f) => CheckRequiredFields(f) },
                { typeof(SyncedAnimator), (c, f) => CheckRequiredFields(f) },
                // Only the formula's own rules (expression, rows, target, mode): the whole-scene ones (cycles, shared sinks,
                // Evaluate() wiring) scan every behaviour and would run on every keystroke in the expression field
                {
                    typeof(ValueFormula), (c, f) => FormulaOwnChecks(FormulaInfoOf((ValueFormula)c),
                        (severity, code, message, target) => f.Add(new SdkFinding
                            { Severity = severity, Area = "Content", Code = code, Message = message, Target = target }))
                },
            };

        /// <summary>
        /// The findings of the Check whose Target is this component, most severe first. Cached per component: computed again
        /// after an edit, an undo or a hierarchy change (and after a few seconds regardless), and only while IMGUI lays out,
        /// so a repaint never sees other findings than the layout pass before it. The list is shared: do not change it.
        /// </summary>
        internal static List<SdkFinding> FindingsFor(Component component)
        {
            return component == null ? new List<SdkFinding>() : FindingsCache.Get(component);
        }

        /// <summary>Forget the cached findings (after a fix).</summary>
        internal static void InvalidateFindings() => FindingsCache.Invalidate();

        private static List<SdkFinding> ComputeFindingsFor(Component component)
        {
            // A component in Prefab Mode lives in a preview scene the Check does not scan: scan it for this call, so the
            // inspector keeps its hints there. A prefab asset in the Project window has no scene: no findings.
            var scene = component.gameObject.scene;
            if (!scene.IsValid() || !scene.isLoaded) return new List<SdkFinding>();
            _extraScene = LoadedScenes().Contains(scene) ? default(Scene) : scene;

            try
            {
                var found = new List<SdkFinding>();
                if (FindingRules.TryGetValue(component.GetType(), out var rule))
                {
                    Physics.SyncTransforms();
                    SafeRun(found, component.GetType().Name, list => rule(component, list));
                    found = Sort(found);
                }
                else
                {
                    found = Run();
                }

                return found.Where(f => f.Target == component).ToList();
            }
            finally
            {
                _extraScene = default;
            }
        }

        private static class FindingsCache
        {
            private sealed class Entry
            {
                public int Version;
                public double Time;
                public List<SdkFinding> Findings;
            }

            private static readonly Dictionary<int, Entry> Entries = new Dictionary<int, Entry>();
            private static int _version;

            static FindingsCache()
            {
                EditorApplication.hierarchyChanged += Invalidate;
                Undo.undoRedoPerformed += Invalidate;
                Undo.postprocessModifications += modifications =>
                {
                    Invalidate();
                    return modifications;
                };
            }

            public static void Invalidate() => _version++;

            public static List<SdkFinding> Get(Component component)
            {
                var id = component.GetInstanceID();
                var now = EditorApplication.timeSinceStartup;
                var maxAge = Application.isPlaying ? 5.0 : 2.0;
                var layout = Event.current == null || Event.current.type == EventType.Layout;

                if (Entries.TryGetValue(id, out var entry) && (!layout || (entry.Version == _version && now - entry.Time < maxAge)))
                    return entry.Findings;

                if (Entries.Count > 64) Entries.Clear();
                entry = new Entry { Version = _version, Time = now, Findings = ComputeFindingsFor(component) };
                Entries[id] = entry;
                return entry.Findings;
            }
        }
    }

    /// <summary>Renders SdkDoctor findings in an inspector as help boxes, with the finding's code small below each.</summary>
    internal static class SdkFindingsGui
    {
        private static GUIStyle _codeStyle;

        /// <summary>
        /// Every finding of the component, or with <paramref name="codes"/> only those codes (a hint that belongs next to
        /// one field). Draws nothing when there is none. Same number of controls in the Layout and the Repaint pass.
        /// </summary>
        public static void Draw(Component component, params string[] codes)
        {
            var findings = SdkDoctor.FindingsFor(component);
            if (findings.Count == 0) return;

            if (_codeStyle == null)
            {
                _codeStyle = new GUIStyle(EditorStyles.miniLabel);
                _codeStyle.normal.textColor = Color.gray;
            }

            SdkFinding fixOne = null;
            foreach (var finding in findings)
            {
                if (codes != null && codes.Length > 0 && Array.IndexOf(codes, finding.Code) < 0) continue;

                EditorGUILayout.HelpBox(finding.Message, _typeOf(finding.Severity));
                GUILayout.Label(new GUIContent(finding.Code, "Stable code of this finding — see the README section 'Check findings'."), _codeStyle);
                if (finding.Fix != null && GUILayout.Button(finding.FixLabel ?? "Fix")) fixOne = finding;
            }

            if (fixOne == null) return;

            try
            {
                fixOne.Fix();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }

            SdkDoctor.InvalidateFindings();
            GUIUtility.ExitGUI();
        }

        private static MessageType _typeOf(SdkFindingSeverity severity)
        {
            switch (severity)
            {
                case SdkFindingSeverity.Error: return MessageType.Error;
                case SdkFindingSeverity.Warning: return MessageType.Warning;
                default: return MessageType.Info;
            }
        }
    }
}
