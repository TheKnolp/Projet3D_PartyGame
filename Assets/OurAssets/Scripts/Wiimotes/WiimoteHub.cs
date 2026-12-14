using System;
using System.Collections.Generic;
using UnityEngine;
using WiimoteApi;

/// <summary>
/// Gestionnaire unique des Wiimotes (4 joueurs max).
/// - Scanne régulièrement les nouvelles manettes et les attribue au premier slot libre.
/// - Détecte les déconnexions, libère le slot et prévient les autres scripts.
/// - Ferme tout proprement à la sortie du Play (évite le crash de l'éditeur).
/// À placer sur UN SEUL GameObject.
/// </summary>
/// 
[DefaultExecutionOrder(-100)]   // lit les manettes avant tous les autres scripts
public class WiimoteHub : MonoBehaviour
{
    public const int MaxPlayers = 4;

    public static WiimoteHub Instance { get; private set; }

    [Header("Connexion")]
    [Tooltip("Délai (s) entre deux recherches de nouvelles manettes tant qu'il reste un slot libre.")]
    public float scanInterval = 1f;


    [Tooltip("Si > 0 : une manette qui n'envoie plus aucun rapport pendant ce délai est déclarée déconnectée. 0 = désactivé.")]
    public float noDataTimeout = 0f;


    [Tooltip("Garde le Hub entre les scènes (le GameObject doit être à la racine).")]
    public bool dontDestroyOnLoad = true;


    /// <summary>Une manette vient d'être attribuée à un joueur.</summary>
    public event Action<WiimoteController> ControllerConnected;

    /// <summary>Une manette vient d'être perdue (le slot est déjà libéré).</summary>
    public event Action<WiimoteController> ControllerDisconnected;

    [SerializeField]
    public readonly WiimoteController[] players = new WiimoteController[MaxPlayers];
    float scanTimer;
    bool shuttingDown;

    // ---------- Accès publics ----------
    public IReadOnlyList<WiimoteController> Players { get { return players; } }

    /// <summary>Contrôleur du joueur 0 à 3 (jamais null, vérifier IsConnected).</summary>
    public WiimoteController GetPlayer(int index)
    {
        if (index < 0 || index >= MaxPlayers) return null;
        return players[index];
    }

    public int ConnectedCount
    {
        get
        {
            int n = 0;
            foreach (var p in players) if (p.IsConnected) n++;
            return n;
        }
    }

    public void RumbleAll(float duration)
    {
        foreach (var p in players) if (p.IsConnected) p.Rumble(duration);
    }

    /// <summary>Déconnecte volontairement un joueur (libère le slot).</summary>
    public void Disconnect(int index)
    {
        var p = GetPlayer(index);
        if (p != null && p.IsConnected) HandleDisconnect(p, true);
    }

    // ---------- Cycle de vie ----------
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        for (int i = 0; i < MaxPlayers; i++) players[i] = new WiimoteController(i);

        // Nettoie d'éventuels handles restés ouverts (Play Mode sans Domain Reload)
        try
        {
            foreach (var w in new List<Wiimote>(WiimoteManager.Wiimotes))
                WiimoteManager.Cleanup(w);
        }
        catch (Exception) { }

        if (dontDestroyOnLoad && transform.parent == null) DontDestroyOnLoad(gameObject);
    }

    void OnEnable() { shuttingDown = false; scanTimer = 0f; }

    void Update()
    {
        if (shuttingDown) return;

        // 1. Lecture des manettes connectées + détection des déconnexions
        for (int i = 0; i < MaxPlayers; i++)
        {
            var p = players[i];
            if (p.IsConnected && !p.Tick(noDataTimeout))
                HandleDisconnect(p, false);
        }

        // 2. Recherche de nouvelles manettes tant qu'il reste de la place
        if (ConnectedCount < MaxPlayers)
        {
            scanTimer -= Time.unscaledDeltaTime;
            if (scanTimer <= 0f)
            {
                scanTimer = scanInterval;
                Scan();
            }
        }
    }

    // ---------- Connexions ----------
    void Scan()
    {
        try { WiimoteManager.FindWiimotes(); }
        catch (Exception e)
        {
            Debug.LogWarning("Recherche de Wiimotes impossible : " + e.Message);
            return;
        }

        foreach (var wm in new List<Wiimote>(WiimoteManager.Wiimotes))
        {
            if (IsAssigned(wm)) continue;

            var slot = FirstFreeSlot();
            if (slot == null)
            {
                // Plus de place : on referme ce handle, elle sera reprise plus tard si un slot se libère
                try { WiimoteManager.Cleanup(wm); } catch (Exception) { }
                continue;
            }

            slot.Attach(wm);
            Debug.Log("Wiimote connectée : joueur " + (slot.PlayerIndex + 1));
            if (ControllerConnected != null) ControllerConnected(slot);
        }
    }

    bool IsAssigned(Wiimote wm)
    {
        foreach (var p in players) if (p.Wm == wm) return true;
        return false;
    }

    WiimoteController FirstFreeSlot()
    {
        foreach (var p in players) if (!p.IsConnected) return p;
        return null;
    }

    // ---------- Déconnexions ----------
    void HandleDisconnect(WiimoteController p, bool voluntary)
    {
        // Si la déconnexion est volontaire, la manette est encore vivante : on éteint LEDs/vibration
        p.Release(voluntary);
        Debug.Log("Wiimote déconnectée : joueur " + (p.PlayerIndex + 1));
        if (ControllerDisconnected != null) ControllerDisconnected(p);
    }

    // ---------- Fermeture propre ----------
    public void ShutdownAll()
    {
        if (shuttingDown) return;
        shuttingDown = true;

        if (players[0] != null)
            foreach (var p in players)
                if (p.IsConnected) p.Release(true);

        // Ferme aussi tout handle resté dans le plugin
        try
        {
            foreach (var w in new List<Wiimote>(WiimoteManager.Wiimotes))
                WiimoteManager.Cleanup(w);
        }
        catch (Exception) { }
    }

    void OnDisable() { ShutdownAll(); }
    void OnApplicationQuit() { ShutdownAll(); }

    void OnDestroy()
    {
        ShutdownAll();
        if (Instance == this) Instance = null;
    }

#if UNITY_EDITOR
    // Ferme avant que l'éditeur ne quitte le Play
    [UnityEditor.InitializeOnLoadMethod]
    static void HookEditor()
    {
        UnityEditor.EditorApplication.playModeStateChanged += state =>
        {
            if (state == UnityEditor.PlayModeStateChange.ExitingPlayMode && Instance != null)
                Instance.ShutdownAll();
        };
    }
#endif
}