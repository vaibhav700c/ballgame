using UnityEngine;
using UnityEngine.UI;
using Unity.XR.CoreUtils; // New in Unity 6.2

public class GameManager : MonoBehaviour
{
    [Header("Game Objects")]
    public GameObject spherePrefab;
    public Transform spawnPoint;
    
    [Header("Materials")]
    public Material redSphereMaterial;
    public Material blueSphereMaterial;
    
    [Header("UI")]
    public Text scoreText;
    public Text instructionText;
    public Text emgDataText;  // New EMG data display
    
    [Header("Game Settings")]
    public float spawnInterval = 3f;
    public float sphereSpeed = 5f;
    public float sphereLifetime = 10f;
    public int maxSpheresInScene = 5; // Unity 6.2 performance optimization
    
    [Header("Unity 6.2 Features")]
    public bool useHandTracking = true;
    public bool useHapticFeedback = true;
    
    [Header("EMG Integration")]
    public bool emgIntegrationEnabled = true;
    public float emgThrowBonus = 0.5f;  // Bonus multiplier for high EMG intensity
    
    private int score = 0;
    private bool gameStarted = false;
    private int currentSphereCount = 0;
    private UDPReceiver udpReceiver;
    
    // EMG statistics
    private float totalEMGThrows = 0;
    private float averageIntensity = 0;
    
    void Start()
    {
        // Unity 6.2: Initialize XR
        InitializeXR();
        
        // Initialize game
        UpdateScoreDisplay();
        ShowInstructions();
        
        // Setup EMG receiver
        SetupEMGIntegration();
        
        // Start spawning with new coroutine system
        StartCoroutine(GameLoop());
    }
    
    void InitializeXR()
    {
        // Unity 6.2: Ensure XR is properly initialized
        var xrOrigin = FindFirstObjectByType<XROrigin>(); // Fixed deprecated method
        if (xrOrigin != null)
        {
            Debug.Log("XR Origin found and configured for Unity 6.2");
        }
    }
    
    void SetupEMGIntegration()
    {
        if (emgIntegrationEnabled)
        {
            udpReceiver = FindFirstObjectByType<UDPReceiver>(); // Fixed deprecated method
            if (udpReceiver != null)
            {
                udpReceiver.OnEMGDataReceived += OnEMGDataUpdate;
                Debug.Log("EMG Integration enabled");
                
                if (emgDataText != null)
                {
                    emgDataText.text = "EMG: Waiting for signal...";
                }
            }
            else
            {
                Debug.LogWarning("UDPReceiver not found! EMG integration disabled.");
                emgIntegrationEnabled = false;
                
                if (emgDataText != null)
                {
                    emgDataText.text = "EMG: Not Connected";
                }
            }
        }
    }
    
    System.Collections.IEnumerator GameLoop()
    {
        yield return new WaitForSeconds(2f);
        gameStarted = true;
        instructionText.text = "Game Started! Catch and throw spheres!";
        
        while (gameStarted)
        {
            if (currentSphereCount < maxSpheresInScene)
            {
                SpawnSphere();
            }
            yield return new WaitForSeconds(spawnInterval);
        }
    }
    
    void SpawnSphere()
    {
        if (!gameStarted) return;
        
        // Create sphere
        GameObject sphere = Instantiate(spherePrefab, spawnPoint.position, spawnPoint.rotation);
        currentSphereCount++;
        
        // Randomly assign color
        bool isRed = Random.Range(0, 2) == 0;
        Material chosenMaterial = isRed ? redSphereMaterial : blueSphereMaterial;
        string colorTag = isRed ? "Red" : "Blue";
        
        // Apply material and tag
        sphere.GetComponent<Renderer>().material = chosenMaterial;
        sphere.tag = colorTag;
        
        // Unity 6.2: Enhanced physics with better performance
        Rigidbody rb = sphere.GetComponent<Rigidbody>();
        Vector3 throwDirection = (Vector3.zero - spawnPoint.position).normalized;
        rb.linearVelocity = throwDirection * sphereSpeed;
        
        // Add realistic physics variance
        rb.linearVelocity += new Vector3(
            Random.Range(-1f, 1f),
            Random.Range(-0.5f, 0.5f),
            Random.Range(-1f, 1f)
        );
        
        // Unity 6.2: Improved object cleanup
        StartCoroutine(DestroySphereAfterTime(sphere, sphereLifetime));
    }
    
