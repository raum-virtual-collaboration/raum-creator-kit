using System.Collections.Generic;
using System.Linq;
using Raum.Sdk;

namespace Raum.Sdk.Editor
{
    internal static partial class SdkDoctor
    {
        /// <summary>Hold Action (SDK-83): a source that can be held, a tool that can be used, a work zone that reports.</summary>
        private static void CheckHoldAction(List<SdkFinding> findings)
        {
            foreach (var action in FindAll<HoldAction>())
            {
                void Add(SdkFindingSeverity severity, string code, string message)
                {
                    findings.Add(new SdkFinding { Severity = severity, Area = "Content", Code = code, Message = message, Target = action });
                }

                switch (action.source)
                {
                    case HoldActionSource.Button:
                        if (action.button == null)
                            Add(SdkFindingSeverity.Error, "hold-no-source", "Source is Button but no Button is set — nothing can hold this Hold Action.");
                        else if (action.button.mode == InteractiveButtonMode.Toggle)
                            Add(SdkFindingSeverity.Warning, "hold-button-toggle",
                                $"Button '{action.button.name}' is in Toggle mode: every press flips it. Use Hold mode (or Button mode) for a button people hold.");
                        break;

                    case HoldActionSource.Tool:
                        CheckHoldActionTool(action, Add);
                        break;

                    case HoldActionSource.PresenceZone:
                        if (action.presenceZone == null)
                            Add(SdkFindingSeverity.Error, "hold-no-source", "Source is Presence Zone but no zone is set — nothing can hold this Hold Action.");
                        break;
                }

                if (action.workZone != null && action.source != HoldActionSource.Tool)
                    Add(SdkFindingSeverity.Warning, "hold-work-zone-unused", "Work Zone is set but only counts for Source Tool — it is ignored here.");

                // Any wired event counts: a progress display alone (On Progress Changed) is a valid use
                if (NoListener(action.OnCompleted) && NoListener(action.OnDone) && NoListener(action.OnNotDone) && NoListener(action.OnStateChanged) &&
                    NoListener(action.OnProgressChanged) && NoListener(action.OnRemainingChanged) && NoListener(action.OnStarted) &&
                    NoListener(action.OnInterrupted))
                    Add(SdkFindingSeverity.Info, "hold-no-result", "No event is wired (On Completed, On Done, On State Changed, On Progress Changed, …) — holding it changes and shows nothing.");
            }
        }

        private static void CheckHoldActionTool(HoldAction action, System.Action<SdkFindingSeverity, string, string> add)
        {
            if (action.tool == null)
            {
                add(SdkFindingSeverity.Error, "hold-no-source", "Source is Tool but no Tool is set — nothing can hold this Hold Action.");
                return;
            }

            var spawner = action.tool.GetComponent<GrabbableSpawner>();
            var grabEvents = spawner == null ? action.tool.GetComponentInChildren<GrabEvents>(true) : null;
            if (spawner == null && grabEvents == null)
            {
                add(SdkFindingSeverity.Error, "hold-tool-not-grabbable",
                    $"Tool '{action.tool.name}' has no Grabbable Spawner or Grab Events — drag the Grabbable Spawner's object (or the model root with Grab Events) into Tool.");
                return;
            }

            if (action.toolNeedsUse)
            {
                // Below a Grabbable Spawner, the spawner's Enable Use decides for Grab Events too
                var useOn = spawner != null
                    ? spawner.enableUse
                    : grabEvents.enableUse || (grabEvents.GetComponentInParent<GrabbableSpawner>(true) is GrabbableSpawner parent && parent.enableUse);
                if (!useOn)
                    add(SdkFindingSeverity.Warning, "hold-tool-use-off",
                        $"Tool '{action.tool.name}' has Enable Use off: it never counts unless something calls SetUseEnabled(true). Switch Enable Use on, or Tool Needs Use off to count while it is held.");
            }

            var zone = action.workZone;
            if (zone == null) return;

            if (zone.snapEnabled || !zone.reportWhileSnapOff)
                add(SdkFindingSeverity.Warning, "hold-work-zone-setup",
                    $"Work Zone '{zone.name}' needs Snap Enabled off and Report While Snap Off on — otherwise the tool snaps in (and leaves the hand) or is never reported inside.");

            if ((zone.allowedTags ?? new string[0]).All(string.IsNullOrWhiteSpace))
                add(SdkFindingSeverity.Info, "hold-work-zone-no-tags",
                    $"Work Zone '{zone.name}' has no Allowed Tags: any object held into it counts as the tool being there. Give the tool a Tag Component and list its tag.");
        }
    }
}
