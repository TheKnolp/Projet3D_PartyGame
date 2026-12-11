using System.Collections;
using UnityEngine;
using WiimoteApi;

public class WiimoteVibration : MonoBehaviour
{/*
    Wiimote wm;
    Coroutine rumbleRoutine;

    void Update()
    {
        var hub = WiimoteHub.Instance;
        wm = hub.Wm;
        if (hub == null || hub.Wm == null) return;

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
    }*/
}