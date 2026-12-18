using System;
using System.IO;
using _App.AppAssets.Tools.ToolFactory;
using UnityEditor;
using UnityEngine;
using UnityEngine.Events;

namespace RaumSdkTest.Demo
{
    /// <summary>
    /// Asset paths and low-level helpers shared by the SDK Demo builder and the catalog. A copy of the Showroom's kit
    /// (the Showroom is frozen and will be retired): own paths, own bundle, own text shader.
    /// </summary>
    public static class DemoKit
    {
        // Ships with the SDK (customers generate it into their project); the RAUM app project keeps its test output
        // under _Dev (git-ignored there)
        public static string Root => AssetDatabase.IsValidFolder("Assets/_Dev/RAUM_SdkTest") ? "Assets/_Dev/RAUM_SdkTest" : "Assets/RAUM SDK Showroom";
        public static string DefinitionPath => Root + "/SdkDemo_Definition.asset";
        public static string BuildSettingsPath => Root + "/SdkDemo_BuildSettings.asset";
        public const string BundleName = "sdkdemo";
        public static string ScenePath => Root + "/Scenes/SdkDemo.unity";
        public static string GeneratedDir => Root + "/Generated/SdkDemo";
        public static string MaterialDir => GeneratedDir + "/Materials";
        /// <summary>Station prefabs: &lt;PrefabDir&gt;/&lt;area&gt;/&lt;group slug&gt;/&lt;id&gt;.prefab.</summary>
        public static string PrefabDir => GeneratedDir + "/Stations";
        public static string SignDir => GeneratedDir + "/Signs";
        public static string AnimationDir => GeneratedDir + "/Animation";
        public static string AudioDir => GeneratedDir + "/Audio";

        /// <summary>Folder of the ToolFactory spawner prefabs, wherever the SDK/app keeps them.</summary>
        public static string SpawnerPrefabDir
        {
            get
            {
                foreach (var guid in AssetDatabase.FindAssets("Spawner_SpawnPoint t:Prefab"))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (path.EndsWith("/Spawner_SpawnPoint.prefab")) return Path.GetDirectoryName(path).Replace('\\', '/');
                }

                return "Assets/_RAUM/SDK/_App/AppAssets/Tools/ToolFactory/Prefabs";
            }
        }

        public static GameObject SpawnerPrefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{SpawnerPrefabDir}/{name}.prefab");

        /// <summary>A placeholder prefab instance (null when the SDK prefab is missing — deploy the SDK first).</summary>
        public static GameObject Spawner(string prefabName, Transform parent, string name = null)
        {
            var prefab = SpawnerPrefab(prefabName);
            if (prefab == null)
            {
                Debug.LogWarning($"[Demo] {prefabName} not found — deploy the SDK first.");
                return null;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            if (name != null) instance.name = name;
            return instance;
        }

        /// <summary>
        /// A Spawner_TeleportDestination at <paramref name="pad"/> (world). With <paramref name="target"/> it is an
        /// in-scene teleporter (L-28 pattern): only its destination child moves there, the pad and its marker stay.
        /// </summary>
        public static TeleportDestinationSpawner Teleporter(Transform parent, string name, Vector3 pad, Vector3? target = null, float targetYaw = 0f)
        {
            var instance = Spawner("Spawner_TeleportDestination", parent, name);
            if (instance == null) return null;
            instance.transform.SetPositionAndRotation(pad, Quaternion.identity);
            var spawner = instance.GetComponent<TeleportDestinationSpawner>();
            if (spawner == null || target == null) return spawner;

            var destination = spawner.teleportDestination;
            if (destination == null || destination == spawner.transform)
            {
                destination = new GameObject("targetPosition").transform;
                destination.SetParent(spawner.transform, false);
                spawner.teleportDestination = destination;
                PrefabUtility.RecordPrefabInstancePropertyModifications(spawner);
            }

            destination.SetPositionAndRotation(target.Value, Quaternion.Euler(0f, targetYaw, 0f));
            PrefabUtility.RecordPrefabInstancePropertyModifications(destination);
            return spawner;
        }

        public static void EnsureFolders()
        {
            Directory.CreateDirectory(Root + "/Scenes");
            Directory.CreateDirectory(MaterialDir);
            Directory.CreateDirectory(PrefabDir);
            AssetDatabase.Refresh();
        }

        /// <summary>A material per name (reused across runs; the colour is updated).</summary>
        public static Material Material(string name, Color color, bool emissive = false)
        {
            var path = $"{MaterialDir}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.color = color;
            if (emissive)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 1.5f);
            }

