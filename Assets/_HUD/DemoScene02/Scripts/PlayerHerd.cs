using System.Collections.Generic;
using UnityEngine;

/**
 * PlayerHerd
 *
 * Sits on the player and keeps track of the player's herd of sheep.
 *
 * Right now it does two jobs:
 *   1. Counts how many sheep are in the herd.
 *   2. Finds every sheep standing inside the player's interaction range,
 *      but only sheep whose type matches one of the prefabs in Sheep Prefabs.
 *
 * Setup:
 *   - Add this component to the player.
 *   - Fill Sheep Prefabs with the sheep prefabs this herd should recognise.
 *     Every prefab needs a SheepInstance component with a SheepDefinition
 *     assigned. A prefab without one is skipped and a warning is logged.
 *   - Every sheep in the scene needs a (non-trigger) collider somewhere on
 *     itself or its children.
 *   - Set Sheep Layer Mask to the layer the sheep are on. The project has no
 *     "Sheep" layer yet, so "Everything" works for now. The search still only
 *     returns matching sheep, it just has to look at more colliders to find them.
 *
 * Example use from another script on the player:
 *
 *   IReadOnlyList<SheepInstance> nearby = playerHerd.FindSheepInRange();
 *   foreach (SheepInstance sheep in nearby)
 *   {
 *       // do something with each sheep, for example sheep.OnInteract();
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

    [Tooltip("The sheep prefabs to use as part of the herd. Only sheep whose SheepDefinition matches one of these prefabs will be found.")]
    [SerializeField] private GameObject[] sheepPrefabs;

    [Tooltip("The layer mask for the sheep.")]
    [SerializeField] private LayerMask sheepLayerMask;

    private int herdCount;
    private readonly Collider[] overlapResults = new Collider[MaxOverlapResults];
    private readonly List<SheepInstance> sheepInRange = new List<SheepInstance>(MaxOverlapResults);

    // The sheep types this herd recognises, read from sheepPrefabs in Awake.
    // A HashSet is used because we only ever ask "is this definition in here?",
    // and a HashSet answers that instantly no matter how many items it holds.
    private readonly HashSet<SheepDefinition> allowedDefinitions = new HashSet<SheepDefinition>();

    /**
     * Build the list of allowed sheep types from the prefabs.
     * This runs in Awake (not Start) so the set is ready before any other
     * script calls FindSheepInRange from its own Start method.
     */
    private void Awake()
    {
        CacheAllowedDefinitions();
    }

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
    public IReadOnlyList<SheepInstance> FindSheepInRange()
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
            SheepInstance sheep = overlapResults[i].GetComponentInParent<SheepInstance>();
            
            if (sheep == null)
            {
                continue;
            }

            if (sheep.definition == null || !allowedDefinitions.Contains(sheep.definition))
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
     * Build the set of allowed sheep types from the prefabs.
     */
    private void CacheAllowedDefinitions()
    {
        allowedDefinitions.Clear();

        if(sheepPrefabs == null || sheepPrefabs.Length == 0)
        {
            Debug.LogWarning("No sheep prefabs assigned to PlayerHerd. No sheep will be recognised.");
            return;
        }

        foreach(GameObject prefab in sheepPrefabs)
        {
            if (prefab == null) continue;

            SheepInstance prefabSheep = prefab.GetComponent<SheepInstance>();

            if (prefabSheep == null)
            {
                Debug.LogWarning($"Sheep prefab {prefab.name} does not have a SheepInstance component. It will be ignored.", this);
                continue;
            }

            if(prefabSheep.definition == null)
            {
                Debug.LogWarning($"Sheep prefab {prefab.name} does not have a SheepDefinition assigned. It will be ignored.", this);
                continue;
            }

            // HashSet.Add returns false if the item was already in the set, so we can use that to detect duplicates.
            allowedDefinitions.Add(prefabSheep.definition);
        }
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
