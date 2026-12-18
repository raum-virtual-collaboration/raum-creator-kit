using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    /// <summary>
    /// The Check tab of RAUM → Building Blocks for scripts and AI agents: runs the same checks over the open scenes and
    /// returns one line per finding — "error|warning|info &lt;TAB&gt; code &lt;TAB&gt; Location|Content &lt;TAB&gt;
    /// hierarchy path of the object (or -) &lt;TAB&gt; message". The code is the stable kebab-case id of the problem
    /// (e.g. hinge-no-button, listed in the README section "Check findings", anchor check-findings); unlike the message text it never changes. Read-only: offers no
    /// fixes.
    /// Batch mode: Unity -batchmode -projectPath &lt;project&gt; -executeMethod Raum.Sdk.Editor.SdkCheck.RunBatch
    /// [-raumCheckScene Assets/My.unity] [-raumCheckOutput path.txt] [-checkAllow allow.txt]. The output file starts with
    /// the Summary() line ("# …"), then one line per finding.
    /// Exit code: 0 = no errors; 1 = errors; 2 = the check itself failed (or the allow file is unreadable or malformed).
    /// Without -checkAllow warnings and infos do not fail (a hint says the warnings were not gated). With -checkAllow
    /// the file lists the warnings that are fine to deliver, one code per line with its reason after "#"
    /// ("hinge-no-button # the lift opens by calls only"; lines starting with "#" and blank lines are ignored): the exit
    /// code is 0 only when there are no errors AND every warning's code is in that file; otherwise 1, and each
    /// warning that is not allow-listed is printed. A code without a reason is a malformed file (exit 2). Infos never fail.
    /// </summary>
    public static class SdkCheck
    {
        /// <summary>All findings of the open scenes, errors first.</summary>
        public static string[] Run()
        {
            return SdkDoctor.Run().Select(_format).ToArray();
        }

        /// <summary>Whether any finding of the open scenes is an error (the content would not work as built).</summary>
        public static bool HasErrors()
        {
            return SdkDoctor.Run().Any(f => f.Severity == SdkFindingSeverity.Error);
        }

        /// <summary>One summary line for the open scenes: "# RAUM Check: 0 errors, 2 warnings, 1 info" — the first line of
        /// the batch output file, so a check without findings still leaves a non-empty, quotable result.</summary>
        public static string Summary()
        {
            return _summary(SdkDoctor.Run());
        }

        private static string _summary(List<SdkFinding> findings)
        {
            int Count(SdkFindingSeverity severity) => findings.Count(f => f.Severity == severity);
            return $"# RAUM Check: {Count(SdkFindingSeverity.Error)} errors, {Count(SdkFindingSeverity.Warning)} warnings, " +
                   $"{Count(SdkFindingSeverity.Info)} infos";
        }

        public static void RunBatch()
        {
            try
            {
                var scene = _argument("-raumCheckScene");
                if (!string.IsNullOrEmpty(scene)) EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);

                var findings = SdkDoctor.Run();
                var lines = findings.Select(_format).ToArray();
                var output = _argument("-raumCheckOutput");
                var summary = _summary(findings);
                if (!string.IsNullOrEmpty(output)) File.WriteAllLines(output, new[] { summary }.Concat(lines));
                Debug.Log("[RAUM Check] " + summary);
                foreach (var line in lines) Debug.Log("[RAUM Check] " + line);

                EditorApplication.Exit(ExitCodeFor(findings, _argument("-checkAllow")));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(2);
            }
        }

        private static readonly Regex CodePattern = new Regex("^[a-z0-9]+(-[a-z0-9]+)*$");

        /// <summary>
        /// The batch exit code for these findings (see the class comment): 0, 1 or 2. <paramref name="allowFile"/> null or
        /// empty = errors only. Prints what it decides to the Console (batch log).
        /// </summary>
        internal static int ExitCodeFor(List<SdkFinding> findings, string allowFile)
        {
            var errors = findings.Count(f => f.Severity == SdkFindingSeverity.Error);
            var warnings = findings.Where(f => f.Severity == SdkFindingSeverity.Warning).ToList();

            if (string.IsNullOrEmpty(allowFile))
            {
                if (warnings.Count > 0)
                    Debug.Log($"[RAUM Check] {warnings.Count} warnings were not gated (no -checkAllow file): only errors fail this run.");
                return errors > 0 ? 1 : 0;
            }

            var allowed = _readAllowFile(allowFile, out var problems);
            if (problems.Count > 0)
            {
                foreach (var problem in problems) Debug.LogError($"[RAUM Check] allow file {allowFile}: {problem}");
                return 2;
            }

            var offending = warnings.Where(w => !allowed.ContainsKey(w.Code ?? "uncoded")).ToList();
            foreach (var warning in offending)
                Debug.LogError("[RAUM Check] warning not in the allow file: " + _format(warning));
            foreach (var code in allowed.Keys.Where(c => warnings.All(w => w.Code != c)))
                Debug.Log($"[RAUM Check] allow file entry '{code}' matches no warning in this run.");

            if (offending.Count > 0)
                Debug.LogError($"[RAUM Check] {offending.Count} of {warnings.Count} warnings are not in the allow file {allowFile}: the delivery fails.");
            return errors > 0 || offending.Count > 0 ? 1 : 0;
        }

        /// <summary>The allow file: "code # reason" per line; code → reason. Problems lists malformed lines.</summary>
        private static Dictionary<string, string> _readAllowFile(string path, out List<string> problems)
        {
            problems = new List<string>();
            var allowed = new Dictionary<string, string>();
            if (!File.Exists(path))
            {
                problems.Add("the file does not exist.");
                return allowed;
            }

            var number = 0;
            foreach (var raw in File.ReadAllLines(path))
            {
                number++;
                var text = raw.Trim();
                if (text.Length == 0 || text[0] == '#') continue;

                var hash = text.IndexOf('#');
                var code = (hash >= 0 ? text.Substring(0, hash) : text).Trim();
                var reason = hash >= 0 ? text.Substring(hash + 1).Trim() : "";
                if (!CodePattern.IsMatch(code))
                    problems.Add($"line {number}: '{code}' is not a check code (kebab-case, e.g. hinge-no-button).");
                else if (reason.Length == 0)
                    problems.Add($"line {number}: '{code}' has no reason after '#'.");
                else
                    allowed[code] = reason;
            }

            return allowed;
        }

        private static string _format(SdkFinding finding)
        {
            return string.Join("\t",
                finding.Severity.ToString().ToLowerInvariant(),
                string.IsNullOrEmpty(finding.Code) ? "uncoded" : finding.Code,
                finding.Area ?? "",
                _path(finding.Target),
                (finding.Message ?? "").Replace('\t', ' ').Replace('\n', ' '));
        }

        private static string _path(UnityEngine.Object target)
        {
            var transform = target is Component component ? component.transform : target is GameObject go ? go.transform : null;
            if (transform == null) return target != null ? target.name : "-";

            var names = new List<string>();
            for (var t = transform; t != null; t = t.parent) names.Add(t.name);
            names.Reverse();
            return string.Join("/", names);
        }

        private static string _argument(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
