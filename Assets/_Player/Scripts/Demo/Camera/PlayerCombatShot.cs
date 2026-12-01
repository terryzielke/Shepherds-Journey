using UnityEngine;
using Unity.Cinemachine;
using UnityEngine.InputSystem.Utilities;



[DisallowMultipleComponent]
[RequireComponent(typeof(CinemachineCamera))]



public sealed class PlayerCombatShot : MonoBehaviour
{
    [SerializeField] private bool orthographic = true;
    [SerializeField, Range(0.5f, 0.95f)] private float screenFill = 0.80f;
    [SerializeField, Min(0.1f)] private float minimumHalfHeight = 3f;
    [SerializeField, Min(1f)] private float overheadHeight = 18f;
    [SerializeField, Range(25f, 65f)] private float perspectiveFieldOfView = 42f;
    [SerializeField, Min(0.05f)] private float reframeTime = 0.54f;


    private Bounds pendingBounds;
    private Vector2 viewCenter;
    private float viewHalfHeight;
    private float planeHeight;
    private bool volleyActive;
    private Vector3 arenaOrigin;
    private Quaternion arenaYaw;
    private Quaternion overheadRotation;


    // The arena is stationary during combay, geometry and lens only
    // need to be sent to Cine.M. when the framing solution changes.
    private bool poseWritten;
    private Vector2 writtenCenter;
    private float writtenSize;
    private bool writtenOrthographic;


    internal CinemachineCamera Rig { get; private set; }
    internal Transform Arena { get; private set; }
    internal bool UsesOrthographic => orthographic;



    private void Awake()
    {
        Rig = GetComponent<CinemachineCamera>();
    }



    internal void Begin(Transform owner, Bounds localBounds, float aspect)
    {
        pendingBounds = localBounds;

        if (Arena == owner)
            return;

        Arena = owner;
        arenaOrigin = owner.position;
        Vector3 forward = Vector3.ProjectOnPlane(owner.forward, Vector3.up);

        if (forward.sqrMagnitude < 0.0001f)
            forward = Vector3.forward;

        arenaYaw = Quaternion.LookRotation(forward, Vector3.up);
        overheadRotation = Quaternion.LookRotation(Vector3.down, arenaYaw * Vector3.forward);
        poseWritten = false;

        // the comabt system's arena uses local +X towards the wold and local
        // +Z towards the up end of the player/sheepy arc. Local Y is floor.
        planeHeight = localBounds.center.y;
        viewCenter = CameraFramingMath.PlanePoint(localBounds.center);
        viewHalfHeight = RequiredSize(viewCenter, aspect);
        
        volleyActive = false;
        WritePose(false);
    }



    internal void SetBounds(Bounds localBounds)
    {
        // combat builds these bounds from the no. of sheep in herd (normal sheep)...
        // so how much space can sheep, player and wolf actually take up.
        pendingBounds = localBounds;
    }



    internal void SetVolleyActive(bool active)
    {
        // combat sets this from the start of windup until the projectile is done
        volleyActive = active;
    }



    internal void Tick(float deltaTime, float aspect, bool blendFinihsed)
    {
        if (Arena == null)
            return;

        if (!volleyActive)
        {
            Vector2 targetCenter = CameraFramingMath.PlanePoint(pendingBounds.center);
            float step = CameraFramingMath.DampingStep(deltaTime, reframeTime);
            float targetSize = RequiredSize(targetCenter, aspect);

            viewCenter = (targetCenter - viewCenter).sqrMagnitude < 0.0004f
                ? targetCenter : Vector2.Lerp(viewCenter, targetCenter, step);

            float easedSize = Mathf.Abs(targetSize - viewHalfHeight) < 0.02f
                ? targetSize : Mathf.Lerp(viewHalfHeight, targetSize, step);

            // Zooming inward is gradual, If the viewport needs more room
            // this makes sure the current view fits before starting another volley.
            viewHalfHeight = Mathf.Max(easedSize, RequiredSize(viewCenter, aspect));
        }

        // Rise in perspective, Change projection at the end of the blend when both
        // lenses see the same-sized patch of the floor.
        WritePose(orthographic && blendFinihsed);
    }



    internal bool IsFramedFor(float aspect)
    {
        Vector2 center = CameraFramingMath.PlanePoint(pendingBounds.center);

        return (center - viewCenter).sqrMagnitude < 0.0025f
            && Mathf.Abs(viewHalfHeight - RequiredSize(center, aspect)) < 0.05f;
    }



    internal void End()
    {
        if (Arena == null)
            return;

        WritePose(false);
        Arena = null;
        volleyActive = false;
    }



    private float RequiredSize(Vector2 center, float aspect)
    {
        return CameraFramingMath.RequiredHalfHeight(pendingBounds, center, aspect, 
            screenFill, minimumHalfHeight);
    }



    private void WritePose(bool useOrtho)
    {
        if (poseWritten && writtenCenter.Equals(viewCenter) && writtenSize == viewHalfHeight
            && writtenOrthographic == useOrtho)
            return;

        Vector3 localCenter = new Vector3(viewCenter.x, planeHeight, viewCenter.y);
        Vector3 center = arenaOrigin + arenaYaw * localCenter;

        float height = orthographic
            ? overheadHeight
            : viewHalfHeight
            / Mathf.Tan(perspectiveFieldOfView * 0.5f * Mathf.Deg2Rad);

        LensSettings lens = Rig.Lens;
        lens.OrthographicSize = viewHalfHeight;

        lens.FieldOfView = orthographic
            ? 2f * Mathf.Atan(viewHalfHeight / height) * Mathf.Rad2Deg
            : perspectiveFieldOfView;

        lens.ModeOverride = useOrtho
            ? LensSettings.OverrideModes.Orthographic
            : LensSettings.OverrideModes.Perspective;

        Rig.Lens = lens;

        transform.SetPositionAndRotation(center + Vector3.up * height, overheadRotation);

        poseWritten = true;
        writtenCenter = viewCenter;
        writtenSize = viewHalfHeight;
        writtenOrthographic = useOrtho;
    }
}