    System.Collections.IEnumerator DestroySphereAfterTime(GameObject sphere, float lifetime)
    {
        yield return new WaitForSeconds(lifetime);
        if (sphere != null)
        {
            currentSphereCount--;
            Destroy(sphere);
        }
    }
    
    public void AddScore(bool correctHit)
    {
        if (correctHit)
        {
            int baseScore = 1;
            int finalScore = baseScore;
            
            // EMG bonus scoring
            if (emgIntegrationEnabled && udpReceiver != null && udpReceiver.currentIntensity > 0.7f)
            {
                finalScore += Mathf.RoundToInt(emgThrowBonus);
                ShowFeedback($"Perfect EMG Throw! +{finalScore} Points", Color.green);
            }
            else
            {
                ShowFeedback($"Good Shot! +{finalScore} Point", Color.green);
            }
            
            score += finalScore;
            
            // Unity 6.2: Enhanced haptic feedback
            if (useHapticFeedback)
            {
                TriggerHapticFeedback(0.5f, 0.2f);
            }
        }
        else
        {
            ShowFeedback("Wrong Color! Try Again", Color.red);
            
            if (useHapticFeedback)
            {
                TriggerHapticFeedback(0.2f, 0.1f);
            }
        }
        
        UpdateScoreDisplay();
    }
    
    // Added missing method for Wall.cs compatibility
    public void DecrementSphereCount()
    {
        currentSphereCount = Mathf.Max(0, currentSphereCount - 1);
    }
    
    void OnEMGDataUpdate(float intensity, string throwType, int fallTime)
    {
        // Update EMG statistics
        totalEMGThrows++;
        averageIntensity = ((averageIntensity * (totalEMGThrows - 1)) + intensity) / totalEMGThrows;
        
        // Update UI
        if (emgDataText != null)
        {
            string intensityBar = GetIntensityBar(intensity);
            emgDataText.text = $"EMG: {throwType} | {intensityBar} | Avg: {averageIntensity:P0}";
        }
        
        // Log EMG data for debugging
        Debug.Log($"EMG Update - Type: {throwType}, Intensity: {intensity:P0}, Fall Time: {fallTime}ms");
    }
    
    string GetIntensityBar(float intensity)
    {
        int bars = Mathf.RoundToInt(intensity * 10);
        string result = "[";
        for (int i = 0; i < 10; i++)
        {
            result += i < bars ? "█" : "░";
        }
        result += "]";
        return result;
    }
    
    void TriggerHapticFeedback(float amplitude, float duration)
    {
        // Unity 6.2: Improved haptic system
        Debug.Log($"Haptic feedback: {amplitude} amplitude, {duration} duration");
    }
    
    public void OnSphereDestroyed()
    {
        currentSphereCount = Mathf.Max(0, currentSphereCount - 1);
    }
    
    void UpdateScoreDisplay()
    {
        if (scoreText != null)
        {
            scoreText.text = $"Score: {score}";
            
            if (emgIntegrationEnabled && totalEMGThrows > 0)
            {
                scoreText.text += $" | EMG Throws: {totalEMGThrows}";
            }
        }
    }
    
    void ShowInstructions()
    {
        if (instructionText != null)
        {
            string baseInstructions = "Red Spheres → Red Wall | Blue Spheres → Blue Wall";
            if (emgIntegrationEnabled)
            {
                baseInstructions += "\nUse EMG sensor for throw power!";
            }
            instructionText.text = baseInstructions;
        }
    }
    
    void ShowFeedback(string message, Color color)
    {
        if (instructionText != null)
        {
            instructionText.text = message;
            instructionText.color = color;
            
            // Reset after delay
            StartCoroutine(ResetFeedbackText());
        }
    }
    
    System.Collections.IEnumerator ResetFeedbackText()
    {
        yield return new WaitForSeconds(2f);
        if (instructionText != null)
        {
            instructionText.color = Color.white;
            ShowInstructions();
        }
    }
    
    void Update()
    {
        // Unity 6.2: Adaptive frame rate for VR
        if (UnityEngine.XR.XRSettings.enabled)
        {
            Application.targetFrameRate = UnityEngine.XR.XRDevice.refreshRate > 0 ? 
                (int)UnityEngine.XR.XRDevice.refreshRate : 72;
        }
    }
    
    void OnDestroy()
    {
        // Cleanup EMG integration
        if (udpReceiver != null)
        {
            udpReceiver.OnEMGDataReceived -= OnEMGDataUpdate;
        }
    }
}
