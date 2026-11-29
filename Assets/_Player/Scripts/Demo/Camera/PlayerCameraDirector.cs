using JetBrains.Annotations;
using System.Data.SqlTypes;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEditor.Timeline;
using UnityEngine;



[DefaultExecutionOrder(100)]
[DisallowMultipleComponent]



public sealed class PlayerCameraDirector : MonoBehaviour
{
    public enum CameraMode
    {
        Exploration,
        Puzzle,
        Combat,
        Recruitment
    }


    [Header("Scene Refrences")]
    [SerializeField] private CinemachineBrain brain;
    [SerializeField] private CharacterController playerBody;
    [SerializeField] private Transform playerFocus;
    [SerializeField] private Transform movementBasis;


    [Header("Cinemachine per Cam View")]
    [SerializeField] private CinemachineCamera exploration;
    [SerializeField] private CinemachineCamera puzzle;
    [SerializeField] private PlayerCombatShot combat;
    [SerializeField] private PlayerRecruitmentShot recruitment;


    [Header("Exporation")]
    [SerializeField, Min(0f)] private float mouseSensitivity = 0.16f;
    [SerializeField, Range(5f, 65f)] private float homePitch = 30f;
    [SerializeField] private bool invertVerticalLook;
    [SerializeField] private bool autoRecenter = true;
    [SerializeField, Min(0f)] private float recenterDelay = 2f;
    [SerializeField, Min(1f)] private float recenterSpeed = 65f;


    [Header("Puzzle")]
    [SerializeField, Min(0.05f)] private float puzzleTurnTime = 0.35f;
    [SerializeField, Min(0f)] private float puzzleFacingHold = 0.32f;


    private const float MinPitch = 5f;
    private const float MaxPitch = 65f;
    private const int LivePriority = 100;
    private const int StandbyPriority = -10;


    private Camera outputCamera;
    private CinemachineOrbitalFollow orbit;
    private CinemachineCamera selectedCamera;
    private CinemachineBrain.UpdateMethods previousUpdateMethod;
    private CinemachineBrain.BrainUpdateMethods previousBlendUpdateMethod;
    private CinemachineBrain.LensModeOverrideSettings previousLensSettings;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;
    private bool ready;


    private Vector2 lookDelta;
    private bool moving;
    private bool inspectHeld;
    private bool toggleLock;
    private bool angleLocked;
    private bool sheepAim;
    private bool interfaceOpen;
    private bool cursorPolicyApplied;
    private bool wantedCursorLock;
    private bool wantedCursorVisible;
    private bool skipNextLook;
    private float idleTime;
    private bool recenterStarted;
    private float recenterYaw;


    private PuzzleCameraRoom room;
    private Transform currentRoomPose;
    private Transform facingCandidate;
    private Transform requestedWallPose;
    private Transform activeWallPose;
    private float candidateTime;


    private Transform Arena => combat != null ? combat.Arena : null;
    private bool RecruitPlaying => recruitment != null && recruitment.IsPlaying;


    // Events in the game set context. The camera director decides which rig is live.
    public CameraMode Mode
    {
        get
        {
            if (Arena != null) return CameraMode.Combat;
            if (RecruitPlaying) return CameraMode.Recruitment;
            if (room != null) return CameraMode.Puzzle;
            return CameraMode.Exploration;
        }
    }


    public bool IsAngleLocked => angleLocked;


    // Player Movement!!!
    // The normal motor can read this and pass zero movement during the shot
    // or combat. The combat minigame will have its own up/down controller.
    public bool AllowsFreeMovement => !ready || !isActiveAndEnabled 
        || (!interfaceOpen && !RecruitPlaying && Arena == null);


