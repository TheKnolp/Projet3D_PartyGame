using UnityEngine;
using UnityEngine.Playables;
using WiimoteApi;

public class WiimoteTest : MonoBehaviour
{
    Wiimote wm;

    void Update()
    {
        // Recherche de Wiimotes tant qu'aucune n'est connectée
        if (wm == null)
        {
            WiimoteManager.FindWiimotes();
            if (!WiimoteManager.HasWiimote()) return;

            wm = WiimoteManager.Wiimotes[0];
            Debug.Log("Wiimote trouvée !");
            wm.SendPlayerLED(true, false, false, false);
            wm.SendDataReportMode(InputDataType.REPORT_BUTTONS_ACCEL);
        }

        // Lire tous les rapports en attente
        int ret;
        do { ret = wm.ReadWiimoteData(); } while (ret > 0);

        if (wm.Button.a) Debug.Log("Bouton A");
        if (wm.Button.b) {Debug.Log("Bouton B");};
        if (wm.Button.d_up) { Debug.Log("Haut");} ;

    }

    void OnApplicationQuit()
    {
        if (wm != null) WiimoteManager.Cleanup(wm);
    }
}
