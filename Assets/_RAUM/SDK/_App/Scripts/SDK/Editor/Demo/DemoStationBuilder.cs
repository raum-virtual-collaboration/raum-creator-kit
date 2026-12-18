using System;
using _App.AppAssets.Tools.ToolFactory;
using Raum.Sdk;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;

namespace RaumSdkTest.Demo
{
    /// <summary>
    /// What a station's Build function gets: its root and plinth, and helpers that create the parts the way a customer
    /// would (the same components, readable names). Local space of the root: the visitor stands at -Z and looks along
    /// +Z; X runs along the aisle; the plinth top is at <see cref="TopHeight"/>. A copy of the Showroom's ExhibitBuilder.
    /// </summary>
    public sealed class DemoStationBuilder
    {
        public const float TopHeight = 0.95f;

        public readonly DemoSpec Spec;
        public readonly Transform Root;
        /// <summary>Plinth width (X) and depth (Z) in m; for Floor stations the spec's floor size.</summary>
        public readonly float Width, Depth;

        /// <summary>
        /// The station's static dressing (child "Dressing" of the root, same local space): plinth body, signs, posts,
        /// static props. The area hides it on devices whose head is in another area (§4.6). Never put SDK components,
        /// buttons, lamps that events switch, texts that events write, or colliders things rest on in here — see
        /// <see cref="Decor"/>.
        /// </summary>
        public Transform Dressing { get; internal set; }

        /// <summary>
        /// Floor stations: a control post at the front left (its top at <see cref="TopHeight"/>) carrying the Reset button;
        /// put the station's own buttons there too (<see cref="OnPost"/>). Null for plinth stations.
        /// </summary>
        public Transform Post { get; internal set; }

        /// <summary>A point on the control post's top (Floor stations), x along the post.</summary>
        public Vector3 OnPost(float x) => Root.InverseTransformPoint(Post.TransformPoint(new Vector3(x, 0f, 0f)));

        public DemoStationBuilder(DemoSpec spec, Transform root, float width, float depth)
        {
            Spec = spec;
            Root = root;
            Width = width;
            Depth = depth;
        }

        /// <summary>A point on the plinth top: x across (−Width/2 … Width/2), z from the front edge (0) to the back (Depth).</summary>
        public Vector3 OnTop(float x, float z, float up = 0f) => new Vector3(x, TopHeight + up, z);

        /// <summary>An empty child (a group or an anchor).</summary>
        public Transform Group(string name, Vector3 localPosition, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent ?? Root, false);
            go.transform.localPosition = localPosition;
            return go.transform;
        }

        #region Shapes, lights, texts

        /// <summary>A primitive prop without collider (or with a trigger collider).</summary>
        public GameObject Shape(string name, PrimitiveType type, Vector3 localPosition, Vector3 scale, Color color, Transform parent = null, bool trigger = false, bool emissive = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent ?? Root, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = scale;
            var collider = go.GetComponent<Collider>();
            if (trigger) collider.isTrigger = true;
            else UnityEngine.Object.DestroyImmediate(collider);
            go.GetComponent<Renderer>().sharedMaterial = DemoKit.Material(DemoKit.ColorName(name, color), color, emissive);
            return go;
        }

        /// <summary>
        /// A static prop in the dressing (static batching; hidden while the visitor is in another area). With
        /// <paramref name="solid"/> its collider stays outside the dressing (a "… collider" object next to it), so what
        /// lies on it never falls through on a device that hides the dressing.
        /// </summary>
        public GameObject Decor(string name, PrimitiveType type, Vector3 localPosition, Vector3 scale, Color color, bool solid = false)
        {
            var go = Shape(name, type, localPosition, scale, color, Dressing ?? Root);
            DemoKit.MarkStatic(go);
            if (solid) SolidCollider(name, type, localPosition, scale);
            return go;
        }

