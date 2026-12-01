using UnityEngine;

/// Rotates a Directional Light around the vertical axis.
/// Hook SetAngle to a UI Slider (On Value Changed -> Dynamic float), range 0..360.
public class LightRotator : MonoBehaviour
{
    [Tooltip("How steeply the light points downward (0 = horizontal, 90 = straight down)")]
    [Range(0f, 90f)] public float elevationDeg = 40f;

    [Tooltip("Slider value 0 starts with the light on the camera's side, slightly off to one side, " +
             "so the first view already shows shading, highlight and a terminator.")]
    public float yawOffsetDeg = 140f;

    float angleDeg;

    void Start() { Apply(); }

    public void SetAngle(float degrees)     { angleDeg = degrees;     Apply(); }
    public void SetElevation(float degrees) { elevationDeg = degrees; Apply(); }

    void Apply()
    {
        // Euler order here is (pitch, yaw, roll): pitch tilts the light downward, yaw spins it around Y.
        transform.rotation = Quaternion.Euler(elevationDeg, angleDeg + yawOffsetDeg, 0f);
    }

    void OnValidate() { if (Application.isPlaying) Apply(); }
}