using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace Raum.Sdk
{
    /// <summary>Which time a TimerDisplay shows.</summary>
    public enum TimerDisplayValue
    {
        /// <summary>Seconds counted so far.</summary>
        Elapsed,
        /// <summary>Countdown: seconds left.</summary>
        Remaining
    }

    /// <summary>How a TimerDisplay writes the time.</summary>
    public enum TimerDisplayFormat
    {
        /// <summary>"01:05"</summary>
        MinutesSeconds,
        /// <summary>"01:05.3"</summary>
        MinutesSecondsTenths,
        /// <summary>"65"</summary>
        Seconds,
        /// <summary>"65.3"</summary>
        SecondsTenths,
        /// <summary>"1:01:05"</summary>
        HoursMinutesSeconds
    }

    /// <summary>
    /// Shows a Synced Timer's time as text — the same for everyone. Wire On Text Changed to the text of a
    /// TextMeshPro or UI Text (pick "text" under Dynamic string).
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Output, SdkPersist.Follows, Group = "Logic & Values", Order = 7,
        Description = "Shows a Synced Timer's time as text (mm:ss and more).")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Logic & Values/Timer Display")]
    public class TimerDisplay : MonoBehaviour
    {
        [Tooltip("The timer to show.")]
        public SyncedTimer timer;

        [Tooltip("Elapsed: time counted so far. Remaining: countdown time left (counts down, shows 0 when done).")]
        [FormerlySerializedAs("value")]
        public TimerDisplayValue show = TimerDisplayValue.Elapsed;

        [Tooltip("mm:ss, mm:ss.f, seconds, seconds with tenths, or h:mm:ss.")]
        public TimerDisplayFormat format = TimerDisplayFormat.MinutesSeconds;

        [Tooltip("Text before the time, e.g. \"Time: \".")]
        public string prefix = "";

        [Tooltip("Text after the time, e.g. \" s\".")]
        public string suffix = "";

        [Header(SdkHeaders.SharedState)]
        [Tooltip("The formatted time, whenever it changes (and once at start). Wire it to TextMeshPro/Text → text " +
                 "(Dynamic string).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<string> OnTextChanged = new UnityEvent<string>();

        private string _last;
        private string _lastFromTimer;

        // No Update: the display listens to the timer's own On Elapsed Changed (a running timer raises it every frame,
        // a stopped one on every state change) and formats only when the shown unit (second or tenth) or one of the
        // display's settings changed since the last pass (no string per frame)
        private SyncedTimer _boundTimer;
        private UnityAction<float> _onElapsed;
        private bool _hasUnits;
        private int _lastUnits;
        private TimerDisplayValue _lastShow;
        private TimerDisplayFormat _lastFormat;
        private string _lastPrefix;
        private string _lastSuffix;

        /// <summary>The text currently shown.</summary>
        public string Text => _last ?? Format(0f);

        /// <summary>
        /// Shows these seconds with this display's format, prefix and suffix on THIS device — e.g. a Record Store's On
        /// Last Duration Changed (Dynamic float). Stays until the timer's time changes next (a running timer: at once).
        /// </summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void SetSeconds(float seconds) => _show(Format(seconds));

        private void OnEnable()
        {
            _last = null;
            _lastFromTimer = null;
            _hasUnits = false;
            _refresh();
        }

        private void OnDisable()
        {
            _unbind();
        }

        private void _bind()
        {
            if (ReferenceEquals(_boundTimer, timer)) return;

            _unbind();
            _boundTimer = timer;
            if (_boundTimer == null || _boundTimer.OnElapsedChanged == null) return;

            if (_onElapsed == null) _onElapsed = _onElapsedChanged;
            _boundTimer.OnElapsedChanged.AddListener(_onElapsed);
        }

        private void _unbind()
        {
            if (_boundTimer != null && _boundTimer.OnElapsedChanged != null && _onElapsed != null)
                _boundTimer.OnElapsedChanged.RemoveListener(_onElapsed);
            _boundTimer = null;
        }

        private void _onElapsedChanged(float elapsed) => _refresh();

        private void _refresh()
        {
            if (timer == null) return;

            // The timer may be assigned after OnEnable (a spawned display wired in code): follow it
            _bind();

            var seconds = show == TimerDisplayValue.Remaining ? timer.RemainingSeconds : timer.ElapsedSeconds;
            var units = _unitsOf(seconds);
            if (_hasUnits && units == _lastUnits && show == _lastShow && format == _lastFormat && prefix == _lastPrefix &&
                suffix == _lastSuffix) return;

            _hasUnits = true;
            _lastUnits = units;
            _lastShow = show;
            _lastFormat = format;
            _lastPrefix = prefix;
            _lastSuffix = suffix;

            var text = Format(seconds);
            if (text == _lastFromTimer) return;

            _lastFromTimer = text;
            _show(text);
        }

        /// <summary>The unit the text is made of: tenths for the tenths formats, else whole seconds (same rounding as _formatTime).</summary>
        private int _unitsOf(float seconds)
        {
            seconds = Mathf.Max(0f, seconds);
            var tenths = format == TimerDisplayFormat.MinutesSecondsTenths || format == TimerDisplayFormat.SecondsTenths;
            if (show == TimerDisplayValue.Remaining)
                return tenths ? Mathf.CeilToInt(seconds * 10f - 0.0001f) : Mathf.CeilToInt(seconds - 0.0001f);
            return tenths ? Mathf.FloorToInt(seconds * 10f + 0.0001f) : Mathf.FloorToInt(seconds + 0.0001f);
        }

        private void _show(string text)
        {
            if (text == _last) return;

            _last = text;
            OnTextChanged?.Invoke(text);
        }

        /// <summary>
        /// Formats seconds with this display's format, prefix and suffix. Remaining time rounds up (a countdown shows 1
        /// until it is over).
        /// </summary>
        public string Format(float seconds) => prefix + _formatTime(seconds) + suffix;

        private string _formatTime(float seconds)
        {
            seconds = Mathf.Max(0f, seconds);
            var tenths = show == TimerDisplayValue.Remaining
                ? Mathf.CeilToInt(seconds * 10f - 0.0001f)
                : Mathf.FloorToInt(seconds * 10f + 0.0001f);
            var whole = show == TimerDisplayValue.Remaining
                ? Mathf.CeilToInt(seconds - 0.0001f)
                : Mathf.FloorToInt(seconds + 0.0001f);

            switch (format)
            {
                case TimerDisplayFormat.MinutesSecondsTenths:
                    return $"{tenths / 600:00}:{tenths / 10 % 60:00}.{tenths % 10}";
                case TimerDisplayFormat.Seconds:
                    return whole.ToString();
                case TimerDisplayFormat.SecondsTenths:
                    return $"{tenths / 10}.{tenths % 10}";
                case TimerDisplayFormat.HoursMinutesSeconds:
                    return $"{whole / 3600}:{whole / 60 % 60:00}:{whole % 60:00}";
                default:
                    return $"{whole / 60:00}:{whole % 60:00}";
            }
        }
    }
}