    // Sheep!!!
    // Use this in the exisiting pointer adapter before it sends a click or ray.
    public bool CanUseSheepPointer
    {
        get
        {
            bool usePointer = Mode == CameraMode.Puzzle || (Mode == CameraMode.Exploration 
                && (sheepAim || inspectHeld));
            return ready && isActiveAndEnabled && Application.isFocused && !interfaceOpen 
                && Cursor.lockState == CursorLockMode.None && usePointer && IsSettled(selectedCamera);
        }
    }


    // Combat!!
    // The encounter can wait on this before beginning its first enemy wind-up.
    public bool IsCombatViewReady => Arena != null && IsSettled(combat.Rig) 
        && outputCamera.orthographic == combat.UsesOrthographic;


    //Lets the encounter wait for reframe to finish before it begins the next wind-up.
    public bool IsCombatReframeSettled => IsCombatViewReady && combat.IsFramedFor(outputCamera.aspect);


    // Puzzle!!
    // A room can checkthis before asking the player to take the first jump.
    public bool IsWallViewReady => room != null && requestedWallPose != null 
        && activeWallPose == requestedWallPose && IsSettled(puzzle) 
        && Vector3.SqrMagnitude(puzzle.transform.position - activeWallPose.position) < 0.0025f &&
        Quaternion.Angle(puzzle.transform.rotation, activeWallPose.rotation) < 1f;


    private bool Grounded => playerBody.isGrounded;



    private void Awake()
    {
        outputCamera = brain != null ? brain.GetComponent<Camera>() : null;

        if (outputCamera == null 
            || playerBody == null 
            || playerFocus == null
            || movementBasis == null 
            || exploration == null 
            || puzzle == null
            || combat == null 
            || recruitment == null)
        {
            Debug.LogError("Add the Brain, refrences, and all four camera rigs you dum dum!", this);
            enabled = false;
            return;
        }

        if (combat.Rig == null || recruitment.Rig == null)
        {
            Debug.LogError("Add the combat and recruitment shot scrips on their rigs.", this);
            enabled = false;
            return;
        }

        orbit = exploration.GetComponent<CinemachineOrbitalFollow>();

        if (orbit == null)
        {
            Debug.LogError("Add orbital follow to the explore cam.", exploration);
            ready = true;
        }

        ConfigureOrbit();
        movementBasis.rotation = YawFrom(playerBody.transform.forward, Quaternion.identity);
        ready = true;
    }



    private void OnEnable()
    {
        if (!ready) 
            return;

        previousUpdateMethod = brain.UpdateMethod;
        previousBlendUpdateMethod = brain.BlendUpdateMethod;
        previousLensSettings = brain.LensModeOverride;
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;

        // One update after the player motor and before sheep aim.. soo
        // the aim ray using the last frame's camera on a blend frame!
        brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;
        brain.BlendUpdateMethod = CinemachineBrain.BrainUpdateMethods.LateUpdate;

        brain.LensModeOverride = new CinemachineBrain.LensModeOverrideSettings
        {
            Enabled = true,
            DefaultMode = LensSettings.OverrideModes.Perspective
        };

        cursorPolicyApplied = false;
        selectedCamera = null;
        SelectRig(CameraForMode());
    }



    private void OnDisable()
    {
        if (!ready) 
            return;
        
        if (brain != null)
        {
            brain.UpdateMethod = previousUpdateMethod;
            brain.BlendUpdateMethod = previousBlendUpdateMethod;
            brain.LensModeOverride = previousLensSettings;
        }

        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
    }



    private void OnApplicationFocus(bool focus)
    {
        // Mr. Unity can release the mouse when the window loses focur.
        cursorPolicyApplied = false;
        skipNextLook = true;
        ResetRecenter();
    }



    public void SetInput(Vector2 mouseDelta, Vector2 moveInput, bool lockPressed, 
        bool inspectPressed)
    {
        lookDelta = mouseDelta;
        bool nextMoving = moveInput.sqrMagnitude > 0.0025f;

        if (nextMoving && !moving) 
            ResetRecenter();

        moving = nextMoving;
        toggleLock = lockPressed;
        inspectHeld = inspectPressed;
    }



