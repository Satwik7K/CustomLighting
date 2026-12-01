using UnityEngine;
using UnityEngine.UI;

/// Connects one UI Slider to one shader property on the CURRENT lighting-model material.
/// - Slider range is read from the shader's Range(...) declaration automatically.
/// - The row hides itself when the current shader doesn't have this property.
/// - When you switch models, the slider shows that material's own current value.
///
/// Put this on the Slider object, or on a parent "row" object that contains the label and the Slider.
public class ParameterSlider : MonoBehaviour
{
    public enum Kind { Float, ColorR, ColorG, ColorB }

    [Tooltip("Exact shader property name, e.g. _Shininess (must match the Properties block)")]
    public string propertyName;

    [Tooltip("Float = a normal number property. ColorR/G/B = one channel of a Color property.")]
    public Kind kind = Kind.Float;

    [Tooltip("Snap to whole numbers (useful for _Bands)")]
    public bool wholeNumbers;

    [Tooltip("The object to hide when this property doesn't exist on the current shader. " +
             "Leave empty to use this object.")]
    public GameObject row;

    Slider slider;
    PlaygroundController controller;
    bool refreshing;

    public void Init(PlaygroundController owner)
    {
        controller = owner;
        slider = GetComponentInChildren<Slider>(true);
        if (row == null) row = gameObject;
        if (slider == null)
        {
            Debug.LogError("ParameterSlider: no Slider found on or under " + name, this);
            return;
        }
        slider.onValueChanged.AddListener(OnSliderChanged);
    }

    public void Refresh(Material m)
    {
        if (slider == null) return;

        bool has = m.HasProperty(propertyName);
        row.SetActive(has);
        if (!has) return;

        // Changing min/max/wholeNumbers can fire onValueChanged, which would overwrite the
        // material with a stale value, so ignore callbacks while we update the slider.
        refreshing = true;

        if (kind == Kind.Float)
        {
            int index = m.shader.FindPropertyIndex(propertyName);
            if (index >= 0 && m.shader.GetPropertyType(index) == UnityEngine.Rendering.ShaderPropertyType.Range)
            {
                Vector2 limits = m.shader.GetPropertyRangeLimits(index);
                slider.minValue = limits.x;
                slider.maxValue = limits.y;
            }
            slider.wholeNumbers = wholeNumbers;
            slider.SetValueWithoutNotify(m.GetFloat(propertyName));
        }
        else
        {
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            Color c = m.GetColor(propertyName);
            float value = kind == Kind.ColorR ? c.r : kind == Kind.ColorG ? c.g : c.b;
            slider.SetValueWithoutNotify(value);
        }

        refreshing = false;
    }

    void OnSliderChanged(float value)
    {
        if (refreshing || controller == null) return;

        Material m = controller.CurrentMaterial;
        if (!m.HasProperty(propertyName)) return;

        if (kind == Kind.Float)
        {
            m.SetFloat(propertyName, value);
            return;
        }

        Color c = m.GetColor(propertyName);
        if (kind == Kind.ColorR) c.r = value;
        else if (kind == Kind.ColorG) c.g = value;
        else c.b = value;
        m.SetColor(propertyName, c);
    }
}