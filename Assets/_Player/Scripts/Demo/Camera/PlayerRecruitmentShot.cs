using Unity.Cinemachine;
using UnityEngine;




[DisallowMultipleComponent]
[RequireComponent(typeof(CinemachineCamera))]



public sealed class PlayerRecruitmentShot : MonoBehaviour
{
    [Tooltip("Include solid Cam blockers. Exclude sheep, the player and triggers.")]
    [SerializeField] private LayerMask scenery;
    [SerializeField, Min(0.1f)] private float lensRadius = 0.22f;
    [SerializeField, Min(0.5f)] private float preferredDistance = 4.5f;
    [SerializeField, Min(0.1f)] private float subjectPadding = 0.65f;
    [SerializeField, Min(0.5f)] private float maxDistance = 8f;
    [SerializeField, Min(0.1f)] private float ordinaryDuration = 0.95f;
    [SerializeField, Min(0.1f)] private float specialDuration = 1.45f;


    private Transform player;
    private Transform sheep;
    private float startAngle;
    private float startElevation;
    private float startDistance;
    private float endDistance;
    private float sweep;
    private float duration;
    private float elapsed;


    internal bool IsPlaying { get; private set; }
    internal CinemachineCamera Rig { get; private set; }



    private void Awake()
    {
        Rig = GetComponent<CinemachineCamera>();
    }



    internal bool TryBegin(Camera renderedCamera, Transform playerAnchor, Transform sheepAnchor, 
        bool special)
    {
        // Herd supplies the visual anchor of the newly reqcruited sheepy. The orbit uses the actual
        // position of the sheep and player so it can play anywhere!
        player = playerAnchor;
        sheep = sheepAnchor;

        Vector3 center = Focus;
        Vector3 current = renderedCamera.transform.position - center;
        Vector3 flat = Vector3.ProjectOnPlane(current, Vector3.up);

        if (flat.sqrMagnitude < 0.01f)
            flat = Vector3.back;

        startAngle = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
        startElevation = Mathf.Clamp(Mathf.Atan2(current.y, flat.magnitude) * Mathf.Rad2Deg, 10f, 55f);

        // Fit a sphere around the sheep and player (anchors). Use the tighter side of the lens so a narrow
        // game window can still hold both of em. 
        float verticalAngle = Rig.Lens.FieldOfView * 0.5f * Mathf.Deg2Rad;
        float horizontalAngle = Mathf.Atan(Mathf.Tan(verticalAngle) * renderedCamera.aspect);

        float pairRadius = Vector3.Distance(player.position, sheep.position) * 0.5f + subjectPadding;
        float needed = pairRadius / Mathf.Max(0.05f, Mathf.Sin(Mathf.Min(verticalAngle, horizontalAngle)));

        endDistance = Mathf.Max(preferredDistance, needed);

        if (endDistance > maxDistance)
            return false;

        startDistance = Mathf.Clamp(current.magnitude, needed, maxDistance);
        duration = special ? specialDuration : ordinaryDuration;
        elapsed = 0f;

        // Try two sides of the enviroment, then try an in place angle if it is a tight room.
        // A blocked orbit can fall back to a held shot.
        float preferredSweep = special ? 70f : 38f;
        sweep = preferredSweep;

        if (!PathClear(center, sweep))
        {
            sweep = -preferredSweep;

            if (!PathClear(center, sweep))
            {
                sweep = 0f;

                if (!PathClear(center, sweep))
                    return false;
            }
        }

        IsPlaying = true;
        WritePose(center, Offset(0f, sweep));
        return true;
    }



    internal void Tick(float deltaTime)
    {
        if (!IsPlaying)
            return;

        if (player == null || sheep == null)
        {
            Stop();
            return;
        }

        elapsed += deltaTime;

        float progress = Mathf.Clamp01(elapsed / duration);
        Vector3 center = Focus;
        Vector3 offset = Offset(Mathf.SmoothStep(0f, 1f, progress), sweep);
    }



    internal void Stop()
    {
        IsPlaying = false;
        player = null;
        sheep = null;
    }



    private Vector3 Focus => (player.position + sheep.position) * 0.5f;



    private bool PathClear(Vector3 center, float angle)
    {
        Vector3 previous = Offset(0f, angle);

        for (int sample = 0; sample <= 4; sample++)
        {
            // A sight line check protects the duo, A sweep between samples also catches
            // blockers the curved path can cross.
            Vector3 next = Offset(sample / 4f, angle);

            if (Blocked(center, next) || Blocked(center + previous, next - previous))
                return false;

            previous = next;
        }

        return true;
    }



    private bool Blocked(Vector3 start, Vector3 offset)
    {
        float distance = offset.magnitude;

        return distance > 0.001f && Physics.SphereCast(start, lensRadius, offset / distance, out _,
            distance, scenery, QueryTriggerInteraction.Ignore);
    }



    private Vector3 Offset(float t, float angle)
    {
        float elevation = Mathf.Lerp(startElevation, 20f, t);
        float yaw = startAngle + angle * t;
        float distance = Mathf.Lerp(startDistance, endDistance, t);

        return Quaternion.Euler(-elevation, yaw, 0f) * Vector3.forward * distance;
    }



    private void WritePose(Vector3 center, Vector3 offset)
    {
        transform.SetPositionAndRotation(center + offset, Quaternion.LookRotation(-offset, Vector3.up));
    }

}
