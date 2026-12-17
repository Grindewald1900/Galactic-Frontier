using System;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Runs a popup's close callback at most once, whichever dismiss path (button, scrim, auto-close timer)
    /// gets there first.
    /// </summary>
    public sealed class UiDismissGate
    {
        private Action onClosed;

        public UiDismissGate(Action onClosed)
        {
            this.onClosed = onClosed;
        }

        public bool Fired { get; private set; }

        /// <summary>Invokes the callback and returns true on the first call; later calls do nothing.</summary>
        public bool TryFire()
        {
            if (Fired)
                return false;
            Fired = true;
            var callback = onClosed;
            onClosed = null;
            callback?.Invoke();
            return true;
        }
    }
}
