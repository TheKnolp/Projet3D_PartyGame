using System.Collections;
using UnityEngine;
using WiimoteApi;

public class WiimoteVibration : MonoBehaviour
{
    Wiimote wm;
    Coroutine rumbleRoutine;

    void Update()
    {
        if (wm == null)
        {
            WiimoteManager.FindWiimotes();
            if (!WiimoteManager.HasWiimote()) return;
            wm = WiimoteManager.Wiimotes[0];
            wm.SendPlayerLED(true, false, false, false);
            wm.SendDataReportMode(InputDataType.REPORT_BUTTONS_ACCEL);
        }

        int ret;
        do { ret = wm.ReadWiimoteData(); } while (ret > 0);

        if (wm.Button.a) Rumble(0.3f);
    }

    public void Rumble(float duration)
    {
        if (wm == null || rumbleRoutine != null) return;
        rumbleRoutine = StartCoroutine(RumbleCoroutine(duration));
    }

    IEnumerator RumbleCoroutine(float duration)
    {
        wm.RumbleOn = true;
        wm.SendPlayerLED(true, false, false, false);   // applique la vibration

        yield return new WaitForSeconds(duration);

        wm.RumbleOn = false;
        wm.SendPlayerLED(true, false, false, false);   // arrête la vibration
        rumbleRoutine = null;
    }

    void OnApplicationQuit()
    {
        if (wm != null)
        {
            wm.RumbleOn = false;
            wm.SendPlayerLED(true, false, false, false);
            WiimoteManager.Cleanup(wm);
        }
    }
}