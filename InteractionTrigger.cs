using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A trigger zone that fires actions when the player enters it: spawn enemies,
/// open doors, play audio, reveal objects.
///
/// SETUP
///  1. GameObject -> Create Empty, name it e.g. "Trigger_CaveEntrance".
///  2. Add a Box Collider and check "Is Trigger". Scale it to cover the area.
///  3. Add this script and configure the actions below.
///  4. Keep the object NOT static, and give it a distinctive name so it is easy
///     to find in the Hierarchy later.
///
/// Tip: turn on Gizmos in the Scene view to see the zone drawn in yellow.
/// </summary>
[RequireComponent(typeof(Collider))]
public class InteractionTrigger : MonoBehaviour
{
    [Header("Activation Rules")]
    [Tooltip("Only colliders with this tag fire the trigger. Leave empty to allow anything.")]
    [SerializeField] private string requiredTag = "Player";

    [Tooltip("Fires once, then disables itself.")]
    [SerializeField] private bool oneTimeOnly = true;

    [Tooltip("For repeatable triggers, minimum seconds between activations.")]
    [SerializeField] private float cooldown = 2f;

    [Tooltip("Delay in seconds between entering the zone and the actions firing.")]
    [SerializeField] private float activationDelay = 0f;

    [Header("Action: Spawning")]
    [Tooltip("Prefabs to spawn (enemies, effects, items).")]
    [SerializeField] private GameObject[] prefabsToSpawn;

    [Tooltip("Where to spawn them. If empty, spawns at this trigger's position.")]
    [SerializeField] private Transform[] spawnPoints;

    [Header("Action: Audio")]
    [SerializeField] private AudioClip soundToPlay;
    [SerializeField, Range(0f, 1f)] private float soundVolume = 1f;

    [Header("Action: Objects")]
    [Tooltip("Objects switched ON when the trigger fires (doors, lights, enemies already in scene).")]
    [SerializeField] private GameObject[] objectsToEnable;

    [Tooltip("Objects switched OFF when the trigger fires (barriers, hint text).")]
    [SerializeField] private GameObject[] objectsToDisable;

    [Header("Action: Animation")]
    [Tooltip("Animator to play a trigger on, e.g. a door opening.")]
    [SerializeField] private Animator targetAnimator;
    [SerializeField] private string animatorTriggerName = "Open";

    [Header("Events")]
    [Tooltip("Anything else you want to happen. Wire up in the Inspector.")]
    public UnityEvent OnTriggerFired;

    [Header("Debug")]
    [SerializeField] private Color gizmoColor = new Color(1f, 0.92f, 0.2f, 0.3f);

    private bool hasFired;
    private float lastFireTime = -999f;

    private void Reset()
    {
        // Auto-configure the collider as a trigger when the component is added.
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (oneTimeOnly && hasFired) return;
        if (Time.time - lastFireTime < cooldown) return;

        bool valid = string.IsNullOrEmpty(requiredTag)
                     || other.CompareTag(requiredTag)
                     || (other.transform.root != null && other.transform.root.CompareTag(requiredTag));

        if (!valid) return;

        lastFireTime = Time.time;

        if (activationDelay > 0f)
            StartCoroutine(FireAfterDelay());
        else
            Fire();
    }

    private IEnumerator FireAfterDelay()
    {
        yield return new WaitForSeconds(activationDelay);
        Fire();
    }

    /// <summary>Runs all configured actions. Public so it can be called manually.</summary>
    public void Fire()
    {
        hasFired = true;

        SpawnPrefabs();

        if (soundToPlay != null)
            AudioSource.PlayClipAtPoint(soundToPlay, transform.position, soundVolume);

        foreach (var go in objectsToEnable)
            if (go != null) go.SetActive(true);

        foreach (var go in objectsToDisable)
            if (go != null) go.SetActive(false);

        if (targetAnimator != null && !string.IsNullOrEmpty(animatorTriggerName))
            targetAnimator.SetTrigger(animatorTriggerName);

        OnTriggerFired?.Invoke();

        Debug.Log($"[InteractionTrigger] '{name}' fired.");

        if (oneTimeOnly)
            gameObject.SetActive(false);
    }

    private void SpawnPrefabs()
    {
        if (prefabsToSpawn == null || prefabsToSpawn.Length == 0) return;

        for (int i = 0; i < prefabsToSpawn.Length; i++)
        {
            if (prefabsToSpawn[i] == null) continue;

            Transform point = (spawnPoints != null && spawnPoints.Length > 0)
                ? spawnPoints[i % spawnPoints.Length]
                : transform;

            Instantiate(prefabsToSpawn[i], point.position, point.rotation);
        }
    }

    /// <summary>Allows a one-time trigger to be used again (for testing).</summary>
    public void ResetTrigger()
    {
        hasFired = false;
        lastFireTime = -999f;
        gameObject.SetActive(true);
    }

    private void OnDrawGizmos()
    {
        var col = GetComponent<Collider>();
        if (col == null) return;

        Gizmos.color = gizmoColor;
        Gizmos.matrix = transform.localToWorldMatrix;

        if (col is BoxCollider box)
            Gizmos.DrawCube(box.center, box.size);
        else if (col is SphereCollider sphere)
            Gizmos.DrawSphere(sphere.center, sphere.radius);
    }
}