        /// <summary>A collider without renderer on the root (the solid part of a dressing prop).</summary>
        public GameObject SolidCollider(string name, PrimitiveType type, Vector3 localPosition, Vector3 scale)
        {
            var go = new GameObject(name + " collider");
            go.transform.SetParent(Root, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = scale;
            switch (type)
            {
                case PrimitiveType.Sphere: go.AddComponent<SphereCollider>(); break;
                case PrimitiveType.Capsule: go.AddComponent<CapsuleCollider>(); break;
                case PrimitiveType.Cylinder: go.AddComponent<CapsuleCollider>(); break;
                default: go.AddComponent<BoxCollider>(); break;
            }

            DemoKit.MarkStatic(go, false);
            return go;
        }

        /// <summary>
        /// A light (emissive sphere), off by default — the usual "it worked" indicator. With <paramref name="socket"/>
        /// a dark bulb stays at its place while it is off, so people see that there is a light (and its caption has
        /// something to belong to). No realtime light: the Quest budget has none (§4.6).
        /// </summary>
        public GameObject Light(string name, Vector3 localPosition, Color color, bool on = false, float size = 0.07f, Transform parent = null, bool socket = true)
        {
            if (socket) Shape(name + " socket", PrimitiveType.Sphere, localPosition, Vector3.one * size * 0.94f, new Color(0.2f, 0.21f, 0.24f), parent);
            var go = Shape(name, PrimitiveType.Sphere, localPosition, Vector3.one * size, color, parent, emissive: true);
            go.SetActive(on);
            return go;
        }

        /// <summary>A lamp = <see cref="Light"/> with its socket (name it "… light" or "… lamp"; the builder captions it).</summary>
        public GameObject Lamp(string name, Vector3 localPosition, Color color, bool on = false, float size = 0.07f, Transform parent = null) =>
            Light(name, localPosition, color, on, size, parent, socket: true);

        /// <summary>A text facing the visitor (TextMesh: the SDK project has no TMP essentials guaranteed).</summary>
        public TextMesh Text(string name, Vector3 localPosition, string initial, float size = 0.006f, Transform parent = null, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var text = DemoKit.Text(parent ?? Root, name, localPosition, size, anchor);
            text.text = initial;
            return text;
        }

        /// <summary>
        /// A caption for a control, upright on the front face of the plinth (or the control post) right below it.
        /// Buttons standing elsewhere (on a wall, a machine) get it just under themselves; everything that is not a button
        /// (a light) gets it just above itself — on the front face it would land on the caption of the button below it.
        /// </summary>
        public TextMesh Caption(Transform control, string text)
        {
            var local = Root.InverseTransformPoint(control.position);
            var isButton = control.GetComponent<InteractiveButton>() != null;
            Vector3 position;
            if (isButton && Post != null && Mathf.Abs(local.z - Post.localPosition.z) < 0.2f && Mathf.Abs(local.y - TopHeight) < 0.1f)
                position = new Vector3(local.x, TopHeight - 0.03f, Post.localPosition.z - 0.156f);
            else if (isButton && Post == null && Mathf.Abs(local.y - TopHeight) < 0.1f)
                position = new Vector3(local.x, TopHeight - 0.03f, -0.006f);
            else if (!isButton)
                position = local + new Vector3(0f, 0.075f, -0.02f); // above the light
            else
                position = local + new Vector3(0f, -0.05f, -0.03f);

            var caption = DemoKit.Text(Root, control.name + " caption", position, 0.0042f, TextAnchor.UpperCenter);
            caption.text = text;
            return caption;
        }

        #endregion

        #region Controls

        /// <summary>A push button on the plinth top: a box with an Interactive Button, pressable from above and the front.</summary>
        public InteractiveButton Button(string name, Vector3 localPosition, InteractiveButtonMode mode, Color color, string caption = null, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent ?? Root, false);
            go.transform.localPosition = localPosition + new Vector3(0f, 0.02f, 0f);
            // Local +Z (the button's Front) points toward the visitor; the top face is Up
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            go.transform.localScale = new Vector3(0.08f, 0.04f, 0.08f);
            go.GetComponent<BoxCollider>().isTrigger = true;
            go.GetComponent<Renderer>().sharedMaterial = DemoKit.Material(DemoKit.ColorName("Button", color), color * 0.85f);

            var button = DemoKit.Add<InteractiveButton>(go);
            button.mode = mode;
            if (caption != null) Caption(go.transform, caption);
            return button;
        }

