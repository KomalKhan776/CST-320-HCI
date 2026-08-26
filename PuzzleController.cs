using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Watches a group of PuzzleElements and fires OnPuzzleSolved when the win
/// condition is met. This is the "link puzzle elements together" step.
///
/// SETUP
///  1. Create an empty GameObject named e.g. "Puzzle_RunicDoor" and add this script.
///  2. Drag every PuzzleElement that belongs to the puzzle into the Elements list.
///  3. Choose a Solve Condition:
///       AllActive       - every element must be on at the same time (pressure plates).
///       CorrectSequence - elements must be activated in list order (rune buttons).
///  4. Hook OnPuzzleSolved to whatever the reward is: open a door (Animator),
///     enable a collectible, play audio, etc.
/// </summary>
public class PuzzleController : MonoBehaviour
{
    public enum SolveCondition
    {
        AllActive,
        CorrectSequence
    }

    [Header("Puzzle Setup")]
    [SerializeField] private SolveCondition solveCondition = SolveCondition.AllActive;

    [Tooltip("For CorrectSequence mode, the order here IS the required order.")]
    [SerializeField] private List<PuzzleElement> elements = new List<PuzzleElement>();

    [Tooltip("Puzzle can only be solved once.")]
    [SerializeField] private bool solveOnce = true;

    [Tooltip("In sequence mode, a wrong activation resets progress and fires OnPuzzleFailed.")]
    [SerializeField] private bool resetOnMistake = true;

    [Header("Feedback")]
    [SerializeField] private AudioClip solvedSound;

    [Header("Events")]
    public UnityEvent OnPuzzleSolved;
    public UnityEvent OnPuzzleFailed;

    public bool IsSolved { get; private set; }

    private int sequenceIndex;

    private void OnEnable()
    {
        // Subscribe to each element so the controller re-checks whenever anything changes.
        for (int i = 0; i < elements.Count; i++)
        {
            if (elements[i] == null)
            {
                Debug.LogWarning($"[PuzzleController] Element slot {i} on '{name}' is empty.", this);
                continue;
            }

            int captured = i; // capture the index for the sequence check
            elements[i].OnActivated.AddListener(() => HandleActivation(captured));
            elements[i].OnDeactivated.AddListener(CheckSolved);
        }
    }

    private void HandleActivation(int index)
    {
        if (IsSolved && solveOnce) return;

        if (solveCondition == SolveCondition.CorrectSequence)
        {
            if (index == sequenceIndex)
            {
                sequenceIndex++;
                if (sequenceIndex >= elements.Count)
                    Solve();
            }
            else if (resetOnMistake)
            {
                Debug.Log($"[PuzzleController] Wrong order on '{name}'. Resetting.");
                sequenceIndex = 0;
                foreach (var e in elements)
                    if (e != null) e.ResetElement();

                OnPuzzleFailed?.Invoke();
            }
        }
        else
        {
            CheckSolved();
        }
    }

    private void CheckSolved()
    {
        if (IsSolved && solveOnce) return;
        if (solveCondition != SolveCondition.AllActive) return;

        foreach (var e in elements)
        {
            if (e == null || !e.IsActive)
                return; // not solved yet
        }

        Solve();
    }

    private void Solve()
    {
        IsSolved = true;

        if (solvedSound != null)
            AudioSource.PlayClipAtPoint(solvedSound, transform.position);

        Debug.Log($"[PuzzleController] Puzzle '{name}' solved.");
        OnPuzzleSolved?.Invoke();
    }

    /// <summary>Resets the whole puzzle. Useful for testing or repeatable puzzles.</summary>
    public void ResetPuzzle()
    {
        IsSolved = false;
        sequenceIndex = 0;
        foreach (var e in elements)
            if (e != null) e.ResetElement();
    }
}
