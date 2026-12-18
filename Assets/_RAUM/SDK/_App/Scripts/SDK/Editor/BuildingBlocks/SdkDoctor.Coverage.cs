using System;
using System.Collections.Generic;
using System.Linq;
using Raum.Sdk;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    internal static partial class SdkDoctor
    {
        // ------------------------------------------------------------------------------------------------------
        // Required object-reference fields (SDK-164): one table, one rule
        // ------------------------------------------------------------------------------------------------------

        /// <summary>
        /// One row: a public object-reference field of a shipped component that the component cannot do without, and that no
        /// other rule covers. The rule CheckRequiredFields reports an empty field as a Warning — unless the component gets
        /// the same thing another way (<see cref="Other"/>: an Animator on the same object; <see cref="CalledMethods"/>: an
        /// event that feeds it by calling one of these methods).
        /// </summary>
        private sealed class RequiredField
        {
            public string Code;
            public string Message;                       // {0} = the component's object name
            public Func<List<Component>> All;
            public Func<Component, UnityEngine.Object> Read;
            public Func<Component, bool> Other;          // null = no other way
            public string[] CalledMethods;               // null = not fed by events
        }

        /// <summary>
        /// A row for component T. Code null = "&lt;component&gt;-no-&lt;field&gt;" in kebab-case (timer-display-no-timer); a
        /// row whose problem reads better in its own words (an empty Value Display is fed by events, not "no value") names
        /// its code. Codes are listed in the README section "Check findings" (anchor check-findings) and never change.
        /// </summary>
        private static RequiredField Required<T>(Func<T, UnityEngine.Object> field, string fieldName, string code, string message,
            Func<T, bool> other = null, string[] calledMethods = null) where T : Component
        {
            return new RequiredField
            {
                Code = code ?? SdkKebab.Of(typeof(T).Name) + "-no-" + SdkKebab.Of(fieldName),
                Message = message,
                All = () => FindAll<T>().Cast<Component>().ToList(),
                Read = c => field((T)c),
                Other = other == null ? (Func<Component, bool>)null : c => other((T)c),
                CalledMethods = calledMethods
            };
        }

        // Add a row here, plus its code in the README table (section "Check findings") — nothing else. Before adding one,
        // check that no per-component rule already reports the empty field (Group Ranking, Motion Recorder, Record Table,
        // Hold Action, Position Value, Hit Source and others have their own).
        private static readonly RequiredField[] RequiredFields =
        {
            Required<ValueDisplay>(d => d.value, nameof(ValueDisplay.value), "value-display-no-feed",
                "Value Display '{0}' shows nothing: no Synced Value is set in Value and no event calls its SetNumber(). Drag a Synced Value into Value, or wire a number event (a Record Store's On Record Count Changed, a Value Formula's On Value Changed) to SetNumber.",
                calledMethods: new[] { nameof(ValueDisplay.SetNumber) }),
            Required<TimerDisplay>(d => d.timer, nameof(TimerDisplay.timer), null,
                "Timer Display '{0}' shows nothing: no Synced Timer is set in Timer and no event calls its SetSeconds(). Drag a Synced Timer into Timer, or wire a seconds event (a Record Store's On Last Duration Changed) to SetSeconds.",
                calledMethods: new[] { nameof(TimerDisplay.SetSeconds) }),
            Required<SyncedAnimator>(a => a.animator, nameof(SyncedAnimator.animator), "animator-no-animator",
                "Synced Animator '{0}' syncs nothing: it has no Animator — none is set in Animator and there is none on this object. Drag the Animator in, or put the Synced Animator on the object that has it.",
                other: a => a.GetComponent<Animator>() != null),
        };

        private static void CheckRequiredFields(List<SdkFinding> findings)
        {
            HashSet<(int target, string method)> calls = null;
            foreach (var row in RequiredFields)
            {
                foreach (var component in row.All())
                {
                    if (component == null || row.Read(component) != null) continue;
                    if (row.Other != null && row.Other(component)) continue;
                    if (row.CalledMethods != null)
                    {
                        calls = calls ?? PersistentCallIndex();
                        var id = component.GetInstanceID();
                        if (row.CalledMethods.Any(method => calls.Contains((id, method)))) continue;
                    }

                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = row.Code,
                        Message = string.Format(row.Message, component.name),
                        Target = component
                    });
                }
            }
        }

        /// <summary>Every persistent event call of the open scenes as (instance id of the target, method name).</summary>
        private static HashSet<(int target, string method)> PersistentCallIndex()
        {
            var index = new HashSet<(int, string)>();
            foreach (var behaviour in FindAll<MonoBehaviour>())
            {
                if (behaviour == null) continue;

                using (var serialized = new SerializedObject(behaviour))
                {
                    var property = serialized.GetIterator();
                    var enter = true;
                    while (property.Next(enter))
                    {
                        enter = property.propertyType == SerializedPropertyType.Generic;
                        if (property.name != "m_Calls" || !property.isArray || !property.propertyPath.EndsWith("m_PersistentCalls.m_Calls")) continue;

                        for (var i = 0; i < property.arraySize; i++)
                        {
                            var call = property.GetArrayElementAtIndex(i);
                            var target = call.FindPropertyRelative("m_Target")?.objectReferenceValue;
                            var method = call.FindPropertyRelative("m_MethodName")?.stringValue;
                            if (target != null && !string.IsNullOrEmpty(method)) index.Add((target.GetInstanceID(), method));
                        }
                    }
                }
            }

            return index;
        }

        // ------------------------------------------------------------------------------------------------------
        // Grab Events, Interactive Hinge
        // ------------------------------------------------------------------------------------------------------

        /// <summary>
        /// Grab Events listens to the grabbable item RAUM wraps around a placed model (or around a Grabbable Spawner's
        /// model). In a location, nothing is such an item except what a Grabbable Spawner makes: below the spawner, or the
        /// object the spawner's Target moves in. Elsewhere (a model or an add-on scene) the object becomes the item when
        /// someone places it, so the rule stays silent.
        /// </summary>
        private static void CheckGrabEvents(List<SdkFinding> findings)
        {
            var grabs = FindAll<GrabEvents>();
            if (grabs.Count == 0 || !IsLocationScene()) return;

            var spawnerTargets = FindAll<GrabbableSpawner>().Where(s => s.target != null).Select(s => s.target.transform).ToList();
            foreach (var grab in grabs)
            {
                if (grab.GetComponentInParent<GrabbableSpawner>(true) != null) continue;
                if (spawnerTargets.Any(t => grab.transform == t || grab.transform.IsChildOf(t))) continue;

                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Warning,
                    Area = "Content",
                    Code = "grab-events-no-item",
                    Message = $"Grab Events on '{grab.name}' never fires: nothing here is a grabbable item. In a location only a Grabbable Spawner makes an object grabbable — put the Grab Events on the spawner's model (below it, or the object in its Target). Grab Events on its own belongs on the root of a model that people place from the library.",
                    Target = grab
                });
            }
        }

        /// <summary>
        /// The hinge stops at hard limits (Min / Max Angle): limits beyond ±180°, or a span of 360° or more, give a hinge
        /// that cannot turn endlessly. A hinge with Endless on has no limits (Min / Max are ignored) and no finding.
        /// </summary>
        private static void CheckHingeLimits(List<SdkFinding> findings)
        {
            foreach (var hinge in FindAll<InteractiveHinge>())
            {
                if (hinge.endless) continue;

                var span = hinge.maxAngle - hinge.minAngle;
                if (span < 360f && hinge.minAngle >= -180f && hinge.maxAngle <= 180f) continue;

                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Info,
                    Area = "Content",
                    Code = "hinge-limits-wrap",
                    Message = $"Interactive Hinge '{hinge.name}': Min Angle {hinge.minAngle:0.#}° to Max Angle {hinge.maxAngle:0.#}° spans {span:0.#}° and leaves ±180°. A hinge stops at its limits, so it cannot turn endlessly — switch Endless on for a dial or turntable, or keep the limits within ±180° and let a Synced Timer drive an Animator clip for a constant spin.",
                    Target = hinge
                });
            }
        }
    }
}