            // GPU instancing lets the many equal lamps and buttons share a draw call where static batching cannot
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Material name from a role and a colour, so equal colours share one material (§4.6: shared by colour).</summary>
        public static string ColorName(string role, Color color)
        {
            var kind = role.Contains("Light") || role.Contains("Lamp") ? "Light" : role.Contains("Button") ? "Button" : "Paint";
            return kind + "_" + ColorUtility.ToHtmlStringRGB(color);
        }

        /// <summary>
        /// Static batching (Quest budget §4.6): for everything that never moves — plinths, signs, posts, floor tints,
        /// walls. Never on parts that hinges, slides, movers, grabs or Animators move.
        /// </summary>
        public static void MarkStatic(GameObject go, bool children = true)
        {
            var flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI;
            if (!children)
            {
                GameObjectUtility.SetStaticEditorFlags(go, flags);
                return;
            }

            foreach (var t in go.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags);
        }

        /// <summary>A plain cube without collider (headers, boards, floor tints), shared material by colour.</summary>
        public static GameObject Cube(string name, Transform parent, Vector3 localPosition, Vector3 scale, Color color, bool collider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!collider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = Material(ColorName(name, color), color);
            return go;
        }

        public static TextMesh Text(Transform parent, string name, Vector3 localPosition, float characterSize, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var text = new GameObject(name).AddComponent<TextMesh>();
            text.transform.SetParent(parent, false);
            text.transform.localPosition = localPosition;
            text.fontSize = 64;
            text.characterSize = characterSize;
            text.anchor = anchor;
            text.alignment = anchor == TextAnchor.UpperLeft || anchor == TextAnchor.MiddleLeft || anchor == TextAnchor.LowerLeft ? TextAlignment.Left : TextAlignment.Center;
            text.color = Color.white;
            text.richText = true;
            if (text.font == null) text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var material = TextMaterial(text.font);
            if (material != null) text.GetComponent<MeshRenderer>().sharedMaterial = material;
            return text;
        }

        private const string TextShaderName = "RAUM/SdkDemo Text";

