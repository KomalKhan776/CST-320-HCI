using System;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A collectible pickup for VR. Works two ways:
///   A) Walk-through / touch collection via a trigger collider (default).
///   B) Grab collection - hook an XR Grab Interactable's "Select Entered" event
///      to the public Collect() method in the Inspector.
///
/// SETUP
///  1. Create a 3D object (sphere, coin, crystal) in the scene.
///  2. Add this script.
///  3. Add a Sphere/Box Collider with "Is Trigger" checked. Make it slightly
///     larger than the mesh so it is easy to touch in VR.
///  4. Tag your XR Origin (or its Main Camera / controllers) as "Player".
///  5. Drag the finished object into Assets/Prefabs to make a prefab, then place
///     multiple instances around the scene.
///
/// NOTE: do NOT mark collectibles as Static - they move and get destroyed.
/// </summary>
[DisallowMultipleComponent]
public class CollectibleItem : MonoBehaviour
{
    [Header("Scoring")]
    [Tooltip("Points added to the running total when collected.")]
    [SerializeField] private int pointsValue = 10;

    [Tooltip("Optional category name, e.g. 'Crystal' or 'Coin'. Useful for quest logic.")]
    [SerializeField] private string itemType = "Crystal";

    [Header("Collection Rules")]
    [Tooltip("Only colliders with this tag can collect the item. Leave empty to allow anything.")]
    [SerializeField] private string playerTag = "Player";

    [Tooltip("Item can only be collected once.")]
    [SerializeField] private bool destroyOnCollect = true;

    [Tooltip("If not destroying, how long before the item reappears (seconds). 0 = never.")]
    [SerializeField] private float respawnDelay = 0f;

    [Header("Feedback")]
    [Tooltip("Sound played at the item's position when collected.")]
    [SerializeField] private AudioClip collectionSound;
    [SerializeField, Range(0f, 1f)] private float soundVolume = 1f;

    [Tooltip("Particle prefab spawned on collection. Destroyed after the lifetime below.")]
    [SerializeField] private GameObject collectionEffect;
    [SerializeField] private float effectLifetime = 3f;

    [Header("Idle Animation")]
    [SerializeField] private bool spin = true;
    [SerializeField] private float spinSpeed = 60f;
    [SerializeField] private bool bob = true;
    [SerializeField] private float bobHeight = 0.15f;
    [SerializeField] private float bobSpeed = 2f;

    [Header("Events")]
    [Tooltip("Extra actions to run on collection - open a door, update UI, etc.")]
    public UnityEvent onCollected;

    private Vector3 startPosition;
    private bool isCollected;

    private void Start()
    {
        startPosition = transform.position;

        // Warn early instead of failing silently during a demo.
        var col = GetComponent<Collider>();
        if (col == null || !col.isTrigger)
            Debug.LogWarning($"[CollectibleItem] '{name}' needs a Collider with 'Is Trigger' enabled.", this);
    }

    private void Update()
    {
        if (isCollected) return;

        if (spin)
            transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);

        if (bob)
        {
            float offset = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            transform.position = startPosition + Vector3.up * offset;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isCollected) return;

        // Accept a hit on the player collider itself or on any child of the XR rig.
        bool isPlayer = string.IsNullOrEmpty(playerTag)
                        || other.CompareTag(playerTag)
                        || (other.transform.root != null && other.transform.root.CompareTag(playerTag));

        if (isPlayer)
            Collect();
    }

    /// <summary>
    /// Collects the item. Public so it can be called from an XR Interactable's
    /// Select Entered event, a UI button, or another script.
    /// </summary>
    public void Collect()
    {
        if (isCollected) return;
        isCollected = true;

        ScoreKeeper.Add(pointsValue, itemType);

        if (collectionSound != null)
            AudioSource.PlayClipAtPoint(collectionSound, transform.position, soundVolume);

        if (collectionEffect != null)
        {
            GameObject fx = Instantiate(collectionEffect, transform.position, Quaternion.identity);
            Destroy(fx, effectLifetime);
        }

        onCollected?.Invoke();

        if (destroyOnCollect)
        {
            Destroy(gameObject);
        }
        else
        {
            SetVisible(false);
            if (respawnDelay > 0f)
                Invoke(nameof(Respawn), respawnDelay);
        }
    }

    private void Respawn()
    {
        isCollected = false;
        transform.position = startPosition;
        SetVisible(true);
    }

    private void SetVisible(bool visible)
    {
        foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = visible;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = visible;
    }
}

/// <summary>
/// Simple global score tracker. Not a MonoBehaviour, so nothing to place in the
/// scene. Subscribe to OnScoreChanged from a UI script to display the total.
/// </summary>
public static class ScoreKeeper
{
    public static int TotalScore { get; private set; }
    public static int ItemsCollected { get; private set; }

    /// <summary>Fired whenever the score changes: (newTotal, itemType).</summary>
    public static event Action<int, string> OnScoreChanged;

    public static void Add(int points, string itemType = "")
    {
        TotalScore += points;
        ItemsCollected++;
        OnScoreChanged?.Invoke(TotalScore, itemType);
        Debug.Log($"[ScoreKeeper] +{points} ({itemType}). Total: {TotalScore} from {ItemsCollected} items.");
    }

    /// <summary>Call when restarting a level - static values survive scene loads.</summary>
    public static void Reset()
    {
        TotalScore = 0;
        ItemsCollected = 0;
        OnScoreChanged?.Invoke(0, "");
    }
}
