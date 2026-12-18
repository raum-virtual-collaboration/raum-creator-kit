using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace RaumSdkTest.Demo
{
    /// <summary>
    /// Generated Unity Animators for stations (plain Unity, PR-2), so every chunk makes its controllers without touching
    /// another file. Written to Generated/SdkDemo/Animation/&lt;name&gt;.controller (+ &lt;name&gt;_&lt;clip&gt;.anim),
    /// regenerated on every build. Clip paths are relative to the Animator's GameObject ("Visual", "Arm/Hand").
    /// </summary>
    public static class DemoAnimators
    {
        /// <summary>A transition: from a state (null = Any State) to a state when a condition holds.</summary>
        public struct Transition
        {
            public string From;
            public string To;
            public string Parameter;
            public AnimatorConditionMode Mode;
            public float Threshold;
            /// <summary>Instead of a condition: leave when the clip has played once (From → To after exit time 1).</summary>
            public bool AtEnd;

            /// <summary>When a bool is true (If) or false (IfNot), or a trigger fires (If).</summary>
            public static Transition When(string from, string to, string parameter, bool value = true) =>
                new Transition { From = from, To = to, Parameter = parameter, Mode = value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot };

            /// <summary>When an int equals a value.</summary>
            public static Transition WhenEquals(string from, string to, string parameter, int value) =>
                new Transition { From = from, To = to, Parameter = parameter, Mode = AnimatorConditionMode.Equals, Threshold = value };

            /// <summary>When a float / int is greater (Greater) or less (Less) than a value.</summary>
            public static Transition WhenCompare(string from, string to, string parameter, AnimatorConditionMode mode, float threshold) =>
                new Transition { From = from, To = to, Parameter = parameter, Mode = mode, Threshold = threshold };

            /// <summary>After the clip played once.</summary>
            public static Transition After(string from, string to) => new Transition { From = from, To = to, AtEnd = true };
        }

        /// <summary>
        /// An Animator Controller: parameters, states (the first is the default; a null clip = an empty state), transitions
        /// (no exit time, no blend, unless <see cref="Transition.AtEnd"/>). Example (O-26):
        /// <code>Controller("SetBool", new[] { ("spin", AnimatorControllerParameterType.Bool) },
        ///     new[] { ("Idle", Hold("Visual")), ("Spin", Spin("Visual")) },
        ///     Transition.When("Idle", "Spin", "spin"), Transition.When("Spin", "Idle", "spin", false));</code>
        /// </summary>
        public static AnimatorController Controller(string name, (string param, AnimatorControllerParameterType type)[] parameters,
            (string state, AnimationClip clip)[] states, params Transition[] transitions)
        {
            Directory();
            var path = $"{DemoKit.AnimationDir}/{name}.controller";
            AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            foreach (var (param, type) in parameters) controller.AddParameter(param, type);

            var sm = controller.layers[0].stateMachine;
            var byName = new Dictionary<string, AnimatorState>();
            foreach (var (stateName, clip) in states)
            {
                var state = sm.AddState(stateName);
                state.motion = clip != null ? Save(name + "_" + stateName, clip) : null;
                byName[stateName] = state;
            }

            if (states.Length > 0) sm.defaultState = byName[states[0].state];
            foreach (var t in transitions) AddTransition(sm, byName, t);
            AssetDatabase.SaveAssets();
            return controller;
        }

        /// <summary>
        /// A second layer (Override, weight 0) with its own states — for Animator Set Layer Weight (O-29). Returns the
        /// layer index.
        /// </summary>
        public static int AddLayer(AnimatorController controller, string layerName, (string state, AnimationClip clip)[] states, params Transition[] transitions)
        {
            controller.AddLayer(layerName);
            var index = controller.layers.Length - 1;
            var layers = controller.layers;
            layers[index].defaultWeight = 0f;
            controller.layers = layers;
            var sm = controller.layers[index].stateMachine;
            var byName = new Dictionary<string, AnimatorState>();
            foreach (var (stateName, clip) in states)
            {
                var state = sm.AddState(stateName);
                state.motion = clip != null ? Save(controller.name + "_" + layerName + "_" + stateName, clip) : null;
                byName[stateName] = state;
            }

            if (states.Length > 0) sm.defaultState = byName[states[0].state];
            foreach (var t in transitions) AddTransition(sm, byName, t);
            AssetDatabase.SaveAssets();
            return index;
        }

        /// <summary>One state whose clip is scrubbed by a float (0 … 1) — a value drives a pose (Animator Set Float, faders).</summary>
        public static AnimatorController Scrub(string name, string floatParameter, AnimationClip clip)
        {
            var controller = Controller(name, new[] { (floatParameter, AnimatorControllerParameterType.Float) }, new[] { ("Scrub", clip) });
            var state = controller.layers[0].stateMachine.defaultState;
            state.timeParameterActive = true;
            state.timeParameter = floatParameter;
            state.speed = 0f;
            AssetDatabase.SaveAssets();
            return controller;
        }

        #region Clips

        /// <summary>Turns <paramref name="path"/> once around Y in <paramref name="seconds"/> (loops).</summary>
        public static AnimationClip Spin(string path, float seconds = 2f) =>
            Clip("Spin", true, c => c.SetCurve(path, typeof(Transform), "localEulerAnglesRaw.y", AnimationCurve.Linear(0f, 0f, seconds, 360f)));

        /// <summary>A hop up by <paramref name="height"/> and back (once).</summary>
        public static AnimationClip Hop(string path, float height = 0.3f, float seconds = 0.6f) =>
            Clip("Hop", false, c => c.SetCurve(path, typeof(Transform), "m_LocalPosition.y",
                new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(seconds * 0.5f, height), new Keyframe(seconds, 0f))));

        /// <summary>From one local position to another (once; with <paramref name="loop"/> back and forth).</summary>
        public static AnimationClip Move(string path, Vector3 from, Vector3 to, float seconds = 1f, bool loop = false)
        {
            return Clip("Move", loop, c =>
            {
                foreach (var (axis, a, b) in new[] { ("x", from.x, to.x), ("y", from.y, to.y), ("z", from.z, to.z) })
                {
                    var curve = loop
                        ? new AnimationCurve(new Keyframe(0f, a), new Keyframe(seconds, b), new Keyframe(seconds * 2f, a))
                        : AnimationCurve.EaseInOut(0f, a, seconds, b);
                    c.SetCurve(path, typeof(Transform), "m_LocalPosition." + axis, curve);
                }
            });
        }

        /// <summary>Uniform scale from one value to another (once).</summary>
        public static AnimationClip Scale(string path, float from, float to, float seconds = 1f)
        {
            return Clip("Scale", false, c =>
            {
                foreach (var axis in new[] { "x", "y", "z" })
                    c.SetCurve(path, typeof(Transform), "m_LocalScale." + axis, AnimationCurve.Linear(0f, from, seconds, to));
            });
        }

        /// <summary>Local Y from <paramref name="from"/> to <paramref name="to"/> over 1 s: scrubbed by a float 0 … 1 (<see cref="Scrub"/>).</summary>
        public static AnimationClip BlendHeight(string path, float from, float to) =>
            Clip("Height", false, c => c.SetCurve(path, typeof(Transform), "m_LocalPosition.y", AnimationCurve.Linear(0f, from, 1f, to)));

        /// <summary>Keeps <paramref name="path"/> where it is (an idle state that resets nothing).</summary>
        public static AnimationClip Hold(string path, float y = 0f) =>
            Clip("Hold", false, c => c.SetCurve(path, typeof(Transform), "m_LocalPosition.y", AnimationCurve.Constant(0f, 0.1f, y)));

        /// <summary>Any clip from curves (set with clip.SetCurve).</summary>
        public static AnimationClip Clip(string name, bool loop, Action<AnimationClip> curves)
        {
            var clip = new AnimationClip { name = name };
            curves(clip);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return clip;
        }

        #endregion

        private static void Directory() => System.IO.Directory.CreateDirectory(DemoKit.AnimationDir);

        /// <summary>Saves a clip next to its controller as &lt;controller&gt;_&lt;state&gt;.anim (a clip used twice is saved once).</summary>
        private static AnimationClip Save(string assetName, AnimationClip clip)
        {
            if (AssetDatabase.Contains(clip)) return clip;
            var clipPath = $"{DemoKit.AnimationDir}/{assetName}.anim";
            AssetDatabase.DeleteAsset(clipPath);
            AssetDatabase.CreateAsset(clip, clipPath);
            return clip;
        }

        private static void AddTransition(AnimatorStateMachine sm, Dictionary<string, AnimatorState> byName, Transition t)
        {
            if (!byName.TryGetValue(t.To, out var to)) throw new ArgumentException($"[Demo] no state '{t.To}'");
            AnimatorStateTransition transition;
            if (t.From == null) transition = sm.AddAnyStateTransition(to);
            else if (byName.TryGetValue(t.From, out var from)) transition = from.AddTransition(to);
            else throw new ArgumentException($"[Demo] no state '{t.From}'");

            transition.duration = 0f;
            if (t.AtEnd)
            {
                transition.hasExitTime = true;
                transition.exitTime = 1f;
                return;
            }

            transition.hasExitTime = false;
            transition.AddCondition(t.Mode, t.Threshold, t.Parameter);
        }
    }
}
