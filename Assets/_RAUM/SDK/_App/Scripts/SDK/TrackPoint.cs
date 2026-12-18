using UnityEngine;

namespace Raum.Sdk
{
    /// <summary>
    /// The measuring point of an object: a descendant named exactly "_TRACK" (inactive ones included, the first found
    /// depth-first), else the object itself. Position Value measures it; Object Zone will count by it.
    /// </summary>
    public static class TrackPoint
    {
        public const string ChildName = "_TRACK";

        /// <summary>The "_TRACK" descendant of root, else root; null root → null. Allocation-free.</summary>
        public static Transform Resolve(Transform root)
        {
            if (root == null) return null;
            var found = _find(root);
            return found != null ? found : root;
        }

        private static Transform _find(Transform parent)
        {
            for (var i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if (child.name == ChildName) return child;
                var deeper = _find(child);
                if (deeper != null) return deeper;
            }
            return null;
        }
    }
}
