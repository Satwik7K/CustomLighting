using UnityEngine;

/// Drives the playground: which shape is shown, which lighting-model material is used,
/// and which parameter sliders are visible. Put it on any empty GameObject.
///
/// Each lighting model gets its own runtime COPY of its material, so slider changes
/// never touch your material assets on disk, and every model remembers its own settings.
public class PlaygroundController : MonoBehaviour
{
    [Header("Shapes (same order as the Shape dropdown)")]
    public GameObject[] shapes;

    [Header("Lighting-model materials (same order as the Model dropdown)")]
    public Material[] modelMaterials;

    [Tooltip("Carry the base color over when switching lighting models")]
    public bool keepBaseColor = true;

    const string BaseColorName = "_BaseColor";

    Material[] runtimeMaterials;
    ParameterSlider[] sliders;
    int shapeIndex;
    int modelIndex;

    public Material CurrentMaterial => runtimeMaterials[modelIndex];

    void Awake()
    {
        if (modelMaterials == null || modelMaterials.Length == 0 || shapes == null || shapes.Length == 0)
        {
            Debug.LogError("PlaygroundController: assign at least one shape and one material.", this);
            enabled = false;
            return;
        }

        runtimeMaterials = new Material[modelMaterials.Length];
        for (int i = 0; i < modelMaterials.Length; i++)
            runtimeMaterials[i] = new Material(modelMaterials[i]);
    }

    void Start()
    {
        // Include inactive objects, because sliders for other models start hidden.
        sliders = FindObjectsByType<ParameterSlider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (ParameterSlider s in sliders) s.Init(this);
        Refresh();
    }

    void OnDestroy()
    {
        if (runtimeMaterials == null) return;
        foreach (Material m in runtimeMaterials)
            if (m != null) Destroy(m);
    }

    // Dropdown -> On Value Changed -> Dynamic int
    public void SetShape(int index)
    {
        shapeIndex = Mathf.Clamp(index, 0, shapes.Length - 1);
        Refresh();
    }

    // Dropdown -> On Value Changed -> Dynamic int
    public void SetModel(int index)
    {
        int newIndex = Mathf.Clamp(index, 0, runtimeMaterials.Length - 1);

        if (keepBaseColor)
        {
            Material from = runtimeMaterials[modelIndex];
            Material to = runtimeMaterials[newIndex];
            if (from.HasProperty(BaseColorName) && to.HasProperty(BaseColorName))
                to.SetColor(BaseColorName, from.GetColor(BaseColorName));
        }

        modelIndex = newIndex;
        Refresh();
    }

    void Refresh()
    {
        Material current = CurrentMaterial;

        for (int i = 0; i < shapes.Length; i++)
        {
            shapes[i].SetActive(i == shapeIndex);

            // Imported models can have several renderers and material slots, so fill every slot.
            foreach (Renderer r in shapes[i].GetComponentsInChildren<Renderer>(true))
            {
                Material[] slots = new Material[r.sharedMaterials.Length];
                for (int s = 0; s < slots.Length; s++) slots[s] = current;
                r.sharedMaterials = slots;
            }
        }

        if (sliders != null)
            foreach (ParameterSlider s in sliders) s.Refresh(current);
    }
}