    public void SetInterfaceOpen(bool open)
    {
        if (interfaceOpen == open)
            return;

        interfaceOpen = open;
        ResetRecenter();

        if (open)
            recruitment.Stop();
    }



    public void SetSheepAim(bool active)
    {
        if (sheepAim == active)
            return;

        sheepAim = active;
        ResetRecenter();
    }



    public bool EnterPuzzle(PuzzleCameraRoom nextRoom)
    {
        if (!CanReceiveRequests() || nextRoom == null || nextRoom.Overview == null)
            return false;

        if (room == nextRoom)
            return true;

        recruitment.Stop();
        currentRoomPose = room.Overview;
        activeWallPose = null;
        ResetFacingCandidate();
        PlaceRig(puzzle, currentRoomPose);
        ResetRecenter();
        return true;
    }



    public void ExitPuzzle(PuzzleCameraRoom owner)
    {
        if (room == null || room != owner)
            return;

        room = null;
        requestedWallPose = null;
        activeWallPose = null;
        recruitment.Stop();
        ResetRecenter();
    }



    public void SetWallView(PuzzleCameraRoom owner, Transform view)
    {
        if (room == null || room != owner)
            return;

        requestedWallPose = view;
        ResetFacingCandidate();
    }



    public bool EnterCombat(Transform owner, Bounds localBounds)
    {
        if (!CanReceiveRequests() || owner == null)
        return false;

        bool changedArena = Arena != owner;
        combat.Begin(owner, localBounds, outputCamera.aspect);

        if (changedArena)
        {
            recruitment.Stop();
            ResetRecenter();
        }

        return true;
    }



    public void SetCombatBounds(Transform owner, Bounds localBounds)
    {
        if (Arena != null && Arena == owner)
            combat.SetBounds(localBounds);

    }



    public void SetCombatVolleyActive(Transform owner, bool active)
    {
        if (Arena != null && Arena == owner) 
            combat.SetVolleyActive(active);
    }



    public void ExitCombat(Transform owner)
    {
        if (Arena == null || Arena != owner)
            return;

        combat.End();
        ResetRecenter();
    }



    public bool TryPlayRecruitment(Transform sheepFocus, bool special)
    {
        if (!CanReceiveRequests()
            || sheepFocus == null
            || !Grounded
            || interfaceOpen
            || Arena != null
            || RecruitPlaying
            || sheepAim
            || inspectHeld
            || requestedWallPose != null
            || activeWallPose != null
            || !IsSettled(selectedCamera))
            return false;

        return recruitment.TryBegin(outputCamera, playerFocus, sheepFocus, special);
    }



    private void LateUpdate()
    {
        if (!ready)
            return;

        float dt = Time.deltaTime;

        if (RecruitPlaying && (!Grounded || interfaceOpen))
            recruitment.Stop();

        CameraMode mode = Mode;
        ApplyCursor(mode);

        switch (mode)
        {
            case CameraMode.Exploration:
                UpdateExploration(dt);
                break;
            case CameraMode.Puzzle:
                UpdatePuzzle(dt);
                break;
            case CameraMode.Combat:
                combat.Tick(dt, outputCamera.aspect, IsSettled(combat.Rig));
                break;
            case CameraMode.Recruitment:
                recruitment.Tick(dt);
                if (!RecruitPlaying)
                    ResetRecenter();
                break;
        }

        // Recruitment driver can finish on this frame
        SelectRig(CameraForMode());

        if (mode != Mode)
            ApplyCursor(Mode);

        brain.ManualUpdate();
        UpdateMovementBasis();

        // If input reader is off, and old mouse delta should NEVErKSJDFOSI! Be repeated.
        lookDelta = Vector2.zero;
        toggleLock = false;
    }



