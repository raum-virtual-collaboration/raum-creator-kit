using System.Collections.Generic;
using System.Linq;
using _App.Scripts.VR.Interaction;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    internal static partial class SdkDoctor
    {
        /// <summary>Controls whose input an Interaction Scope blocks (they hold an SdkScopeLink at runtime).</summary>
        private static readonly System.Type[] ScopedControlTypes = { typeof(InteractiveButton), typeof(InteractiveHinge), typeof(InteractiveSlide), typeof(GrabbableSpawner) };

        /// <summary>
        /// Interaction Scope (SDK-85). What is actually wrong, not every combination: a scope over no control or with
        /// nothing to decide; a condition without its object (the scope never opens), an option that does not exist, a
        /// Button-mode button (never On); a toggle that unlocks the scope sitting below it (once Off, nobody can switch
        /// it On again); a condition marked Shared that reads a one-device source; a condition object that can be
        /// switched off at runtime (never started on a device = its start value there, and per person below a Deactivate
        /// Children filter). Info: a control below a scope that events also lock — both apply, which may be intended.
        /// A scope with only per-person conditions over networked
        /// controls is the intended use (observer sees, operator presses) and is not reported.
        /// </summary>
        private static void CheckInteractionScope(List<SdkFinding> findings)
        {
            var scopes = FindAll<InteractionScope>();
            if (scopes.Count == 0) return;

            // Event Gates fed by a one-device event — same rule as the Event Gate check, reused so both stay in step
            var gateFindings = new List<SdkFinding>();
            CheckEventGateInputs(gateFindings);
            var localGates = new HashSet<EventGate>(gateFindings.Select(f => f.Target).OfType<EventGate>());

            var stateTargets = ScopeStateTargets();

            foreach (var scope in scopes)
            {
                var hasControl = ScopedControlTypes.Any(type => scope.GetComponentsInChildren(type, true).Length > 0);
                if (!hasControl)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "scope-no-control",
                        Message = $"Interaction Scope '{scope.name}' has no Interactive Button, Interactive Hinge, Interactive Slide or Grabbable Spawner below it: it blocks nothing. Put it on the parent of the controls.",
                        Target = scope
                    });
                }

                var conditions = (scope.conditions ?? new ScopeCondition[0]).Where(c => c != null).ToList();
                var badges = scope.badges ?? new PlayerBadge[0];
                if (conditions.Count == 0 && badges.Length == 0 && ScopeAllowsAllRoles(scope.allowedRoles))
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "scope-decides-nothing",
                        Message = $"Interaction Scope '{scope.name}' has no condition, allows every role and uses no badge: everyone may always use the controls. Add a condition, roles or badges — or remove it.",
                        Target = scope
                    });
                }

                if (badges.Any(b => b == null))
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "scope-badge-missing",
                        Message = scope.usableFor == BadgeAudience.Holders
                            ? $"Interaction Scope '{scope.name}' has an empty entry in Badges: nobody holds it. Drag the Player Badge in or remove the entry."
                            : $"Interaction Scope '{scope.name}' has an empty entry in Badges: it counts as never held. Drag the Player Badge in or remove the entry.",
                        Target = scope
                    });
                }

                for (var i = 0; i < conditions.Count; i++)
                    CheckScopeCondition(findings, scope, conditions[i], i, localGates, stateTargets);
            }

            CheckScopeAlsoLockedByEvents(findings, scopes);
        }

        private static bool ScopeAllowsAllRoles(UserRoleFlags roles)
        {
            const UserRoleFlags known = UserRoleFlags.guest | UserRoleFlags.user | UserRoleFlags.host | UserRoleFlags.admin |
                                        UserRoleFlags.owner | UserRoleFlags.billinguser | UserRoleFlags.support | UserRoleFlags.superadmin;
            return (roles & known) == known;
        }

        private static void CheckScopeCondition(List<SdkFinding> findings, InteractionScope scope, ScopeCondition condition, int index,
            HashSet<EventGate> localGates, HashSet<GameObject> stateTargets)
        {
            var label = $"Interaction Scope '{scope.name}', condition {index + 1}";

            Component source;
            switch (condition.kind)
            {
                case ScopeConditionKind.EventGateSatisfied: source = condition.eventGate; break;
                case ScopeConditionKind.SelectorOption: source = condition.selector; break;
                case ScopeConditionKind.SequenceAtStep:
                case ScopeConditionKind.SequenceCompleted: source = condition.sequence; break;
                default: source = condition.button; break;
            }

            if (source == null)
            {
                var field = condition.kind == ScopeConditionKind.EventGateSatisfied ? "Event Gate"
                    : condition.kind == ScopeConditionKind.SelectorOption ? "Selector"
                    : condition.kind == ScopeConditionKind.SequenceAtStep || condition.kind == ScopeConditionKind.SequenceCompleted ? "Step Sequence" : "Button";
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Error,
                    Area = "Content",
                    Code = "scope-condition-missing",
                    Message = $"{label} ({ObjectNames.NicifyVariableName(condition.kind.ToString())}) has no {field}: it never holds, so nobody can use the controls below. Drag it in or remove the condition.",
                    Target = scope
                });
                return;
            }

            if (condition.kind == ScopeConditionKind.SelectorOption)
            {
                var count = condition.selector.options?.Length ?? 0;
                if (condition.option < 0 || condition.option >= count)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Error,
                        Area = "Content",
                        Code = "scope-option-out-of-range",
                        Message = $"{label}: Synced Selector '{condition.selector.name}' has no option {condition.option} (it has {count}; the first is 0) — the condition never {(condition.invert ? "fails" : "holds")}.",
                        Target = scope
                    });
                }
            }

            if (condition.kind == ScopeConditionKind.ButtonOn)
            {
                if (condition.button.mode == InteractiveButtonMode.Button)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "scope-button-never-on",
                        Message = $"{label}: Interactive Button '{condition.button.name}' is in Button mode, which is never On. Use Toggle (or Hold) mode, or a Synced Selector.",
                        Target = scope
                    });
                }
                else if (condition.button.transform.IsChildOf(scope.transform))
                {
                    // Not inverted: Off closes the scope, nobody presses it On. Inverted Toggle: On closes it, nobody
                    // switches it Off. (An inverted Hold button opens the scope again when let go.)
                    if (!condition.invert)
                    {
                        findings.Add(new SdkFinding
                        {
                            Severity = SdkFindingSeverity.Warning,
                            Area = "Content",
                            Code = "scope-locks-itself",
                            Message = $"{label}: Interactive Button '{condition.button.name}' opens the scope but sits below it — once it is Off, nobody can press it On again. Move the button outside the scope.",
                            Target = condition.button
                        });
                    }
                    else if (condition.button.mode == InteractiveButtonMode.Toggle)
                    {
                        findings.Add(new SdkFinding
                        {
                            Severity = SdkFindingSeverity.Warning,
                            Area = "Content",
                            Code = "scope-locks-itself",
                            Message = $"{label}: Interactive Button '{condition.button.name}' (inverted) closes the scope when On but sits below it — once it is On, nobody can switch it Off again. Move the button outside the scope.",
                            Target = condition.button
                        });
                    }
                }
            }

            if (condition.reach == ScopeConditionReach.Shared)
            {
                string localWhy = null;
                if (condition.kind == ScopeConditionKind.ButtonOn && !condition.button.networked) localWhy = "the button has Networked off";
                else if (condition.kind == ScopeConditionKind.SelectorOption && !condition.selector.networked) localWhy = "the selector has Networked off";
                else if (condition.kind == ScopeConditionKind.EventGateSatisfied && localGates.Contains(condition.eventGate)) localWhy = "the gate gets an input from an event that runs on one device only";
                else if ((condition.kind == ScopeConditionKind.SequenceAtStep || condition.kind == ScopeConditionKind.SequenceCompleted) && !condition.sequence.networked) localWhy = "the sequence has Networked off";

                if (localWhy != null)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "scope-condition-not-shared",
                        Message = $"{label} is marked Shared, but {localWhy}: the controls are usable for different people at different times. Make the source shared — or set the condition's Reach to This Person if that is the plan.",
                        Target = scope
                    });
                }
            }

            var hidden = ScopeHiddenReason(source.transform, stateTargets);
            if (hidden != null)
            {
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Warning,
                    Area = "Content",
                    Code = "scope-condition-hidden",
                    Message = $"{label} reads '{source.name}', but {hidden}: on a device where it has not started yet it reads its start value (not satisfied / nothing selected / Off). Keep the condition's object always active, outside switched areas.",
                    Target = source
                });
            }
        }

        /// <summary>Objects switched on and off at runtime by Active When On/Off and Active When Selected.</summary>
        private static HashSet<GameObject> ScopeStateTargets()
        {
            var targets = new HashSet<GameObject>();
            void Add(IEnumerable<GameObject> objects)
            {
                if (objects == null) return;
                foreach (var go in objects)
                    if (go != null) targets.Add(go);
            }

            foreach (var button in FindAll<InteractiveButton>())
            {
                Add(button.activeWhenOn);
                Add(button.activeWhenOff);
            }
            foreach (var selector in FindAll<SyncedSelector>())
                foreach (var option in selector.options ?? new SelectorOption[0])
                    if (option != null) Add(option.activeWhenSelected);

            return targets;
        }

        /// <summary>Why the object can be inactive at runtime, or null: inactive in the scene, a switched state object, or
        /// below a child of a Role/Badge Visibility in Deactivate Children mode (then per person).</summary>
        private static string ScopeHiddenReason(Transform t, HashSet<GameObject> stateTargets)
        {
            for (var p = t; p != null; p = p.parent)
            {
                if (!p.gameObject.activeSelf) return $"'{p.name}' is inactive in the scene";
                if (stateTargets.Contains(p.gameObject)) return $"'{p.name}' is switched on and off at runtime (Active When On/Off or Active When Selected)";

                if (p == t) continue;
                var role = p.GetComponent<RoleVisibility>();
                var badge = p.GetComponent<BadgeVisibility>();
                if (IsDeactivatingFilter(role) || IsDeactivatingFilter(badge))
                    return $"'{p.name}' deactivates it for some people ({(IsDeactivatingFilter(role) ? "Role" : "Badge")} Visibility, Deactivate Children)";
                var debug = p.GetComponent<DebugVisibility>();
                if (IsDeactivatingFilter(debug))
                    return $"'{p.name}' deactivates it while the workspace's debug setting is off (Debug Visibility, Deactivate Children)";
            }

            return null;
        }

        /// <summary>A control below a scope that persistent events also lock (Set Interactable / Set Locked): both apply.</summary>
        private static void CheckScopeAlsoLockedByEvents(List<SdkFinding> findings, List<InteractionScope> scopes)
        {
            var reported = new HashSet<Component>();
            foreach (var behaviour in FindAll<MonoBehaviour>())
            {
                if (behaviour == null) continue;

                var so = new SerializedObject(behaviour);
                var it = so.GetIterator();
                var enter = true;
                while (it.Next(enter))
                {
                    enter = it.propertyType == SerializedPropertyType.Generic;
                    if (!enter || !it.isArray || it.name != "m_Calls") continue;

                    for (var i = 0; i < it.arraySize; i++)
                    {
                        var call = it.GetArrayElementAtIndex(i);
                        var target = call.FindPropertyRelative("m_Target")?.objectReferenceValue as Component;
                        var method = call.FindPropertyRelative("m_MethodName")?.stringValue;
                        var locks = (target is InteractiveButton && method == nameof(InteractiveButton.SetInteractable)) ||
                                    (target is InteractiveHinge && method == nameof(InteractiveHinge.SetLocked)) ||
                                    (target is InteractiveSlide && method == nameof(InteractiveSlide.SetLocked));
                        if (!locks || reported.Contains(target)) continue;

                        var scope = scopes.FirstOrDefault(s => target.transform.IsChildOf(s.transform));
                        if (scope == null) continue;

                        reported.Add(target);
                        findings.Add(new SdkFinding
                        {
                            Severity = SdkFindingSeverity.Info,
                            Area = "Content",
                            Code = "scope-control-also-locked",
                            Message = $"'{target.name}' is below Interaction Scope '{scope.name}' and also gets {method}() from '{behaviour.name}': both apply — either can block, neither unblocks the other. Fine if intended; otherwise make it a condition of the scope.",
                            Target = target
                        });
                    }
                }
            }
        }
    }
}
