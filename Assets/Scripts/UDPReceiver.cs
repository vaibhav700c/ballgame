using UnityEngine;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

public class UDPReceiver : MonoBehaviour
{
    [Header("UDP Settings")]
    public int udpPort = 4210;
    
    [Header("EMG Data")]
    public float currentIntensity = 0f;
    public string lastThrowType = "None";
    public int lastFallTime = 0;
    
    private UdpClient udpClient;
    private Thread receiveThread;
    private bool isReceiving = false;
    
    // Events for other scripts to subscribe to
    public System.Action<float, string, int> OnEMGDataReceived;
    
    void Start()
    {
        StartUDPListener();
    }
    
    void StartUDPListener()
    {
        try
        {
            udpClient = new UdpClient(udpPort);
            receiveThread = new Thread(new ThreadStart(ReceiveData));
            receiveThread.IsBackground = true;
            receiveThread.Start();
            isReceiving = true;
            Debug.Log($"UDP Listener started on port {udpPort}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to start UDP listener: {e.Message}");
        }
    }
    
    void ReceiveData()
    {
        IPEndPoint anyIP = new IPEndPoint(IPAddress.Any, udpPort);
        
        while (isReceiving)
        {
            try
            {
                byte[] data = udpClient.Receive(ref anyIP);
                string message = Encoding.UTF8.GetString(data);
                
                // Parse the ESP32 message format: "timestamp,throwType,fallTime,intensity"
                ParseEMGData(message.Trim());
            }
            catch (System.Exception e)
            {
                if (isReceiving)
                {
                    Debug.LogWarning($"UDP receive error: {e.Message}");
                }
            }
        }
    }
    
    void ParseEMGData(string message)
    {
        try
        {
            string[] parts = message.Split(',');
            if (parts.Length >= 4)
            {
                // Extract data from ESP32 format
                string throwType = parts[1];
                int fallTime = int.Parse(parts[2]);
                int intensityRaw = int.Parse(parts[3]);
                
                // Convert intensity from 0-100 to 0-1 float
                float intensity = Mathf.Clamp01(intensityRaw / 100f);
                
                // Update main thread values
                UnityMainThreadDispatcher.Instance().Enqueue(() => {
                    currentIntensity = intensity;
                    lastThrowType = throwType;
                    lastFallTime = fallTime;
                    
                    // Trigger event for other scripts
                    OnEMGDataReceived?.Invoke(intensity, throwType, fallTime);
                    
                    Debug.Log($"EMG Data: {throwType} | Intensity: {intensity:F2} | Fall Time: {fallTime}ms");
                });
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Failed to parse EMG data: {message} | Error: {e.Message}");
        }
    }
    
    void OnApplicationQuit()
    {
        StopUDPListener();
    }
    
    void OnDestroy()
    {
        StopUDPListener();
    }
    
    void StopUDPListener()
    {
        isReceiving = false;
        
        if (receiveThread != null && receiveThread.IsAlive)
        {
            receiveThread.Abort();
        }
        
        if (udpClient != null)
        {
            udpClient.Close();
        }
    }
}
