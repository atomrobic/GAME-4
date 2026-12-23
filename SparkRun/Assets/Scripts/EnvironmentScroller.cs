using UnityEngine;

/// <summary>Endless-highway recycling: the truck drives forward forever, so finished 60 m road segments are
/// lifted from behind and moved to the front. Horizon objects (hills, clouds) simply keep their offset
/// ahead of the truck so the world never runs out.</summary>
public class EnvironmentScroller : MonoBehaviour
{
    public static EnvironmentScroller Instance { get; private set; }

    public Transform truck;
    public float segmentLength = 60f;
    public Transform[] segments;   // ordered back to front at start; each root sits at its centre z
    public Transform[] followers;  // distant hills / clouds that should stay ahead of the truck

    float[] followerOffsets;
    float maxZ;
    int recycled;

    public int RecycledCount => recycled;

    void Awake()
    {
        Instance = this;
        if (truck == null)
        {
            var tc = FindFirstObjectByType<TruckController>();
            if (tc != null) truck = tc.transform;
        }
        followerOffsets = new float[followers != null ? followers.Length : 0];
    }

    void Start()
    {
        if (truck == null) return;
        float tz = truck.position.z;
        maxZ = float.NegativeInfinity;
        if (segments != null)
            for (int i = 0; i < segments.Length; i++)
                if (segments[i] != null && segments[i].position.z > maxZ) maxZ = segments[i].position.z;
        if (followers != null)
            for (int i = 0; i < followers.Length; i++)
                if (followers[i] != null) followerOffsets[i] = followers[i].position.z - tz;
    }

    public void LateUpdate()
    {
        if (truck == null) return;
        float tz = truck.position.z;

        if (segments != null)
        {
            float half = segmentLength * 0.5f;
            for (int i = 0; i < segments.Length; i++)
            {
                var s = segments[i];
                if (s == null) continue;
                // Recycle once the whole segment is 50 m behind the truck.
                if (s.position.z + half < tz - 50f)
                {
                    maxZ += segmentLength;
                    s.position = new Vector3(s.position.x, s.position.y, maxZ);
                    recycled++;
                }
            }
        }

        if (followers != null)
        {
            for (int i = 0; i < followers.Length; i++)
            {
                var f = followers[i];
                if (f == null) continue;
                var p = f.position;
                p.z = tz + followerOffsets[i];
                f.position = p;
            }
        }
    }
}
