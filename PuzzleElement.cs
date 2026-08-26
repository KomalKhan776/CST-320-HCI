using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A single interactive puzzle piece: pressure plate, lever, or button.
///
/// SETUP
///  Pressure plate  - flat cube + Box Collider (Is Trigger ON), Activation = Trigger.
///  Lever / button  - add an XR Grab Interactable or XR Simple Interactable, set
///                    Activation = ExternalOnly, then drag this object into the
///                    interactable's "Select Entered" event and choose
///                    PuzzleElement -> Activate() (or Toggle()).
///
/// The OnActivated / OnDeactivated events are how you "link puzzle elements
/// together" - point them at doors, other puzzle elements, or a PuzzleController.
/// </summary>
[DisallowMultipleComponent]
public class PuzzleElement : MonoBehaviour
{
    public enum ActivationMode
    {
        Trigger,        // Activates while something is inside the trigger collider
        ToggleOnTrigger,// Flips state each time something enters
        ExternalOnly    // Only activated by script / UnityEvent (XR interactables)
    }

    [Header("Behaviour")]
    [SerializeField] private ActivationMode activationMode = ActivationMode.Trigger;

    [Tooltip("Once activated, the element can never be deactivated.")]
    [SerializeField] private bool latchWhenActivated = false;

    [Tooltip("Only objects with this tag can activate it. Leave empty to allow anything.")]
    [SerializeField] private string requiredTag = "Player";

    [Header("Visual Feedback")]
    [Tooltip("Object that physically moves when activated (e.g. the plate top).")]
    [SerializeField] private Transform movingPart;
    [SerializeField] private Vector3 activatedOffset = new Vector3(0f, -0.05f, 0f);
    [SerializeField] private float moveSpeed = 6f;

    [Tooltip("Renderer whose emission colour changes with state.")]
    [SerializeField] private Renderer indicatorRenderer;
    [SerializeField] private Color inactiveColor = Color.red;
    [SerializeField] private Color activeColor = Color.green;

    [Header("Audio")]
    [SerializeField] private AudioClip activateSound;
    [SerializeField] private AudioClip deactivateSound;

    [Header("Events")]
    public UnityEvent OnActivated;
    public UnityEvent OnDeactivated;

    /// <summary>Current solved state of this element. Read by PuzzleController.</summary>
    public bool IsActive { get; private set; }

    private Vector3 restPosition;
    private int occupantCount;
    private MaterialPropertyBlock propertyBlock;

    private void Awake()
    {
        if (movingPart != null)
            restPosition = movingPart.localPosition;

        propertyBlock = new MaterialPropertyBlock();
        ApplyIndicatorColor();
    }

    private void Update()
    {
        if (movingPart == null) return;

        Vector3 target = IsActive ? restPosition + activatedOffset : restPosition;
        movingPart.localPosition = Vector3.Lerp(movingPart.localPosition, target, Time.deltaTime * moveSpeed);
    }

    // ---------------------------------------------------------------- triggers

    private void OnTriggerEnter(Collider other)
    {
        if (!IsValidActivator(other)) return;

        occupantCount++;

        if (activationMode == ActivationMode.Trigger)
            Activate();
        else if (activationMode == ActivationMode.ToggleOnTrigger)
            Toggle();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsValidActivator(other)) return;

        occupantCount = Mathf.Max(0, occupantCount - 1);

        if (activationMode == ActivationMode.Trigger && occupantCount == 0)
            Deactivate();
    }

    private bool IsValidActivator(Collider other)
    {
        if (activationMode == ActivationMode.ExternalOnly) return false;
        if (string.IsNullOrEmpty(requiredTag)) return true;
        return other.CompareTag(requiredTag)
               || (other.transform.root != null && other.transform.root.CompareTag(requiredTag));
    }

    // ---------------------------------------------------------------- public API

    /// <summary>Turns the element on. Hook this to an XR interactable's Select Entered event.</summary>
    public void Activate()
    {
        if (IsActive) return;

        IsActive = true;
        ApplyIndicatorColor();
        PlaySound(activateSound);
        OnActivated?.Invoke();
    }

    /// <summary>Turns the element off, unless it is latched.</summary>
    public void Deactivate()
    {
        if (!IsActive || latchWhenActivated) return;

        IsActive = false;
        ApplyIndicatorColor();
        PlaySound(deactivateSound);
        OnDeactivated?.Invoke();
    }

    /// <summary>Flips the current state.</summary>
    public void Toggle()
    {
        if (IsActive) Deactivate();
        else Activate();
    }

    /// <summary>Forces the element back to its starting state (used when resetting a puzzle).</summary>
    public void ResetElement()
    {
        IsActive = false;
        occupantCount = 0;
        ApplyIndicatorColor();
    }

    // ---------------------------------------------------------------- helpers

    private void ApplyIndicatorColor()
    {
        if (indicatorRenderer == null) return;

        Color c = IsActive ? activeColor : inactiveColor;

        // MaterialPropertyBlock avoids creating a new material instance per object,
        // which keeps draw calls and memory down on Quest.
        indicatorRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor("_BaseColor", c);          // URP Lit base colour
        propertyBlock.SetColor("_EmissionColor", c * 2f); // glow, if emission is enabled on the material
        indicatorRenderer.SetPropertyBlock(propertyBlock);
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip != null)
            AudioSource.PlayClipAtPoint(clip, transform.position);
    }
}
