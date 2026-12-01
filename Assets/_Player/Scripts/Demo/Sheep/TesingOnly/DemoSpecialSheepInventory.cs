using UnityEngine;



[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerSheepPlacement))]



public sealed class DemoSpecialSheepInventory : MonoBehaviour, ISheepSurfaceRules
{
    [SerializeField] private PlaceableSheep demoPrefab;


    // False = floors and gentle slops, On = walls and ceilings too
    // !!!Surface MUST be in the player's placement layers!!!
    [SerializeField] private bool allowWallsAndCeilings;


    // The Y component of a surface normal @45 degs
    private const float MinimumGroundNormalY = 0.7071068f;


    private PlayerSheepPlacement placement;
    private PlaceableSheep deployedSheep;



    private void Awake()
    {
        placement = GetComponent<PlayerSheepPlacement>();
    }



    /// <summary>Spawns and attaches a demo sheep if the carry slot is empty.</summary>
    /// <returns>True if the sheep is successfully called and held.</returns>
    public bool TryCall()
    {
        // Only one demo sheep exists at a time. Calling also requires
        // an empty carry slot
        if (demoPrefab == null || deployedSheep != null || !placement.CanHold)
            return false;

        PlaceableSheep sheep = Instantiate(demoPrefab, transform.position, Quaternion.identity);

        // Pass this as the temporary RULE PROVIDER. If a rule is already added,
        // that one will take priority. 
        if (!placement.TryHold(sheep, this))
        {
            //Destroy happens later in the frame, but hides a failure.
            sheep.gameObject.SetActive(false);
            Destroy(sheep.gameObject);
            return false;
        }

        deployedSheep = sheep;
        return true;
    }



    /// <summary>Validates placement based on the surface angle.</summary>
    /// <param name="sheep">The sheep being placed.</param>
    /// <param name="hit">The detected surface.</param>
    /// <returns>True if the surface is permitted.</returns>
    bool ISheepSurfaceRules.AllowsSurface(PlaceableSheep sheep, RaycastHit hit)
    {
        // A flat floor points up with a Y of 1... a wall points sideways with a 
        // Y of 0, toggle lets you test both placement cases.
        return allowWallsAndCeilings || hit.normal.y >= MinimumGroundNormalY;
    }
}
