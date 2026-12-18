using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace _BLX.Lib.Tools
{
    public class ParentConstraint : MonoBehaviour
    {
        public List<GameObject> childs;

        // Use this for initialization
        void Start()
        {
            foreach (GameObject obj in childs)
            {
                if (obj != null)
                    obj.transform.SetParent(transform);
            }
        }
    } 
}