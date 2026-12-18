using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    /// <summary>
    /// Fills a Bot Body's mouth table from the blendshape names of the Mouth Renderer. Three naming families are known:
    /// expression (FACS-style: jawDrop, lipFunneler … — tested with the RAUM avatar head), Meta/Oculus visemes
    /// (viseme_aa, viseme_PP …) and ARKit (jawOpen, mouthFunnel …). Names match by their ending, ignoring case,
    /// prefixes ("eo1_", "Face.", "blendShape1.") and separators. The family with the most matches wins.
    /// </summary>
    internal static class BotMouthMapping
    {
        public const int ShapeCount = 22;

        /// <summary>What each of the 22 mouth shapes sounds like (Azure viseme ids), for the inspector.</summary>
        public static readonly string[] ShapeLabels =
        {
            "0 silence", "1 a (cat), uh", "2 ah (father)", "3 aw (law)", "4 e (bed), oo (book)", "5 er (bird)",
            "6 y, ee, i", "7 w, oo (food)", "8 o (go)", "9 ow (now)", "10 oy (boy)", "11 eye (my)", "12 h", "13 r",
            "14 l", "15 s, z", "16 sh, ch, j", "17 th (the)", "18 f, v", "19 d, t, n", "20 k, g, ng", "21 p, b, m"
        };

        private sealed class Family
        {
            public string Name;
            public string[][] Candidates; // per shape id: names to try in order (null = none)
        }

        private static string[] C(params string[] names) => names;

        private static readonly Family[] Families =
        {
            new Family
            {
                Name = "expression (FACS) names",
                Candidates = new[]
                {
                    null, C("jawDrop"), C("jawDrop"), C("lipFunneler"), C("lipStretcher"), C("lipFunneler"),
                    C("lipStretcher"), C("lipPucker"), C("lipFunneler"), C("jawDrop"), C("lipFunneler"), C("jawDrop"),
                    C("jawDrop"), C("lipFunneler"), C("upperLipRaiser"), C("lipStretcher"), C("lipFunneler"),
                    C("upperLipRaiser"), C("lipSuck"), C("upperLipRaiser"), C("jawDrop"), C("lipPressor")
                }
            },
            new Family
            {
                Name = "Meta viseme names",
                Candidates = new[]
                {
                    C("viseme_sil"), C("viseme_aa"), C("viseme_aa"), C("viseme_O", "viseme_oh"), C("viseme_E"),
                    C("viseme_RR"), C("viseme_I", "viseme_ih"), C("viseme_U", "viseme_ou"), C("viseme_O", "viseme_oh"),
                    C("viseme_aa"), C("viseme_O", "viseme_oh"), C("viseme_aa"), C("viseme_E"), C("viseme_RR"),
                    C("viseme_nn"), C("viseme_SS"), C("viseme_CH"), C("viseme_TH"), C("viseme_FF"), C("viseme_DD"),
                    C("viseme_kk"), C("viseme_PP")
                }
            },
            new Family
            {
                Name = "ARKit names",
                Candidates = new[]
                {
                    null, C("jawOpen"), C("jawOpen"), C("mouthFunnel"), C("mouthStretchLeft", "mouthStretch_L", "mouthSmileLeft", "mouthSmile_L"),
                    C("mouthFunnel"), C("mouthStretchLeft", "mouthStretch_L", "mouthSmileLeft", "mouthSmile_L"), C("mouthPucker"),
                    C("mouthFunnel"), C("jawOpen"), C("mouthFunnel"), C("jawOpen"), C("jawOpen"), C("mouthFunnel"),
                    C("mouthUpperUpLeft", "mouthUpperUp_L", "jawOpen"), C("mouthStretchLeft", "mouthStretch_L", "mouthSmileLeft", "mouthSmile_L"),
                    C("mouthFunnel"), C("mouthUpperUpLeft", "mouthUpperUp_L", "jawOpen"), C("mouthRollLower"),
                    C("mouthUpperUpLeft", "mouthUpperUp_L", "jawOpen"), C("jawOpen"), C("mouthClose", "mouthPressLeft", "mouthPress_L")
                }
            }
        };

        private static string Normalize(string s) => new string((s ?? "").Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();

        /// <summary>
        /// The mouth table for these blendshape names (index per shape id, -1 = none), the family used and how many shape
        /// ids got a blendshape. A family needs at least three distinct blendshapes, else (null, "", 0).
        /// </summary>
        public static (int[] table, string family, int mapped) Map(IList<string> blendShapeNames)
        {
            var normalized = blendShapeNames.Select(Normalize).ToList();
            int Find(string candidate)
            {
                var c = Normalize(candidate);
                for (var i = 0; i < normalized.Count; i++)
                    if (normalized[i].EndsWith(c, StringComparison.Ordinal)) return i;
                return -1;
            }

            int[] best = null;
            string bestName = "";
            int bestDistinct = 0, bestMapped = 0;
            foreach (var family in Families)
            {
                var table = new int[ShapeCount];
                for (var id = 0; id < ShapeCount; id++)
                {
                    table[id] = -1;
                    var candidates = family.Candidates[id];
                    if (candidates == null) continue;
                    foreach (var candidate in candidates)
                    {
                        var index = Find(candidate);
                        if (index < 0) continue;
                        table[id] = index;
                        break;
                    }
                }

                var distinct = table.Where(i => i >= 0).Distinct().Count();
                if (distinct <= bestDistinct) continue;
                best = table;
                bestName = family.Name;
                bestDistinct = distinct;
                bestMapped = table.Count(i => i >= 0);
            }

            return bestDistinct >= 3 ? (best, bestName, bestMapped) : (null, "", 0);
        }
    }

    /// <summary>
    /// Bot Body inspector: the mouth table as 22 rows with blendshape names instead of raw indices, and an Auto-map
    /// button (BotMouthMapping). Everything else is the default inspector.
    /// </summary>
    [CustomEditor(typeof(BotBody))]
    internal sealed class BotBodyEditor : UnityEditor.Editor
    {
        private string _result = "";
        private MessageType _resultType = MessageType.None;
        private bool _showTable = true;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, "m_Script", "visemeBlendShapes");
            serializedObject.ApplyModifiedProperties();

            var body = (BotBody)target;
            var mesh = body.mouthRenderer != null ? body.mouthRenderer.sharedMesh : null;
            EditorGUILayout.Space();
            if (mesh == null || mesh.blendShapeCount == 0)
            {
                EditorGUILayout.HelpBox(body.mouthRenderer == null
                    ? "Set a Mouth Renderer to map the mouth shapes onto its blendshapes."
                    : "The Mouth Renderer's mesh has no blendshapes. Use Mouth Material Property, or a mesh with face blendshapes.", MessageType.Info);
                return;
            }

            var names = Enumerable.Range(0, mesh.blendShapeCount).Select(mesh.GetBlendShapeName).ToList();
            if (GUILayout.Button("Auto-map mouth shapes from blendshape names"))
            {
                var (table, family, mapped) = BotMouthMapping.Map(names);
                if (table == null)
                {
                    _result = "No known naming found (expression/FACS, Meta visemes, ARKit). Map the shapes by hand below.";
                    _resultType = MessageType.Warning;
                }
                else
                {
                    Undo.RecordObject(body, "Auto-map mouth shapes");
                    body.visemeBlendShapes = table;
                    EditorUtility.SetDirty(body);
                    var used = table.Where(i => i >= 0).Distinct().Select(i => names[i]);
                    _result = $"Mapped {mapped} of {BotMouthMapping.ShapeCount} mouth shapes using {family}: {string.Join(", ", used)}. Check it in the RAUM app.";
                    _resultType = MessageType.Info;
                }
            }

            if (_result.Length > 0) EditorGUILayout.HelpBox(_result, _resultType);

            _showTable = EditorGUILayout.Foldout(_showTable, "Mouth shapes → blendshapes", true);
            if (!_showTable) return;

            var options = new[] { "(none)" }.Concat(names.Select((n, i) => $"{i}: {n}")).ToArray();
            var current = body.visemeBlendShapes ?? new int[BotMouthMapping.ShapeCount];
            EditorGUI.indentLevel++;
            for (var id = 0; id < BotMouthMapping.ShapeCount && id < current.Length; id++)
            {
                var value = current[id];
                var selected = value >= 0 && value < names.Count ? value + 1 : 0;
                var chosen = EditorGUILayout.Popup(BotMouthMapping.ShapeLabels[id], selected, options);
                if (chosen == selected) continue;
                Undo.RecordObject(body, "Change mouth shape");
                body.visemeBlendShapes[id] = chosen - 1;
                EditorUtility.SetDirty(body);
            }

            EditorGUI.indentLevel--;
        }
    }
}
