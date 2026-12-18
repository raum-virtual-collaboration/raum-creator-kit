using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace _BLX.Lib.Util
{
    /// <summary>
    /// Enables to tag collider with multiple tags.
    /// </summary>
    /// <example>
    /// Put this Script on a GameObject with the Collider you want to tag.
    /// If you don't want tog it's children recursive, uncheck the <see cref="tagChildren"/> checkbox, in the Inspector.
    /// Now add all your tags to the <see cref="tags"/> list, in the inspector.
    /// You can now use the public Methods to check specific Colliders for tags.
    /// </example>
    
    public class TagComponent : MonoBehaviour
    {
        // SerializedField to be able to add tags in the editor, is being converted to HashSet on Start().
        [SerializeField] private List<string> tags = new();
        // Is being filled from List tags on Start(). Is Hashset for more efficient comparisons.
        private HashSet<string> _tagsHashSet = new();
        /// <summary>
        /// When true, tags all children collider recursive until there is an other TagComponent in the children.
        /// </summary>
        [Tooltip("Determines whether children should also be tagged.")]
        [SerializeField] private bool tagChildren = true;
        
        private static Dictionary<Collider, HashSet<string>> _colliders = new();
        // Colliders this component tagged, removed from _colliders again in OnDestroy.
        private readonly HashSet<Collider> _taggedColliders = new();
        // Safety net for colliders destroyed without their TagComponent (e.g. a tagged child destroyed on its own):
        // destroyed keys are pruned whenever the dictionary grows past this size.
        private const int MinPruneThreshold = 256;
        private static int _pruneThreshold = MinPruneThreshold;
        private static readonly List<Collider> _pruneBuffer = new();

        public static bool TryGetTags(Collider col, out HashSet<string> outTags)
        {
            return _colliders.TryGetValue(col, out outTags);
        }

        /// <summary>
        /// Takes a tag and a collider and checks if the collider is tagged with this tag.
        /// </summary>
        /// <param name="tag"></param>
        /// <param name="collider"></param>
        /// <returns>Returns true if collider is tagged with tag.</returns>
        public static bool HasTag(string tag, Collider collider)
        {
            return TryGetTags(collider, out var tagsHashSet) && tagsHashSet.Contains(tag);
        }

        private void Start()
        {
            EnsureTags();
            AddCollider();
        }

        // The tag set is built from the serialized list once, by Start or by the first TagSubtree before it (a
        // container adopting a model from its Awake). Rebuilt in place: entries tagged by an AddTag before Start keep
        // pointing at this component's set, and AddTag puts the tag into the list as well.
        private bool _tagsReady;

        private void EnsureTags()
        {
            if (_tagsReady) return;
            _tagsReady = true;
            _tagsHashSet.Clear();
            _tagsHashSet.UnionWith(tags);
        }

        private void OnDestroy()
        {
            foreach (var col in _taggedColliders)
            {
                // Removal by reference also works for a destroyed collider (hash = instance id). Skip entries another
                // TagComponent has re-tagged since.
                if (_colliders.TryGetValue(col, out var set) && ReferenceEquals(set, _tagsHashSet))
                {
                    _colliders.Remove(col);
                }
            }
            _taggedColliders.Clear();

            // Colliders this component joined (TagSubtree) get its tags taken back
            var joined = new List<Collider>();
            foreach (var pair in _joins) if (pair.Value.ContainsKey(this)) joined.Add(pair.Key);
            foreach (var col in joined) Leave(col);
        }

        private static void PruneDestroyedColliders()
        {
            foreach (var pair in _colliders)
            {
                if (pair.Key == null) _pruneBuffer.Add(pair.Key);
            }
            foreach (var col in _pruneBuffer)
            {
                _colliders.Remove(col);
                _joins.Remove(col);
            }
            _pruneBuffer.Clear();
            _pruneThreshold = Mathf.Max(MinPruneThreshold, _colliders.Count * 2);
        }

        private void AddCollider()
        {
            var colliders = GetComponents<Collider>(); 
            foreach (var col in colliders)
            {
                TagCollider(col);
            }

            if (tagChildren)
            {
                TagCollidersInChildren(gameObject);
            }
        }

        /// <summary>
        /// Tags Recurve all colliders in its children, but stops tagging deeper children on a path if a TagComponent was found.
        /// </summary>
        /// <param name="parent"></param>
        private void TagCollidersInChildren(GameObject parent)
        {
            foreach (Transform child in parent.transform)
            {
                if (!child.GetComponent<TagComponent>())
                {
                    var childColliders = child.GetComponents<Collider>();
                    foreach (var childCollider in childColliders)
                    {
                        TagCollider(childCollider);
                    }
                    TagCollidersInChildren(child.gameObject);
                }
            }
        }

        private void TagCollider(Collider col)
        {
            if (_colliders.Count >= _pruneThreshold) PruneDestroyedColliders();
            _colliders[col] = _tagsHashSet;
            _taggedColliders.Add(col);
            ReapplyJoins(col);
        }

        // Tags other components joined into a collider's set (TagSubtree), per collider and joining component: the tags
        // that component added (its own tags that the set did not have). Re-applied whenever a component (re)tags the
        // collider, so a child TagComponent starting AFTER a parent's TagSubtree keeps the parent's tags.
        private static readonly Dictionary<Collider, Dictionary<TagComponent, List<string>>> _joins = new();

        private void ReapplyJoins(Collider col)
        {
            if (!_joins.TryGetValue(col, out var joins)) return;
            foreach (var pair in joins)
            {
                if (pair.Key == this || pair.Key == null) continue;
                pair.Value.Clear();
                foreach (var tag in pair.Key._tagsHashSet)
                    if (_tagsHashSet.Add(tag)) pair.Value.Add(tag);
            }
        }

        /// <summary>
        /// Tags every collider below <paramref name="root"/> with this component's tags — also the colliders inside
        /// subtrees that carry their own TagComponent (Start stops at those): their own tags stay, this component's
        /// tags join their set, and they survive that component's own (re)tagging later (its Start, AddTag, RemoveTag).
        /// For content that arrives after Start, e.g. a model adopted under a networked container (the SDK Grabbable
        /// Spawner, from its Awake: the tag set is built here when Start has not run yet), or a collider added later.
        /// Idempotent.
        /// </summary>
        public void TagSubtree(GameObject root)
        {
            if (root == null) return;
            EnsureTags();
            foreach (var col in root.GetComponentsInChildren<Collider>(true))
            {
                if (!_joins.TryGetValue(col, out var joins)) _joins[col] = joins = new Dictionary<TagComponent, List<string>>();
                if (!joins.TryGetValue(this, out var added)) joins[this] = added = new List<string>();
                added.Clear();

                if (_colliders.TryGetValue(col, out var set) && !ReferenceEquals(set, _tagsHashSet))
                {
                    foreach (var tag in _tagsHashSet)
                        if (set.Add(tag)) added.Add(tag);
                    continue;
                }

                TagCollider(col);
            }
        }

        /// <summary>
        /// Takes back what TagSubtree gave a subtree that leaves this component (the adopted model goes back to the
        /// scene): colliders this component tagged alone lose their entry, sets it joined lose only the tags it added.
        /// </summary>
        public void UntagSubtree(GameObject root)
        {
            if (root == null) return;
            foreach (var col in root.GetComponentsInChildren<Collider>(true))
            {
                if (col.gameObject == gameObject) continue;
                Leave(col);
            }
        }

        private void Leave(Collider col)
        {
            if (_joins.TryGetValue(col, out var joins) && joins.TryGetValue(this, out var added))
            {
                joins.Remove(this);
                if (joins.Count == 0) _joins.Remove(col);
                if (col != null && _colliders.TryGetValue(col, out var set) && !ReferenceEquals(set, _tagsHashSet))
                    foreach (var tag in added) set.Remove(tag);
            }

            if (_taggedColliders.Remove(col) && _colliders.TryGetValue(col, out var mine) && ReferenceEquals(mine, _tagsHashSet))
                _colliders.Remove(col);
        }

        /// <summary>
        /// Adds a tag at runtime.
        /// </summary>
        /// <param name="tag">The tag to be added.</param>
        public void AddTag(string tag)
        {
            if (_tagsHashSet.Add(tag)) // Adds the tag if it does not yet exist
            {
                //Add to list for inspector
                tags.Add(tag);
                AddCollider();
            }
        }

        /// <summary>
        /// Removes a tag at runtime.
        /// </summary>
        /// <param name="tag">The tag to be removed.</param>
        public void RemoveTag(string tag)
        {
            if (_tagsHashSet.Remove(tag)) // Removes the tag if it exists
            {
                //Remove from list for inspector
                tags.Remove(tag);
                AddCollider();
            }
        }

        /// <summary>
        /// Returns a list of all colliders that have the specified tag.
        /// </summary>
        /// <param name="tag">The tag to be searched for.</param>
        /// <returns>A list of colliders that have the specified tag.</returns>
        public static List<Collider> GetAllByTag(string tag)
        {
            return (from pair in _colliders where pair.Value.Contains(tag) select pair.Key).ToList();
        }
    }
}