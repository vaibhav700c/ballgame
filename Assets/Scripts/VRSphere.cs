using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable))]
public class VRSphere : MonoBehaviour
{
    [Header("Physics Settings")]
    public float throwMultiplier = 1.5f;
    public float maxThrowForce = 20f;
    public float bounceForce = 0.7f;
    
    [Header("Unity 6.2 Features")]
    public bool enableAdvancedPhysics = true;
    public bool enableHandTracking = true;
    
    [Header("EMG Integration")]
    public bool useEMGControl = true;
    public float emgIntensityMultiplier = 2f;
    public float minEMGThrowForce = 2f;
    
    [Header("Audio")]
    public AudioClip grabSound;
    public AudioClip throwSound;
    public AudioClip bounceSound;
    
    private Rigidbody rb;
    private UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable grabInteractable;
    private Vector3 lastPosition;
    private Vector3 velocity;
    private AudioSource audioSource;
    private GameManager gameManager;
    private UDPReceiver udpReceiver;
    
    void Start()
    {
        SetupComponents();
        SetupPhysics();
        SetupInteraction();
        SetupAudio();
    }
    
    void SetupComponents()
    {
        rb = GetComponent<Rigidbody>();
        grabInteractable = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        gameManager = FindFirstObjectByType<GameManager>();
        
        // Find UDP receiver for EMG integration
        udpReceiver = FindFirstObjectByType<UDPReceiver>();
        if (udpReceiver == null && useEMGControl)
        {
            Debug.LogWarning("UDPReceiver not found! EMG control disabled.");
            useEMGControl = false;
        }
        
        if (grabInteractable == null)
        {
            grabInteractable = gameObject.AddComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        }
    }
    
    void SetupPhysics()
    {
        // Unity 6.2: Enhanced physics settings
        rb.mass = 0.1f;
        rb.linearDamping = 0.3f;
        rb.angularDamping = 0.8f;
        rb.useGravity = true;
        
        // Unity 6.2: New interpolation options
        if (enableAdvancedPhysics)
        {
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }
        
        // Add physics materials for better bouncing
        PhysicsMaterial sphereMaterial = new PhysicsMaterial("SphereMaterial");
        sphereMaterial.bounciness = bounceForce;
        sphereMaterial.dynamicFriction = 0.3f;
        sphereMaterial.staticFriction = 0.3f;
        
        GetComponent<SphereCollider>().material = sphereMaterial;
    }
    
    void SetupInteraction()
    {
        // Unity 6.2: Simplified grab interaction settings
        grabInteractable.throwOnDetach = true;
        grabInteractable.throwSmoothingDuration = 0.25f;
        grabInteractable.throwVelocityScale = throwMultiplier;
        grabInteractable.throwAngularVelocityScale = 0.5f;
        
        // Unity 6.2: Event system
        grabInteractable.selectEntered.AddListener(OnGrabbed);
        grabInteractable.selectExited.AddListener(OnReleased);
        grabInteractable.hoverEntered.AddListener(OnHoverEnter);
        grabInteractable.hoverExited.AddListener(OnHoverExit);
    }
    
