using UnityEngine;

[RequireComponent(typeof(SheepInstance))]
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(SphereCollider))]
public class AbilityController : MonoBehaviour
{
    private SheepInstance sheepInstance;
    private Rigidbody rb;
    private Collider col;

    // Cached default values in case reset is required
    private float defaultMass;
    private PhysicsMaterial defaultMaterial;

    void Awake()
    {
        sheepInstance = GetComponent<SheepInstance>();
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();

        if (rb != null) defaultMass = rb.mass;
        if (col != null) defaultMaterial = col.material;
    }

    void Start()
    {
        //Specific code for initial spawn behaviour that deviates from the normal sheep 
        //ex. if we want their abilities to be doing something funky

        ApplyMagicToInstance(sheepInstance.definition.ability);
    }

    void InitializeAbility()
    {
        if (sheepInstance == null || sheepInstance.definition == null) return;

        ApplyMagicToInstance(sheepInstance.definition.ability);
        ExecuteAbility(sheepInstance.definition.ability);
    }

    void ApplyMagicToInstance(SheepDefinition.SheepAbility ability)
    {
        switch (ability)
        {
            case SheepDefinition.SheepAbility.Heavy:
                if (rb != null)
                {
                    rb.mass = defaultMass * 2f;
                }
                break;

            case SheepDefinition.SheepAbility.Bouncy:
                if (rb != null)
                {
                    rb.mass = defaultMass * 0.5f;
                    //Can also add custom bouncy material
                }
                break;

            case SheepDefinition.SheepAbility.Magnetic:
                // Setup magnetic configuration
                break;

            case SheepDefinition.SheepAbility.Projectile:
                // Setup projectile constraints and forces
                break;
        }
    }

    // Call this method when the sheep gets picked up / stored in the crook / inventory
    public void OnPickedUp()
    {
        // Disable ability processing while in inventory
        enabled = false;
    }

    // Call this method when the sheep is placed back down into the world
    public void OnPlacedDown()
    {
        enabled = true;
        InitializeAbility();
    }

    #region Ability Specifics
    void ExecuteAbility(SheepDefinition.SheepAbility ability)
    {
        switch (ability)
        {
            case SheepDefinition.SheepAbility.Heavy:
                // Applies downward force when placed in a specific area
                ApplySheepWeight();
                break;

            case SheepDefinition.SheepAbility.Bouncy:
                // Apply a bouncy physics material if available
                ApplyBouncyBody();
                break;

            case SheepDefinition.SheepAbility.Magnetic:
                // Allows sheep to stick to walls  or steep inclines
                ApplyMagneticPull();
                break;

            case SheepDefinition.SheepAbility.Projectile:
                // Allows sheep to shoot projectiles toward designated targets
                ApplyShoot();
                break;
        }
    }


    void ApplySheepWeight()
    {
        //Heavy Sheep ability
        rb.useGravity = true;

    }


    void ApplyBouncyBody()
    {
        //Bouncy Sheep ability
    }

    void ApplyMagneticPull()
    {
        //Magnetic Sheep ability
    }

    void ApplyShoot()
    {
        //Projectile sheep ability
    }

    #endregion

}