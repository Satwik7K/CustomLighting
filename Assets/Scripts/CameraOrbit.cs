using UnityEngine;

/// Orbits the camera around a target at a fixed distance.
/// Hook SetAngle to a UI Slider (On Value Changed -> Dynamic float), range 0..360.
public class CameraOrbit : MonoBehaviour
{
    public Transform target;
    public float radius = 5f;
    [Range(0f, 80f)] public float elevationDeg = 25f;

    float angleDeg;

    void Start() { Apply(); }

    public void SetAngle(float degrees)     { angleDeg = degrees;     Apply(); }
    public void SetElevation(float degrees) { elevationDeg = degrees; Apply(); }
    public void SetRadius(float newRadius)  { radius = newRadius;     Apply(); }

    void Apply()
    {
        if (target == null) return;

        float a = angleDeg * Mathf.Deg2Rad;
        float e = elevationDeg * Mathf.Deg2Rad;

        // Point on a sphere of the given radius around the target.
        float horizontal = radius * Mathf.Cos(e);
        float height     = radius * Mathf.Sin(e);

        Vector3 offset = new Vector3(horizontal * Mathf.Sin(a), height, horizontal * Mathf.Cos(a));
        transform.position = target.position + offset;
        transform.LookAt(target);
    }

    // Lets you tweak radius / elevation in the Inspector while the game is running.
    void OnValidate() { if (Application.isPlaying) Apply(); }
}