    private void ConfigureOrbit()
    {
        exploration.Follow = playerFocus;

        orbit.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
       
        orbit.TrackerSettings.BindingMode = BindingMode.WorldSpace;
        
        orbit.HorizontalAxis.Range = new Vector2(-180f, 180f);
        orbit.HorizontalAxis.Wrap = true;

        orbit.VerticalAxis.Range = new Vector2(MinPitch, MaxPitch);
        orbit.VerticalAxis.Wrap = false;

        orbit.RadialAxis.Value = 1f;

        // This script owns the idel timer, including aim and jump gates.
        orbit.HorizontalAxis.Recentering.Enabled = false;
        orbit.VerticalAxis.Recentering.Enabled = false;
        orbit.RadialAxis.Recentering.Enabled = false;

        orbit.HorizontalAxis.Value = Mathf.DeltaAngle(0f, playerBody.transform.eulerAngles.y);

        orbit.VerticalAxis.Value = homePitch;
    }



    private void UpdateExploration(float dt)
    {
        if (toggleLock && !interfaceOpen && Application.isFocused)
        {
            angleLocked = !angleLocked;
            ResetRecenter();
        }

        // An unlocked pointner belongs to sheep aiming or UI. Kill both 
        // orbit and recenter to the pointers ray stays happy.
        if (interfaceOpen || sheepAim || inspectHeld || Application.isFocused 
            || Cursor.lockState != CursorLockMode.Locked || !IsSettled(exploration))
        {
            ResetRecenter();
            return;
        }

        if (skipNextLook)
        {
            skipNextLook = false;
            return;
        }

        if (angleLocked)
            return;

        if (lookDelta.sqrMagnitude > 0.0001f)
        {
            ResetRecenter();

            float yaw = orbit.HorizontalAxis.Value + lookDelta.x * mouseSensitivity;
            float verticalSign = invertVerticalLook ? 1f : -1f;
            float pitch = orbit.VerticalAxis.Value + lookDelta.y * mouseSensitivity * verticalSign;

            orbit.HorizontalAxis.Value = Mathf.DeltaAngle(0f, yaw);
            orbit.VerticalAxis.Value = Mathf.Clamp(pitch, MinPitch, MaxPitch);

            return;
        }

        // Player still owns manual look in the air, only the auto return waits for a landing.
        if (!autoRecenter || !Grounded)
        {
            ResetRecenter();
            return;
        }

        idleTime += dt;

        if (idleTime < recenterDelay)
            return;

        if (!recenterStarted)
        {
            // Take a heading sample, otherwise it might steer player in a circle. 
            recenterStarted = true;
            recenterYaw = playerBody.transform.eulerAngles.y;
        }

        float step = recenterSpeed * dt;

        orbit.HorizontalAxis.Value = Mathf.DeltaAngle(0f,
            Mathf.MoveTowardsAngle(orbit.HorizontalAxis.Value, recenterYaw, step));
        orbit.VerticalAxis.Value = Mathf.MoveTowards(orbit.VerticalAxis.Value, homePitch, step);
    }



    private void ResetRecenter()
    {
        idleTime = 0f;
        recenterStarted = false;
    }



    private void UpdatePuzzle(float dt)
    {
        // A jump of active sheepy aim hold the current view... wall shots should
        // be requested before player reaches lip.
        if (!Grounded || sheepAim || inspectHeld || interfaceOpen)
        {
            ResetFacingCandidate();
            return;
        }

        if (activeWallPose != requestedWallPose)
        {
            activeWallPose = requestedWallPose;
            ResetFacingCandidate();
        }

        if (activeWallPose == null)
            UpdatePuzzleFacing(dt);

        Transform target = activeWallPose != null ? activeWallPose : currentRoomPose;

        if (target == null)
            target = room.Overview;

        if (target == null)
            return;

        Transform rig = puzzle.transform;
        float blend = CameraFramingMath.DampingStep(dt, puzzleTurnTime);
        Vector3 position = Vector3.Lerp(rig.position, target.position, blend);
        Quaternion rotation = Quaternion.Slerp(rig.rotation, target.rotation, blend);

        rig.SetPositionAndRotation(position, rotation);
    }