        /// <summary>
        /// A grabbable object: a Grabbable Spawner (named <paramref name="name"/>) with the model as its child, lying on
        /// the plinth. The model gets a trigger collider and, with <paramref name="tag"/>, a Tag Component for Allowed Tags.
        /// </summary>
        public GrabbableSpawner Grabbable(string name, PrimitiveType shape, Vector3 localPosition, Vector3 scale, Color color, string tag = null, Transform parent = null)
        {
            var spawnerGo = new GameObject(name);
            spawnerGo.transform.SetParent(parent ?? Root, false);
            spawnerGo.transform.localPosition = localPosition;
            var spawner = DemoKit.Add<GrabbableSpawner>(spawnerGo);

            var model = GameObject.CreatePrimitive(shape);
            model.name = name + " model";
            model.transform.SetParent(spawnerGo.transform, false);
            // Bottom on the spawner (a primitive cylinder is 2 units high, the others 1)
            model.transform.localPosition = new Vector3(0f, shape == PrimitiveType.Cylinder ? scale.y : scale.y * 0.5f, 0f);
            model.transform.localScale = scale;
            UnityEngine.Object.DestroyImmediate(model.GetComponent<Collider>());
            model.AddComponent<BoxCollider>().isTrigger = true;
            model.GetComponent<Renderer>().sharedMaterial = DemoKit.Material(DemoKit.ColorName("Part", color), color);
            if (!string.IsNullOrEmpty(tag)) DemoKit.SetTags(model, tag);
            return spawner;
        }

        /// <summary>
        /// A place for objects: Spawner_SnapDropZone (null when the SDK prefab is missing; own syncId) with a visible mark —
        /// the zone itself shows nothing in RAUM until a part is near. <paramref name="label"/> is written behind the mark
        /// (null = none). The mark stays where it was built: re-parenting the zone later keeps it in place.
        /// </summary>
        public SnapDropZoneSpawner Place(string name, Vector3 localPosition, Vector3 size, string label, string[] allowedTags = null, Color? markColor = null)
        {
            var zone = DemoKit.SnapZone(Root, name, localPosition);
            if (zone == null) return null;
            zone.size = size;
            if (allowedTags != null && allowedTags.Length > 0) zone.allowedTags = allowedTags;
            PrefabUtility.RecordPrefabInstancePropertyModifications(zone);
            PlaceMark(zone.transform, size, label, markColor);
            return zone;
        }

