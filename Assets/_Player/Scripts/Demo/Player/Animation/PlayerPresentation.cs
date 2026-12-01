using UnityEngine;



[DefaultExecutionOrder(10)]
[DisallowMultipleComponent]
[RequireComponent(typeof(Animator), typeof(PlayerMovement), typeof(PlayerSheepPlacement))]



public sealed class PlayerPresentation : MonoBehaviour
{
    //THIS MUST MATCH THE "VisualState" CONDITION IN player.controller!!!!
    private enum Pose
    {
        Idle = 0,
        Walk = 1,
        Jump = 2,
        Holding = 3,
        Sprint = 4,
        Die = 5,
    }

    private const float MinimumWalkSpeed = 0.1f;

    // Converts parameter name to an ID
    private static readonly int VisualState = Animator.StringToHash("VisualState");

    private Animator animator;
    private PlayerMovement movement;
    private PlayerSheepPlacement sheepPlacement;


    private bool isSprinting;
    private bool isDead;
    private int lastPose;



    private void Awake()
    {
        // Find the three components in Player
        animator = GetComponent<Animator>();
        movement = GetComponent<PlayerMovement>();
        sheepPlacement = GetComponent<PlayerSheepPlacement>();
    }



    private void OnEnable()
    {
        // Forces first update to send the current pose.
        lastPose = -1;
    }



    private void Update()
    {
        int nextPose = (int)ChoosePose();

        if (nextPose == lastPose)
            return;

        // Send a new value only when the pose changes.
        animator.SetInteger(VisualState, nextPose);
        lastPose = nextPose;
    }



    private Pose ChoosePose()
    {
        if (isDead)
            return Pose.Die;

        // Keep showing the sheep while the player walks or jumps with it.
        if (sheepPlacement.IsHoldingSheep)
            return Pose.Holding;

        // Use the moveent result so the pose lasts until landing
        if (movement.State == PlayerMovement.LocomotionState.Airborne)
            return Pose.Jump;

        // Use actual speed after collisions
        if (movement.PlanarSpeed < MinimumWalkSpeed)
            return Pose.Idle;

        return isSprinting ? Pose.Sprint : Pose.Walk;
    }



    public void SetSprinting(bool sprinting)
    {
        isSprinting = sprinting;
    }



    // The health system passes true on death and false on respawn.
    public void SetDeath(bool dead)
    {
        isDead = dead;
    }

}
