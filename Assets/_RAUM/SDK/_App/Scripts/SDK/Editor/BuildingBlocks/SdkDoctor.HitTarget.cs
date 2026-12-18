using System;
using System.Collections.Generic;
using System.Linq;
using _App.AppAssets.Tools.ToolFactory;
using Raum.Sdk;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    internal static partial class SdkDoctor
    {
        /// <summary>One persistent call of a Hit Target event; Mode is the UnityEventCallState mode (4 = float argument).</summary>
        private struct HitCall
        {
            public UnityEngine.Object Target;
            public string Method;
            public int Mode;
            public float Arg;

            public bool HasFloat => Mode == 4;
        }

        /// <summary>
        /// Hit Target and Hit Source: a source nobody can use, on the wrong object or without what it needs; a target
        /// nothing can hit; score, damage and step calls in events that run on the wrong device; Shoot() and
        /// TeleportMe() from events that run on every device.
        /// </summary>
        private static void CheckHitTarget(List<SdkFinding> findings)
        {
            var sources = FindAll<HitSource>();
            var targets = FindAll<HitTarget>();
            if (sources.Count == 0 && targets.Count == 0) return;

            var seen = new HashSet<string>();
            void Add(SdkFindingSeverity severity, string code, string message, UnityEngine.Object target)
            {
                if (!seen.Add(code + "|" + (target != null ? target.GetInstanceID().ToString() : "") + "|" + message)) return;
                findings.Add(new SdkFinding { Severity = severity, Area = "Content", Code = code, Message = message, Target = target });
            }

            HitSources(sources, Add);
            HitTargets(targets, Add);
            HitSharedCalls(Add);
        }

        private static void HitSources(List<HitSource> sources, Action<SdkFindingSeverity, string, string, UnityEngine.Object> add)
        {
            Dictionary<HitSource, bool> shootWired = null;
            var isLocationScene = IsLocationScene();
            foreach (var source in sources)
            {
                if (source == null) continue;

                var belowSpawner = source.GetComponentInParent<GrabbableSpawner>(true) != null;
                // A prefab placed from the library (checked outside a location scene): RAUM wraps its root in a grabbable
                // item that carries the Rigidbody, so the prefab itself has none.
                // (also the prefab open in Prefab Mode: it becomes that model when it is placed)
                var placedModel = !isLocationScene && (PrefabUtility.IsAnyPrefabInstanceRoot(source.transform.root.gameObject) ||
                                                       UnityEditor.SceneManagement.PrefabStageUtility.GetPrefabStage(source.gameObject) != null);

                if (source.mode == HitSourceMode.Ray && source.shootOnUse)
                {
                    var canUse = source.GetComponentsInParent<GrabEvents>(true).Any(g => g.enableUse) ||
                                 source.GetComponentsInParent<GrabbableSpawner>(true).Any(s => s.enableUse);
                    if (!canUse)
                    {
                        shootWired = shootWired ?? HitShootWired();
                        if (!shootWired.ContainsKey(source))
                            add(SdkFindingSeverity.Warning, "hit-source-no-use",
                                $"Hit Source '{source.name}' shoots On Use, but nothing lets anybody use it: there is no Grab Events or Grabbable Spawner with Enable Use on this object or above, and no event calls Shoot(). Turn Enable Use on, or call Shoot() from a button's On Clicked.",
                                source);
                    }
                }

                if (source.GetComponent<GrabbableSpawner>() != null)
                    add(SdkFindingSeverity.Error, "hit-source-on-spawner",
                        $"Hit Source '{source.name}' sits on the same object as a Grabbable Spawner: the spawner stays where it was built, its model moves — put the Hit Source on the model below it.",
                        source);

                if (source.mode == HitSourceMode.Particles && source.particles == null && source.GetComponentInChildren<ParticleSystem>(true) == null)
                    add(SdkFindingSeverity.Error, "hit-source-no-particles",
                        $"Hit Source '{source.name}' is set to Particles, but has no Particle System set and none below it: there are no shots. Set Particles, or put a Particle System below this object.",
                        source);

                if (source.mode == HitSourceMode.Contact)
                {
                    if (source.GetComponentInChildren<Collider>(true) == null)
                        add(SdkFindingSeverity.Error, "hit-source-no-collider",
                            $"Hit Source '{source.name}' is set to Contact, but has no Collider on it or below it: nothing can touch a target. Add a Collider (a trigger is fine).",
                            source);
                    else if (!belowSpawner && !placedModel && source.GetComponentInParent<Rigidbody>(true) == null)
                        add(SdkFindingSeverity.Error, "hit-source-no-collider",
                            $"Hit Source '{source.name}' is set to Contact, but there is no Rigidbody on this object or above it: trigger and contact messages need a Rigidbody on one side — any grabbable or placed model has one. Add a Rigidbody (kinematic is fine) or put the source on a model.",
                            source);
                }

                if ((source.mode == HitSourceMode.Particles || source.mode == HitSourceMode.Contact) && !belowSpawner && !HasPhotonViewAbove(source.transform))
                    add(SdkFindingSeverity.Info, "hit-source-unowned",
                        $"Hit Source '{source.name}' ({source.mode}) is not on a model from a Grabbable Spawner and has no PhotonView above it: its hits are decided by the host (the first person in the session); a hidden host = no hits. A model placed from the library is decided by the person who holds or moved it.",
                        source);

                // The magazine (SDK-101 r): a Synced Value that counts whole shots, with room for at least one
                if (source.ammo != null && source.mode == HitSourceMode.Ray)
                {
                    var ammo = source.ammo;
                    if (ammo.max < 1f)
                        add(SdkFindingSeverity.Error, "hit-source-ammo",
                            $"Hit Source '{source.name}' has the Synced Value '{ammo.name}' as Ammo, but its Max is {ammo.max.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}: the magazine holds nothing, the source never shoots. Set Max to the magazine size (and Start Value to it for a full start).",
                            source);
                    else if (!ammo.integer || ammo.min > 0f || ammo.smoothSeconds > 0f)
                        add(SdkFindingSeverity.Warning, "hit-source-ammo",
                            $"Hit Source '{source.name}' counts shots in the Synced Value '{ammo.name}', which {(ammo.integer ? "" : "is not Integer")}{(!ammo.integer && (ammo.min > 0f || ammo.smoothSeconds > 0f) ? ", " : "")}{(ammo.min > 0f ? "has Min above 0 (it never runs empty)" : "")}{(ammo.min > 0f && ammo.smoothSeconds > 0f ? ", " : "")}{(ammo.smoothSeconds > 0f ? "glides (Smooth Seconds)" : "")}: set Integer on, Min 0 and Smooth Seconds 0 for a magazine.",
                            source);
                    if (ammo.startValue < ammo.max - 0.5f)
                        add(SdkFindingSeverity.Info, "hit-source-ammo",
                            $"Hit Source '{source.name}': the magazine '{ammo.name}' starts at {ammo.startValue.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)} of {ammo.max.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)} shots (Start Value below Max): the first person has to Reload() first.",
                            source);
                }
                else if (source.ammo != null)
                    add(SdkFindingSeverity.Info, "hit-source-ammo",
                        $"Hit Source '{source.name}' has Ammo set but is in {source.mode} mode: the magazine, Reload() and On Empty apply to Ray only.",
                        source);
            }
        }

        /// <summary>PhotonView is not part of the public SDK: found by type name.</summary>
        private static bool HasPhotonViewAbove(Transform t)
        {
            foreach (var component in t.GetComponentsInParent<Component>(true))
                if (component != null && component.GetType().Name == "PhotonView") return true;
            return false;
        }

        /// <summary>Hit Sources that some persistent event calls Shoot() on.</summary>
        private static Dictionary<HitSource, bool> HitShootWired()
        {
            var wired = new Dictionary<HitSource, bool>();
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
                            if (call.FindPropertyRelative("m_Target")?.objectReferenceValue is HitSource source &&
                                call.FindPropertyRelative("m_MethodName")?.stringValue == nameof(HitSource.Shoot))
                                wired[source] = true;
                        }
                    }
                }
            }
            return wired;
        }

        private static void HitTargets(List<HitTarget> targets, Action<SdkFindingSeverity, string, string, UnityEngine.Object> add)
        {
            HashSet<GameObject> stateTargets = null;
            foreach (var target in targets)
            {
                if (target == null) continue;

                if (target.targets == HitTargetKind.ThisObject && target.GetComponentInChildren<Collider>(true) == null)
                    add(SdkFindingSeverity.Error, "hit-target-no-collider",
                        $"Hit Target '{target.name}' targets This Object, but there is no Collider on it or below it: nothing can be hit. Add a Collider, or set Targets to People.",
                        target);

                var local = HitCallsOf(target, nameof(HitTarget.OnLocalHit));
                if (target.targets == HitTargetKind.ThisObject && local.Count > 0)
                    add(SdkFindingSeverity.Warning, "hit-local-hit-on-object",
                        $"Hit Target '{target.name}' has On Local Hit listeners but targets This Object: On Local Hit fires only for the person who was hit, and an object has no person — it never fires. Use On Hit, or set Targets to People.",
                        target);

                foreach (var call in local)
                {
                    if (call.Target == null) continue;
                    var method = call.Method;
                    var scores =
                        (call.Target is GroupValue && (method == nameof(GroupValue.IncrementMine) || (method == nameof(GroupValue.AddMine) && call.HasFloat && call.Arg > 0f))) ||
                        (call.Target is SyncedValue && (method == nameof(SyncedValue.Increment) || (method == nameof(SyncedValue.Add) && call.HasFloat && call.Arg > 0f))) ||
                        call.Target is RecordStore;
                    if (!scores) continue;

                    add(SdkFindingSeverity.Warning, "hit-score-from-local-hit",
                        $"Hit Target '{target.name}' → On Local Hit calls {HitCallName(call)}: On Local Hit runs on the person who was hit, so the victim would score. Score from On Hit (it runs on the shooter), and use On Local Hit for what the hit person suffers.",
                        target);
                }

                foreach (var eventName in new[] { nameof(HitTarget.OnHit), nameof(HitTarget.OnHitEffect) })
                {
                    foreach (var call in HitCallsOf(target, eventName))
                    {
                        if (call.Target == null) continue;
                        var method = call.Method;
                        var damages =
                            (call.Target is GroupValue && (method == nameof(GroupValue.DecrementMine) || (method == nameof(GroupValue.AddMine) && call.HasFloat && call.Arg < 0f))) ||
                            (call.Target is PlayerBadge && (method == nameof(PlayerBadge.GiveToMe) || method == nameof(PlayerBadge.TakeFromMe))) ||
                            (call.Target is TeleportDestinationSpawner && method == nameof(TeleportDestinationSpawner.TeleportMe));
                        if (!damages) continue;

                        var why = eventName == nameof(HitTarget.OnHit)
                            ? "On Hit runs on the shooter, so the shooter would be damaged"
                            : "On Hit Effect acts on the shooter only (it runs on every device, for each device's own person), so it cannot hurt the person who was hit";
                        add(SdkFindingSeverity.Warning, "hit-damage-from-hit",
                            $"Hit Target '{target.name}' → {ObjectNames.NicifyVariableName(eventName)} calls {HitCallName(call)}: {why}. Put damage, badges and teleports on On Local Hit (it runs on the person who was hit).",
                            target);
                    }
                }

                foreach (var eventName in new[] { nameof(HitTarget.OnHitEffect), nameof(HitTarget.OnHitCountChanged) })
                {
                    foreach (var call in HitCallsOf(target, eventName))
                    {
                        if (call.Target == null) continue;
                        if (!HitStepCalls.TryGetValue((call.Target.GetType(), call.Method), out var step)) continue;

                        add(SdkFindingSeverity.Warning, "hit-step-from-effect",
                            $"{step.target} '{call.Target.name}' gets {call.Method}() from Hit Target '{target.name}' → {ObjectNames.NicifyVariableName(eventName)}, which runs on every device: each device adds a step. Use a call with a fixed result ({step.alternative}), or On Hit (it runs once, on the shooter).",
                            call.Target);
                    }
                }

                if (target.targets == HitTargetKind.People)
                {
                    stateTargets = stateTargets ?? ScopeStateTargets();
                    var hidden = ScopeHiddenReason(target.transform, stateTargets);
                    if (hidden != null)
                        add(SdkFindingSeverity.Info, "hit-people-hidden",
                            $"Hit Target '{target.name}' targets People, but {hidden}: hidden people get no On Local Hit (score without damage). Keep the Hit Target always active, outside switched areas.",
                            target);
                }
            }
        }

        // SDK-150: one table for every step-call rule (SdkDoctor.StepCalls + Synced Value + per-person Group Value steps)
        private static Dictionary<(Type, string), (string target, string alternative)> HitStepCalls => StepCallsWithPersonSteps;

        private static string HitCallName(HitCall call)
        {
            var type = ObjectNames.NicifyVariableName(call.Target.GetType().Name);
            var argument = call.HasFloat ? call.Arg.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) : "";
            return $"{type} '{call.Target.name}' {call.Method}({argument})";
        }

        /// <summary>The persistent calls of one public UnityEvent field of a Hit Target, with the float argument of each.</summary>
        private static List<HitCall> HitCallsOf(Component owner, string eventField)
        {
            var result = new List<HitCall>();
            using (var serialized = new SerializedObject(owner))
            {
                var calls = serialized.FindProperty(eventField + ".m_PersistentCalls.m_Calls");
                for (var i = 0; calls != null && calls.isArray && i < calls.arraySize; i++)
                {
                    var call = calls.GetArrayElementAtIndex(i);
                    result.Add(new HitCall
                    {
                        Target = call.FindPropertyRelative("m_Target")?.objectReferenceValue,
                        Method = call.FindPropertyRelative("m_MethodName")?.stringValue ?? "",
                        Mode = call.FindPropertyRelative("m_Mode")?.intValue ?? -1,
                        Arg = call.FindPropertyRelative("m_Arguments.m_FloatArgument")?.floatValue ?? 0f
                    });
                }
            }
            return result;
        }

        private static void HitSharedCalls(Action<SdkFindingSeverity, string, string, UnityEngine.Object> add)
        {
            foreach (var (source, eventName, evt) in SharedStateEvents())
            {
                if (source == null || evt == null) continue;

                for (var i = 0; i < evt.GetPersistentEventCount(); i++)
                {
                    var target = evt.GetPersistentTarget(i);
                    var method = evt.GetPersistentMethodName(i);
                    var origin = $"{source.name} → {eventName}";

                    if (target is HitSource shooter && method == nameof(HitSource.Shoot))
                        add(SdkFindingSeverity.Warning, "hit-shoot-from-state",
                            $"Hit Source '{shooter.name}' gets Shoot() from {origin}, which runs on every device: every device present shoots, and late joiners again. Fire it from On Clicked of one (networked) button.",
                            shooter);
                    else if (target is HitSource reloader && method == nameof(HitSource.Reload))
                        add(SdkFindingSeverity.Warning, "hit-reload-from-state",
                            $"Hit Source '{reloader.name}' gets Reload() from {origin}, which runs on every device: every device present reloads this magazine, and late joiners again. Use On Clicked of a reload button, or an On Local … event (Grab Events On Released).",
                            reloader);
                    else if (target is TeleportDestinationSpawner spawner && method == nameof(TeleportDestinationSpawner.TeleportMe))
                        add(SdkFindingSeverity.Warning, "teleport-me-from-state",
                            $"Teleport Destination '{spawner.name}' gets TeleportMe() from {origin}, which runs on every device: everyone present is teleported, and late joiners again. Use On Clicked, or an On Local … event (Hit Target On Local Hit, Group Value On Mine Reached Min).",
                            spawner);
                }
            }
        }
    }
}