        /// <summary>
        /// The visible mark of a place, next to it below the same parent (it moves with a tray): a coloured frame with a
        /// dark inlay where the place lies on a surface, the outline of its box where it hangs in the air.
        /// </summary>
        public Transform PlaceMark(Transform zone, Vector3 size, string label, Color? color = null)
        {
            var parent = zone.parent;
            var mark = new GameObject(zone.name + " mark").transform;
            mark.SetParent(parent, false);
            mark.localPosition = zone.localPosition;
            mark.localRotation = zone.localRotation;
            var c = color ?? new Color(0.3f, 0.9f, 0.75f);
            const float bar = 0.008f;
            var inAir = parent == Root && zone.localPosition.y - TopHeight > 0.1f;
            if (inAir)
            {
                // The twelve edges of the box
                var h = size * 0.5f;
                foreach (var y in new[] { -h.y, h.y })
                foreach (var z in new[] { -h.z, h.z })
                    Shape("Edge light", PrimitiveType.Cube, new Vector3(0f, y, z), new Vector3(size.x, bar, bar), c, mark, emissive: true);
                foreach (var x in new[] { -h.x, h.x })
                foreach (var z in new[] { -h.z, h.z })
                    Shape("Edge light", PrimitiveType.Cube, new Vector3(x, 0f, z), new Vector3(bar, size.y, bar), c, mark, emissive: true);
                foreach (var x in new[] { -h.x, h.x })
                foreach (var y in new[] { -h.y, h.y })
                    Shape("Edge light", PrimitiveType.Cube, new Vector3(x, y, 0f), new Vector3(bar, bar, size.z), c, mark, emissive: true);
            }
            else
            {
                // Lying on the surface below the zone (a zone on the plinth top sits a little above it)
                var y = parent == Root && zone.localPosition.y >= TopHeight ? TopHeight - zone.localPosition.y + 0.003f : 0f;
                var w = size.x;
                var d = size.z;
                Shape("Inlay", PrimitiveType.Cube, new Vector3(0f, y, 0f), new Vector3(w, 0.002f, d), new Color(0.12f, 0.14f, 0.16f), mark);
                Shape("Frame light", PrimitiveType.Cube, new Vector3(0f, y + 0.002f, -d * 0.5f), new Vector3(w + bar, 0.004f, bar), c, mark, emissive: true);
                Shape("Frame light", PrimitiveType.Cube, new Vector3(0f, y + 0.002f, d * 0.5f), new Vector3(w + bar, 0.004f, bar), c, mark, emissive: true);
                Shape("Frame light", PrimitiveType.Cube, new Vector3(-w * 0.5f, y + 0.002f, 0f), new Vector3(bar, 0.004f, d), c, mark, emissive: true);
                Shape("Frame light", PrimitiveType.Cube, new Vector3(w * 0.5f, y + 0.002f, 0f), new Vector3(bar, 0.004f, d), c, mark, emissive: true);
            }

            if (!string.IsNullOrEmpty(label))
            {
                var labelY = inAir ? size.y * 0.5f + 0.03f : (parent == Root && zone.localPosition.y >= TopHeight ? TopHeight - zone.localPosition.y : 0f) + 0.03f;
                var text = Text("Label", new Vector3(0f, labelY, size.z * 0.5f + 0.01f), label, 0.0035f, mark, TextAnchor.LowerCenter);
                text.color = c;
            }

            return mark;
        }

        /// <summary>Records changes made to a placed prefab instance (a snap zone) after Place.</summary>
        public void Changed(Component prefabInstanceComponent) => PrefabUtility.RecordPrefabInstancePropertyModifications(prefabInstanceComponent);

