using System.Collections.Generic;
using UnityEngine;

/**
 * PlayerHerd
 *
 * Sits on the player and keeps track of the player's herd of sheep.
 *
 * Right now it does two jobs:
 *   1. Counts how many sheep are in the herd.
 *   2. Finds every sheep standing inside the player's interaction range.
 *
 * Setup:
 *   - Add this component to the player.
 *   - Every sheep needs a SheepCarriable component on its root object and a
 *     (non-trigger) collider somewhere on itself or its children.
 *   - Set Sheep Layer Mask to the layer the sheep are on. The project has no
 *     "Sheep" layer yet, so "Everything" works for now. The search still only
 *     returns sheep, it just has to look at more colliders to find them.
 *
 * Example use from another script on the player:
 *
 *   IReadOnlyList<SheepCarriable> nearby = playerHerd.FindSheepInRange();
 *   foreach (SheepCarriable sheep in nearby)
 *   {
 *       // do something with each sheep
 *   }
 */
public class PlayerHerd : MonoBehaviour
{
    // The maximum number of colliders that can be returned by Physics.OverlapSphere.
    private const int MaxOverlapResults = 32;

    [Tooltip("The number of sheep the player starts with. The spawner will spawn this many sheep at the start of the game.")]
    [Min(0)]
    [SerializeField] private int startingSheepCount = 3;

    [Tooltip("The range in which the player can interact with a sheep.")]
    [Min(0)]
    [SerializeField] private float interactionRange = 5f;

    [Tooltip("The range in which the herd will follow the player.")]
    [Min(0)]
    [SerializeField] private float herdFollowRange = 10f;

    [Tooltip("The layer mask for the sheep.")]
    [SerializeField] private LayerMask sheepLayerMask;

    private int herdCount;
    private readonly Collider[] overlapResults = new Collider[MaxOverlapResults];
    private readonly List<SheepCarriable> sheepInRange = new List<SheepCarriable>(MaxOverlapResults);

    /**
     * Set the herd count to the starting sheep count.
     */
    private void Start()
    {
        herdCount = startingSheepCount;
    }

    /**
     * Debug log the number of sheep in range every frame.
     */
    private void Update()
    {
        Debug.Log($"Sheep in range: {FindSheepInRange().Count}");
    }

    /**
     * Add another sheep to the herd.
     */
    public void AddSheep()
    {
        herdCount++;
    }

    /**
     * Remove a sheep from the herd.
     */
    public void RemoveSheep()
    {
        if (herdCount <= 0)
        {
            Debug.LogWarning("Cannot remove sheep from herd. Herd count is already zero.");
            return;
        }
        herdCount--;
    }

    /**
     * Finds every sheep inside the interaction range around the player.
     */
    public IReadOnlyList<SheepCarriable> FindSheepInRange()
    {
        // Clear the list of sheep in range.
        sheepInRange.Clear();

        // OverlapSphereNonAlloc attributes
        // - position: the center of the sphere
        // - radius: the radius of the sphere
        // - results: the array to store the results
        // - layerMask: the layer mask to filter the results
        // - queryTriggerInteraction: whether to include trigger colliders in the results
        int hitCount = Physics.OverlapSphereNonAlloc(
            transform.position,
            interactionRange,
            overlapResults,
            sheepLayerMask,
            QueryTriggerInteraction.Ignore);

        for(int i = 0; i < hitCount; i++)
        {
            SheepCarriable sheep = overlapResults[i].GetComponentInParent<SheepCarriable>();
            
            if (sheep == null)
            {
                continue;
            }

            if (!sheepInRange.Contains(sheep))
            {
                sheepInRange.Add(sheep);
            }
        }
        return sheepInRange;
    }

    /**
     * Draw Gizmos
     */
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, interactionRange);
    }
}