        // The font material's shader (GUI/Text Shader) draws text without a depth test: in 3D every text shows through
        // signs and walls in front of it. This one is the same, with ZTest LEqual; single-pass / multiview stereo for VR.
        private const string TextShaderSource = @"// Generated by the RAUM SDK Demo builder: 3D text (TextMesh) WITH a depth test
Shader ""RAUM/SdkDemo Text""
{
    Properties
    {
        _MainTex (""Font Texture"", 2D) = ""white"" {}
        _Color (""Text Color"", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { ""Queue""=""Transparent"" ""IgnoreProjector""=""True"" ""RenderType""=""Transparent"" ""PreviewType""=""Plane"" }
        Lighting Off Cull Off ZWrite Off ZTest LEqual
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include ""UnityCG.cginc""

            struct appdata_t { float4 vertex : POSITION; fixed4 color : COLOR; float2 texcoord : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 texcoord : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;

            v2f vert (appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _Color;
                o.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 col = i.color;
                col.a *= tex2D(_MainTex, i.texcoord).a;
                return col;
            }
            ENDCG
        }
    }
}
";

        /// <summary>
        /// The text material of the Demo (one per font): its own shader with a depth test, written next to the
        /// generated materials on the first use. Null when the shader could not be created (texts keep the font material).
        /// </summary>
        public static Material TextMaterial(Font font)
        {
            if (font == null || font.material == null) return null;
            var path = $"{MaterialDir}/Text_{font.name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = _textShader();
                if (shader == null) return null;
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.mainTexture = font.material.mainTexture;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Shader _textShader()
        {
            var path = GeneratedDir + "/Shaders/SdkDemoText.shader";
            if (!File.Exists(path) || File.ReadAllText(path) != TextShaderSource)
            {
                Directory.CreateDirectory(GeneratedDir + "/Shaders");
                File.WriteAllText(path, TextShaderSource);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }

            var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
            if (shader == null) Debug.LogWarning("[Demo] " + TextShaderName + " could not be created — texts show through objects in front of them.");
            return shader;
        }

        /// <summary>
        /// AddComponent + every UnityEvent field that is still null gets an instance (a component added by script has
        /// no serializer pass; a persistent listener needs the event object).
        /// </summary>
        public static T Add<T>(GameObject go) where T : Component
        {
            var component = go.AddComponent<T>();
            InitEvents(component);
            return component;
        }

        public static void InitEvents(object target)
        {
            foreach (var field in target.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public))
            {
                if (typeof(UnityEventBase).IsAssignableFrom(field.FieldType) && field.GetValue(target) == null)
                    field.SetValue(target, Activator.CreateInstance(field.FieldType));
            }
        }

        /// <summary>A Tag Component with the given tags (Allowed Tags of snap zones, Trigger Tags of buttons).</summary>
        public static void SetTags(GameObject go, params string[] tags)
        {
            var tagComponent = new SerializedObject(go.AddComponent<_BLX.Lib.Util.TagComponent>());
            var list = tagComponent.FindProperty("tags");
            list.arraySize = tags.Length;
            for (var i = 0; i < tags.Length; i++) list.GetArrayElementAtIndex(i).stringValue = tags[i];
            tagComponent.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// A Spawner_SnapDropZone instance (null when the SDK prefab is missing) with a syncId of its own: an instance
        /// inherits the prefab asset's id, and two places with one id mirror each other at runtime.
        /// </summary>
        public static SnapDropZoneSpawner SnapZone(Transform parent, string name, Vector3 localPosition)
        {
            var instance = Spawner("Spawner_SnapDropZone", parent, name);
            if (instance == null) return null;
            instance.transform.localPosition = localPosition;
            var zone = instance.GetComponent<SnapDropZoneSpawner>();
            InitEvents(zone);
            NewSyncId(zone);
            return zone;
        }

        /// <summary>Gives a component with a serialized "syncId" (SDK synced components, places) a new one.</summary>
        public static void NewSyncId(Component component)
        {
            for (var type = component.GetType(); type != null; type = type.BaseType)
            {
                var field = type.GetField("syncId", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                if (field == null || field.FieldType != typeof(string)) continue;
                field.SetValue(component, Guid.NewGuid().ToString("N"));
                if (PrefabUtility.IsPartOfPrefabInstance(component)) PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                EditorUtility.SetDirty(component);
                return;
            }
        }

        /// <summary>True when the component carries a syncId (counts as a synced component in the budget).</summary>
        public static bool HasSyncId(Component component)
        {
            for (var type = component.GetType(); type != null && type != typeof(MonoBehaviour); type = type.BaseType)
                if (type.GetField("syncId", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly) != null)
                    return true;
            return false;
        }

        /// <summary>Wraps text into lines of at most <paramref name="width"/> characters.</summary>
        public static string Wrap(string text, int width)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var result = new System.Text.StringBuilder();
            foreach (var paragraph in text.Split('\n'))
            {
                var line = 0;
                foreach (var word in paragraph.Split(' '))
                {
                    if (line > 0 && line + 1 + word.Length > width)
                    {
                        result.Append('\n');
                        line = 0;
                    }
                    else if (line > 0)
                    {
                        result.Append(' ');
                        line++;
                    }

                    result.Append(word);
                    line += word.Length;
                }

                result.Append('\n');
            }

            return result.ToString().TrimEnd('\n');
        }

        /// <summary>A file / folder name from a title ("Logic &amp; Values" → "Logic-and-Values").</summary>
        public static string Slug(string title)
        {
            var s = System.Text.RegularExpressions.Regex.Replace(title.Replace("&", "and"), @"[^A-Za-z0-9]+", "-");
            return s.Trim('-');
        }

        public static Type FindType(string typeName)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var type = assembly.GetType(typeName);
                if (type != null) return type;
            }

            return null;
        }
    }
}