        public PlayerBadge Badge(string name, string badgeName, int maxHolders = 0, string group = "", Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent ?? Root, false);
            var badge = DemoKit.Add<PlayerBadge>(go);
            badge.badgeName = badgeName;
            badge.group = group;
            badge.maxHolders = maxHolders;
            return badge;
        }

        /// <summary>A Synced Value with a Value Display on a text: a shared counter.</summary>
        public SyncedValue Counter(string name, Vector3 textPosition, string prefix, float max = 999f, bool saveWithSession = false, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent ?? Root, false);
            var value = DemoKit.Add<SyncedValue>(go);
            value.integer = true;
            value.min = 0f;
            value.max = max;
            value.step = 1f;
            value.startValue = 0f;
            value.saveWithSession = saveWithSession;

            var display = DemoKit.Add<ValueDisplay>(go);
            display.value = value;
            display.prefix = prefix;
            var text = Text(name + " text", textPosition, prefix + "0", 0.006f, parent);
            Wire.Text(display.OnTextChanged, text);
            return value;
        }

        /// <summary>
        /// A readout (driver, PR-3): a Value Display with an empty Value on a new child <paramref name="name"/>, its text
        /// "<paramref name="name"/> text" beside it. Feed it from the subject's events: Wire.Call&lt;int&gt;(evt, display.SetNumber)
        /// (or float). Bind <c>display.value</c> to a Synced Value instead where the partner is a Synced Value.
        /// </summary>
        public ValueDisplay Readout(string name, Vector3 localPosition, string prefix, string format = "0", Transform parent = null, float size = 0.006f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent ?? Root, false);
            go.transform.localPosition = localPosition;
            var display = DemoKit.Add<ValueDisplay>(go);
            display.prefix = prefix;
            display.format = format;
            var text = Text(name + " text", Vector3.zero, display.Format(0f), size, go.transform);
            Wire.Text(display.OnTextChanged, text);
            return display;
        }

        /// <summary>A Timer Display (driver) on a new child with its text "<paramref name="name"/> text"; bound to <paramref name="timer"/> or fed by SetSeconds.</summary>
        public TimerDisplay TimerReadout(string name, Vector3 localPosition, SyncedTimer timer = null, string prefix = "", Transform parent = null, float size = 0.006f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent ?? Root, false);
            go.transform.localPosition = localPosition;
            var display = DemoKit.Add<TimerDisplay>(go);
            display.timer = timer;
            display.prefix = prefix;
            var text = Text(name + " text", Vector3.zero, display.Format(0f), size, go.transform);
            Wire.Text(display.OnTextChanged, text);
            return display;
        }

        /// <summary>
        /// A ring that fills (plain Unity UI, PR-2): a world-space Canvas with a dark ring and an Image (Filled, Radial 360)
        /// on top; drive <c>fillAmount</c> from a Dynamic float (README: verified on Quest). Faces the visitor.
        /// </summary>
        public UnityEngine.UI.Image FillRing(string name, Vector3 localPosition, float radius, Color? color = null, Transform parent = null)
        {
            var canvasObject = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(parent ?? Root, false);
            canvasObject.transform.localPosition = localPosition;
            canvasObject.transform.localRotation = Quaternion.identity;
            canvasObject.transform.localScale = Vector3.one * 0.002f;
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var pixels = radius * 2f / 0.002f;
            ((RectTransform)canvasObject.transform).sizeDelta = new Vector2(pixels, pixels);

            var sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            UnityEngine.UI.Image Layer(string layerName, Color layerColor)
            {
                var go = new GameObject(layerName, typeof(RectTransform), typeof(UnityEngine.UI.Image));
                go.transform.SetParent(canvasObject.transform, false);
                var rect = (RectTransform)go.transform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                var image = go.GetComponent<UnityEngine.UI.Image>();
                image.sprite = sprite;
                image.color = layerColor;
                return image;
            }

            Layer("Back", new Color(0.15f, 0.15f, 0.18f));
            var fill = Layer("Fill", color ?? new Color(0.35f, 1f, 0.45f));
            fill.type = UnityEngine.UI.Image.Type.Filled;
            fill.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            fill.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
            fill.fillClockwise = true;
            fill.fillAmount = 0f;
            return fill;
        }

        /// <summary>
        /// A plain Unity Audio Source (PR-2) with a generated tone (<see cref="DemoAudio.Tone"/>): 3D, not on awake,
        /// heard within 6 m (PR-8: nothing outside the footprint). Play it from an event: Wire.Call(evt, source.Play).
        /// </summary>
        public AudioSource AudioTone(string name, Vector3 localPosition, int frequency = 660, float seconds = 0.6f, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent ?? Root, false);
            go.transform.localPosition = localPosition;
            var source = go.AddComponent<AudioSource>();
            source.clip = DemoAudio.Tone(frequency, seconds);
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1f;
            source.maxDistance = 6f;
            return source;
        }

        /// <summary>A trigger box on the floor with a coloured floor marker (Presence Zone, Voice Zone, Ride Area …).</summary>
        public GameObject Area(string name, Vector3 localPosition, Vector3 size, Color color, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent ?? Root, false);
            go.transform.localPosition = localPosition;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            box.center = new Vector3(0f, size.y * 0.5f, 0f);
            Shape(name + " floor", PrimitiveType.Cube, localPosition + new Vector3(0f, 0.006f, 0f), new Vector3(size.x, 0.01f, size.z), color * 0.7f, parent);
            return go;
        }

        /// <summary>
        /// A Value Formula on a new child (named <paramref name="name"/>): the expression, then one row per name bound to
        /// a member of a source component. Set mode, rounding and format on the result; text via Wire.Text(OnTextChanged).
        /// </summary>
        public ValueFormula Formula(string name, Vector3 localPosition, string expression, params (string variable, Component source, FormulaSourceMember member)[] rows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(Root, false);
            go.transform.localPosition = localPosition;
            var formula = DemoKit.Add<ValueFormula>(go);
            formula.expression = expression;
            formula.SyncRows();
            foreach (var (variable, source, member) in rows)
            {
                FormulaVariable row = null;
                foreach (var candidate in formula.variables)
                    if (candidate != null && candidate.name == variable) row = candidate;
                if (row == null) throw new ArgumentException("the formula '" + expression + "' has no name '" + variable + "'");
                row.source = source;
                row.member = member;
            }

            return formula;
        }

        /// <summary>A placeholder prefab instance below the root at a local position / rotation (null when the SDK prefab is missing).</summary>
        public GameObject Spawner(string prefabName, string name, Vector3 localPosition, Quaternion? localRotation = null, Transform parent = null)
        {
            var instance = DemoKit.Spawner(prefabName, parent ?? Root, name);
            if (instance == null) return null;
            instance.transform.localPosition = localPosition;
            instance.transform.localRotation = localRotation ?? Quaternion.identity;
            return instance;
        }

        public T Add<T>(GameObject go) where T : Component => DemoKit.Add<T>(go);

        #endregion
    }

    /// <summary>Persistent listeners, as a customer would wire them in the Inspector.</summary>
    public static class Wire
    {
        public static void SetActive(UnityEvent evt, GameObject target, bool active) =>
            UnityEventTools.AddBoolPersistentListener(evt, target.SetActive, active);

        /// <summary>Dynamic bool → SetActive (On Changed, On Held Changed …).</summary>
        public static void SetActive(UnityEvent<bool> evt, GameObject target) =>
            UnityEventTools.AddPersistentListener(evt, target.SetActive);

        /// <summary>An event with an argument (On Failed (string), On Ready Changed (bool) …) → SetActive with a fixed value, the argument ignored.</summary>
        public static void SetActive<T>(UnityEvent<T> evt, GameObject target, bool active) =>
            UnityEventTools.AddBoolPersistentListener(evt, target.SetActive, active);

        public static void Call(UnityEvent evt, UnityAction action) => UnityEventTools.AddPersistentListener(evt, action);

        public static void Call(UnityEvent evt, UnityAction<string> action, string argument) =>
            UnityEventTools.AddStringPersistentListener(evt, action, argument);

        public static void Call(UnityEvent evt, UnityAction<int> action, int argument) =>
            UnityEventTools.AddIntPersistentListener(evt, action, argument);

        public static void Call(UnityEvent evt, UnityAction<float> action, float argument) =>
            UnityEventTools.AddFloatPersistentListener(evt, action, argument);

        public static void Call(UnityEvent evt, UnityAction<bool> action, bool argument) =>
            UnityEventTools.AddBoolPersistentListener(evt, action, argument);

        /// <summary>An object argument (RecordValue(SyncedSelector) …).</summary>
        public static void Call<T>(UnityEvent evt, UnityAction<T> action, T argument) where T : UnityEngine.Object =>
            UnityEventTools.AddObjectPersistentListener(evt, action, argument);

        public static void Call<T>(UnityEvent<T> evt, UnityAction<T> action) => UnityEventTools.AddPersistentListener(evt, action);

        /// <summary>An event with an argument → a method without one (On Wrong Step → Increment), the argument ignored.</summary>
        public static void Call<T>(UnityEvent<T> evt, UnityAction action) => UnityEventTools.AddVoidPersistentListener(evt, action);

        /// <summary>Dynamic string → TextMesh.text.</summary>
        public static void Text(UnityEvent<string> evt, TextMesh text) =>
            UnityEventTools.AddPersistentListener(evt, (UnityAction<string>)Delegate.CreateDelegate(typeof(UnityAction<string>), text, "set_text"));
    }
}
