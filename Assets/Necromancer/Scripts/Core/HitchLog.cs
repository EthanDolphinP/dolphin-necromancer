using UnityEngine;

namespace Necro
{
    /// <summary>
    /// Writes any frame that takes longer than a quarter second to the player log
    /// (AppData/LocalLow/Ethan/Dolphin Necromancer/Player.log), with the screen it happened on,
    /// so a freeze seen in play can be traced afterwards.
    /// </summary>
    public class HitchLog : MonoBehaviour
    {
        const float Threshold = 0.25f;
        GameScreen lastScreen = (GameScreen)(-1);
        float screenChangedAt;
        int lastGc;

        public static void Ensure(GameObject host)
        {
            if (host.GetComponent<HitchLog>() == null) host.AddComponent<HitchLog>();
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null || Time.frameCount < 30) return;
            if (gm.screen != lastScreen)
            {
                lastScreen = gm.screen;
                screenChangedAt = Time.realtimeSinceStartup;
            }
            float dt = Time.unscaledDeltaTime;
            int gc = System.GC.CollectionCount(0);
            int gcDelta = gc - lastGc;
            lastGc = gc;
            if (dt < Threshold) return;
            Debug.Log("Necro hitch: frame took " + (dt * 1000f).ToString("0") + " ms on " + gm.screen +
                      " (" + (Time.realtimeSinceStartup - screenChangedAt).ToString("0.0") + " s after entering it" +
                      (gm.run != null ? ", floor " + gm.run.floor + ", legion " + gm.run.legion.Count : "") +
                      ", GC runs " + gcDelta + ", heap " + (System.GC.GetTotalMemory(false) / (1024 * 1024)) + " MB, " +
                      (AudioManager.I != null ? AudioManager.I.DebugState() : "") + ")");
        }
    }
}
