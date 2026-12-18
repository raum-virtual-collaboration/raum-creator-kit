using UnityEngine;
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace Raum.Sdk
{
    /// <summary>
    /// Anything that carries an edit-time syncId: SyncedBehaviour, and SDK components that must derive from another
    /// base class (e.g. SnapDropZoneSpawner).
    /// </summary>
    internal interface ISyncIdentity
    {
        string SyncId { get; }

#if UNITY_EDITOR
        /// <summary>Editor only: replaces the syncId (duplicate guard). The caller records Undo.</summary>
        void AssignNewSyncId();
#endif
    }

    /// <summary>
    /// Base for RAUM components that are synchronized between everyone in a session. Carries a stable network
    /// identity (syncId) generated in the editor — no PhotonView or view id is needed in location content.
    /// </summary>
    public abstract class SyncedBehaviour : MonoBehaviour, ISyncIdentity
    {
        [SerializeField, HideInInspector] private string syncId;

        /// <summary>Stable network identity (generated in the editor, unique per scene/prefab).</summary>
        public string SyncId => syncId;

        protected virtual void Reset()
        {
            syncId = SyncIds.New();
        }

        protected virtual void OnValidate()
        {
            if (string.IsNullOrEmpty(syncId)) syncId = SyncIds.New();
        }

        [ContextMenu("Regenerate Sync Id")]
        private void RegenerateSyncId()
        {
#if UNITY_EDITOR
            Undo.RecordObject(this, "Regenerate Sync Id");
#endif
            syncId = SyncIds.New();
        }

#if UNITY_EDITOR
        void ISyncIdentity.AssignNewSyncId() => syncId = SyncIds.New();
#endif
    }

    internal static class SyncIds
    {
        public static string New() => System.Guid.NewGuid().ToString("N");

#if UNITY_EDITOR
        /// <summary>
        /// Copies (Ctrl+D, prefab instances) share a syncId and would mirror each other at runtime.
        /// Every scene/prefab save keeps the first occurrence and regenerates the others.
        /// </summary>
        [InitializeOnLoadMethod]
        private static void Hook()
        {
            EditorSceneManager.sceneSaving += (scene, path) =>
            {
                var components = new List<ISyncIdentity>();
                foreach (var root in scene.GetRootGameObjects())
                    components.AddRange(root.GetComponentsInChildren<ISyncIdentity>(true));
                MakeUnique(components, true);
            };

            PrefabStage.prefabSaving += root => MakeUnique(root.GetComponentsInChildren<ISyncIdentity>(true), false);
        }

        /// <param name="ownIdForPrefabInstances">
        /// Scenes: a prefab instance that still inherits the prefab asset's syncId gets its own — otherwise two scenes
        /// loaded together (location + add-on) that use the same prefab would mirror each other.
        /// </param>
        private static void MakeUnique(IEnumerable<ISyncIdentity> components, bool ownIdForPrefabInstances)
        {
            var seen = new HashSet<string>();
            foreach (var component in components)
            {
                var inherited = ownIdForPrefabInstances && InheritsPrefabSyncId(component);
                if (!inherited && !string.IsNullOrEmpty(component.SyncId) && seen.Add(component.SyncId)) continue;

                var unityObject = (Component)component;
                // Scene save: the hook runs before the file is written, so the new id is saved anyway. An undo record or
                // SetDirty here marks the scene dirty again right after the save (scripts saved twice and still saw it
                // dirty). Prefab save keeps both.
                if (!ownIdForPrefabInstances) Undo.RecordObject(unityObject, "Unique Sync Id");
                component.AssignNewSyncId();
                PrefabUtility.RecordPrefabInstancePropertyModifications(unityObject);
                if (!ownIdForPrefabInstances) EditorUtility.SetDirty(unityObject);
                seen.Add(component.SyncId);
            }
        }

        private static bool InheritsPrefabSyncId(ISyncIdentity component)
        {
            var unityObject = (Component)component;
            if (!PrefabUtility.IsPartOfPrefabInstance(unityObject)) return false;

            var source = PrefabUtility.GetCorrespondingObjectFromSource(unityObject) as ISyncIdentity;
            return source != null && source.SyncId == component.SyncId;
        }
#endif
    }
}
