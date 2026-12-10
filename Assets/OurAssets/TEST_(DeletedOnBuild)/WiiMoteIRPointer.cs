using UnityEngine;
using WiimoteApi;

public class WiiMoteIRPointer : MonoBehaviour
{
    [Header("Pointeur")]
    public float pointerSize = 24f;
    public Color pointerColor = Color.red;
    public bool invertY = false;          // à cocher si le pointeur monte/descend à l'envers
    [Range(0f, 0.95f)] public float smoothing = 0.5f;

    [Header("Debug")]
    public bool showRawIRDots = true;     // affiche les points IR bruts (0..1023 x 0..767)

    Wiimote wm;
    Texture2D tex;
    Vector2 pointerPos;                   // position normalisée 0..1
    bool pointerVisible;
    bool irReady;

    void Start()
    {
        tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
    }

    void Update()
    {
        // 1. Recherche de la Wiimote
        if (wm == null)
        {
            WiimoteManager.FindWiimotes();
            if (!WiimoteManager.HasWiimote()) return;

            wm = WiimoteManager.Wiimotes[0];
            wm.SendPlayerLED(true, false, false, false);
            irReady = false;
        }

        // 2. Activation de la caméra IR (une seule fois)
        if (!irReady)
        {
            wm.SetupIRCamera(IRDataType.BASIC);
            irReady = true;
        }

        // 3. Lecture de tous les rapports en attente
        int ret;
        do { ret = wm.ReadWiimoteData(); } while (ret > 0);

        // 4. Position du pointeur
        float[] p = wm.Ir.GetPointingPosition();
        if (p != null && p.Length >= 2 && p[0] >= 0f && p[1] >= 0f)
        {
            Vector2 target = new Vector2(p[0], invertY ? 1f - p[1] : p[1]);
            pointerPos = pointerVisible ? Vector2.Lerp(target, pointerPos, smoothing) : target;
            pointerVisible = true;
        }
        else
        {
            pointerVisible = false;
        }
    }

    void OnGUI()
    {
        if (wm == null)
        {
            GUI.Label(new Rect(10, 10, 500, 25), "Aucune Wiimote détectée...");
            return;
        }

        GUI.Label(new Rect(10, 10, 500, 25),
            pointerVisible ? $"Pointeur : {pointerPos.x:F2}, {pointerPos.y:F2}"
                           : "Pointeur perdu (barre de capteurs non visible)");

        // Points IR bruts
        if (showRawIRDots)
        {
            for (int i = 0; i < 4; i++)
            {
                int rx = wm.Ir.ir[i, 0];
                int ry = wm.Ir.ir[i, 1];
                if (rx == -1 || ry == -1) continue;

                float sx = rx / 1023f * Screen.width;
                float sy = ry / 767f * Screen.height;
                GUI.color = Color.green;
                GUI.DrawTexture(new Rect(sx - 4, sy - 4, 8, 8), tex);
            }
        }

        // Pointeur
        if (pointerVisible)
        {
            float x = pointerPos.x * Screen.width;
            float y = pointerPos.y * Screen.height;
            GUI.color = pointerColor;
            GUI.DrawTexture(new Rect(x - pointerSize / 2, y - pointerSize / 2, pointerSize, pointerSize), tex);
        }
        GUI.color = Color.white;
    }

    void OnApplicationQuit()
    {
        if (wm != null) WiimoteManager.Cleanup(wm);
    }
}