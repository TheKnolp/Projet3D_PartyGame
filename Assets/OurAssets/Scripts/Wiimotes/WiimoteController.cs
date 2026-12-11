using System;
using UnityEngine;
using WiimoteApi;

public enum WiimoteButton
{
    A, B, One, Two, Plus, Minus, Home, Up, Down, Left, Right
}

/// <summary>
/// Représente UNE manette (un joueur). Les 4 instances sont créées par WiimoteHub
/// et restent valides toute la partie : seule la Wiimote branchée dessus change.
/// Toutes les fonctions sont sûres à appeler même si la manette est déconnectée.
/// </summary>
public class WiimoteController
{
    public const int ButtonCount = 11;

    // ---------- État ----------
    public int PlayerIndex { get; private set; }          // 0 à 3
    public Wiimote Wm { get; private set; }
    public bool IsConnected { get { return Wm != null; } }
    public bool IRActive { get; private set; }

    readonly bool[] now = new bool[ButtonCount];
    readonly bool[] prev = new bool[ButtonCount];
    readonly bool[] leds = new bool[4];

    Vector3 accel, lastAccel;
    float shakeAmount;
    float rumbleEnd;
    float lastDataTime;

    Vector2 pointer;

    // ---------- Réglages IR ----------
    public bool InvertY = false;
    [Range(0f, 0.95f)] public float PointerSmoothing = 0.5f;
    public bool PointerVisible { get; private set; }

    public WiimoteController(int playerIndex)
    {
        PlayerIndex = playerIndex;
    }

    // =====================================================================
    //  Appelé par le Hub
    // =====================================================================
    internal void Attach(Wiimote wm)
    {
        Wm = wm;
        lastDataTime = Time.unscaledTime;
        Array.Clear(now, 0, ButtonCount);
        Array.Clear(prev, 0, ButtonCount);
        IRActive = false;
        PointerVisible = false;
        rumbleEnd = 0f;

        Wm.SendDataReportMode(InputDataType.REPORT_BUTTONS_ACCEL);
        SetPlayerLED(PlayerIndex);
    }

    /// <summary>Retourne false si la manette est considérée comme déconnectée.</summary>
    internal bool Tick(float noDataTimeout)
    {
        if (Wm == null) return false;

        bool got = false;
        int ret = 0, guard = 0;
        try
        {
            do
            {
                ret = Wm.ReadWiimoteData();
                if (ret > 0) got = true;
                guard++;
            } while (ret > 0 && guard < 32);
        }
        catch (Exception) { return false; }

        if (ret < 0) return false;                               // erreur de lecture = déconnectée

        if (got) lastDataTime = Time.unscaledTime;
        else if (noDataTimeout > 0f && Time.unscaledTime - lastDataTime > noDataTimeout)
            return false;                                         // plus aucun rapport reçu

        // Boutons
        Array.Copy(now, prev, ButtonCount);
        ButtonData b = Wm.Button;
        now[(int)WiimoteButton.A] = b.a;
        now[(int)WiimoteButton.B] = b.b;
        now[(int)WiimoteButton.One] = b.one;
        now[(int)WiimoteButton.Two] = b.two;
        now[(int)WiimoteButton.Plus] = b.plus;
        now[(int)WiimoteButton.Minus] = b.minus;
        now[(int)WiimoteButton.Home] = b.home;
        now[(int)WiimoteButton.Up] = b.d_up;
        now[(int)WiimoteButton.Down] = b.d_down;
        now[(int)WiimoteButton.Left] = b.d_left;
        now[(int)WiimoteButton.Right] = b.d_right;

        // Accéléromètre
        float[] a = Wm.Accel.GetCalibratedAccelData();
        lastAccel = accel;
        accel = new Vector3(a[0], a[1], a[2]);
        shakeAmount = (accel - lastAccel).magnitude;

        // Pointeur IR
        if (IRActive)
        {
            float[] p = Wm.Ir.GetPointingPosition();
            if (p != null && p.Length >= 2 && p[0] >= 0f && p[1] >= 0f)
            {
                Vector2 t = new Vector2(p[0], InvertY ? 1f - p[1] : p[1]);
                pointer = PointerVisible ? Vector2.Lerp(t, pointer, PointerSmoothing) : t;
                PointerVisible = true;
            }
            else PointerVisible = false;
        }

        // Fin de vibration programmée
        if (rumbleEnd > 0f && Time.unscaledTime >= rumbleEnd)
        {
            rumbleEnd = 0f;
            SetRumble(false);
        }

        return true;
    }

    internal void Release(bool sendOff)
    {
        if (Wm != null)
        {
            if (sendOff)
            {
                try
                {
                    Wm.RumbleOn = false;
                    Wm.SendPlayerLED(false, false, false, false);
                }
                catch (Exception) { }
            }
            try
            {
                if (WiimoteManager.Wiimotes.Contains(Wm)) WiimoteManager.Cleanup(Wm);
            }
            catch (Exception) { }
        }

        Wm = null;
        IRActive = false;
        PointerVisible = false;
        rumbleEnd = 0f;
        Array.Clear(now, 0, ButtonCount);
        Array.Clear(prev, 0, ButtonCount);
    }

    // =====================================================================
    //  BOUTONS
    // =====================================================================
    /// <summary>Vrai tant que le bouton est maintenu.</summary>
    public bool IsHeld(WiimoteButton btn) { return IsConnected && now[(int)btn]; }

