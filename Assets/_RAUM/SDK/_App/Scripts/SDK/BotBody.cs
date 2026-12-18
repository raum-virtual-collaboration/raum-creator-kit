using UnityEngine;

namespace Raum.Sdk
{
    /// <summary>
    /// Makes your own model the body of a Bot (Bot: Body = Custom, Custom Body = this). The Bot plays the Animator
    /// states Appear, Idle, Thinking (while the voice is prepared), Talking and Disappear when they exist, sets an int
    /// parameter Mood when it exists, and moves the mouth by blendshapes and/or a material property. Everything is
    /// optional — a body without an Animator is simply shown and hidden.
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Output, SdkPersist.Follows, Group = "Bot", Order = 1,
        Description = "Makes your own model the body of a Bot (states, mood, mouth shapes).")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Bot/Bot Body")]
    public partial class BotBody : MonoBehaviour
    {
        // Number of mouth shapes the voice reports (Azure viseme ids 0–21)
        private const int VisemeCount = 22;

        [Tooltip("Optional. States used when they exist (layer 0): Appear, Idle, Thinking, Talking, Disappear. " +
                 "An int parameter named Mood receives the mood of the current text.")]
        public Animator animator;

        [Tooltip("Optional: the mesh with the mouth blendshapes.")]
        public SkinnedMeshRenderer mouthRenderer;

        [Tooltip("Mouth Renderer only: the blendshape index for each of the 22 mouth shapes of the voice (0 = silence, " +
                 "1–21 = sounds). -1 = no blendshape for this shape. The Auto-map button below the component fills it " +
                 "from the blendshape names (expression, Meta viseme and ARKit naming).")]
        public int[] visemeBlendShapes = NewVisemeTable();

        [Tooltip("Optional: a float property on the Mouth Renderer's material that opens the mouth (0 closed … 1 open), " +
                 "e.g. _SpeechMasks. Empty = not used.")]
        public string mouthMaterialProperty = "";

        [Tooltip("How far the mouth opens, 0.1–1 (1 = the blendshapes at full weight). Lower it when your blendshapes " +
                 "look too strong for speech, e.g. a jaw that opens too wide. Also scales the Mouth Material Property.")]
        [Range(0.1f, 1f)]
        public float mouthStrength = 1f;

        [Tooltip("Seconds to blend from one mouth shape to the next (0 = switch at once). 0.05–0.1 looks like speech; " +
                 "longer looks mumbled.")]
        [Range(0f, 0.3f)]
        public float mouthBlendSeconds = 0.07f;

        [Tooltip("Optional: the bone that turns towards the person the Bot talks to. Empty = the body does not turn its head.")]
        public Transform lookAtBone;

        private static int[] NewVisemeTable()
        {
            var table = new int[VisemeCount];
            for (var i = 0; i < table.Length; i++) table[i] = -1;
            return table;
        }

        private void OnValidate()
        {
            mouthStrength = Mathf.Clamp(mouthStrength, 0.1f, 1f);
            mouthBlendSeconds = Mathf.Clamp(mouthBlendSeconds, 0f, 0.3f);
            if (visemeBlendShapes != null && visemeBlendShapes.Length == VisemeCount) return;

            var table = NewVisemeTable();
            if (visemeBlendShapes != null)
                for (var i = 0; i < Mathf.Min(visemeBlendShapes.Length, VisemeCount); i++) table[i] = visemeBlendShapes[i];
            visemeBlendShapes = table;
        }
    }
}
