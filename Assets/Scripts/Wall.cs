using UnityEngine;
using System.Collections;

public class Wall : MonoBehaviour
{
    [Header("Wall Configuration")]
    [Tooltip("Set to 'Red' or 'Blue' - must match exactly")]
    public string wallColor = "Red";
    
    [Header("Audio Settings")]
    public AudioClip correctHitSound;
    public AudioClip wrongHitSound;
    [Range(0f, 1f)]
    public float audioVolume = 0.7f;
    
    [Header("Visual Effects")]
    public bool enableFlashEffect = true;
    public float flashDuration = 0.3f;
    
    // Private variables
    private GameManager gameManager;
    private AudioSource audioSource;
    private Renderer wallRenderer;
    private Material originalMaterial;
    
    void Start()
    {
        // Find GameManager in scene
        gameManager = Object.FindFirstObjectByType<GameManager>();
        if (gameManager == null)
        {
            Debug.LogError("Wall: No GameManager found in scene!");
        }
        
        // Get renderer component
        wallRenderer = GetComponent<Renderer>();
        if (wallRenderer != null)
        {
            originalMaterial = wallRenderer.material;
        }
        
        // Setup audio if sounds are provided
        SetupAudio();
        
        // Validate wall color
        ValidateWallColor();
        
        // Ensure collider exists
        ValidateCollider();
    }
    
    void SetupAudio()
    {
        if (correctHitSound != null || wrongHitSound != null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
            
            // Configure audio source
            audioSource.volume = audioVolume;
            audioSource.spatialBlend = 1.0f; // 3D audio
            audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
            audioSource.minDistance = 1f;
            audioSource.maxDistance = 10f;
            audioSource.playOnAwake = false;
        }
    }
    
    void ValidateWallColor()
    {
        if (wallColor != "Red" && wallColor != "Blue")
        {
            Debug.LogWarning($"Wall '{gameObject.name}': wallColor should be 'Red' or 'Blue', current value is '{wallColor}'");
        }
    }
    
    void ValidateCollider()
    {
        Collider wallCollider = GetComponent<Collider>();
        if (wallCollider == null)
        {
            Debug.LogError($"Wall '{gameObject.name}': No Collider component found! Adding BoxCollider.");
            gameObject.AddComponent<BoxCollider>();
        }
    }
    
    void OnCollisionEnter(Collision collision)
    {
        // Check if the colliding object is a sphere with the correct tags
        GameObject collidingObject = collision.gameObject;
        
        if (collidingObject.CompareTag("Red") || collidingObject.CompareTag("Blue"))
        {
            HandleSphereHit(collidingObject);
        }
    }
    
    void OnTriggerEnter(Collider other)
    {
        // Alternative collision detection if using triggers
        if (other.CompareTag("Red") || other.CompareTag("Blue"))
        {
            HandleSphereHit(other.gameObject);
        }
    }
    
    void HandleSphereHit(GameObject sphere)
    {
        if (sphere == null) return;
        
        string sphereColor = sphere.tag;
        bool isCorrectColor = sphereColor.Equals(wallColor);
        
        // Play appropriate sound effect
        PlayHitSound(isCorrectColor);
        
        // Update game score
        if (gameManager != null)
        {
            gameManager.AddScore(isCorrectColor);
        }
        
        // Visual feedback
        if (enableFlashEffect)
        {
            StartCoroutine(FlashWallEffect(isCorrectColor));
        }
        
        // Destroy the sphere
        DestroySphere(sphere);
    }
    
    void PlayHitSound(bool correctHit)
    {
        if (audioSource == null) return;
        
        AudioClip soundToPlay = correctHit ? correctHitSound : wrongHitSound;
        
        if (soundToPlay != null)
        {
            audioSource.PlayOneShot(soundToPlay, audioVolume);
        }
    }
    
    IEnumerator FlashWallEffect(bool correctHit)
    {
        if (wallRenderer == null || originalMaterial == null) yield break;
        
        // Create temporary flash material
        Material flashMaterial = new Material(originalMaterial);
        
        if (correctHit)
        {
            // White flash for correct hit
            flashMaterial.color = Color.white;
        }
        else
        {
            // Dark flash for wrong hit
            flashMaterial.color = Color.black;
        }
        
        // Apply flash material
        wallRenderer.material = flashMaterial;
        
        // Wait for flash duration
        yield return new WaitForSeconds(flashDuration);
        
        // Restore original material
        if (wallRenderer != null)
        {
            wallRenderer.material = originalMaterial;
        }
        
        // Clean up temporary material
        if (flashMaterial != null)
        {
            Destroy(flashMaterial);
        }
    }
    
    void DestroySphere(GameObject sphere)
    {
        // Notify GameManager about sphere destruction
        if (gameManager != null)
        {
            gameManager.DecrementSphereCount();
        }
        
        // Destroy sphere
        Destroy(sphere);
    }
    
    // Public method to change wall color during runtime
    public void SetWallColor(string newColor)
    {
        if (newColor == "Red" || newColor == "Blue")
        {
            wallColor = newColor;
            Debug.Log($"Wall color changed to: {wallColor}");
        }
        else
        {
            Debug.LogWarning($"Invalid wall color: {newColor}. Use 'Red' or 'Blue'");
        }
    }
    
    // Debug method
    void OnDrawGizmos()
    {
        // Draw wall color indicator in scene view
        Gizmos.color = wallColor == "Red" ? Color.red : Color.blue;
        Gizmos.DrawWireCube(transform.position, transform.localScale);
    }
}