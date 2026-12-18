using System.Globalization;
using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>
    /// Shows a Synced Value as text — the same for everyone. Wire On Text Changed to the text of a TextMeshPro or
    /// UI Text (pick "text" under Dynamic string).
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Output, SdkPersist.Follows, Group = "Logic & Values", Order = 5,
        Description = "Shows a Synced Value as text (format, prefix, suffix).")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Logic & Values/Value Display")]
    public class ValueDisplay : MonoBehaviour
    {
        [Tooltip("The value to show.")]
        public SyncedValue value;

        [Tooltip("Number format: 0 = whole number, 0.0 = one decimal, 0.00 = two, 0% = percent of the 0→1 value, " +
                 "00 = at least two digits.")]
        public string format = "0";

        [Tooltip("Text before the number, e.g. \"Score: \".")]
        public string prefix = "";

        [Tooltip("Text after the number, e.g. \" pts\".")]
        public string suffix = "";

        [Tooltip("Show the 0→1 value between Min and Max instead of the value itself (use with the 0% format).")]
        public bool normalized;

        [Header(SdkHeaders.SharedState)]
        [Tooltip("The formatted text, whenever it changes (and once at start). Wire it to TextMeshPro/Text → text (Dynamic string).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<string> OnTextChanged = new UnityEvent<string>();

        private string _last;
        private string _lastFromValue;

        // No Update: the display listens to the value's own On Value Changed and formats only when the number or one of
        // the display's settings changed since the last pass (no string per frame)
        private SyncedValue _boundValue;
        private UnityAction<float> _onValueChanged;
        private bool _hasNumber;
        private float _lastNumber;
        private bool _lastNormalized;
        private string _lastFormat;
        private string _lastPrefix;
        private string _lastSuffix;

        /// <summary>The text currently shown.</summary>
        public string Text => _last ?? Format(0f);

        /// <summary>
        /// Shows this number with the display's format, prefix and suffix on THIS device — e.g. a Record Store's On
        /// Record Count Changed. Stays until the bound Synced Value changes next.
        /// </summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void SetNumber(float number) => _show(Format(number));

        /// <summary>The same for whole numbers — wire int events here (Unity lists only int methods under Dynamic int).</summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void SetNumber(int number) => _show(Format(number));

        private void OnEnable()
        {
            _last = null;
            _lastFromValue = null;
            _hasNumber = false;
            _refresh();
        }

        private void OnDisable()
        {
            _unbind();
        }

        private void _bind()
        {
            if (ReferenceEquals(_boundValue, value)) return;

            _unbind();
            _boundValue = value;
            if (_boundValue == null || _boundValue.OnValueChanged == null) return;

            if (_onValueChanged == null) _onValueChanged = _onValue;
            _boundValue.OnValueChanged.AddListener(_onValueChanged);
        }

        private void _unbind()
        {
            if (_boundValue != null && _boundValue.OnValueChanged != null && _onValueChanged != null)
                _boundValue.OnValueChanged.RemoveListener(_onValueChanged);
            _boundValue = null;
        }

        private void _onValue(float changed) => _refresh();

        private void _refresh()
        {
            if (value == null) return;

            // The value may be assigned after OnEnable (a spawned display wired in code): follow it
            _bind();

            var number = normalized ? value.Normalized : value.Value;
            if (_hasNumber && number == _lastNumber && normalized == _lastNormalized && format == _lastFormat &&
                prefix == _lastPrefix && suffix == _lastSuffix) return;

            _hasNumber = true;
            _lastNumber = number;
            _lastNormalized = normalized;
            _lastFormat = format;
            _lastPrefix = prefix;
            _lastSuffix = suffix;

            var text = Format(number);
            if (text == _lastFromValue) return;

            _lastFromValue = text;
            _show(text);
        }

        private void _show(string text)
        {
            if (text == _last) return;

            _last = text;
            OnTextChanged?.Invoke(text);
        }

        /// <summary>Formats a number with this display's format, prefix and suffix.</summary>
        public string Format(float number)
        {
            string body;
            try
            {
                body = number.ToString(string.IsNullOrEmpty(format) ? "0" : format, CultureInfo.InvariantCulture);
            }
            catch (System.FormatException)
            {
                body = number.ToString("0.##", CultureInfo.InvariantCulture);
            }

            return prefix + body + suffix;
        }
    }
}
