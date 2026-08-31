using System;

namespace ColonySim.Networking
{
    /// <summary>
    /// The reason a host or join attempt could not establish a session.
    /// </summary>
    public enum SessionFailure
    {
        /// <summary>A join attempt to found nothing listening on the target endpoint.</summary>
        NoHost,

        /// <summary>A host attempt could not bind its socket, e.g. another host already owns the port.</summary>
        HostUnavailable
    }

    /// <summary>
    /// A static class that manages the state of a multiplayer session, including triggering and
    /// handling the session start, end, and failure events.
    /// </summary>
    public static class SessionState
    {
        public static event Action Started;
        public static event Action Ended;
        public static event Action<SessionFailure> Failed;

        private static bool _startOccured;
        private static bool _endOccured;

        /// <summary>
        /// Whether the session has successfully started (a client connection was established).
        /// </summary>
        public static bool HasStarted => _startOccured;

        /// <summary>
        /// Triggers the start of the session and invokes the <see cref="Started"/> event if it
        /// hasn't already been triggered.
        /// </summary>
        public static void TriggerStart()
        {
            if (_startOccured)
            {
                return;
            }

            _startOccured = true;
            Started?.Invoke();
        }

        /// <summary>
        /// Triggers the end of the session and invokes the <see cref="Ended"/> event if it hasn't
        /// already been triggered.
        /// </summary>
        public static void TriggerEnd()
        {
            if (_endOccured)
            {
                return;
            }

            _endOccured = true;
            Ended?.Invoke();
        }

        /// <summary>
        /// Signals that a host or join attempt failed before a session was established.
        /// </summary>
        public static void TriggerFailed(SessionFailure failure)
        {
            Failed?.Invoke(failure);
        }

        /// <summary>
        /// Resets the session state, allowing the <see cref="Started"/> and <see cref="Ended"/>
        /// events to be triggered again in future sessions.
        /// </summary>
        public static void Reset()
        {
            _startOccured = false;
            _endOccured = false;
        }
    }
}