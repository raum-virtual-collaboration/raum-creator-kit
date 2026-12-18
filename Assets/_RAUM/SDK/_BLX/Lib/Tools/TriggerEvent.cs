using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace _BLX.Lib.Tools
{
    public class TriggerEvent : MonoBehaviour
    {
        public bool triggerOnce = true;
        public bool triggerImmediate = false;
        public bool wasTriggered = false;
        public float delay = 0f;
        public string triggerName = "Head";
        public string triggerTagName = "";

        public GameObject triggerObject = null;

        public UnityEvent jobList;
        public UnityEvent jobListStart;
        public UnityEvent jobListExit;

        public Collider remoteCollider;
        // Use this for initialization

        public Collider enterTrigger;
        public Collider exitTrigger;

        /// <summary>
        /// The trigger box sits where people walk: on Default it stops the teleport pointer (VRTK's pointer ignores
        /// the Ignore Raycast layer, not triggers), so nobody could teleport into the area. A pure trigger object
        /// (trigger colliders only, no renderer, layer Default) moves to Ignore Raycast; OnTriggerEnter still fires
        /// there (the layer collides with Default and Player). Same rule as Presence Zone and Sound Zone; a renderer,
        /// a solid collider or a layer the creator chose keeps the object where it is.
        /// </summary>
        void Awake()
        {
            if (gameObject.layer != 0 || TryGetComponent<Renderer>(out _)) return;
            var colliders = GetComponents<Collider>();
            if (colliders.Length == 0) return;
            foreach (var trigger in colliders)
                if (!trigger.isTrigger) return;

            gameObject.layer = IgnoreRaycastLayer;
        }

        private const int IgnoreRaycastLayer = 2;

        void OnEnable()
        {
            if (triggerImmediate && !(triggerOnce && wasTriggered))
            {
                StartCoroutine(InvokeNow());
            }
        }

        public void DoTrigger()
        {
            StartCoroutine(InvokeNow());
        }

        void OnTriggerEnter(Collider other)
        {
            if (!triggerImmediate && !(triggerOnce && wasTriggered))
            {
                //Debug.Log(gameObject.name + " collided with " + other.gameObject.name);
                if ((triggerName != "" && other.name != triggerName) || (triggerTagName != "" && other.CompareTag(triggerTagName)))
                    return;

                if (enterTrigger != null && exitTrigger != null)
                {
                    var curCol = GetComponentInChildren<Collider>();

                    if (!enterTrigger.enabled)
                        return;
                }

                StartCoroutine(InvokeNow());
            }
        }

        void OnTriggerExit(Collider other)
        {


            if (triggerName == "" || other.name == triggerName)
            {
                if (enterTrigger != null && exitTrigger != null)
                {
                    var curCol = GetComponentInChildren<Collider>(false);

                    if (!exitTrigger.enabled)
                        return;
                }

                StartCoroutine(InvokeTrigger());
            }
        }

        IEnumerator InvokeTrigger()
        {
            yield return null;

            wasTriggered = true;
            jobListExit.Invoke();


        }

        private WaitForSeconds _waiter;
        
        public IEnumerator InvokeNow()
        {
            if (ReferenceEquals(_waiter, null))
                _waiter = new WaitForSeconds(delay);
            
            yield return _waiter;

            if (!triggerImmediate)
                jobListStart.Invoke();
            jobList.Invoke();
        }
    }

}