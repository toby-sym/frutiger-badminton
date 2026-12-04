using UnityEngine;

namespace FrutigerBadminton
{
    /// <summary>Mirrors the rally score on the generated arena display.</summary>
    public sealed class AeroArenaScoreboard : MonoBehaviour
    {
        static readonly int[] DigitMasks = { 63, 6, 91, 79, 102, 109, 125, 7, 127, 111 };
        Renderer[] segments;
        Renderer[] arenaRenderers;
        AeroRallyController rally;
        int lastPlayerScore = -1;
        int lastRivalScore = -1;
        bool scoreboardVisible = true;

        public void Initialize(Renderer[] digitSegments)
        {
            segments = digitSegments;
            arenaRenderers = GetComponentsInChildren<Renderer>();
        }

        void Start() => rally = FindFirstObjectByType<AeroRallyController>();

        void LateUpdate()
        {
            if (!rally || segments == null || arenaRenderers == null) return;
            bool visible = !rally.MatchComplete;
            if (visible != scoreboardVisible)
            {
                scoreboardVisible = visible;
                foreach (Renderer renderer in arenaRenderers) renderer.enabled = visible;
                if (visible)
                {
                    lastPlayerScore = -1;
                    lastRivalScore = -1;
                }
            }
            if (!visible) return;

            int player = Mathf.Clamp(rally.PlayerScore, 0, 99);
            int rival = Mathf.Clamp(rally.RivalScore, 0, 99);
            if (player == lastPlayerScore && rival == lastRivalScore) return;
            lastPlayerScore = player;
            lastRivalScore = rival;
            SetDigit(0, player / 10);
            SetDigit(1, player % 10);
            SetDigit(2, rival / 10);
            SetDigit(3, rival % 10);
        }

        void SetDigit(int digit, int value)
        {
            int mask = DigitMasks[value];
            for (int segment = 0; segment < 7; segment++)
                segments[digit * 7 + segment].enabled = (mask & (1 << segment)) != 0;
        }
    }
}
