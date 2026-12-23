using UnityEngine;
using UnityEngine.SceneManagement;

namespace Necro
{
    /// <summary>
    /// Put this on an empty GameObject (the editor menu Dolphin Necromancer > Create Game Scene does it for you).
    /// Everything else (camera, UI, battles) is created at runtime.
    /// </summary>
    public class NecroBootstrap : MonoBehaviour
    {
        void Awake()
        {
            if (GameManager.I != null) { Destroy(gameObject); return; }
            Application.targetFrameRate = 60;
            gameObject.name = "NecroGame";
            gameObject.AddComponent<GameManager>();
        }

        /// <summary>Safety net: if the Necromancer scene is played without the bootstrap object, add it.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoStart()
        {
            if (GameManager.I != null || FindObjectOfType<NecroBootstrap>() != null) return;
            if (SceneManager.GetActiveScene().name != "Necromancer") return;
            new GameObject("NecroGame").AddComponent<NecroBootstrap>();
        }
    }
}
