using UnityEngine;
using UnityEngine.SocialPlatforms.Impl;



[DisallowMultipleComponent]



public sealed class PuzzleCameraRoom : MonoBehaviour
{
    [SerializeField] private Transform overview;
    [Tooltip("Optional!!! Local +Z is a world movement Up/Q while in this room.")]
    [SerializeField] private Transform movementReference;
    [Tooltip("Optional!!! wide views facing diffrenct sections of the room.")]
    [SerializeField] private Transform[] facingViews;
    [Tooltip("New views need to beat the current view by this much.")]
    [SerializeField, Range(0f, 0.8f)] private float facingMargin = 0.18f;


    public Transform Overview => overview;
    public Transform MovementReference => movementReference;



    internal Transform ChooseFacingView(Vector3 facing, Transform current)
    {
        if (overview == null)
            return current;

        // No new transform, list or sort is needed!! Rooms only need a handful
        // of views and an occcccassssional stable facing change.
        Vector3 flatFacing = Vector3.ProjectOnPlane(facing, Vector3.up).normalized;
        Transform bestView = overview;
        float bestScore = Score(overview, flatFacing);

        if (facingViews != null)
        {
            foreach (Transform view in facingViews)
            {
                if (view == null)
                    continue;

                float score = Score(view, flatFacing);

                if (score <= bestScore)
                    continue;

                bestView = view;
                bestScore = score;
            }
        }

        if (current != null && bestScore < Score(current, flatFacing) + facingMargin)
            return current;

        return bestView;
    }



    private static float Score(Transform view, Vector3 facing)
    {
        // choose a shot that looks broadly in the direction the player is facing...
        // the tilt of the cam does not count.
        Vector3 viewForward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
        return Vector3.Dot(viewForward, facing);
    }    
}
