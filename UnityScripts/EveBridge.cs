// EveBridge.cs
// WebSocket client that connects to the Python controller and forwards
// emotion / gesture / speech commands into the scene.
//
// Requires: NativeWebSocket (Package Manager -> + -> Add from git URL):
//   https://github.com/endel/NativeWebSocket.git#upm
//
// Attach to an empty GameObject called "EveBridge" in the scene.

using System;
using System.Collections.Generic;
using NativeWebSocket;
using UnityEngine;

[Serializable]
public class EveCommand
{
    public string type;        // "emotion" | "say" | "gesture" | "look" | "ping"
    public string emotion;     // joy | angry | sorrow | fun | neutral | surprised
    public float  intensity;   // 0..1
    public string text;        // for "say"
    public string gesture;     // wave | nod | shake | idle
    public float  lookX;       // -1..1 (head yaw)
    public float  lookY;       // -1..1 (head pitch)
    public float  hold;        // seconds to hold expression (0 = default)
}

public class EveBridge : MonoBehaviour
{
    [Tooltip("Python controller URL")]
    public string serverUrl = "ws://127.0.0.1:8765";

    [Tooltip("Reconnect delay in seconds when the socket drops")]
    public float reconnectDelay = 2f;

    public EveDriver driver;          // assign in Inspector

    private WebSocket ws;
    private float reconnectTimer = 0f;
    private bool wantReconnect = false;

    async void Start()
    {
        if (driver == null) driver = FindObjectOfType<EveDriver>();
        await Connect();
    }

    async System.Threading.Tasks.Task Connect()
    {
        ws = new WebSocket(serverUrl);

        ws.OnOpen    += ()    => Debug.Log("[EveBridge] connected to " + serverUrl);
        ws.OnError   += (e)   => Debug.LogWarning("[EveBridge] error: " + e);
        ws.OnClose   += (c)   => { Debug.Log("[EveBridge] closed: " + c); wantReconnect = true; };
        ws.OnMessage += (data) =>
        {
            var json = System.Text.Encoding.UTF8.GetString(data);
            try
            {
                var cmd = JsonUtility.FromJson<EveCommand>(json);
                if (driver != null) driver.Apply(cmd);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[EveBridge] bad message: " + ex.Message + " :: " + json);
            }
        };

        await ws.Connect();
    }

    void Update()
    {
        #if !UNITY_WEBGL || UNITY_EDITOR
        if (ws != null) ws.DispatchMessageQueue();
        #endif

        if (wantReconnect)
        {
            reconnectTimer += Time.deltaTime;
            if (reconnectTimer >= reconnectDelay)
            {
                reconnectTimer = 0f;
                wantReconnect  = false;
                _ = Connect();
            }
        }
    }

    async void OnApplicationQuit()
    {
        if (ws != null) await ws.Close();
    }
}
