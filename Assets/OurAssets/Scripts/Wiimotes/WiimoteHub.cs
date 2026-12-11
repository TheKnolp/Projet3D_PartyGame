using UnityEngine;
using WiimoteApi;

public class WiimoteHub : MonoBehaviour
{
    public static WiimoteHub Instance { get; private set; }
    public Wiimote Wm { get; private set; }

    bool cleaned;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Update()
    {
        if (cleaned) return;

        if (Wm == null)
        {
            WiimoteManager.FindWiimotes();
            if (!WiimoteManager.HasWiimote()) return;

            Wm = WiimoteManager.Wiimotes[0];
            Wm.SendPlayerLED(true, false, false, false);
            Wm.SendDataReportMode(InputDataType.REPORT_BUTTONS_ACCEL);
        }

        // Lecture centralisée : une seule fois par frame pour tous les scripts
        int ret;
        do { ret = Wm.ReadWiimoteData(); } while (ret > 0);
    }

    void CleanUp()
    {
        if (cleaned) return;
        cleaned = true;

        if (Wm != null)
        {
            try
            {
                Wm.RumbleOn = false;
                Wm.SendPlayerLED(false, false, false, false);
            }
            catch { }

            if (WiimoteManager.Wiimotes.Contains(Wm))
                WiimoteManager.Cleanup(Wm);

            Wm = null;
        }
    }

    void OnDisable() { CleanUp(); }
    void OnDestroy() { CleanUp(); }
    void OnApplicationQuit() { CleanUp(); }

#if UNITY_EDITOR
    // Ferme proprement avant que l'éditeur ne quitte le Play
    [UnityEditor.InitializeOnLoadMethod]
    static void HookEditor()
    {
        UnityEditor.EditorApplication.playModeStateChanged += state =>
        {
            if (state == UnityEditor.PlayModeStateChange.ExitingPlayMode && Instance != null)
                Instance.CleanUp();
        };
    }
#endif
}