using UnityEngine;



[DisallowMultipleComponent]



public sealed class DemoCameraArena : MonoBehaviour
{
    private const int MaxSheep = 10;
    private const float GaurdLimit = 3.4f;


    private readonly Transform[] sheep = new Transform[MaxSheep];
    private Transform actors;
    private Transform shepherd;
    private Transform wolf;
    private float gaurdPosition;



    public void ShowFormation(int count)
    {
        BuildActorsOnce();
        actors.gameObject.SetActive(true);

        count = Mathf.Clamp(count, 1, MaxSheep);

        for (int i = 0; i < sheep.Length; i++)
        {
            bool present = i < count;
            sheep[i].gameObject.SetActive(present);
            
            if (!present)
                continue;

            float z = (i - (count - 1) * 0.5f) * 1.75f;
            sheep[i].localPosition = new Vector3(-6.5f - 0.04f * z * z, 0.45f, z);
        }
    }



    public void MoveGuard(float input, float deltaTime)
    {
        if (shepherd == null)
            return;

        gaurdPosition = Mathf.Clamp(gaurdPosition = input * 7f * deltaTime, -GaurdLimit, GaurdLimit);
        shepherd.localPosition = new Vector3(-2.2f - 0.08f * gaurdPosition * gaurdPosition, 0.5f, gaurdPosition);

    }



    public bool RemoveSheep(bool fromEdge)
    {
        int selected = -1;
        float bestScore = float.NegativeInfinity;

        for (int i = 0; i < sheep.Length; i++)
        {
            if (sheep[i] == null || !sheep[i].gameObject.activeSelf)
                continue;

            float distanceFromMiddle = Mathf.Abs(sheep[i].localPosition.z);
            float score = fromEdge ? distanceFromMiddle : -distanceFromMiddle;

            if (score <= bestScore)
                continue;

            bestScore = score;
            selected = i;
        }

        if (selected < 0)
            return false;

        sheep[selected].gameObject.SetActive(false);
        return true;
    }



    public Bounds GetFramingBounds()
    {
        // Start with entire gaurd (player) ac, not just the players current spot.
        Bounds bounds = new Bounds(new Vector3(-2.8f, 0f, 0f),
            new Vector3(2.8f, 0f, (GaurdLimit + 0.65f) * 2f));

        IncludeDisc(ref bounds, wolf.localPosition, 0.9f);

        foreach (Transform item in sheep)
        {
            if (item.gameObject.activeSelf)
                IncludeDisc(ref bounds, item.localPosition, 0.6f);
        }

        return bounds;
    }



    public void HideFormation()
    {
        if (actors != null)
            actors.gameObject.SetActive(false);
    }



    private static void IncludeDisc( ref Bounds bounds, Vector3 center, float radius)
    {
        bounds.Encapsulate(new Vector3(center.x - radius, 0f, center.z - radius));
        bounds.Encapsulate(new Vector3(center.x + radius, 0f, center.z + radius));
    }



    private void BuildActorsOnce()
    {
        if (actors != null)
            return;

        actors = new GameObject("Demo Combat Sheep").transform;
        actors.SetParent(transform, false);

        // The standins get made once, then reused between tests. Their colliders are disabled so they
        // can't fuck up gameplay. 
        MaterialPropertyBlock colorBlock = new MaterialPropertyBlock();

        MakeMarker("Arena Board", PrimitiveType.Cube, 
            new Vector3(-0.25f, 0.12f, 0f),
            new Vector3(20f, 0.2f, 19f),
            new Color(0.12f, 0.19f, 0.17f), colorBlock);

        wolf = MakeMarker("Wolf", PrimitiveType.Capsule,
            new Vector3(6.2f, 0.26f, 0f),
            new Vector3(1.6f, 0.75f, 1.25f),
            new Color(0.82f, 0.24f, 0.17f), colorBlock);

        shepherd = MakeMarker("Gaurd", PrimitiveType.Cylinder, Vector3.zero,
            new Vector3(0.95f, 0.4f, 0.95f),
            new Color(0.27f, 0.83f, 0.17f), colorBlock);

        for (int i = 0; i < sheep.Length; i++)
            sheep[i] = MakeMarker("Sheep" + (i + 1), PrimitiveType.Sphere, Vector3.zero,
                new Vector3(0.95f, 0.9f, 0.9f),
                new Color(0.94f, 0.88f, 0.73f), colorBlock);
    }



    private Transform MakeMarker(string label, PrimitiveType shape, Vector3 position, Vector3 scale, Color color,
        MaterialPropertyBlock block)
    {
        GameObject marker = GameObject.CreatePrimitive(shape);

        marker.name = label;
        marker.transform.SetParent(actors, false);
        marker.transform.localPosition = position;
        marker.transform.localScale = scale;
        marker.GetComponent<Collider>().enabled = false;

        // URP uses BaseColor, built in standard materials use color, us a property block so the demo does
        // not create new materials each time.
        block.Clear();
        block.SetColor("_BaseColor", color);
        block.SetColor("_Color", color);
        marker.GetComponent<Renderer>().SetPropertyBlock(block);

        return marker.transform;
    }
}
