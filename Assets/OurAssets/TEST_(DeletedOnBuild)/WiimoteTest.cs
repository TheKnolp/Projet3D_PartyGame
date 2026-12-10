using UnityEngine;
using UnityEngine.Playables;
using WiimoteApi;

public class WiimoteTest : MonoBehaviour
{
    Wiimote wm;

    void Update()
    {
        var hub = WiimoteHub.Instance;
        wm = hub.Wm;
        if (hub == null || hub.Wm == null) return;

        if (wm.Button.a) Debug.Log("Bouton A");
        if (wm.Button.b) {Debug.Log("Bouton B");};
        if (wm.Button.d_up) { Debug.Log("Haut");} ;
    }
}