    private void UpdatePuzzleFacing(float dt)
    {
        Transform best = room.ChooseFacingView(playerBody.transform.forward, currentRoomPose);

        if (best == currentRoomPose || best == null)
        {
            ResetFacingCandidate();
            return;
        }

        // A new angle has to stay best for a little bit, so it won't flib back and forth
        if (best != facingCandidate)
        {
            facingCandidate = best;
            candidateTime = 0f;
        }

        candidateTime += dt;

        if (candidateTime < puzzleFacingHold)
            return;

        currentRoomPose = best;
        ResetFacingCandidate();
    }



    private void ResetFacingCandidate()
    {
        facingCandidate = null;
        candidateTime = 0f;
    }



    private void ApplyCursor(CameraMode mode)
    {
        bool wantLock = Application.isFocused && !interfaceOpen && mode == CameraMode.Exploration
            && !inspectHeld && !sheepAim;

        bool wantVisible = Application.isFocused && (interfaceOpen || mode == CameraMode.Puzzle
            || (mode == CameraMode.Exploration && (inspectHeld || sheepAim)));

        // Apply on a policy change... so pressing escape can still release the cursor
        // in the editor without the script grabbing the little bugger every frame.
        if (cursorPolicyApplied && wantedCursorLock == wantLock && wantedCursorVisible == wantVisible)
            return;

        cursorPolicyApplied = true;
        wantedCursorLock = wantLock;
        wantedCursorVisible = wantVisible;
        Cursor.lockState = wantLock ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = wantVisible;
        skipNextLook = true;
    }



    private void UpdateMovementBasis()
    {
        if (Mode == CameraMode.Exploration && IsSettled(exploration))
        {
            // Hold the  movement axes during an auto swing if the player
            // was already moving ... manual mouse shit still works
            if (!moving || !recenterStarted)
                movementBasis.rotation = YawFrom(outputCamera.transform.forward, movementBasis.rotation);
            return;
        }

        if (Mode == CameraMode.Puzzle && Grounded && !moving && IsSettled(puzzle))
        {
            // Only change the movement axes between input stuff. If player holds W
            // or an jump... it keeps the same world direction through a pan.
            Transform reference = room.MovementReference;
            Vector3 forward = reference != null ? reference.forward : outputCamera.transform.forward;
            movementBasis.rotation = YawFrom(forward, movementBasis.rotation);
        }
    }



    private bool CanReceiveRequests() => ready && isActiveAndEnabled;



    private bool IsSettled(CinemachineCamera rig) => rig != null
        && (brain.ActiveVirtualCamera as CinemachineCamera) == rig
        && !brain.IsBlending;



    private CinemachineCamera CameraForMode()
    {
        switch (Mode)
        {
            case CameraMode.Puzzle:
                return puzzle;
            case CameraMode.Combat:
                return combat.Rig;
            case CameraMode.Recruitment:
                return recruitment.Rig;
            default:
                return exploration;
        }
    }



    private void SelectRig(CinemachineCamera next)
    {
        if (selectedCamera == next)
            return;

        exploration.Priority = StandbyPriority;
        puzzle.Priority = StandbyPriority;
        combat.Rig.Priority = StandbyPriority;
        recruitment.Rig.Priority = StandbyPriority;
       
        selectedCamera = next;
        next.Priority = LivePriority;
    }



    private static void PlaceRig(CinemachineCamera rig, Transform marker)
    {
        rig.transform.SetPositionAndRotation(marker.position, marker.rotation);
    }



    private static Quaternion YawFrom(Vector3 forward, Quaternion fallback)
    {
        Vector3 flat = Vector3.ProjectOnPlane(forward, Vector3.up);
        return flat.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(flat, Vector3.up) : fallback;
    }
}