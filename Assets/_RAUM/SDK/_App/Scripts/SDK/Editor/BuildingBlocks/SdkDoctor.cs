using System;
using System.Collections.Generic;
using System.Linq;
using _App.AppAssets.Tools.ToolFactory;
using _BLX.Lib.Tools;
using Raum.Sdk;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Raum.Sdk.Editor
{
    internal enum SdkFindingSeverity
    {
        Error,
        Warning,
        Info
    }

    internal class SdkFinding
    {
        public SdkFindingSeverity Severity;

        // Stable kebab-case id of the problem (e.g. "hinge-no-button"); never renamed once shipped — customers, the
        // README table "Check findings" and AI skills refer to it. The same problem raised from two places shares one code.
        public string Code;

        public string Area; // "Location" or "Content"
        public string Message; // one short English sentence for customers, plain words
        public UnityEngine.Object Target; // object to select/ping, may be null
        public string FixLabel; // null = no fix button
        public Action Fix; // null = no fix
    }

    /// <summary>
    /// Runs a set of read-only checks ("Check" tab of the RAUM Building Blocks window) over every loaded scene and
    /// reports findings a customer can act on. Never modifies the scene by itself; fixes (only where offered) go
    /// through Undo.
    /// </summary>
    internal static partial class SdkDoctor
    {
        private const string CustomScriptCheckName = "custom scripts";

        public static List<SdkFinding> Run()
        {
            var findings = new List<SdkFinding>();

            // Raycast rules (teleport floor, ride floor) must see colliders created or moved by an editor script in the
            // same tick: with Physics.autoSyncTransforms off they are not in the physics scene yet (false teleport-no-floor)
            Physics.SyncTransforms();

            var isLocationScene = IsLocationScene();
            if (isLocationScene)
            {
                SafeRun(findings, "no spawn point", CheckNoSpawnPoint);
                SafeRun(findings, "spawn point floor", CheckSpawnFloor);
                SafeRun(findings, "camera and event system", CheckAppOwnedObjects);
                SafeRun(findings, "teleport destination floor", CheckTeleportFloor);
                SafeRun(findings, "overlapping spawners", CheckOverlappingSpawners);
                SafeRun(findings, "no voice zone", CheckNoVoiceZone);
            }

            SafeRun(findings, "voice levels", CheckVoiceLevels);

            SafeRun(findings, "tool selector ids", CheckToolSelectorIds);

            SafeRun(findings, "missing scripts", CheckMissingScripts);
            SafeRun(findings, CustomScriptCheckName, CheckCustomScripts);
            SafeRun(findings, "duplicate sync ids", CheckSyncIds);
            SafeRun(findings, "button collider", CheckButtonCollider);
            SafeRun(findings, "button press side", CheckButtonPressSide);
            SafeRun(findings, "selector toggle buttons", CheckSelectorToggleButtons);
            SafeRun(findings, "grabbable spawner", CheckGrabbableSpawner);
            SafeRun(findings, "speak aloud zone", CheckSpeakAloudZone);
            SafeRun(findings, "presence zone", CheckPresenceZone);
            SafeRun(findings, "walk-in triggers", CheckWalkInTriggers);
            SafeRun(findings, "event gate inputs", CheckEventGateInputs);
            SafeRun(findings, "event gate sources", CheckEventGateSources);
            SafeRun(findings, "shared setter from local event", CheckSharedSetterFromLocalEvent);
            SafeRun(findings, "step sequence", CheckStepSequence);
            SafeRun(findings, "record store begin", CheckRecordStoreBegin);
            SafeRun(findings, "record store per person", CheckRecordStorePerPerson);
            SafeRun(findings, "group value", CheckGroupValue);
            SafeRun(findings, "vote", CheckVote);
            SafeRun(findings, "group ranking", CheckGroupRanking);
            SafeRun(findings, "hit target", CheckHitTarget);
            SafeRun(findings, "value formula", CheckValueFormula);
            SafeRun(findings, "record table", CheckRecordTable);
            SafeRun(findings, "record formula", CheckRecordFormula);
            SafeRun(findings, "record rounds", CheckRecordRounds);
            SafeRun(findings, "hold action", CheckHoldAction);
            SafeRun(findings, "bot", CheckBot);
            _checkBotConversation(findings);
            SafeRun(findings, "bot body", CheckBotBody);
            SafeRun(findings, "music speakers", CheckMusicSpeakers);
            SafeRun(findings, "audio sources", CheckAudioSources);
            SafeRun(findings, "sound zones", CheckSoundZones);
            SafeRun(findings, "feedback", CheckFeedback);
            SafeRun(findings, "synced value relative calls", CheckSyncedValueRelativeCalls);
            SafeRun(findings, "step calls from state events", CheckStepCallsFromStateEvents);
            SafeRun(findings, "hinge button", CheckHingeButton);
            SafeRun(findings, "hinge limits", CheckHingeLimits);
            SafeRun(findings, "grab events", CheckGrabEvents);
            SafeRun(findings, "grabbable physics", CheckGrabbablePhysics);
            SafeRun(findings, "required fields", CheckRequiredFields);
            SafeRun(findings, "interactive slide", CheckInteractiveSlide);
            SafeRun(findings, "snap zone options", CheckSnapZoneOptions);
            SafeRun(findings, "snap zone wrong parts", CheckSnapWrong);
            SafeRun(findings, "snap zone overlap", CheckSnapZoneOverlap);
            SafeRun(findings, "snap points in boxes", CheckSnapPointsInBoxes);
            SafeRun(findings, "ride area", CheckRideArea);
            SafeRun(findings, "motion recorder", CheckMotionRecorder);
            SafeRun(findings, "badge visibility", CheckBadgeVisibility);
            SafeRun(findings, "player badge", CheckPlayerBadge);
            SafeRun(findings, "attach to player", CheckAttachToPlayer);
            SafeRun(findings, "position value", CheckPositionValue);
            SafeRun(findings, "interaction scope", CheckInteractionScope);
            SafeRun(findings, "visibility deactivate targets", CheckVisibilityDeactivateTargets);
            SafeRun(findings, "room label", CheckRoomLabel);
            SafeRun(findings, "textmeshpro resources", CheckTmpResources);
            SafeRun(findings, "reset coverage", CheckResetCoverage);
            SafeRun(findings, "reset area", CheckResetArea);
            SafeRun(findings, "animation bindings", CheckAnimationBindings);
            SafeRun(findings, "missing assets", CheckMissingAssets);
            SafeRun(findings, "ktx2 textures", CheckKtx2);
            SafeRun(findings, "xr setup", CheckXrSetup);
            SafeRun(findings, "runtime sharing", CheckRuntimeSharing);

            return Sort(findings);
        }

        // ------------------------------------------------------------------------------------------------------
        // Infrastructure
        // ------------------------------------------------------------------------------------------------------

        /// <summary>Code of the summary line a capped rule adds ("...and 12 more").</summary>
        private const string MoreFindingsCode = "more-findings";

        private static void SafeRun(List<SdkFinding> findings, string checkName, Action<List<SdkFinding>> check)
        {
            var first = findings.Count;
            try
            {
                check(findings);
            }
            catch (Exception e)
            {
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Info,
                    Code = "check-failed",
                    Area = "Content",
                    Message = $"Check {checkName} failed: {e.Message}",
                    Target = null,
                    FixLabel = null,
                    Fix = null
                });
            }

            // Every finding needs its stable code (README "Check findings", SdkCheck output); a forgotten one is a bug in the rule
            for (var i = first; i < findings.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(findings[i].Code)) continue;
                Debug.LogError($"[RAUM Check] Rule '{checkName}' added a finding without a Code: \"{findings[i].Message}\". Give it a stable code in SdkDoctor.");
                findings[i].Code = "uncoded";
            }
        }

        private static List<SdkFinding> Sort(List<SdkFinding> findings)
        {
            return findings
                .OrderBy(f => SeverityRank(f.Severity))
                .ThenBy(f => AreaRank(f.Area))
                .ToList();
        }

        private static int SeverityRank(SdkFindingSeverity severity)
        {
            switch (severity)
            {
                case SdkFindingSeverity.Error: return 0;
                case SdkFindingSeverity.Warning: return 1;
                default: return 2;
            }
        }

        private static int AreaRank(string area) => area == "Location" ? 0 : 1;

        // The scene of a prefab open in Prefab Mode, while FindingsFor computes the findings of one of its components for the
        // inspector (SdkDoctor.Findings.cs). The Check itself covers the loaded scenes only (README 3.6: a prefab through an
        // instance in a scene).
        private static Scene _extraScene;

        private static IEnumerable<Scene> LoadedScenes()
        {
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded) yield return scene;
            }

            if (_extraScene.IsValid() && _extraScene.isLoaded) yield return _extraScene;
        }

        private static bool ShouldSkip(GameObject go)
        {
            return (go.hideFlags & HideFlags.HideAndDontSave) != 0 || (go.hideFlags & HideFlags.DontSaveInEditor) != 0;
        }

        /// <summary>All components of type T below any root of any loaded scene, including inactive objects, skipping
        /// hideFlags HideAndDontSave / DontSaveInEditor objects.</summary>
        private static List<T> FindAll<T>() where T : Component
        {
            var result = new List<T>();
            foreach (var scene in LoadedScenes())
            {
                foreach (var root in scene.GetRootGameObjects())
                {
                    if (ShouldSkip(root)) continue;
                    foreach (var component in root.GetComponentsInChildren<T>(true))
                    {
                        if (component != null && !ShouldSkip(component.gameObject)) result.Add(component);
                    }
                }
            }

            return result;
        }

        private static List<GameObject> FindAllGameObjects()
        {
            var result = new List<GameObject>();
            foreach (var scene in LoadedScenes())
            {
                foreach (var root in scene.GetRootGameObjects())
                {
                    if (ShouldSkip(root)) continue;
                    foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    {
                        if (t != null && !ShouldSkip(t.gameObject)) result.Add(t.gameObject);
                    }
                }
            }

            return result;
        }

        private static Action MakeSaveSceneFix(Scene scene)
        {
            return () =>
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            };
        }

        // Snap zones are content-level (assembly tasks in add-ons and spawnable objects), not a sign of a location
        private static List<ToolSpawnerBase> ToolSpawners()
        {
            return FindAll<ToolSpawnerBase>().Where(s => !(s is SnapDropZoneSpawner)).ToList();
        }

        private static bool IsLocationScene()
        {
            return ToolSpawners().Count > 0 || FindAll<VoiceZone>().Count > 0;
        }

        // ------------------------------------------------------------------------------------------------------
        // Location checks
        // ------------------------------------------------------------------------------------------------------

        private static void CheckNoSpawnPoint(List<SdkFinding> findings)
        {
            if (FindAll<SpawnLocationSpawner>().Count == 0)
            {
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Warning,
                    Area = "Location",
                    Code = "no-spawn-point",
                    Message = "No spawn point (Spawner_SpawnPoint): in a location, people start at the scene origin. Ignore this for add-ons.",
                    Target = null
                });
            }
        }

        private static void CheckSpawnFloor(List<SdkFinding> findings)
        {
            foreach (var spawn in FindAll<SpawnLocationSpawner>())
            {
                if (!spawn.gameObject.activeInHierarchy) continue;
                // Same reach as teleport-no-floor
                if (Physics.Raycast(spawn.transform.position + Vector3.up * 0.5f, Vector3.down, 3.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;

                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Warning,
                    Area = "Location",
                    Code = "spawn-no-floor",
                    Message = "Spawn point: no floor under it (no collider from 0.5 m above to 3 m below). Ignore this if the floor is in another scene.",
                    Target = spawn.gameObject
                });
            }
        }

        /// <summary>
        /// The app brings the camera and the EventSystem; the ones of a new scene are easily left behind. Not in play mode
        /// (there they are the app's own), not below an EditorOnly object (not in bundles), not a camera that draws into a
        /// Render Texture (a mirror, a monitor).
        /// </summary>
        private static void CheckAppOwnedObjects(List<SdkFinding> findings)
        {
            if (Application.isPlaying) return;

            foreach (var camera in FindAll<Camera>())
            {
                if (!camera.isActiveAndEnabled || camera.targetTexture != null || IsEditorOnly(camera.transform)) continue;
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Warning,
                    Area = "Location",
                    Code = "camera-in-location",
                    Message = $"Camera '{camera.name}' in a location: RAUM brings its own camera and can take this one for it. Delete it.",
                    Target = camera.gameObject
                });
            }

            foreach (var eventSystem in FindAll<UnityEngine.EventSystems.EventSystem>())
            {
                if (!eventSystem.isActiveAndEnabled || IsEditorOnly(eventSystem.transform)) continue;
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Warning,
                    Area = "Location",
                    Code = "event-system-in-location",
                    Message = $"EventSystem '{eventSystem.name}' in a location: RAUM brings its own, a second one can disturb pointing and clicking. Delete it.",
                    Target = eventSystem.gameObject
                });
            }
        }

        private static bool IsEditorOnly(Transform transform)
        {
            for (var t = transform; t != null; t = t.parent)
                if (t.CompareTag("EditorOnly")) return true;
            return false;
        }

        private static void CheckTeleportFloor(List<SdkFinding> findings)
        {
            foreach (var spawner in FindAll<TeleportDestinationSpawner>())
            {
                // People land at the landing point (Teleport Destination, empty = the placeholder), not at the
                // placeholder: an in-scene teleporter moves it elsewhere. A seat (Adjust To Seated) lands standing
                // people 0.4 m below it, so the ray starts 0.5 m above and reaches 3 m down; trigger zones are no floor
                var landing = spawner.teleportDestination != null ? spawner.teleportDestination : spawner.transform;
                var origin = landing.position + Vector3.up * 0.5f;
                if (!Physics.Raycast(origin, Vector3.down, 3.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Location",
                        Code = "teleport-no-floor",
                        Message = "Teleport destination: no floor at the landing point (no collider from 0.5 m above to 3 m below its Teleport Destination).",
                        Target = landing.gameObject
                    });
                }

                // RAUM makes the pointer area a sphere as wide as the largest scale: a box-shaped scale (an arch
                // opening 1.5 × 2.4 × 0.3) becomes a 2.4 m ball that catches pointing at the floor in front of it
                var area = spawner.teleportCollider != null ? spawner.teleportCollider : spawner.transform;
                var scale = area.lossyScale;
                var largest = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
                var smallest = Mathf.Min(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
                if (largest > 1.5f * smallest + 0.01f)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Location",
                        Code = "teleport-area-stretched",
                        Message = $"Teleport destination: the pointer area is scaled unevenly ({scale.x:0.##} × {scale.y:0.##} × {scale.z:0.##}). " +
                                  $"RAUM makes it a sphere {largest:0.##} m wide, so pointing beside the target also teleports here. Scale Teleport Collider evenly.",
                        Target = area.gameObject
                    });
                }
            }
        }

        /// <summary>
        /// A held part inside two snap zone boxes is handed to one of them only: when that is the other zone (occupied or the
        /// wrong tag), letting go does nothing and the part never snaps (Night Castle: upper crest boxes moved onto the lower
        /// ones with Trigger Offset, so the gate never opened). Size and Trigger Offset are world units in the zone's axes.
        /// </summary>
        private static void CheckSnapZoneOverlap(List<SdkFinding> findings)
        {
            Bounds Box(SnapDropZoneSpawner zone)
            {
                var t = zone.transform;
                var center = t.position + t.rotation * zone.triggerOffset;
                var half = new Vector3(Mathf.Abs(zone.size.x), Mathf.Abs(zone.size.y), Mathf.Abs(zone.size.z)) * 0.5f;
                var bounds = new Bounds(center, Vector3.zero);
                for (var i = 0; i < 8; i++)
                    bounds.Encapsulate(center + t.rotation * Vector3.Scale(half, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                return bounds;
            }

            var zones = FindAll<SnapDropZoneSpawner>().ToList();
            var boxes = zones.Select(Box).ToList();
            for (var i = 0; i < zones.Count; i++)
            {
                for (var j = i + 1; j < zones.Count; j++)
                {
                    var a = boxes[i];
                    var b = boxes[j];
                    var depth = Mathf.Min(Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x),
                        Mathf.Min(Mathf.Min(a.max.y, b.max.y) - Mathf.Max(a.min.y, b.min.y), Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z)));
                    if (depth <= 0.01f) continue;

                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "snap-zones-overlap",
                        Message = $"The trigger boxes of the snap zones {zones[i].name} and {zones[j].name} overlap: a part held in both is handed to one zone only and may never snap. Make the boxes smaller or move them apart (Size, Trigger Offset).",
                        Target = zones[i]
                    });
                }
            }
        }

        private static void CheckOverlappingSpawners(List<SdkFinding> findings)
        {
            // Several snap zones on one slot (different allowed tags) are intended
            var spawners = ToolSpawners();
            for (var i = 0; i < spawners.Count; i++)
            {
                for (var j = i + 1; j < spawners.Count; j++)
                {
                    if (Vector3.Distance(spawners[i].transform.position, spawners[j].transform.position) < 0.1f)
                    {
                        findings.Add(new SdkFinding
                        {
                            Severity = SdkFindingSeverity.Warning,
                            Area = "Location",
                            Code = "spawners-overlap",
                            Message = "Two spawners at the same spot.",
                            Target = spawners[i]
                        });
                    }
                }
            }
        }

        private static void CheckNoVoiceZone(List<SdkFinding> findings)
        {
            if (FindAll<VoiceZone>().Count == 0)
            {
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Warning,
                    Area = "Location",
                    Code = "no-voice-zone",
                    Message = "No Voice Zone: in a location nobody hears anybody — add one covering the walkable area (Priority Low is enough). Ignore this for add-ons.",
                    Target = null
                });
            }
        }

        /// <summary>
        /// Tool selection panels are configured in RAUM by their Id. An empty Id falls back to the object name at
        /// runtime (breaks on rename, collides with same-named copies); two panels with one Id get the same tools.
        /// Checked across all loaded scenes.
        /// </summary>
        private static void CheckToolSelectorIds(List<SdkFinding> findings)
        {
            var selectors = FindAll<ToolSelectorSpawner>();
            if (selectors.Count == 0) return;

            foreach (var selector in selectors.Where(s => string.IsNullOrWhiteSpace(s.id)))
            {
                var target = selector;
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Error,
                    Area = "Location",
                    Code = "tool-selector-no-id",
                    Message = $"Tool selection panel '{selector.name}' has no Id — RAUM configures its tools by Id.",
                    Target = selector,
                    FixLabel = "Use name",
                    Fix = () => SetToolSelectorId(target, UniqueToolSelectorId(target.name, target))
                });
            }

            foreach (var group in selectors.Where(s => !string.IsNullOrWhiteSpace(s.id)).GroupBy(s => s.id.Trim()))
            {
                var list = group.ToList();
                if (list.Count <= 1) continue;

                var copies = list.Skip(1).ToList();
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Error,
                    Area = "Location",
                    Code = "tool-selector-duplicate-id",
                    Message = $"{list.Count} tool selection panels share the Id '{group.Key}' ({string.Join(", ", list.Select(s => s.name).Distinct())}) — they get the same tools.",
                    Target = list[1],
                    FixLabel = "Make unique",
                    Fix = () =>
                    {
                        foreach (var copy in copies)
                        {
                            if (copy != null) SetToolSelectorId(copy, UniqueToolSelectorId(copy.id.Trim(), copy));
                        }
                    }
                });
            }
        }

        /// <summary>The wanted id, or wanted_2, wanted_3 … — unique among all tool selectors except the given one.</summary>
        private static string UniqueToolSelectorId(string wanted, ToolSelectorSpawner self)
        {
            var taken = new HashSet<string>(FindAll<ToolSelectorSpawner>()
                .Where(s => s != self && !string.IsNullOrWhiteSpace(s.id))
                .Select(s => s.id.Trim()));

            var id = string.IsNullOrWhiteSpace(wanted) ? "ToolSelector" : wanted.Trim();
            if (!taken.Contains(id)) return id;

            for (var i = 2; ; i++)
            {
                var candidate = id + "_" + i;
                if (!taken.Contains(candidate)) return candidate;
            }
        }

        private static void SetToolSelectorId(ToolSelectorSpawner selector, string id)
        {
            if (selector == null) return;

            Undo.RecordObject(selector, "Set Tool Selector Id");
            selector.id = id;
            EditorUtility.SetDirty(selector);
            if (selector.gameObject.scene.IsValid()) EditorSceneManager.MarkSceneDirty(selector.gameObject.scene);
        }

        // ------------------------------------------------------------------------------------------------------
        // Content checks
        // ------------------------------------------------------------------------------------------------------

        private static void CheckMissingScripts(List<SdkFinding> findings)
        {
            foreach (var go in FindAllGameObjects())
            {
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go) <= 0) continue;

                var target = go;
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Error,
                    Area = "Content",
                    Code = "missing-script",
                    Message = $"Missing script on {go.name}.",
                    Target = go,
                    FixLabel = "Remove",
                    Fix = () =>
                    {
                        Undo.RegisterCompleteObjectUndo(target, "Remove Missing Scripts");
                        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(target);
                    }
                });
            }
        }

        private static string ResolveSdkRoot()
        {
            const string suffix = "/_App/Scripts/SDK/SyncedBehaviour.cs";
            var guids = AssetDatabase.FindAssets("SyncedBehaviour t:MonoScript");
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.EndsWith(suffix, StringComparison.Ordinal))
                {
                    return path.Substring(0, path.Length - suffix.Length);
                }
            }

            return null;
        }

        private static bool IsUnderSdkRoot(string path, string sdkRoot)
        {
            if (string.IsNullOrEmpty(sdkRoot)) return true; // couldn't resolve: don't flag anything, safe default
            return path == sdkRoot || path.StartsWith(sdkRoot + "/", StringComparison.Ordinal);
        }

        private static bool IsInEditorFolder(string path)
        {
            var parts = path.Split('/');
            foreach (var part in parts)
            {
                if (string.Equals(part, "Editor", StringComparison.Ordinal)) return true;
            }

            return false;
        }

        private static void CheckCustomScripts(List<SdkFinding> findings)
        {
            var sdkRoot = ResolveSdkRoot();
            var count = 0;
            const int cap = 50;

            foreach (var mb in FindAll<MonoBehaviour>())
            {
                if (mb == null) continue; // missing script, reported by CheckMissingScripts

                var script = MonoScript.FromMonoBehaviour(mb);
                if (script == null) continue;

                var path = AssetDatabase.GetAssetPath(script);
                if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/", StringComparison.Ordinal)) continue; // Packages/ allowed
                if (IsUnderSdkRoot(path, sdkRoot)) continue;
                if (IsInEditorFolder(path)) continue;

                count++;
                if (count > cap) continue;

                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Warning,
                    Area = "Content",
                    Code = "custom-script",
                    Message = $"Custom script {mb.GetType().Name} on {mb.gameObject.name} — it shows as Missing Script in RAUM (custom scripts do not run there).",
                    Target = mb
                });
            }

            if (count > cap)
            {
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Info,
                    Area = "Content",
                    Code = MoreFindingsCode,
                    Message = $"...and {count - cap} more custom scripts.",
                    Target = null
                });
            }
        }

        private static void CheckSyncIds(List<SdkFinding> findings)
        {
            var entries = new List<(Scene scene, string id, UnityEngine.Object target, bool isSyncedBehaviour)>();

            foreach (var sb in FindAll<SyncedBehaviour>())
            {
                entries.Add((sb.gameObject.scene, sb.SyncId, sb, true));
            }

            foreach (var spawner in FindAll<SnapDropZoneSpawner>())
            {
                var so = new SerializedObject(spawner);
                var prop = so.FindProperty("syncId");
                var id = prop != null ? prop.stringValue : null;
                entries.Add((spawner.gameObject.scene, id, spawner, false));
            }

            foreach (var entry in entries)
            {
                if (entry.isSyncedBehaviour && string.IsNullOrEmpty(entry.id))
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "no-sync-id",
                        Message = "No ID yet — save the scene.",
                        Target = entry.target,
                        FixLabel = "Save scene",
                        Fix = MakeSaveSceneFix(entry.scene)
                    });
                }
            }

            // Across all loaded scenes: network keys are room-wide, so a location and an add-on (or two add-ons) with
            // the same id mirror each other. The save hook only fixes duplicates inside one scene.
            var groups = entries
                .Where(e => !string.IsNullOrEmpty(e.id))
                .GroupBy(e => e.id);

            foreach (var group in groups)
            {
                var list = group.ToList();
                if (list.Count <= 1) continue;

                var copies = list.Skip(1).Select(e => e.target).ToList();
                var names = string.Join(", ", list.Select(e => e.target.name).Distinct());
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Error,
                    Area = "Content",
                    Code = "duplicate-sync-id",
                    Message = $"{list.Count} synced objects share one ID ({names}) — copied objects mirror each other in RAUM (give each copy its own ID).",
                    Target = list[1].target,
                    FixLabel = "New IDs",
                    Fix = () => AssignNewIds(copies)
                });
            }
        }

        /// <summary>Gives each object a fresh syncId (same format as the SDK's own generator), with Undo.</summary>
        private static void AssignNewIds(List<UnityEngine.Object> targets)
        {
            foreach (var target in targets)
            {
                if (target == null) continue;

                var so = new SerializedObject(target);
                var prop = so.FindProperty("syncId");
                if (prop == null) continue;

                prop.stringValue = Guid.NewGuid().ToString("N");
                so.ApplyModifiedProperties(); // records Undo and marks the scene dirty
            }
        }

        /// <summary>
        /// RAUM takes the press side from where the hand comes from, in the button's own axes. A trigger box that is flat
        /// on top (a mushroom cap, a plate on a pillar) is pressed from above = Up; without Up every hand press is refused
        /// (mouse clicks still work, so desktop tests look fine).
        /// </summary>
        private static void CheckButtonPressSide(List<SdkFinding> findings)
        {
            const int allSides = (1 << 6) - 1;
            foreach (var button in FindAll<InteractiveButton>())
            {
                var mask = (int)button.allowedPressDirections;
                if ((mask & allSides) == allSides || (mask & (int)PressDirections.Up) != 0) continue;
                if (!(button.triggerCollider is BoxCollider box)) continue;

                // extents of the box along the button's local axes (rotation only)
                var toButton = Quaternion.Inverse(button.transform.rotation);
                var extent = Vector3.zero;
                for (var i = 0; i < 3; i++)
                {
                    var axis = Vector3.zero;
                    axis[i] = box.size[i];
                    var local = toButton * box.transform.TransformVector(axis);
                    extent += new Vector3(Mathf.Abs(local.x), Mathf.Abs(local.y), Mathf.Abs(local.z));
                }

                if (extent.y >= 0.6f * Mathf.Min(extent.x, extent.z)) continue;

                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Warning,
                    Area = "Content",
                    Code = "button-up-not-allowed",
                    Message = "Button's trigger is flat on top, so hands press it from above (Up), but Allowed Press Directions does not include Up — every press by hand is refused.",
                    Target = button,
                    FixLabel = "Allow Up",
                    Fix = () =>
                    {
                        Undo.RecordObject(button, "Allow Up");
                        button.allowedPressDirections |= PressDirections.Up;
                    }
                });
            }
        }

        private static void CheckButtonCollider(List<SdkFinding> findings)
        {
            foreach (var button in FindAll<InteractiveButton>())
            {
                if (button.triggerCollider != null)
                {
                    if (button.triggerCollider.enabled) continue;

                    var collider = button.triggerCollider;
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Error,
                        Area = "Content",
                        Code = "button-collider-disabled",
                        Message = "Button's trigger collider is disabled — it cannot be pressed.",
                        Target = button,
                        FixLabel = "Enable",
                        Fix = () =>
                        {
                            Undo.RecordObject(collider, "Enable Trigger Collider");
                            collider.enabled = true;
                        }
                    });
                    continue;
                }

                var anyEnabled = false;
                foreach (var collider in button.GetComponentsInChildren<Collider>(true))
                {
                    if (!collider.enabled) continue;
                    anyEnabled = true;
                    break;
                }

                if (!anyEnabled)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Error,
                        Area = "Content",
                        Code = "button-no-collider",
                        Message = "Button has no collider — it cannot be pressed.",
                        Target = button
                    });
                }
            }
        }

        private static void CheckSelectorToggleButtons(List<SdkFinding> findings)
        {
            foreach (var selector in FindAll<SyncedSelector>())
            {
                if (selector.options == null) continue;

                foreach (var option in selector.options)
                {
                    if (option == null || option.button == null) continue;
                    if (option.button.mode != InteractiveButtonMode.Toggle) continue;

                    var button = option.button;
                    var label = string.IsNullOrEmpty(option.label) ? "(no label)" : option.label;

                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "selector-toggle-button",
                        Message = $"Selector option '{label}' uses a Toggle button — use Button mode.",
                        Target = selector,
                        FixLabel = "Set Button mode",
                        Fix = () =>
                        {
                            Undo.RecordObject(button, "Set Button Mode");
                            button.mode = InteractiveButtonMode.Button;
                        }
                    });
                }
            }
        }

        private static void CheckGrabbableSpawner(List<SdkFinding> findings)
        {
            foreach (var spawner in FindAll<GrabbableSpawner>())
            {
                var hasCollider = spawner.GetComponentsInChildren<Collider>(true).Length > 0;
                if (!hasCollider && spawner.target != null && spawner.target.scene.IsValid())
                {
                    hasCollider = spawner.target.GetComponentsInChildren<Collider>(true).Length > 0;
                }

                if (!hasCollider)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Info,
                        Area = "Content",
                        Code = "grabbable-no-collider",
                        Message = "No collider: a box around the model is used for grabbing.",
                        Target = spawner
                    });
                }

                if (spawner.gameObject.activeSelf && !spawner.gameObject.activeInHierarchy)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Info,
                        Area = "Content",
                        Code = "grabbable-inactive-parent",
                        Message = "Below an inactive parent: the object appears when the parent is first shown.",
                        Target = spawner
                    });
                }
            }
        }

        /// <summary>The zone is made of the customer's trigger colliders on the same object, which RAUM moves to Ignore Raycast (teleport passes).</summary>
        private static void CheckPresenceZone(List<SdkFinding> findings)
        {
            foreach (var zone in FindAll<PresenceZone>())
            {
                var colliders = zone.GetComponents<Collider>();
                if (colliders.Length == 0)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Error,
                        Area = "Content",
                        Code = "zone-no-collider",
                        Message = "Presence Zone without a collider on the same object: add a Box/Sphere/Capsule Collider (Is Trigger on) — it is the area.",
                        Target = zone
                    });
                }

                if (colliders.Any(c => !c.isTrigger))
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "zone-solid-collider",
                        Message = "Presence Zone has a solid (non-trigger) collider: people would bump into it. Turn Is Trigger on.",
                        Target = zone
                    });
                }

                // RAUM moves a pure zone object (trigger colliders only) to Ignore Raycast at runtime, so the teleport
                // pointer passes through it; anything visible on the same object keeps it on its layer
                if (zone.GetComponent<Renderer>() != null && zone.gameObject.layer == 0)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "zone-mesh-blocks-teleport",
                        Message = "Presence Zone shares its object with a visible mesh: the zone's box then blocks the teleport pointer — nobody can teleport into it. Move the mesh (floor marker, sign) to a child object.",
                        Target = zone
                    });
                }

                if (colliders.OfType<MeshCollider>().Any(m => !m.convex))
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Error,
                        Area = "Content",
                        Code = "zone-mesh-collider-not-convex",
                        Message = "Presence Zone with a non-convex Mesh Collider: it cannot tell inside from outside. Tick Convex or use a Box Collider.",
                        Target = zone
                    });
                }

                if (zone.GetComponentInParent<RoleVisibility>(true) != null)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "zone-below-visibility-filter",
                        Message = "Presence Zone below a Role Visibility: it is hidden for some roles, so people would count differently. Move it out.",
                        Target = zone
                    });
                }

                if (zone.GetComponentInParent<BadgeVisibility>(true) != null)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "zone-below-visibility-filter",
                        Message = "Presence Zone below a Badge Visibility: it is hidden for some people, so people would count differently. Move it out.",
                        Target = zone
                    });
                }
            }
        }

        /// <summary>
        /// A trigger collider on Default where people walk stops the teleport pointer: VRTK's pointer ignores the
        /// Ignore Raycast layer, not triggers (Queries Hit Triggers is on in the app), so the arc lands on top of the
        /// box or stops beside it (SdkDemo 2026-11-04: the per-device dressing switches, 20 × 4 × 16 m Trigger Events
        /// on Default, blocked every court). Presence Zone, Sound Zone and Trigger Event move a pure zone object
        /// (trigger colliders only, no renderer, layer Default) to Ignore Raycast at runtime; everything else the
        /// creator moves. Walk-in = at least 1 m² footprint and 1 m high with a floor at most 1.5 m below its bottom:
        /// ceiling sensors, pits, button press zones and tag colliders on parts stay out.
        /// </summary>
        private static void CheckWalkInTriggers(List<SdkFinding> findings)
        {
            var selfMoving = new HashSet<GameObject>();
            var shape = new List<Collider>();
            foreach (var zone in FindAll<SoundZone>())
            {
                shape.Clear();
                zone.CollectOwnShape(shape);
                foreach (var zoneCollider in shape)
                    if (zoneCollider != null) selfMoving.Add(zoneCollider.gameObject);
            }

            foreach (var go in FindAllGameObjects())
            {
                if (go.layer != 0 || !go.activeInHierarchy || selfMoving.Contains(go)) continue;
                if (go.GetComponent<PresenceZone>() != null || go.GetComponent<SpeakAloudZone>() != null
                    || go.GetComponent<TriggerEvent>() != null || go.GetComponent<Renderer>() != null) continue;
                var colliders = go.GetComponents<Collider>();
                if (colliders.Length == 0 || colliders.Any(c => !c.isTrigger)) continue;

                var walkIn = false;
                var size = Vector3.zero;
                foreach (var trigger in colliders)
                {
                    if (!trigger.enabled) continue;
                    var bounds = trigger.bounds;
                    if (bounds.size.x * bounds.size.z < 1f || bounds.size.y < 1f) continue;
                    if (!Physics.Raycast(bounds.center, Vector3.down, bounds.extents.y + 1.5f, Physics.DefaultRaycastLayers,
                            QueryTriggerInteraction.Ignore)) continue;
                    walkIn = true;
                    size = bounds.size;
                    break;
                }

                if (!walkIn) continue;

                var target = go;
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Warning,
                    Area = "Content",
                    Code = "trigger-blocks-teleport",
                    Message = $"Trigger collider on the Default layer where people walk ({size.x:0.#} × {size.y:0.#} × {size.z:0.#} m): " +
                              "the teleport pointer lands on it or stops at it. Put the object on the Ignore Raycast layer — Trigger Event, tags and sensors still fire there.",
                    Target = go,
                    FixLabel = "Move to Ignore Raycast",
                    Fix = () =>
                    {
                        Undo.RecordObject(target, "Move to Ignore Raycast");
                        target.layer = 2;
                    }
                });
            }
        }

        /// <summary>
        /// Snap zone options (SDK-67): a tag both allowed and excluded never snaps; a locked zone needs a way back
        /// (board: "reset must always give grabbability back"); an outline prefab is mesh + material only; one start
        /// object in two zones.
        /// </summary>
        private static void CheckSnapZoneOptions(List<SdkFinding> findings)
        {
            var startObjects = new Dictionary<GrabbableSpawner, SnapDropZoneSpawner>();
            var meshOnly = new[] { typeof(Transform), typeof(MeshFilter), typeof(MeshRenderer), typeof(SkinnedMeshRenderer) };

            foreach (var zone in FindAll<SnapDropZoneSpawner>())
            {
                var allowed = (zone.allowedTags ?? new string[0]).Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t.Trim());
                var both = allowed.Intersect((zone.excludedTags ?? new string[0]).Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t.Trim())).ToList();
                if (both.Count > 0)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "snap-tag-allowed-and-excluded",
                        Message = $"Tag '{both[0]}' is in Allowed Tags and Excluded Tags — objects with it never snap here.",
                        Target = zone
                    });
                }

                if (zone.lockSnappedObject && !IsBelowResetArea(zone.transform))
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Info,
                        Area = "Content",
                        Code = "snap-lock-no-reset",
                        Message = "Lock Snapped Object without a Reset Area: make sure something calls SetLocked(false) or Unsnap(), otherwise the object stays in the zone for the rest of the session.",
                        Target = zone
                    });
                }

                if (zone.highlightPrefab != null && zone.highlightPrefab.GetComponentsInChildren<Component>(true).Any(c => c != null && !meshOnly.Contains(c.GetType())))
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "snap-highlight-not-mesh",
                        Message = "Highlight Prefab has more than meshes and materials (colliders, scripts, lights) — those are removed at runtime. Use a plain mesh.",
                        Target = zone
                    });
                }

                if (zone.startSnapped != null)
                {
                    if (startObjects.TryGetValue(zone.startSnapped, out var other))
                    {
                        findings.Add(new SdkFinding
                        {
                            Severity = SdkFindingSeverity.Warning,
                            Area = "Content",
                            Code = "snap-start-object-twice",
                            Message = $"'{zone.startSnapped.name}' is the Start Snapped object of this zone and of '{other.name}' — it can only be in one.",
                            Target = zone
                        });
                    }
                    else startObjects[zone.startSnapped] = zone;
                }
            }
        }

        /// <summary>
        /// Badge Visibility (SDK-68): without a badge it shows to nobody (Holders) or everybody (Everyone Else); a
        /// badge below its own filter in Deactivate Children mode may never start, so nobody ever gains it.
        /// </summary>
        /// <summary>Speed above which riders look shifted to the others (their avatar trails the floor) — v1 guidance.</summary>
        private const float RideComfortSpeed = 1.5f;

        /// <summary>
        /// Ride Area (SDK-58): it must be able to move (stops / clip), someone must be able to stand on it (floor
        /// collider or boarding box), and what it carries must be carried the same everywhere (no loose bodies, no
        /// spawn point). Stops: start pose, duplicate stops, turning while travelling. Clip: speed, tilt, loop jump,
        /// Once + Play On Start. Nothing else may move the object.
        /// </summary>
        private static void CheckRideArea(List<SdkFinding> findings)
        {
            foreach (var area in FindAll<RideArea>())
            {
                void Add(string code, SdkFindingSeverity severity, string message) =>
                    findings.Add(new SdkFinding { Severity = severity, Code = code, Area = "Content", Message = $"Ride Area '{area.name}': {message}", Target = area });

                if (area.motion == RideMotion.Stops)
                {
                    var stops = area.stops ?? new RideStop[0];
                    var markers = stops.Select(s => s != null ? s.marker : null).ToList();
                    if (markers.Count(m => m != null) < 2)
                        Add("ride-too-few-stops", SdkFindingSeverity.Error, "needs at least two stops with a marker to move (right-click the Ride Area → Add Stop Here).");
                    for (var i = 0; i < markers.Count; i++)
                    {
                        if (markers[i] == null)
                        {
                            Add("ride-stop-no-marker", SdkFindingSeverity.Warning, $"stop {i} has no marker — it counts as the place where the Ride Area stands in the editor.");
                            continue;
                        }
                        if (markers[i].IsChildOf(area.transform))
                            Add("ride-marker-moves-along", SdkFindingSeverity.Error, $"the marker of stop {i} ('{markers[i].name}') is below the ride area and would move along. Move it out.");
                    }

                    for (var i = 0; i + 1 < markers.Count; i++)
                    {
                        var a = markers[i];
                        var b = markers[i + 1];
                        if (a == null || b == null) continue;
                        var distance = Vector3.Distance(a.position, b.position);
                        var turn = Quaternion.Angle(a.rotation, b.rotation);
                        if (distance < 0.01f && turn < 1f)
                            Add("ride-stops-same-place", SdkFindingSeverity.Warning, $"stops {i} and {i + 1} are at the same place.");
                        else if (distance > 0.5f && turn > 15f)
                            Add("ride-moves-and-turns", SdkFindingSeverity.Info, $"stops {i} → {i + 1} move {_num(distance)} m AND turn {_num(turn, "0")}°: riders turn slowly the whole way. Give the markers the same rotation, or add a stop that only turns.");
                    }

                    var start = area.startStop >= 0 && area.startStop < markers.Count ? markers[area.startStop] : null;
                    if (start != null && !start.IsChildOf(area.transform) &&
                        (Vector3.Distance(start.position, area.transform.position) > 0.01f || Quaternion.Angle(start.rotation, area.transform.rotation) > 1f))
                        Add("ride-not-at-start-stop", SdkFindingSeverity.Warning, $"it stands somewhere else than its start stop {area.startStop} — at session start it jumps onto the marker (its pivot goes exactly onto the marker's position and rotation).");

                    if (area.speed > RideComfortSpeed)
                        Add("ride-too-fast", SdkFindingSeverity.Warning, $"speed {_num(area.speed)} m/s: above {_num(RideComfortSpeed)} m/s riders look shifted for the others and it gets uncomfortable.");
                    if (area.clip != null)
                        Add("ride-clip-unused", SdkFindingSeverity.Info, "has a Clip, but Motion is Stops — the clip is not used.");
                }
                else
                {
                    if (area.clip == null) Add("ride-no-clip", SdkFindingSeverity.Error, "motion Clip without an Animation Clip.");
                    else CheckRideClip(area, Add);
                    if (area.playback == RideClipPlayback.Once && area.playOnStart)
                        Add("ride-once-play-on-start", SdkFindingSeverity.Warning, "Once + Play On Start: it rides once at session start with nobody on board and then waits at the end. Turn Play On Start off and start it with a button (PlayClip).");
                }

                if (area.GetComponent<Animator>() != null || area.GetComponent<Animation>() != null ||
                    area.GetComponent<SyncedMover>() != null || area.GetComponent<SyncedAnimator>() != null)
                    Add("ride-moved-twice", SdkFindingSeverity.Warning, "something else moves it too (Animator / Animation / Synced Mover / Synced Animator on the same object) — remove it, the Ride Area moves the object itself.");

                if (area.TryGetComponent<Rigidbody>(out var ownBody) && !ownBody.isKinematic)
                    Add("ride-rigidbody-not-kinematic", SdkFindingSeverity.Warning, "its Rigidbody is not kinematic — it is made kinematic at runtime. Tick Is Kinematic (or remove it).");

                var hasFloor = area.GetComponentsInChildren<Collider>(true).Any(c => !c.isTrigger && c.GetComponent<InteractiveButton>() == null);
                var hasBox = area.boardingSize.x > 0f && area.boardingSize.y > 0f && area.boardingSize.z > 0f;
                if (!hasFloor && !hasBox)
                    Add("ride-no-floor", SdkFindingSeverity.Error, "no floor collider below it and no boarding box — nobody can get on.");

                foreach (var body in area.GetComponentsInChildren<Rigidbody>(true).Where(b => b.gameObject != area.gameObject && !b.isKinematic))
                    Add("ride-loose-physics", SdkFindingSeverity.Warning, $"loose physics object '{body.name}' on it is not carried and would fall off differently for everyone. Make it kinematic or move it off.");

                foreach (var spawn in area.GetComponentsInChildren<SpawnLocationSpawner>(true))
                    Add("ride-spawn-point", SdkFindingSeverity.Warning, $"spawn point '{spawn.name}' on a ride area: people may start where it is not (the session can restore it elsewhere).");
            }
        }

        private static string _num(float value, string format = "0.#") => value.ToString(format, System.Globalization.CultureInfo.InvariantCulture);

        private static void CheckRideClip(RideArea area, Action<string, SdkFindingSeverity, string> add)
        {
            var clip = area.clip;
            AnimationCurve Curve(string property) =>
                AnimationUtility.GetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), property));

            var x = Curve("m_LocalPosition.x");
            var y = Curve("m_LocalPosition.y");
            var z = Curve("m_LocalPosition.z");
            var rx = Curve("localEulerAnglesRaw.x");
            var ry = Curve("localEulerAnglesRaw.y");
            var rz = Curve("localEulerAnglesRaw.z");
            var qx = Curve("m_LocalRotation.x");
            var qy = Curve("m_LocalRotation.y");
            var qz = Curve("m_LocalRotation.z");
            var qw = Curve("m_LocalRotation.w");

            var moves = x != null || y != null || z != null;
            var turns = rx != null || ry != null || rz != null || qw != null;
            if (!moves && !turns)
            {
                add("ride-clip-no-motion", SdkFindingSeverity.Warning, $"clip '{clip.name}' does not move or turn this object (no position/rotation curves on the Ride Area itself — was it made on a child?).");
                return;
            }

            var origin = area.transform.localPosition;
            Vector3 PositionAt(float t) => new Vector3(x?.Evaluate(t) ?? origin.x, y?.Evaluate(t) ?? origin.y, z?.Evaluate(t) ?? origin.z);

            Quaternion RotationAt(float t)
            {
                if (qw != null)
                    return new Quaternion(qx?.Evaluate(t) ?? 0f, qy?.Evaluate(t) ?? 0f, qz?.Evaluate(t) ?? 0f, qw.Evaluate(t)).normalized;
                var e = area.transform.localEulerAngles;
                return Quaternion.Euler(rx?.Evaluate(t) ?? e.x, ry?.Evaluate(t) ?? e.y, rz?.Evaluate(t) ?? e.z);
            }

            const float step = 1f / 30f;
            var length = Mathf.Max(step, clip.length);
            float maxSpeed = 0f, maxTilt = 0f;
            var previous = PositionAt(0f);
            for (var t = step; t <= length + 0.0001f; t += step)
            {
                var current = PositionAt(t);
                maxSpeed = Mathf.Max(maxSpeed, (current - previous).magnitude / step);
                maxTilt = Mathf.Max(maxTilt, Vector3.Angle(Vector3.up, RotationAt(t) * Vector3.up));
                previous = current;
            }

            if (maxSpeed > RideComfortSpeed)
                add("ride-too-fast", SdkFindingSeverity.Warning, $"clip reaches {_num(maxSpeed)} m/s: above {_num(RideComfortSpeed)} m/s riders look shifted for the others and it gets uncomfortable.");
            if (maxTilt > 10f)
                add("ride-clip-tilts", SdkFindingSeverity.Info, $"clip tilts up to {_num(maxTilt, "0")}°: riders are carried level (only turns about the vertical axis pass on).");
            if (area.playback == RideClipPlayback.Loop &&
                ((PositionAt(0f) - PositionAt(length)).magnitude > 0.01f || Quaternion.Angle(RotationAt(0f), RotationAt(length)) > 1f))
                add("ride-loop-jumps", SdkFindingSeverity.Warning, "Loop: the clip does not end where (and how turned) it starts — it jumps back every round, riders with it. Use Ping Pong or close the path.");
        }

        /// <summary>
        /// Motion Recorder / Motion Path Display (SDK-71 slice 1): a recorder needs a Record Store and a source, a display
        /// a recorder; one recorder per store; records saved with the session come back without their paths; Max Seconds
        /// beyond what fits into the size limit; a store hidden by a Deactivate Children filter never starts.
        /// </summary>
        private static void CheckMotionRecorder(List<SdkFinding> findings)
        {
            var recorders = FindAll<MotionRecorder>();
            foreach (var recorder in recorders)
            {
                void Add(string code, SdkFindingSeverity severity, string message) =>
                    findings.Add(new SdkFinding { Severity = severity, Code = code, Area = "Content", Message = $"Motion Recorder '{recorder.name}': {message}", Target = recorder });

                if (recorder.recordStore == null)
                {
                    Add("recorder-no-store", SdkFindingSeverity.Error, "no Record Store — it records while the store's attempt is open (Begin → Complete / Abort). Drag the station's Record Store in.");
                    continue;
                }
                if (!recorder.head && !recorder.leftHand && !recorder.rightHand)
                    Add("recorder-no-source", SdkFindingSeverity.Error, "nothing to record — tick Head, Left Hand or Right Hand.");
                if (recorders.Count(r => r != recorder && r.recordStore == recorder.recordStore) > 0)
                    Add("recorder-store-shared", SdkFindingSeverity.Warning, $"another Motion Recorder follows the same Record Store '{recorder.recordStore.name}' — every attempt is recorded twice (memory). Use one.");
                if (recorder.recordStore.saveWithSession)
                    Add("recorder-paths-not-saved", SdkFindingSeverity.Info, "its Record Store is saved with the session: records come back after a reload, their motion paths do not (paths stay in memory on the recording device).");
                // Typical upper estimate ~11 KB per minute (head with direction + both hands, 5 mm simplification); very
                // busy motion can need about twice that
                if (recorder.maxSeconds / 60f * 11f > 64f)
                    Add("recorder-over-size-limit", SdkFindingSeverity.Warning, $"Max Seconds {_num(recorder.maxSeconds, "0")}: the 64 KB size limit is usually reached after about 6 minutes (very busy motion: about 3) — the path is then cut short (On Limit Reached).");

                var filter = FilterAbove(recorder.recordStore.transform, recorder.transform);
                if (filter != null)
                    Add("recorder-store-below-filter", SdkFindingSeverity.Info, $"its Record Store is below '{filter.name}' (Deactivate Children): for people who do not see it, it cannot start an attempt, so nothing is recorded for them.");
            }

            foreach (var recorder in recorders.Where(r => r.recordStore != null))
            {
                if (recorder.keepPaths > recorder.recordStore.maxRecords)
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Info, Code = "recorder-keep-paths-over-max", Area = "Content", Target = recorder,
                        Message = $"Motion Recorder '{recorder.name}': Keep Paths {recorder.keepPaths} is more than the Record Store's Max Records {recorder.recordStore.maxRecords} — a path goes with its record, so at most {recorder.recordStore.maxRecords} are kept."
                    });

                var hider = FilterAbove(recorder.transform);
                if (hider != null)
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Info, Code = "recorder-below-filter", Area = "Content", Target = recorder,
                        Message = $"Motion Recorder '{recorder.name}' is below '{hider.name}' (Deactivate Children): while it is switched off for a person, nothing is recorded for them."
                    });
            }

            foreach (var display in FindAll<MotionPathDisplay>())
            {
                void Add(string code, SdkFindingSeverity severity, string message) =>
                    findings.Add(new SdkFinding { Severity = severity, Code = code, Area = "Content", Message = $"Motion Path Display '{display.name}': {message}", Target = display });

                if (display.recorder == null)
                {
                    Add("path-display-no-recorder", SdkFindingSeverity.Error, "no Motion Recorder — it has nothing to show.");
                    continue;
                }

                if (display.anchor != null)
                {
                    var scale = display.anchor.lossyScale;
                    var widthOnModel = display.lineWidth * (Mathf.Abs(scale.x) + Mathf.Abs(scale.y) + Mathf.Abs(scale.z)) / 3f;
                    if (widthOnModel < 0.002f)
                        Add("path-display-lines-thin", SdkFindingSeverity.Warning, $"on the anchor '{display.anchor.name}' the lines are only {_num(widthOnModel * 1000f, "0.0")} mm wide — hard to see. Raise Line Width (1:10 model: about 0.03).");
                }

                if (display.lineMaterial != null && display.lineMaterial.shader != null &&
                    !display.lineMaterial.shader.name.StartsWith("Sprites/") && !display.lineMaterial.shader.name.Contains("Particles"))
                    Add("path-display-material", SdkFindingSeverity.Info, $"Line Material '{display.lineMaterial.name}' — if its shader ignores vertex colours, head and hands get the same colour and older paths do not fade. Sprites or Particles unlit shaders keep them.");
            }
        }

        private static void CheckBadgeVisibility(List<SdkFinding> findings)
        {
            foreach (var visibility in FindAll<BadgeVisibility>())
            {
                var badges = (visibility.badges ?? new PlayerBadge[0]).Where(b => b != null).ToList();
                if (badges.Count == 0)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "badge-visibility-no-badge",
                        Message = visibility.visibleFor == BadgeAudience.Holders
                            ? "Badge Visibility without a Player Badge: nobody sees the content below it. Drag the badge(s) into Badges."
                            : "Badge Visibility without a Player Badge: it hides nothing. Drag the badge(s) into Badges.",
                        Target = visibility
                    });
                    continue;
                }

                if (!IsDeactivatingFilter(visibility)) continue;

                foreach (var badge in badges.Where(b => b.transform.IsChildOf(visibility.transform) && b.transform != visibility.transform))
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "badge-below-own-filter",
                        Message = $"Player Badge '{badge.name}' sits below the Badge Visibility that uses it (Deactivate Children): it can be switched off before it starts. Move the badge outside.",
                        Target = visibility
                    });
                }
            }
        }

        /// <summary>
        /// Role/Badge Visibility in Deactivate Children mode switches its direct children back ON when the person is
        /// allowed again — whatever a Synced Selector, a button's Active When On/Off or an Asset Toggle State decided
        /// for them meanwhile. Those targets belong one level deeper (or the filter in Hide mode).
        /// </summary>
        private static void CheckVisibilityDeactivateTargets(List<SdkFinding> findings)
        {
            var targets = new Dictionary<GameObject, string>();
            void Add(IEnumerable<GameObject> objects, Component source, string what)
            {
                if (objects == null) return;
                foreach (var go in objects)
                    if (go != null && !targets.ContainsKey(go)) targets[go] = $"{what} of '{source.name}'";
            }

            foreach (var selector in FindAll<SyncedSelector>())
                foreach (var option in selector.options ?? new SelectorOption[0])
                    if (option != null) Add(option.activeWhenSelected, selector, "Active When Selected");
            foreach (var button in FindAll<InteractiveButton>())
            {
                Add(button.activeWhenOn, button, "Active When On");
                Add(button.activeWhenOff, button, "Active When Off");
            }
            foreach (var toggle in FindAll<_App.Networking.AssetToggleState>())
            {
                var list = new SerializedObject(toggle).FindProperty("toggleObjects");
                if (list == null || !list.isArray) continue;
                var objects = new List<GameObject>();
                for (var i = 0; i < list.arraySize; i++) objects.Add(list.GetArrayElementAtIndex(i).objectReferenceValue as GameObject);
                Add(objects, toggle, "Toggle Objects");
            }

            if (targets.Count == 0) return;

            foreach (var filter in DeactivatingFilters())
            {
                foreach (Transform child in filter.transform)
                {
                    if (!targets.TryGetValue(child.gameObject, out var source)) continue;
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "visibility-child-also-switched",
                        Message = $"'{child.name}' is a direct child of a {(filter is RoleVisibility ? "Role" : filter is DebugVisibility ? "Debug" : "Badge")} Visibility (Deactivate Children) and also switched by {source}: when the person is allowed again, it comes back ON regardless. Put it one level deeper or use Hide And Disable Colliders.",
                        Target = filter
                    });
                }
            }
        }

        /// <summary>
        /// An Event Gate derives its result on every device from its inputs; one input from a local-only event makes
        /// the result differ between devices (an observer must not pause a shared timer).
        /// </summary>
        private static void CheckEventGateInputs(List<SdkFinding> findings)
        {
            var localSources = new List<(Component source, string eventName, UnityEngine.Events.UnityEventBase evt)>();
            foreach (var grab in FindAll<GrabbableSpawner>())
            {
                localSources.Add((grab, "On Grabbed", grab.OnGrabbed));
                localSources.Add((grab, "On Released", grab.OnReleased));
                localSources.Add((grab, "On Use Started", grab.OnUseStarted));
                localSources.Add((grab, "On Use Stopped", grab.OnUseStopped));
            }
            foreach (var zone in FindAll<PresenceZone>())
            {
                localSources.Add((zone, "On Local Entered", zone.OnLocalEntered));
                localSources.Add((zone, "On Local Exited", zone.OnLocalExited));
            }
            foreach (var roles in FindAll<RoleVisibility>())
            {
                localSources.Add((roles, "On Allowed", roles.OnAllowed));
                localSources.Add((roles, "On Not Allowed", roles.OnNotAllowed));
            }
            foreach (var debug in FindAll<DebugVisibility>())
            {
                localSources.Add((debug, "On Debug On", debug.OnDebugOn));
                localSources.Add((debug, "On Debug Off", debug.OnDebugOff));
            }
            foreach (var badges in FindAll<BadgeVisibility>())
            {
                localSources.Add((badges, "On Allowed", badges.OnAllowed));
                localSources.Add((badges, "On Not Allowed", badges.OnNotAllowed));
            }
            foreach (var badge in FindAll<PlayerBadge>())
            {
                localSources.Add((badge, "On Local Gained", badge.OnLocalGained));
                localSources.Add((badge, "On Local Lost", badge.OnLocalLost));
                localSources.Add((badge, "On Local Denied", badge.OnLocalDenied));
            }
            foreach (var button in FindAll<InteractiveButton>().Where(b => !b.networked))
            {
                localSources.Add((button, "On Clicked (Networked off)", button.OnClicked));
                foreach (var (eventName, evt) in _toggleStateEvents(button)) localSources.Add((button, eventName + " (Networked off)", evt));
            }
            foreach (var snapZone in FindAll<SnapDropZoneSpawner>())
            {
                localSources.Add((snapZone, "On Object Entered", snapZone.OnObjectEntered));
                localSources.Add((snapZone, "On Object Exited", snapZone.OnObjectExited));
                localSources.Add((snapZone, "On Wrong Object Entered", snapZone.OnWrongObjectEntered));
                localSources.Add((snapZone, "On Wrong Object Released", snapZone.OnWrongObjectReleased));
            }

            foreach (var (source, eventName, evt) in localSources)
            {
                if (evt == null) continue;

                for (var i = 0; i < evt.GetPersistentEventCount(); i++)
                {
                    if (!(evt.GetPersistentTarget(i) is EventGate gate)) continue;

                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "event-gate-local-input",
                        Message = $"Event Gate '{gate.name}' gets an input from {source.name} → {eventName}, which runs on one device only: the gate's result will differ between people. Use a shared event as input.",
                        Target = gate
                    });
                }
            }
        }

        /// <summary>
        /// Record Store Begin() wired from a SHARED event runs on every device: every person tries to open the attempt,
        /// one wins (compare-and-set), the others are denied — and the attempt belongs to whoever won, not to the
        /// person at the station. Begin belongs on a local event (On Local Entered, a button's On Clicked — a
        /// networked click is replayed on the other devices inside the replay scope, where the store writes nothing).
        /// Shared = state-derived events: toggle events, zone counts, snap groups, timers, gates.
        /// </summary>
        private static void CheckRecordStoreBegin(List<SdkFinding> findings)
        {
            var sharedSources = RecordSharedSources();

            foreach (var (source, eventName, evt, _) in sharedSources)
            {
                if (evt == null) continue;

                for (var i = 0; i < evt.GetPersistentEventCount(); i++)
                {
                    if (!(evt.GetPersistentTarget(i) is RecordStore store)) continue;
                    var method = evt.GetPersistentMethodName(i);
                    // One Per Person: Begin / Mark from a shared event have their own rules (record-per-person-*)
                    var perPerson = store.concurrentAttempts == RecordStoreConcurrency.OnePerPerson;

                    if (method == nameof(RecordStore.Begin) && !perPerson)
                    {
                        findings.Add(new SdkFinding
                        {
                            Severity = SdkFindingSeverity.Warning,
                            Area = "Content",
                            Code = "record-begin-from-shared-event",
                            Message = $"Record Store '{store.name}' gets Begin() from {source.name} → {eventName}, which runs on every device: everyone tries to start the attempt and it belongs to whoever wins. Start attempts from a local event: a button's On Clicked (networked or not — a networked press counts once, for the presser) or Presence Zone On Local Entered.",
                            Target = store
                        });
                    }
                    else if ((method == nameof(RecordStore.Mark) || method == nameof(RecordStore.RecordValue)) && store.requiredBadge == null && !perPerson)
                    {
                        // With a Required Badge only the holder's call lands; without one every device adds a mark
                        findings.Add(new SdkFinding
                        {
                            Severity = SdkFindingSeverity.Warning,
                            Area = "Content",
                            Code = "record-mark-from-shared-event",
                            Message = $"Record Store '{store.name}' gets {method}() from {source.name} → {eventName}, which runs on every device: three people = three marks. Use a local event, MarkOnce() for a mark that counts once per attempt, or a Required Badge so only the holder's call counts.",
                            Target = store
                        });
                    }
                    else if (method == nameof(RecordStore.DeleteOldest))
                    {
                        findings.Add(new SdkFinding
                        {
                            Severity = SdkFindingSeverity.Warning,
                            Area = "Content",
                            Code = "record-delete-from-shared-event",
                            Message = $"Record Store '{store.name}' gets DeleteOldest() from {source.name} → {eventName}, which runs on every device: three people = three records deleted. Use a local event (a button's On Clicked) or ClearAll().",
                            Target = store
                        });
                    }
                }
            }

            CheckRecordStoreBeginAfterClaim(findings);
        }

        /// <summary>
        /// Give To Me on a LIMITED badge needs a server round trip; a Begin() of a store that requires that badge in
        /// the same event is checked at once and always denied. Begin belongs on the badge's On Local Gained.
        /// </summary>
        private static void CheckRecordStoreBeginAfterClaim(List<SdkFinding> findings)
        {
            var claimMethods = new HashSet<string> { nameof(PlayerBadge.GiveToMe), nameof(PlayerBadge.ToggleOnMe) };
            foreach (var mb in FindAll<MonoBehaviour>())
            {
                if (mb == null) continue;

                foreach (var field in mb.GetType().GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                {
                    if (!typeof(UnityEngine.Events.UnityEventBase).IsAssignableFrom(field.FieldType)) continue;
                    if (!(field.GetValue(mb) is UnityEngine.Events.UnityEventBase evt)) continue;

                    var claimed = new List<PlayerBadge>();
                    var begins = new List<RecordStore>();
                    for (var i = 0; i < evt.GetPersistentEventCount(); i++)
                    {
                        var target = evt.GetPersistentTarget(i);
                        var method = evt.GetPersistentMethodName(i);
                        if (target is PlayerBadge badge && badge.maxHolders > 0 && claimMethods.Contains(method)) claimed.Add(badge);
                        else if (target is RecordStore store && method == nameof(RecordStore.Begin)) begins.Add(store);
                    }

                    foreach (var store in begins)
                    {
                        if (store.requiredBadge == null || !claimed.Contains(store.requiredBadge)) continue;

                        findings.Add(new SdkFinding
                        {
                            Severity = SdkFindingSeverity.Warning,
                            Area = "Content",
                            Code = "record-begin-with-badge-claim",
                            Message = $"Record Store '{store.name}': Begin() and Give To Me of its Required Badge '{store.requiredBadge.name}' (limited) sit in the same event ({mb.name} → {ObjectNames.NicifyVariableName(field.Name)}). The place is claimed over the network first, so Begin is always denied here — wire Begin() to the badge's On Local Gained instead.",
                            Target = store
                        });
                    }
                }
            }
        }

        /// <summary>
        /// Synced Value Add/Increment/Decrement from a TOGGLE event: toggle events are state events — they fire on
        /// every device (the state echo, outside the replay scope) and once for late joiners, so N people = N steps
        /// and every late joiner adds another. On Clicked is safe: a networked click is replayed inside the replay
        /// scope, where the value ignores it.
        /// </summary>
        private static void CheckSyncedValueRelativeCalls(List<SdkFinding> findings)
        {
            var stepCalls = StepCallsWithPersonSteps;
            foreach (var button in FindAll<InteractiveButton>())
            {
                foreach (var (eventName, evt) in _toggleStateEvents(button))
                {
                    if (evt == null) continue;

                    for (var i = 0; i < evt.GetPersistentEventCount(); i++)
                    {
                        if (!(evt.GetPersistentTarget(i) is SyncedValue value)) continue;
                        if (!value.networked) continue;
                        var method = evt.GetPersistentMethodName(i);
                        if (!stepCalls.TryGetValue((typeof(SyncedValue), method), out var call)) continue;

                        findings.Add(new SdkFinding
                        {
                            Severity = SdkFindingSeverity.Warning,
                            Area = "Content",
                            Code = "step-call-from-state-event",
                            Message = StepFromStateMessage(call.target, value.name, method, $"{button.name} → {eventName}", call.alternative),
                            Target = value
                        });
                    }
                }
            }
        }

        /// <summary>
        /// The state events of a button (they fire on every device and once at start and for late joiners): On Toggle
        /// On / Off and On Changed. None in Button mode — it has no state, those events never fire there.
        /// </summary>
        private static IEnumerable<(string, UnityEngine.Events.UnityEventBase)> _toggleStateEvents(InteractiveButton button)
        {
            if (button.mode == InteractiveButtonMode.Button) yield break;
            yield return ("On Toggle On", button.OnToggleOn);
            yield return ("On Toggle Off", button.OnToggleOff);
            yield return ("On Changed", button.OnChanged);
        }

        /// <summary>(target type, method) → (customer name of the target, call with a fixed result). Derived from the
        /// [StepCall] members (SDK-158); shared by the step-call rules (state events of buttons, Position Value). Synced
        /// Value and Group Value have their own rules and tables below.</summary>
        internal static readonly Dictionary<(Type, string), (string target, string alternative)> StepCalls =
            BuildStepCallTable(type => type != typeof(SyncedValue) && type != typeof(GroupValue));

        /// <summary>SDK-150: one table for every rule. The step calls plus the Synced Value steps (their own rule covers the button
        /// state events, so they are not in StepCalls itself).</summary>
        internal static readonly Dictionary<(Type, string), (string target, string alternative)> StepCallsWithValueSteps =
            BuildStepCallTable(type => type != typeof(GroupValue));

        /// <summary>SDK-150: StepCallsWithValueSteps plus the per-person Group Value steps (Hit Target rules).</summary>
        internal static readonly Dictionary<(Type, string), (string target, string alternative)> StepCallsWithPersonSteps =
            BuildStepCallTable(type => true);

        /// <summary>
        /// The step-call rule for the other step calls (sibling of CheckSyncedValueRelativeCalls, same sources): SelectNext/
        /// SelectPrevious/SelectRandom, Hinge and Mover Toggle, Button ToggleState and Animator SetTrigger from a button's
        /// On Toggle On/Off. Toggle events are state events (every device, again for late joiners), so each device adds a
        /// step. On Clicked is safe: a networked click is replayed inside the replay scope, where these calls do nothing.
        /// </summary>
        private static void CheckStepCallsFromStateEvents(List<SdkFinding> findings)
        {
            var stepCalls = StepCalls;

            foreach (var button in FindAll<InteractiveButton>())
            {
                foreach (var (eventName, evt) in _toggleStateEvents(button))
                {
                    if (evt == null) continue;

                    for (var i = 0; i < evt.GetPersistentEventCount(); i++)
                    {
                        var target = evt.GetPersistentTarget(i);
                        if (target == null) continue;
                        var method = evt.GetPersistentMethodName(i);
                        if (!stepCalls.TryGetValue((target.GetType(), method), out var call)) continue;

                        findings.Add(new SdkFinding
                        {
                            Severity = SdkFindingSeverity.Warning,
                            Area = "Content",
                            Code = "step-call-from-state-event",
                            Message = StepFromStateMessage(call.target, target.name, method, $"{button.name} → {eventName}", call.alternative),
                            Target = target
                        });
                    }
                }
            }
        }

        /// <summary>
        /// Bot: texts, body, autoplay zone and sync id. A Bot below a Role/Badge Visibility in Deactivate Children mode is
        /// switched off for hidden people (its local playback ends, it catches up when shown again). A custom body that is
        /// the Bot's own object or a parent of it would switch the Bot off on Disappear. A Presence Zone below the custom
        /// body is switched off with it (with Autoplay Presence Zone the body is hidden from the start). Customer surface
        /// (SDK-63 review C1/C3): nothing starts the Bot (Autoplay None and no persistent listener calls Play/Replay/GoTo/
        /// Next/Appear), empty or very long texts, language codes, languages without a RAUM voice, Translate Fixed without
        /// a language, Voice Name with translation, and an Infobot anchor with a scale far from 1.
        /// </summary>
        private static void CheckBot(List<SdkFinding> findings)
        {
            var bots = FindAll<Bot>();
            if (bots.Count == 0) return;

            var filters = DeactivatingFilters();
            var startedByEvents = BotChecks.BotsStartedByEvents(FindAll<MonoBehaviour>());

            foreach (var bot in bots)
            {
                void Add(string code, SdkFindingSeverity severity, string message, UnityEngine.Object target = null, string fixLabel = null, Action fix = null)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = severity,
                        Code = code,
                        Area = "Content",
                        Message = $"Bot '{bot.name}': {message}",
                        Target = target != null ? target : bot,
                        FixLabel = fixLabel,
                        Fix = fix
                    });
                }

                var texts = bot.texts?.Count(u => u != null && !string.IsNullOrWhiteSpace(u.text)) ?? 0;
                if (texts == 0)
                    Add("bot-no-texts", SdkFindingSeverity.Warning, bot.source == BotSource.Backend
                        ? "Source Backend is not available yet, so the Bot speaks its own list, and the list has no text. Nobody will hear anything."
                        : "the list of texts is empty. Nobody will hear anything.");

                // Per entry, numbered like the Bot's events (0 = first)
                if (texts > 0)
                {
                    for (var i = 0; i < bot.texts.Count; i++)
                    {
                        var text = bot.texts[i]?.text;
                        if (string.IsNullOrWhiteSpace(text))
                            Add("bot-empty-text", SdkFindingSeverity.Warning, $"Text {i} is empty: the Bot passes over it in silence. Fill it or remove it from the list.");
                        else if (text.Trim().Length > BotChecks.LongTextChars)
                            Add("bot-long-text", SdkFindingSeverity.Info, $"Text {i} is long ({text.Trim().Length} characters): it takes longer to prepare. Split it.");
                    }
                }

                if (bot.autoplay == BotAutoplay.None && !startedByEvents.Contains(bot))
                    Add("bot-never-starts", SdkFindingSeverity.Warning, "Nothing starts this Bot. Set Autoplay to Presence Zone or wire a button to Play or TogglePause.");

                var languageField = ObjectNames.NicifyVariableName(nameof(Bot.language));
                var fixedLanguageField = ObjectNames.NicifyVariableName(nameof(Bot.fixedLanguage));
                var voiceNameField = ObjectNames.NicifyVariableName(nameof(Bot.voiceName));
                var translateField = ObjectNames.NicifyVariableName(nameof(Bot.translate));
                var hasVoiceName = !string.IsNullOrWhiteSpace(bot.voiceName);

                var typedLanguage = (bot.language ?? "").Trim();
                var language = BotChecks.NormalizeLanguage(typedLanguage);
                if (language.Length == 0)
                    Add("bot-language-invalid", SdkFindingSeverity.Warning, typedLanguage.Length == 0
                        ? $"{languageField} is empty, so the Bot reads its texts as de-DE. Enter the language code of the texts, e.g. de-DE, en-US, fr-FR."
                        : $"{languageField} '{typedLanguage}' is not a language code, so the Bot reads its texts as de-DE. Use a code like de-DE, en-US, fr-FR or nl-NL.");
                else if (!hasVoiceName && !BotChecks.HasTableVoice(language))
                    Add("bot-no-voice-for-language", SdkFindingSeverity.Warning, $"No RAUM voice for '{language}': a multilingual voice reads it — check the pronunciation.");

                if (bot.translate == BotTranslate.Fixed)
                {
                    var typedFixed = (bot.fixedLanguage ?? "").Trim();
                    var fixedLanguage = BotChecks.NormalizeLanguage(typedFixed);
                    if (typedFixed.Length == 0)
                        Add("bot-fixed-language-invalid", SdkFindingSeverity.Warning, $"{translateField} is Fixed but {fixedLanguageField} is empty, so nothing is translated. Enter the target language, e.g. en-US.");
                    else if (fixedLanguage.Length == 0)
                        Add("bot-fixed-language-invalid", SdkFindingSeverity.Warning, $"{fixedLanguageField} '{typedFixed}' is not a language code, so nothing is translated. Use a code like en-US, fr-FR or es-ES.");
                    else if (!hasVoiceName && !BotChecks.HasTableVoice(fixedLanguage))
                        Add("bot-no-voice-for-language", SdkFindingSeverity.Warning, $"No RAUM voice for '{fixedLanguage}': a multilingual voice reads it — check the pronunciation.");
                }

                if (hasVoiceName && bot.translate != BotTranslate.None)
                    Add("bot-voice-name-with-translation", SdkFindingSeverity.Warning, $"{voiceNameField} '{bot.voiceName.Trim()}' is set and {translateField} is {ObjectNames.NicifyVariableName(bot.translate.ToString())}: this voice also reads the translated text, even in a language it does not speak. Clear {voiceNameField} so RAUM picks a voice for each language.");

                if (bot.body == BotBodyKind.Infobot)
                {
                    var anchor = bot.bodyAnchor != null ? bot.bodyAnchor : bot.transform;
                    var scale = anchor.lossyScale;
                    var deviation = Mathf.Max(Mathf.Abs(scale.x - 1f), Mathf.Max(Mathf.Abs(scale.y - 1f), Mathf.Abs(scale.z - 1f)));
                    if (deviation > BotChecks.ScaleTolerance)
                    {
                        var uniform = Mathf.Approximately(scale.x, scale.y) && Mathf.Approximately(scale.y, scale.z);
                        var shown = uniform ? _num(scale.x, "0.00") : $"{_num(scale.x, "0.00")} × {_num(scale.y, "0.00")} × {_num(scale.z, "0.00")}";
                        Add("bot-infobot-scale", SdkFindingSeverity.Warning, $"The Infobot inherits the scale ({shown}) of its anchor. Put the {(bot.bodyAnchor != null ? "Body Anchor" : "Bot")} below an object with scale 1, or scale the parents back to 1.", anchor);
                    }
                }

                if (bot.body == BotBodyKind.Custom)
                {
                    if (bot.customBody == null)
                        Add("bot-no-custom-body", SdkFindingSeverity.Warning, "Body is Custom but no Bot Body is set. The Bot speaks without a body (nothing appears, no mouth). Set Custom Body or use Infobot.");
                    else if (bot.transform.IsChildOf(bot.customBody.transform))
                        Add("bot-body-contains-bot", SdkFindingSeverity.Error, $"the Custom Body '{bot.customBody.name}' is the Bot's own object or a parent of it. Disappear switches that object off, and the Bot with it. Put the Bot Body on a separate child model.", bot.customBody);
                }

                if (bot.autoplay == BotAutoplay.PresenceZone)
                {
                    if (bot.presenceZone == null)
                        Add("bot-no-autoplay-zone", SdkFindingSeverity.Warning, "Autoplay is Presence Zone but no zone is set. Only Play starts the Bot.");
                    else
                    {
                        var zone = bot.presenceZone.transform;
                        if (bot.body == BotBodyKind.Custom && bot.customBody != null && zone.IsChildOf(bot.customBody.transform))
                            Add("bot-zone-in-body", SdkFindingSeverity.Error, $"the Presence Zone '{bot.presenceZone.name}' is below the Custom Body. The body is hidden until someone enters the zone, and the zone is switched off with it, so the Bot never starts. Move the zone out of the body.", bot.presenceZone);
                        else if (bot.bodyAnchor != null && zone.IsChildOf(bot.bodyAnchor))
                            Add("bot-zone-below-anchor", SdkFindingSeverity.Warning, $"the Presence Zone '{bot.presenceZone.name}' is below the Body Anchor and moves with the body. Put the zone next to the anchor, not below it.", bot.presenceZone);
                    }

                    if (!bot.networked)
                        Add("bot-autoplay-not-networked", SdkFindingSeverity.Info, "Autoplay is Presence Zone with Networked off: every device starts its own playback when someone enters, so people hear it at slightly different times. Fine if intended.");
                }

                if (bot.networked && string.IsNullOrEmpty(bot.SyncId))
                    Add("no-sync-id", SdkFindingSeverity.Error, "Networked is on but the Bot has no ID yet, so it plays on each device on its own. Save the scene.", null, "Save scene", MakeSaveSceneFix(bot.gameObject.scene));

                foreach (var filter in filters)
                {
                    if (bot.transform == filter.transform || !bot.transform.IsChildOf(filter.transform)) continue;
                    Add("bot-below-visibility-filter", SdkFindingSeverity.Warning, $"it is below the {(filter is RoleVisibility ? "Role" : filter is DebugVisibility ? "Debug" : "Badge")} Visibility '{filter.name}' (Deactivate Children). People who are not allowed neither see nor hear it, and it stops for them; when they are allowed again it joins the running text. Move the Bot out if everyone should hear it.", filter);
                    break;
                }
            }
        }

        // SDK-148: Bot Conversation is not shipped in this SDK release; its rules live in Editor/Core (core only)
        static partial void _checkBotConversation(List<SdkFinding> findings);
        static partial void _addBotConversationBodies(HashSet<BotBody> used);

        /// <summary>Every event of a button, moments and state events (On Changed carries a bool).</summary>
        private static IEnumerable<(string, UnityEngine.Events.UnityEventBase)> _buttonEvents(InteractiveButton button)
        {
            yield return ("On Press Started", button.OnPressStarted);
            yield return ("On Clicked", button.OnClicked);
            yield return ("On Press Cancelled", button.OnPressCancelled);
            foreach (var pair in _toggleStateEvents(button)) yield return pair;
        }

        /// <summary>
        /// A custom body only moves when its Animator states carry the exact names and its mouth table points at real
        /// blendshapes; both fail silently at runtime (found with the brand-bot test, 2026-10-03).
        /// </summary>
        private static void CheckBotBody(List<SdkFinding> findings)
        {
            var used = new HashSet<BotBody>(FindAll<Bot>().Where(b => b.body == BotBodyKind.Custom && b.customBody != null).Select(b => b.customBody));
            _addBotConversationBodies(used);
            string[] stateNames = { "Appear", "Idle", "Thinking", "Talking", "Disappear" };

            foreach (var body in FindAll<BotBody>())
            {
                void Add(string code, SdkFindingSeverity severity, string message)
                {
                    findings.Add(new SdkFinding { Severity = severity, Code = code, Area = "Content", Message = $"Bot Body '{body.name}': {message}", Target = body });
                }

                if (!used.Contains(body))
                    Add("bot-body-unused", SdkFindingSeverity.Info, "no Bot or Bot Conversation uses it (Body = Custom, Custom Body = this).");

                // Animator states: exact names on layer 0
                var controller = body.animator != null ? body.animator.runtimeAnimatorController : null;
                if (controller is AnimatorOverrideController over) controller = over.runtimeAnimatorController;
                if (controller is UnityEditor.Animations.AnimatorController ac && ac.layers.Length > 0)
                {
                    var present = ac.layers[0].stateMachine.states.Select(s => s.state.name).ToList();
                    var found = 0;
                    var misnamed = new HashSet<string>();
                    foreach (var expected in stateNames)
                    {
                        if (present.Contains(expected))
                        {
                            found++;
                            continue;
                        }

                        var near = present.FirstOrDefault(p => string.Equals(p.Replace(" ", "").Replace("_", ""), expected, StringComparison.OrdinalIgnoreCase));
                        if (near != null) misnamed.Add(expected);
                        if (near != null)
                            Add("bot-body-state-misnamed", SdkFindingSeverity.Warning, $"the Animator state '{near}' is not used — the Bot looks for '{expected}' (exact spelling, layer 0). Rename it.");
                    }

                    if (found == 0)
                        Add("bot-body-no-states", SdkFindingSeverity.Warning, "its Animator has none of the states Appear, Idle, Thinking, Talking, Disappear on layer 0, so the body never animates — it is only shown and hidden.");
                    else if (!present.Contains("Talking") && !misnamed.Contains("Talking"))
                        Add("bot-body-no-talking-state", SdkFindingSeverity.Info, "its Animator has no 'Talking' state: the body does not change while the Bot speaks (the mouth still moves).");
                }

                // Mouth
                var hasProperty = !string.IsNullOrWhiteSpace(body.mouthMaterialProperty);
                if (body.mouthRenderer == null)
                {
                    if (!hasProperty)
                        Add("bot-body-no-mouth", SdkFindingSeverity.Info, "no Mouth Renderer: the mouth does not move while the Bot speaks.");
                    continue;
                }

                var mesh = body.mouthRenderer.sharedMesh;
                var count = mesh != null ? mesh.blendShapeCount : 0;
                var table = body.visemeBlendShapes ?? new int[0];
                var mapped = table.Count(i => i >= 0);
                var outOfRange = table.Where(i => i >= count).Distinct().ToList();
                if (outOfRange.Count > 0)
                    Add("bot-body-blendshape-out-of-range", SdkFindingSeverity.Warning, $"Viseme Blend Shapes uses index {string.Join(", ", outOfRange)}, but the Mouth Renderer's mesh has only {count} blendshapes (0–{Math.Max(0, count - 1)}). Those mouth shapes stay closed.");
                if (mapped == 0 && !hasProperty)
                    Add("bot-body-mouth-unmapped", SdkFindingSeverity.Warning, count == 0
                        ? "the Mouth Renderer's mesh has no blendshapes and no Mouth Material Property is set: the mouth does not move."
                        : "Viseme Blend Shapes is empty (all -1) and no Mouth Material Property is set: the mouth does not move. Map the mouth shapes to your blendshapes.");
                else if (mapped > 0 && table.Where(i => i >= 0 && i < count).Distinct().Count() < 3)
                    Add("bot-body-few-mouth-shapes", SdkFindingSeverity.Info, "only one or two blendshapes are mapped: the mouth looks like it opens and closes. 5–8 shapes (open, round, wide, closed lips, teeth on lip) read much better.");
            }
        }

        /// <summary>
        /// Helpers for CheckBot. The Check tab ships in the customer SDK, where the Bot's internal part (BotScript,
        /// ScriptBrain) does not exist, so the language rules are mirrored here: NormalizeLanguage mirrors
        /// BotScript.NormalizeLanguage and TableLanguages the voice table in ScriptBrain. In the core, where that internal
        /// part exists, the mirror is held to it: SdkDoctor.BotConversation.cs (Editor/Core) compares both by reflection
        /// in every Check run and reports any drift as an Error (M71). A single table would need a shipped runtime file.
        /// </summary>
        private static class BotChecks
        {
            public const int LongTextChars = 600;
            public const float ScaleTolerance = 0.2f;

            // Methods that start a Bot from an event (TogglePause = the one-button Play/Pause)
            private static readonly HashSet<string> StartMethods = new HashSet<string>
            {
                nameof(Bot.Play), nameof(Bot.TogglePause), nameof(Bot.Replay), nameof(Bot.GoTo), nameof(Bot.PlayText), nameof(Bot.Next), nameof(Bot.Appear)
            };

            // Order matters like in ScriptBrain.Voices: the first entry of a language prefix is the fallback for its regions.
            // internal: the core-only drift check (Editor/Core/SdkDoctor.BotConversation.cs) compares it with the table
            internal static readonly string[] TableLanguages =
            {
                "de-DE", "en-US", "en-GB", "fr-FR", "es-ES", "it-IT", "nl-NL", "pt-BR", "pt-PT", "pl-PL", "cs-CZ",
                "hu-HU", "sv-SE", "da-DK", "nb-NO", "fi-FI", "el-GR", "tr-TR", "ru-RU", "zh-CN", "ja-JP", "ko-KR"
            };

            /// <summary>Bots that a persistent listener of any public UnityEvent in the loaded scenes starts.</summary>
            public static HashSet<Bot> BotsStartedByEvents(List<MonoBehaviour> behaviours)
            {
                var started = new HashSet<Bot>();
                foreach (var mb in behaviours)
                {
                    if (mb == null) continue;

                    foreach (var field in mb.GetType().GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                    {
                        if (!typeof(UnityEngine.Events.UnityEventBase).IsAssignableFrom(field.FieldType)) continue;
                        if (!(field.GetValue(mb) is UnityEngine.Events.UnityEventBase evt)) continue;

                        for (var i = 0; i < evt.GetPersistentEventCount(); i++)
                            if (evt.GetPersistentTarget(i) is Bot bot && StartMethods.Contains(evt.GetPersistentMethodName(i)))
                                started.Add(bot);
                    }
                }

                return started;
            }

            /// <summary>Mirror of BotScript.NormalizeLanguage: canonical BCP-47 case, "" when it is not a language tag.</summary>
            public static string NormalizeLanguage(string language)
            {
                var parts = (language ?? "").Trim().Replace('_', '-').Split('-');
                if (parts.Length > 3 || !IsLetters(parts[0], 2, 3)) return "";

                var result = parts[0].ToLowerInvariant();
                var next = 1;
                if (next < parts.Length && IsLetters(parts[next], 4, 4))
                {
                    result += "-" + char.ToUpperInvariant(parts[next][0]) + parts[next].Substring(1).ToLowerInvariant();
                    next++;
                }

                if (next < parts.Length && (IsLetters(parts[next], 2, 2) || parts[next].Length == 3 && parts[next].All(c => c >= '0' && c <= '9')))
                {
                    result += "-" + parts[next].ToUpperInvariant();
                    next++;
                }

                return next == parts.Length ? result : "";
            }

            /// <summary>Mirror of ScriptBrain.HasTableVoice: the language or its prefix ("de-AT" → de-DE) has a table voice.</summary>
            public static bool HasTableVoice(string language)
            {
                var lang = (language ?? "").Trim().Replace('_', '-');
                var dash = lang.IndexOf('-');
                var prefix = (dash > 0 ? lang.Substring(0, dash) : lang) + "-";
                return TableLanguages.Any(t => string.Equals(t, lang, StringComparison.OrdinalIgnoreCase)) ||
                       prefix.Length > 1 && TableLanguages.Any(t => t.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            }

            private static bool IsLetters(string value, int minLength, int maxLength)
            {
                return value != null && value.Length >= minLength && value.Length <= maxLength &&
                       value.All(c => c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z');
            }
        }

        /// <summary>Music speaker placeholders: the Station reference must be a music station; a group needs speakers.</summary>
        private static void CheckMusicSpeakers(List<SdkFinding> findings)
        {
            foreach (var speaker in FindAll<MusicSpeakerSpawner>())
            {
                var stationField = typeof(MusicSpeakerSpawner).GetField("station", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var station = stationField?.GetValue(speaker) as ToolSpawnerBase;
                if (station == null) continue;
                if (station is MusicStationSpawner || station is MusicStationDoubleSpawner) continue;

                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Error,
                    Area = "Content",
                    Code = "music-speaker-wrong-station",
                    Message = $"Spawner_MusicSpeaker '{speaker.name}': Station points at '{station.name}', which is not a Spawner_MusicStation / MusicStationDouble — the speaker would never play.",
                    Target = speaker
                });
            }

            foreach (var group in FindAll<MusicSpeakerGroup>())
            {
                var members = group.speakers != null && group.speakers.Length > 0
                    ? group.speakers.Where(s => s != null).ToArray()
                    : group.GetComponentsInChildren<MusicSpeakerSpawner>(true);
                if (members.Length > 0) continue;

                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Warning,
                    Area = "Content",
                    Code = "music-group-no-speakers",
                    Message = $"Music Speaker Group '{group.name}' has no speakers: list Spawner_MusicSpeaker placeholders or put them below the group.",
                    Target = group
                });
            }
        }

        private static void CheckSpeakAloudZone(List<SdkFinding> findings)
        {
            foreach (var zone in FindAll<SpeakAloudZone>())
            {
                if (!zone.GetComponents<Collider>().Any(c => c.isTrigger))
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Error,
                        Area = "Content",
                        Code = "zone-no-collider",
                        Message = "Speak Aloud Zone without a trigger collider on the same object: add a Box/Sphere/Capsule Collider (Is Trigger on) — the zone does nothing otherwise.",
                        Target = zone
                    });
                }

                if (zone.GetComponents<Collider>().Any(c => !c.isTrigger))
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "zone-solid-collider",
                        Message = "Speak Aloud Zone has a solid (non-trigger) collider: people would bump into it. Turn Is Trigger on.",
                        Target = zone
                    });
                }

                if (zone.GetComponent<Renderer>() != null)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "speak-aloud-zone-renderer",
                        Message = "Speak Aloud Zone on an object with a renderer: RAUM moves the object to its voice layer, which may hide it. Put the zone on an empty object.",
                        Target = zone
                    });
                }

                // Inside the zone voices carry Hearing Distance instead of the normal ~50 m and hardly fade: a zone over a
                // whole location makes every voice equally loud from everywhere (meant: a stage)
                var floorArea = zone.GetComponents<Collider>().Where(c => c.isTrigger).Sum(c => c.bounds.size.x * c.bounds.size.z);
                if (floorArea > 100f)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "speak-aloud-too-large",
                        Message = $"Speak Aloud Zone covers about {floorArea:0} m². Inside it voices hardly fade any more, so over a large area everybody sounds equally loud from everywhere. Make it the size of the stage; \"everyone hears everyone\" is a Voice Zone.",
                        Target = zone
                    });
                }
            }
        }

        private static void CheckHingeButton(List<SdkFinding> findings)
        {
            foreach (var hinge in FindAll<InteractiveHinge>())
            {
                if (hinge.operatedBy == HingeOperation.Grab) continue;

                if (hinge.openCloseButton == null)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = hinge.operatedBy == HingeOperation.Button ? SdkFindingSeverity.Warning : SdkFindingSeverity.Info,
                        Code = "hinge-no-button",
                        Area = "Content",
                        Message = hinge.operatedBy == HingeOperation.Button
                            ? "Hinge operated by Button without an Open/Close Button: only Open(), Close(), SetOpen() or Toggle() from other events move it (e.g. lift doors on On Arrived) — fine if that is the plan."
                            : "Hinge operated by Grab Or Button without an Open/Close Button: it opens by grabbing and by calls from other events.",
                        Target = hinge
                    });
                }
                else if (hinge.openCloseButton.mode == InteractiveButtonMode.Toggle)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "hinge-toggle-button",
                        Message = "Open/Close Button of the hinge is in Toggle mode: use Button mode — the hinge keeps the open/closed state.",
                        Target = hinge.openCloseButton
                    });
                }
            }
        }

        /// <summary>The moving part of a slide: its children and its Target (as InteractiveSlide.Internal builds it).</summary>
        private static List<Transform> SlideMovingRoots(InteractiveSlide slide)
        {
            var roots = new List<Transform>();
            foreach (Transform child in slide.transform) roots.Add(child);
            if (slide.target != null && slide.target.scene.IsValid() && slide.target.transform != slide.transform &&
                !slide.target.transform.IsChildOf(slide.transform) && !slide.transform.IsChildOf(slide.target.transform))
                roots.Add(slide.target.transform);
            return roots;
        }

        private static bool IsBelowAny(Transform t, List<Transform> roots)
        {
            foreach (var root in roots)
            {
                if (t == root || t.IsChildOf(root)) return true;
            }

            return false;
        }

        private static void CheckInteractiveSlide(List<SdkFinding> findings)
        {
            foreach (var slide in FindAll<InteractiveSlide>())
            {
                var scale = slide.transform.lossyScale;
                var largest = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
                var smallest = Mathf.Min(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
                if (scale.x < 0f || scale.y < 0f || scale.z < 0f || largest - smallest > largest * 0.01f)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "slide-scale-not-uniform",
                        Message = $"Interactive Slide is scaled unevenly or mirrored ({scale.x:0.###}, {scale.y:0.###}, {scale.z:0.###}): Min/Max Position are in its local units, so the travel in metres differs from what you entered and a mirrored axis runs backwards. Keep the slide object (and its parents) at an even, positive scale; scale the model below it instead.",
                        Target = slide
                    });
                }

                if (slide.maxPosition - slide.minPosition < 0.005f)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "slide-no-range",
                        Message = "Interactive Slide has (almost) no travel: Min and Max Position are less than 5 mm apart. Example: a drawer pulled out 30 cm = Min 0 / Max 0.3.",
                        Target = slide
                    });
                }

                var moving = SlideMovingRoots(slide);
                var listed = slide.grabColliders != null && slide.grabColliders.Any(c => c != null);

                if (listed)
                {
                    foreach (var handle in slide.grabColliders)
                    {
                        if (handle == null) continue;
                        if (!IsBelowAny(handle.transform, moving))
                        {
                            findings.Add(new SdkFinding
                            {
                                Severity = SdkFindingSeverity.Warning,
                                Area = "Content",
                                Code = "slide-grab-collider-outside",
                                Message = $"Grab collider {handle.name} is not part of the slide's moving part (its children or Target): it is ignored, so it cannot start a grab.",
                                Target = slide
                            });
                        }
                        else if (handle.GetComponent<InteractiveButton>() != null || handle.GetComponent<GrabbableSpawner>() != null ||
                                 handle.GetComponent<InteractiveHinge>() != null ||
                                 (handle.GetComponent<InteractiveSlide>() != null && handle.GetComponent<InteractiveSlide>() != slide))
                        {
                            findings.Add(new SdkFinding
                            {
                                Severity = SdkFindingSeverity.Warning,
                                Area = "Content",
                                Code = "slide-grab-collider-interactive",
                                Message = $"Grab collider {handle.name} sits on an object with its own interaction (button, grabbable, hinge or slide): one touch would start both. Use a separate handle collider.",
                                Target = handle
                            });
                        }
                    }
                }
                else
                {
                    var nested = moving.Any(root =>
                        root.GetComponentsInChildren<InteractiveButton>(true).Length > 0 ||
                        root.GetComponentsInChildren<GrabbableSpawner>(true).Length > 0 ||
                        root.GetComponentsInChildren<InteractiveHinge>(true).Length > 0 ||
                        root.GetComponentsInChildren<InteractiveSlide>(true).Length > 0);
                    if (nested)
                    {
                        findings.Add(new SdkFinding
                        {
                            Severity = SdkFindingSeverity.Info,
                            Area = "Content",
                            Code = "slide-whole-part-handle",
                            Message = "Interactive Slide without Grab Colliders: every collider of the moving part without its own interaction grabs the slide (e.g. the table top while someone reaches for a part on it). Put the handle colliders into Grab Colliders.",
                            Target = slide
                        });
                    }
                }

                // Snap zones ride along themselves (their snapped object only with Carry Snapped Object)
                var spawners = moving.SelectMany(root => root.GetComponentsInChildren<GrabbableSpawner>(true).Cast<Component>()
                    .Concat(root.GetComponentsInChildren<ToolSpawnerBase>(true).Where(s => !(s is SnapDropZoneSpawner)))).Distinct().ToList();
                if (spawners.Count > 0)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "slide-moves-spawner",
                        Message = $"{spawners[0].name}{(spawners.Count > 1 ? $" and {spawners.Count - 1} more spawner(s)" : "")} below the Interactive Slide: RAUM places grabbable objects and tools outside your hierarchy, so they do not ride along when the slide moves (yet). Keep spawners off the moving part, or accept that their objects stay in place. (Snap Drop Zones do ride along.)",
                        Target = spawners[0]
                    });
                }

                var leaving = moving.SelectMany(root => root.GetComponentsInChildren<SnapDropZoneSpawner>(true))
                    .Where(z => !z.carrySnappedObject).Distinct().ToList();
                if (leaving.Count > 0)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Info,
                        Area = "Content",
                        Code = "slide-snap-zone-not-carrying",
                        Message = $"Snap zone {leaving[0].name}{(leaving.Count > 1 ? $" and {leaving.Count - 1} more" : "")} below the Interactive Slide: the zone rides along, but an object snapped in it stays where it snapped. Tick Carry Snapped Object to take it along.",
                        Target = leaving[0]
                    });
                }
            }
        }

        private const string TmpImportMenu = "Window/TextMeshPro/Import TMP Essential Resources";

        /// <summary>
        /// TextMeshPro needs its Essential Resources (TMP Settings + default font) imported once per project; without
        /// them the first TMP object opens the importer and has no font. Checked by asset name, no TMP type reference.
        /// </summary>
        private static void CheckTmpResources(List<SdkFinding> findings)
        {
            var usesText = FindAll<TimerDisplay>().Count > 0 || FindAll<RoomLabel>().Count > 0 ||
                           FindAll<MonoBehaviour>().Any(c => c != null && c.GetType().Namespace == "TMPro");
            if (!usesText || Resources.Load("TMP Settings") != null) return;

            findings.Add(new SdkFinding
            {
                Severity = SdkFindingSeverity.Warning,
                Area = "Content",
                Code = "tmp-resources-missing",
                Message = "TextMeshPro Essential Resources are not imported: texts have no default font. Window → TextMeshPro → Import TMP Essential Resources.",
                Target = null,
                FixLabel = "Import",
                Fix = () => EditorApplication.ExecuteMenuItem(TmpImportMenu)
            });
        }

        private static void CheckRoomLabel(List<SdkFinding> findings)
        {
            foreach (var label in FindAll<RoomLabel>())
            {
                if (string.IsNullOrWhiteSpace(label.roomId))
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "room-label-no-id",
                        Message = "Room Label without Room Id: it only ever shows the Fallback Name.",
                        Target = label
                    });
                }

                if (NoListener(label.OnNameChanged) && NoListener(label.OnLabelTextChanged))
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "room-label-not-wired",
                        Message = "Room Label shows nothing: wire On Name Changed or On Label Text Changed to a text (TextMeshPro → text).",
                        Target = label
                    });
                }
            }
        }

        private static bool NoListener(UnityEngine.Events.UnityEventBase unityEvent)
        {
            return unityEvent == null || unityEvent.GetPersistentEventCount() == 0;
        }

        private static void CheckResetCoverage(List<SdkFinding> findings)
        {
            if (FindAll<ResetArea>().Count == 0) return;

            var uncovered = new List<Component>();

            foreach (var button in FindAll<InteractiveButton>())
            {
                if (button.mode == InteractiveButtonMode.Toggle && !IsBelowResetArea(button.transform)) uncovered.Add(button);
            }

            foreach (var hinge in FindAll<InteractiveHinge>())
            {
                if (!IsBelowResetArea(hinge.transform)) uncovered.Add(hinge);
            }

            foreach (var slide in FindAll<InteractiveSlide>())
            {
                if (!IsBelowResetArea(slide.transform)) uncovered.Add(slide);
            }

            foreach (var selector in FindAll<SyncedSelector>())
            {
                if (!IsBelowResetArea(selector.transform)) uncovered.Add(selector);
            }

            foreach (var mover in FindAll<SyncedMover>())
            {
                if (!IsBelowResetArea(mover.transform)) uncovered.Add(mover);
            }

            foreach (var animator in FindAll<SyncedAnimator>())
            {
                if (!IsBelowResetArea(animator.transform)) uncovered.Add(animator);
            }

            foreach (var timer in FindAll<SyncedTimer>())
            {
                if (!IsBelowResetArea(timer.transform)) uncovered.Add(timer);
            }

            foreach (var grabbable in FindAll<GrabbableSpawner>())
            {
                if (!IsBelowResetArea(grabbable.transform)) uncovered.Add(grabbable);
            }

            foreach (var snapZone in FindAll<SnapDropZoneSpawner>())
            {
                if (!IsBelowResetArea(snapZone.transform)) uncovered.Add(snapZone);
            }

            const int cap = 30;
            for (var i = 0; i < uncovered.Count && i < cap; i++)
            {
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Info,
                    Area = "Content",
                    Code = "reset-not-covered",
                    Message = "Not covered by any Reset Area.",
                    Target = uncovered[i]
                });
            }

            if (uncovered.Count > cap)
            {
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Info,
                    Area = "Content",
                    Code = MoreFindingsCode,
                    Message = $"...and {uncovered.Count - cap} more not covered by any Reset Area.",
                    Target = null
                });
            }
        }

        private static bool IsBelowResetArea(Transform t)
        {
            var current = t;
            while (current != null)
            {
                if (current.GetComponent<ResetArea>() != null) return true;
                current = current.parent;
            }

            return false;
        }

        private static void CheckAnimationBindings(List<SdkFinding> findings)
        {
            foreach (var animator in FindAll<Animator>())
            {
                var controller = animator.runtimeAnimatorController;
                if (controller == null) continue;

                var clips = controller.animationClips;
                if (clips == null) continue;

                var animatorGo = animator.gameObject;
                var seenClips = new HashSet<AnimationClip>();
                var perAnimatorCount = 0;
                const int cap = 30;

                foreach (var clip in clips)
                {
                    if (clip == null || !seenClips.Add(clip)) continue;
                    if (perAnimatorCount >= cap) break;

                    var bindings = AnimationUtility.GetCurveBindings(clip);
                    var objectBindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);

                    foreach (var binding in bindings)
                    {
                        if (perAnimatorCount >= cap) break;
                        perAnimatorCount += CheckOneBinding(findings, animatorGo, clip, binding);
                    }

                    foreach (var binding in objectBindings)
                    {
                        if (perAnimatorCount >= cap) break;
                        perAnimatorCount += CheckOneBinding(findings, animatorGo, clip, binding);
                    }
                }

                if (perAnimatorCount >= cap)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Info,
                        Area = "Content",
                        Code = MoreFindingsCode,
                        Message = $"...more animation binding issues on {animatorGo.name} (capped at {cap}).",
                        Target = animator
                    });
                }
            }
        }

        /// <summary>Checks one binding, adds at most one finding, returns 1 if it added a finding, else 0.</summary>
        private static int CheckOneBinding(List<SdkFinding> findings, GameObject animatorGo, AnimationClip clip, EditorCurveBinding binding)
        {
            if (binding.type == null || binding.type == typeof(MonoBehaviour))
            {
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Warning,
                    Area = "Content",
                    Code = "animation-binding-missing-script",
                    Message = $"Animation '{clip.name}' has a binding to a missing script.",
                    Target = animatorGo
                });
                return 1;
            }

            var animated = AnimationUtility.GetAnimatedObject(animatorGo, binding);
            if (animated == null)
            {
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Warning,
                    Area = "Content",
                    Code = "animation-binding-missing-object",
                    Message = $"Animation '{clip.name}' animates '{binding.path}' ({binding.type.Name}) which does not exist below {animatorGo.name}.",
                    Target = animatorGo
                });
                return 1;
            }

            return 0;
        }

        private static void CheckMissingAssets(List<SdkFinding> findings)
        {
            const int cap = 50;
            var count = 0;

            foreach (var go in FindAllGameObjects())
            {
                var flagged = false;

                // TextMeshPro builds its text mesh at run time; an inactive text keeps an empty filter in the saved scene.
                var meshFilter = go.GetComponent<MeshFilter>();
                if (meshFilter != null && meshFilter.sharedMesh == null &&
                    !go.GetComponents<MonoBehaviour>().Any(c => c != null && c.GetType().Namespace == "TMPro")) flagged = true;

                if (!flagged)
                {
                    var skinnedMeshRenderer = go.GetComponent<SkinnedMeshRenderer>();
                    if (skinnedMeshRenderer != null && skinnedMeshRenderer.sharedMesh == null) flagged = true;
                }

                if (!flagged)
                {
                    var renderer = go.GetComponent<Renderer>();
                    if (renderer != null)
                    {
                        var materials = renderer.sharedMaterials;
                        if (materials != null)
                        {
                            foreach (var material in materials)
                            {
                                if (material != null) continue;
                                flagged = true;
                                break;
                            }
                        }
                    }
                }

                if (!flagged && PrefabUtility.IsPrefabAssetMissing(go)) flagged = true;

                if (!flagged) continue;

                count++;
                if (count > cap) continue;

                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Warning,
                    Area = "Content",
                    Code = "missing-asset",
                    Message = $"Missing mesh/material/prefab on {go.name} — was a model copied without its .meta file?",
                    Target = go
                });
            }

            if (count > cap)
            {
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Info,
                    Area = "Content",
                    Code = MoreFindingsCode,
                    Message = $"...and {count - cap} more",
                    Target = null
                });
            }
        }

        /// <summary>
        /// The XR setup bundles need (XrBuildCheck: OpenXR + XR Plug-in Management, OpenXR ticked and Single Pass
        /// Instanced for Android and Windows). Without it Unity strips the VR shader variants: on Quest content renders on
        /// one eye only, and the build reports nothing. The bundle build stops on the same problems.
        /// </summary>
        private static void CheckXrSetup(List<SdkFinding> findings)
        {
            var problems = _BLX.Lib.AssetBundle.Scripts.XrBuildCheck.Problems(BuildTarget.Android)
                .Concat(_BLX.Lib.AssetBundle.Scripts.XrBuildCheck.Problems(BuildTarget.StandaloneWindows64))
                .Distinct().ToList();
            if (problems.Count == 0) return;
            findings.Add(new SdkFinding
            {
                Severity = SdkFindingSeverity.Error,
                Area = "Content",
                Code = "xr-setup-missing",
                Message = "XR setup: " + string.Join("; ", problems) + ". Bundles built here miss the VR shader variants, " +
                          "on Quest content shows on one eye only. Restore it as delivered with the SDK project.",
                Target = null
            });
        }

        private static void CheckKtx2(List<SdkFinding> findings)
        {
            string foundFile = null;

            try
            {
                foreach (var file in System.IO.Directory.EnumerateFiles("Assets", "*.gl*", System.IO.SearchOption.AllDirectories))
                {
                    var ext = System.IO.Path.GetExtension(file).ToLowerInvariant();
                    if (ext != ".glb" && ext != ".gltf") continue;

                    if (FileContainsKtx2Marker(file))
                    {
                        foundFile = file;
                        break;
                    }
                }
            }
            catch
            {
                // directory scan failed (permissions, missing folder, ...) - treat as nothing found
                return;
            }

            if (foundFile == null) return;

            var ktxInstalled = false;
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var name = assembly.GetName().Name;
                if (string.IsNullOrEmpty(name) || name.IndexOf("Ktx", StringComparison.OrdinalIgnoreCase) < 0) continue;
                ktxInstalled = true;
                break;
            }

            if (ktxInstalled) return;

            var assetPath = foundFile.Replace('\\', '/');
            var target = AssetDatabase.LoadMainAssetAtPath(assetPath);

            findings.Add(new SdkFinding
            {
                Severity = SdkFindingSeverity.Error,
                Area = "Content",
                Code = "ktx2-package-missing",
                Message = $"Model {assetPath} uses KTX2 textures, but the KTX package (com.unity.cloud.ktx) is not installed — its textures stay empty.",
                Target = target
            });
        }

        private static bool FileContainsKtx2Marker(string file)
        {
            try
            {
                using (var stream = System.IO.File.OpenRead(file))
                {
                    var length = (int)Math.Min(stream.Length, 1024 * 1024);
                    var buffer = new byte[length];
                    var read = 0;
                    while (read < length)
                    {
                        var n = stream.Read(buffer, read, length - read);
                        if (n <= 0) break;
                        read += n;
                    }

                    var text = System.Text.Encoding.ASCII.GetString(buffer, 0, read);
                    return text.Contains("KHR_texture_basisu");
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