    /// <summary>Vrai uniquement à la frame de l'appui.</summary>
    public bool WasPressed(WiimoteButton btn) { return IsConnected && now[(int)btn] && !prev[(int)btn]; }

    /// <summary>Vrai uniquement à la frame du relâchement.</summary>
    public bool WasReleased(WiimoteButton btn) { return IsConnected && !now[(int)btn] && prev[(int)btn]; }

    public bool AnyButtonPressed()
    {
        for (int i = 0; i < ButtonCount; i++)
            if (IsConnected && now[i] && !prev[i]) return true;
        return false;
    }

    /// <summary>Croix directionnelle : x = droite(+)/gauche(-), y = haut(+)/bas(-).</summary>
    public Vector2 GetDPad()
    {
        float x = (IsHeld(WiimoteButton.Right) ? 1f : 0f) - (IsHeld(WiimoteButton.Left) ? 1f : 0f);
        float y = (IsHeld(WiimoteButton.Up) ? 1f : 0f) - (IsHeld(WiimoteButton.Down) ? 1f : 0f);
        return new Vector2(x, y);
    }

    /// <summary>Liste lisible des boutons maintenus (pour debug).</summary>
    public string GetHeldButtonsText()
    {
        if (!IsConnected) return "-";
        string s = "";
        for (int i = 0; i < ButtonCount; i++)
            if (now[i]) s += ((WiimoteButton)i) + " ";
        return s.Length == 0 ? "-" : s.Trim();
    }

    // =====================================================================
    //  ACCÉLÉROMÈTRE / INCLINAISON
    // =====================================================================
    public Vector3 GetAccel() { return accel; }

    /// <summary>x = pitch (pointe haut/bas), y = roll (inclinaison côté), en degrés.</summary>
    public Vector2 GetTilt()
    {
        if (!IsConnected) return Vector2.zero;
        float roll = Mathf.Atan2(accel.x, accel.z) * Mathf.Rad2Deg;
        float pitch = Mathf.Atan2(accel.y, Mathf.Sqrt(accel.x * accel.x + accel.z * accel.z)) * Mathf.Rad2Deg;
        return new Vector2(pitch, roll);
    }

    /// <summary>Rotation prête à l'emploi (yaw à fournir, l'accéléromètre ne le mesure pas).</summary>
    public Quaternion GetTiltRotation(float yaw = 0f)
    {
        Vector2 t = GetTilt();
        return Quaternion.Euler(t.x, yaw, -t.y);
    }

    /// <summary>Vrai si la manette est secouée (variation brusque d'accélération).</summary>
    public bool IsShaking(float threshold = 1.5f) { return IsConnected && shakeAmount > threshold; }

    public float GetShakeAmount() { return shakeAmount; }

    // =====================================================================
    //  POINTEUR IR
    // =====================================================================
    public void EnableIR()
    {
        if (!IsConnected || IRActive) return;
        try
        {
            Wm.SetupIRCamera(IRDataType.BASIC);
            IRActive = true;
        }
        catch (Exception e) { Debug.LogWarning("Activation IR impossible : " + e.Message); }
    }

    public void DisableIR()
    {
        if (!IsConnected || !IRActive) return;
        Wm.SendDataReportMode(InputDataType.REPORT_BUTTONS_ACCEL);
        IRActive = false;
        PointerVisible = false;
    }

    public void ToggleIR() { if (IRActive) DisableIR(); else EnableIR(); }

    /// <summary>Position normalisée 0..1 (origine en haut à gauche, comme OnGUI).</summary>
    public bool GetPointer01(out Vector2 pos)
    {
        pos = pointer;
        return IsConnected && IRActive && PointerVisible;
    }

    /// <summary>Position en pixels écran Unity (origine en bas à gauche).</summary>
    public bool GetPointerScreen(out Vector2 pos)
    {
        pos = new Vector2(pointer.x * Screen.width, (1f - pointer.y) * Screen.height);
        return IsConnected && IRActive && PointerVisible;
    }

    // =====================================================================
    //  VIBRATION
    // =====================================================================
    public void SetRumble(bool on)
    {
        if (!IsConnected || Wm.RumbleOn == on) return;
        Wm.RumbleOn = on;
        ApplyOutput();                    // le bit de vibration part dans le rapport LED
    }

    /// <summary>Vibre pendant "duration" secondes (arrêt géré par le Hub).</summary>
    public void Rumble(float duration)
    {
        if (!IsConnected) return;
        SetRumble(true);
        rumbleEnd = Time.unscaledTime + duration;
    }

    public void StopRumble()
    {
        rumbleEnd = 0f;
        SetRumble(false);
    }

    // =====================================================================
    //  LEDS
    // =====================================================================
    public void SetLEDs(bool l1, bool l2, bool l3, bool l4)
    {
        leds[0] = l1; leds[1] = l2; leds[2] = l3; leds[3] = l4;
        ApplyOutput();
    }

    /// <summary>Allume uniquement la LED du joueur (0 à 3).</summary>
    public void SetPlayerLED(int index)
    {
        SetLEDs(index == 0, index == 1, index == 2, index == 3);
    }

    void ApplyOutput()
    {
        if (!IsConnected) return;
        Wm.SendPlayerLED(leds[0], leds[1], leds[2], leds[3]);
    }
}