using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

[RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
public abstract class Enemy : MonoBehaviour
{
    // Refer to this list once animations are implemented
    public enum EnemyState
    {
        Idle,
        Patrol, 
        Alerted,
        Attack,
        Flee,
        ReturnHome
    }

    [Header("Home + Radius")]
    [SerializeField] private Vector3 homePosition = Vector3.zero;
    [SerializeField, Min(0.0f)] private float wanderRadius = 3f;

    [Header("Walk Speed + Alert Radius")]
    [SerializeField, Min(1.0f)] private float speed = 5f;
    [SerializeField, Min(0.0f)] private float alertRadius = 5f;

    [Header("Attacking")]
    [SerializeField, Min(1)] private int attackCount = 1;
    [SerializeField, Min(0.0f)] private float cooldownTimer = 3f;

    [Header("Debug")]
    [SerializeField] private bool togglePatrol = true;
    [SerializeField] private bool toggleAlert = true;



    // Any timers that will be used have to be initialized like so
    // Afterwards, run 'variable.Tick(Time.deltaTime)' in an update loop
    protected Timer patrolDelay = new Timer();
    protected Timer attackCooldown = new Timer();



    // Used for patrolling + directional attacks
    // These cases should never overlap with each other and are overwritten in their respective states
    private Vector2 targetPoint;
    private GameObject targetSheep;
    private float turnSpeed = 180f;



    // Read-only variable 
    private EnemyState _state = EnemyState.Idle;
    public EnemyState State 
    { 
        get => _state; 
        private set
        {
            if (_state == value) return;
            _state = value;
            StateChanged?.Invoke(_state);
        }
    } 

    public event Action<EnemyState> StateChanged;

    protected BoxCollider bc;
    protected Rigidbody rb;
    private GameObject playerObject;



    void OnValidate()
    {
        if (float.IsNaN(homePosition.sqrMagnitude) || float.IsInfinity(homePosition.sqrMagnitude)) {
            Debug.LogWarning($"homePosition on {gameObject.name} cannot be NaN or Infinity! Resetting to default (0, 0, 0)...");
            homePosition = Vector3.zero;
        }
    }

    protected virtual void Awake()
    {
        bc = GetComponent<BoxCollider>();
        rb = GetComponent<Rigidbody>();

        // There may be a better way to check if the player exists
        PlayerMovement player = FindAnyObjectByType<PlayerMovement>();

        if (player == null)
        {
            throw new NullReferenceException($"{gameObject.name} is attempting to find PlayerMovement script but couldn't find one! Make sure PlayerMovement is assigned to the Player GameObject.");
        }

        playerObject = player.gameObject;

        // Enemies always spawn at their Home coordinates
        // ALWAYS MAKE SURE THIS IS SET
        transform.position = homePosition; 
        transform.rotation = Quaternion.identity;
    }



    #region Helper Functions
    /// <summary>
    /// Smoothly rotates obj1 towards obj2 along the horizontal plane.
    /// </summary>
    /// <param name="obj1Position">The first object's transform.position.</param>
    /// <param name="obj2Position">The second object's transform.position.</param>
    /// <param name="turnSpeed">The speed at which rotation will occur at.</param>
    /// <returns>The updated rotation towards obj2.</returns>
    protected Quaternion RotateTowardsObject(Vector3 obj1Position, Vector3 obj2Position, float turnSpeed)
    {
        Vector3 direction = obj2Position - obj1Position;
        direction.y = 0;

        if (direction != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            return Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
        }
        return transform.rotation;
    }



    protected void RollRandomSheep()
    {
        // Replace with a proper GameObject check later, this is just for the demo
        GameObject[] sheepGroup = GameObject.FindGameObjectsWithTag("SheepTEMP");
        targetSheep = sheepGroup.Length > 0 ? sheepGroup[Random.Range(0, sheepGroup.Length)] : null;
    }
    #endregion



    /// <summary>
    /// Enemy becomes stationary for 2 seconds. 
    /// If the player enters its detection radius, switch to Alerted state.
    /// Otherwise, switch to Patrol state after timer has finished.
    /// </summary>
    protected virtual void Idle()
    {
        if (toggleAlert == true && Vector3.Distance(transform.position, playerObject.transform.position) <= alertRadius)
        {
            State = EnemyState.Alerted;
            return;
        }

        if (!patrolDelay.IsRunning && togglePatrol == true)
        {
            Vector2 randomCircle = Random.insideUnitCircle * wanderRadius;

            float radiusX = homePosition.x + randomCircle.x;
            float radiusZ = homePosition.z + randomCircle.y;

            targetPoint = new Vector2(radiusX, radiusZ);
            State = EnemyState.Patrol;
        }
    }



    /// <summary>
    /// Enemy chooses a target location, then walks towards it while rotating their angle to match.
    /// If the player enters its detection range, switch to Alerted state.
    /// </summary>
    protected virtual void Patrol()
    {        
        //Switches to Alerted state if Player is within alertRadius
        if (toggleAlert == true && Vector3.Distance(transform.position, playerObject.transform.position) <= alertRadius)
        {
            State = EnemyState.Alerted;
            return;
        }

        // Moves towards targetPosition
        Vector3 targetPosition = new Vector3(targetPoint.x, transform.position.y, targetPoint.y);
        transform.position = Vector3.MoveTowards(transform.position, targetPosition, speed * Time.deltaTime);

        // Rotates towards targetPosition
        transform.rotation = RotateTowardsObject(transform.position, targetPosition, turnSpeed);

        if (Vector3.Distance(transform.position, targetPosition) <= 0.1f)
        {
            float delay = Random.Range(1f, 3f);
            patrolDelay.Start(delay);
            State = EnemyState.Idle;
        }
    }



    #region temporary alert coroutine
    // Created this coroutine since proper combat isn't needed until the end of the 3rd term
    // (according to the spreadsheet at least)

    private Coroutine tempCoroutine;
    private IEnumerator TemporaryCoroutine()
    {
        yield return new WaitForSeconds(3f);
        State = EnemyState.Attack;

        tempCoroutine = null;
    }
    #endregion



    /// <summary>
    /// Transition state to combat.
    /// </summary>
    protected virtual void Alerted()
    {
        // Change game state to combat here
        // Somewhat reliant on animations to continue
        transform.rotation = RotateTowardsObject(transform.position, playerObject.transform.position, turnSpeed);

        if (tempCoroutine == null)
            tempCoroutine = StartCoroutine(TemporaryCoroutine());
    }



    /// <summary>
    /// Initiates an attack.
    /// Must be overriden by child classes for attacks to function.
    /// </summary>
    /// <returns> Whether or not the attack has finished.</returns>
    protected abstract bool InitiateAttack();



    /// <summary>
    /// Enemy rolls a new sheep target, then initiates its attack, then goes on cooldown.
    /// Every attack decreases attackCount by 1 until it reaches 0, where it switches to Flee state.
    /// If all sheep have been scared off, switch to ReturnHome state and exit combat.
    /// </summary>
    protected void Attack()
    {
        if (attackCooldown.IsRunning) return; 

        if (!targetSheep)
        {
            RollRandomSheep();
            if (!targetSheep)
            {
                State = EnemyState.ReturnHome;
                return;
            }
        }

        if (attackCount <= 0)
        {
            State = EnemyState.Flee;
            return;
        }

        transform.rotation = RotateTowardsObject(transform.position, targetSheep.transform.position, turnSpeed);

        if (InitiateAttack())
        {
            attackCooldown.Start(cooldownTimer);
            attackCount -= 1;

            targetSheep = null;
        }
    }



    /// <summary>
    /// Transition state after the enemy has been defeated.
    /// Switches out of combat and deletes the gameObject once this action has been completed.
    /// </summary>
    protected virtual void Flee()
    {
        // Change game state to combat here
        // Reliant on animations to continue

        Destroy(gameObject, 3f);
    }


    /// <summary>
    /// Transition state after all sheep have been scared off.
    /// Switches out of combat and walks the enemy to its home position.
    /// Switches to Idle state once movement has completed.
    /// </summary>
    protected virtual void ReturnHome()
    {
        Vector3 targetPosition = new Vector3(homePosition.x, transform.position.y, homePosition.z);
        transform.position = Vector3.MoveTowards(transform.position, targetPosition, speed * Time.deltaTime);
        transform.rotation = RotateTowardsObject(transform.position, targetPosition, turnSpeed);

        if (Vector3.Distance(transform.position, targetPosition) <= 0.1f)
        {
            float delay = Random.Range(1f, 3f);
            patrolDelay.Start(delay);
            State = EnemyState.Idle;
        }
    }


    /// <summary>
    /// Handles enemy states and timers.
    /// </summary>
    protected virtual void Update()
    {
        switch (State)
        {
            case EnemyState.Idle:
                Idle();
                break;
            case EnemyState.Patrol:
                Patrol();
                break;
            case EnemyState.Alerted:
                Alerted();
                break;
            case EnemyState.Attack:
                Attack();
                break;
            case EnemyState.Flee:
                Flee();
                break;
            case EnemyState.ReturnHome:
                ReturnHome();
                break;
        }

        Debug.Log(State);

        // This is here to maunally decrease each timer
        patrolDelay.Tick(Time.deltaTime);
        attackCooldown.Tick(Time.deltaTime);
    }
}