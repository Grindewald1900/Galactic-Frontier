namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>
    /// Which local position a battle card's shakes, pulses and warning bursts treat as "rest".
    /// The board layout parks every card at its slot centre, i.e. local (0,0); that zero is a real
    /// rest pose, not "unset". Older code used `startPos == zero ? transform.localPosition : startPos`,
    /// so a stale pre-layout position written by the boss-entrance shake (e.g. (130,250)) became the
    /// rest pose of every later hit and left the card off-screen until its first attack flight.
    /// </summary>
    public static class CardRestPoseRules
    {
        /// <summary>Rest pose once captured (Start / board re-parent), otherwise the live position.</summary>
        public static void RestPosition(bool restCaptured, float restX, float restY, float liveX, float liveY,
            out float x, out float y)
        {
            x = restCaptured ? restX : liveX;
            y = restCaptured ? restY : liveY;
        }

        /// <summary>One shake frame: always the current rest pose plus the shake offset (never a stale snapshot).</summary>
        public static void ShakeFrame(float restX, float restY, float offsetX, float offsetY, out float x, out float y)
        {
            x = restX + offsetX;
            y = restY + offsetY;
        }
    }
}