    void SetupAudio()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.volume = 0.7f;
        audioSource.spatialBlend = 1.0f;
        audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
        audioSource.maxDistance = 10f;
    }
    
    void Update()
    {
        // Track velocity when being held
        if (grabInteractable.isSelected)
        {
            velocity = (transform.position - lastPosition) / Time.deltaTime;
            lastPosition = transform.position;
        }
    }
    
    void OnGrabbed(SelectEnterEventArgs args)
    {
        lastPosition = transform.position;
        
        // Play grab sound
        if (grabSound && audioSource)
        {
            audioSource.PlayOneShot(grabSound);
        }
        
        // Unity 6.2: Enhanced haptic feedback
        if (args.interactorObject is UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInputInteractor controllerInteractor)
        {
            controllerInteractor.SendHapticImpulse(0.3f, 0.1f);
        }
        
        AddGrabEffect();
    }
    
    void OnReleased(SelectExitEventArgs args)
    {
        Vector3 throwVelocity;
        
        if (useEMGControl && udpReceiver != null && udpReceiver.currentIntensity > 0f)
        {
            // Use EMG intensity for throw force
            float emgIntensity = udpReceiver.currentIntensity;
            
            // Calculate throw direction
            Vector3 throwDirection = velocity.normalized;
            if (throwDirection.magnitude < 0.1f)
            {
                throwDirection = (Camera.main.transform.forward + Vector3.up * 0.3f).normalized;
            }
            
            // Apply EMG intensity to throw force
            float emgThrowForce = Mathf.Lerp(minEMGThrowForce, maxThrowForce, emgIntensity) * emgIntensityMultiplier;
            throwVelocity = throwDirection * emgThrowForce;
            
            Debug.Log($"EMG Throw: Intensity {emgIntensity:F2} | Force: {emgThrowForce:F1} | Type: {udpReceiver.lastThrowType}");
            
            ShowEMGFeedback(emgIntensity, udpReceiver.lastThrowType);
        }
        else
        {
            // Fallback to normal VR throw physics
            throwVelocity = velocity * throwMultiplier;
            
            if (throwVelocity.magnitude > maxThrowForce)
            {
                throwVelocity = throwVelocity.normalized * maxThrowForce;
            }
        }
        
        rb.linearVelocity = throwVelocity;
        
        // Play throw sound
        if (throwSound && audioSource)
        {
            audioSource.PlayOneShot(throwSound);
        }
        
        // Haptic feedback on release
        if (args.interactorObject is UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInputInteractor controllerInteractor)
        {
            controllerInteractor.SendHapticImpulse(0.2f, 0.05f);
        }
        
        RemoveGrabEffect();
    }
    
    void OnHoverEnter(HoverEnterEventArgs args)
    {
        AddHoverEffect();
    }
    
    void OnHoverExit(HoverExitEventArgs args)
    {
        RemoveHoverEffect();
    }
    
    void OnCollisionEnter(Collision collision)
    {
        // Play bounce sound on impact
        if (bounceSound && audioSource && collision.relativeVelocity.magnitude > 2f)
        {
            float volume = Mathf.Clamp01(collision.relativeVelocity.magnitude / 10f);
            audioSource.PlayOneShot(bounceSound, volume);
        }
    }
    
    void ShowEMGFeedback(float intensity, string throwType)
    {
        GameObject feedbackObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        feedbackObj.transform.position = transform.position;
        feedbackObj.transform.localScale = Vector3.one * (0.1f + intensity * 0.3f);
        
        Destroy(feedbackObj.GetComponent<Collider>());
        
        Renderer feedbackRenderer = feedbackObj.GetComponent<Renderer>();
        Color feedbackColor = throwType == "Fast" ? Color.yellow : Color.cyan;
        feedbackColor.a = 0.7f;
        
        Material feedbackMat = new Material(feedbackRenderer.material);
        feedbackMat.color = feedbackColor;
        feedbackRenderer.material = feedbackMat;
        
        StartCoroutine(AnimateFeedback(feedbackObj));
        Destroy(feedbackObj, 2f);
    }
    
    System.Collections.IEnumerator AnimateFeedback(GameObject feedbackObj)
    {
        Vector3 startPos = feedbackObj.transform.position;
        float duration = 2f;
        float elapsed = 0f;
        
        while (elapsed < duration && feedbackObj != null)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / duration;
            
            feedbackObj.transform.position = startPos + Vector3.up * progress * 2f;
            
            Renderer renderer = feedbackObj.GetComponent<Renderer>();
            if (renderer != null)
            {
                Color color = renderer.material.color;
                color.a = Mathf.Lerp(0.7f, 0f, progress);
                renderer.material.color = color;
            }
            
            yield return null;
        }
    }
    
    void AddGrabEffect()
    {
        Renderer renderer = GetComponent<Renderer>();
        if (renderer != null)
        {
            Material mat = renderer.material;
            mat.SetColor("_EmissionColor", mat.color * 0.3f);
        }
    }
    
    void RemoveGrabEffect()
    {
        Renderer renderer = GetComponent<Renderer>();
        if (renderer != null)
        {
            Material mat = renderer.material;
            mat.SetColor("_EmissionColor", Color.black);
        }
    }
    
    void AddHoverEffect()
    {
        transform.localScale *= 1.05f;
    }
    
    void RemoveHoverEffect()
    {
        transform.localScale /= 1.05f;
    }
    
    void OnDestroy()
    {
        if (gameManager != null)
        {
            gameManager.OnSphereDestroyed();
        }
        
        if (grabInteractable != null)
        {
            grabInteractable.selectEntered.RemoveListener(OnGrabbed);
            grabInteractable.selectExited.RemoveListener(OnReleased);
            grabInteractable.hoverEntered.RemoveListener(OnHoverEnter);
            grabInteractable.hoverExited.RemoveListener(OnHoverExit);
        }
    }
} 
