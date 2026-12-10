using UnityEngine;
using WiimoteApi;

public class WiimoteRotation : MonoBehaviour
{
    [Header("Réglages")]
    [Range(1f, 30f)] public float rotationSpeed = 12f;  // vitesse de lissage
    public bool invertPitch = false;
    public bool invertRoll = false;
    public float yawSpeed = 90f;                         // degrés/s avec la croix gauche/droite

    Wiimote wm;
    float yaw;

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

        // Lecture de l'accéléromètre (la gravité donne l'inclinaison)
        float[] a = wm.Accel.GetCalibratedAccelData();
        float ax = a[0], ay = a[1], az = a[2];

        // Roll : inclinaison gauche/droite, Pitch : pointe vers le haut/bas
        float roll = Mathf.Atan2(ax, az) * Mathf.Rad2Deg;
        float pitch = Mathf.Atan2(ay, Mathf.Sqrt(ax * ax + az * az)) * Mathf.Rad2Deg;

        if (invertRoll) roll = -roll;
        if (invertPitch) pitch = -pitch;

        // Le yaw n'est pas mesurable avec l'accéléromètre : on le pilote à la croix
        if (wm.Button.d_left) yaw -= yawSpeed * Time.deltaTime;
        if (wm.Button.d_right) yaw += yawSpeed * Time.deltaTime;
        if (wm.Button.home) yaw = 0f;                // recentrage

        Quaternion target = Quaternion.Euler(pitch, yaw, -roll);
        transform.rotation = Quaternion.Slerp(transform.rotation, target,
                                              rotationSpeed * Time.deltaTime);
    }

    void OnApplicationQuit()
    {
        if (wm != null) WiimoteManager.Cleanup(wm);
    }
}
