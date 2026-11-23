using UnityEngine;

/// <summary>
/// A simple flashlight (F). Not in the GDD, added because the Archive is very dark.
/// It flickers when the Curator is close, which warns the player.
/// Setup: put on the Main Camera. It creates its own spot light if none is assigned.
/// </summary>
public class Flashlight : MonoBehaviour
{
    [SerializeField] Light beam;
    [SerializeField] KeyCode toggleKey = KeyCode.F;
    [SerializeField] float intensity = 2.2f;
    [SerializeField] float range = 16f;
    [SerializeField] float spotAngle = 55f;
    [SerializeField] float flickerDistance = 9f;
    [SerializeField] AudioClip clickSound;

    bool on = true;
    AudioSource audioSource;

    void Awake()
    {
        if (beam == null)
        {
            GameObject go = new GameObject("Flashlight Beam");
            go.transform.SetParent(transform, false);
            beam = go.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.color = new Color(1f, 0.95f, 0.8f);
            beam.intensity = intensity;
            beam.range = range;
            beam.spotAngle = spotAngle;
            beam.shadows = LightShadows.Soft;
        }

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 0f;
    }

    void Update()
    {
        if (PauseMenu.Paused || UIFocus.Active || PlayerHealth.Frozen) return;

        if (Input.GetKeyDown(toggleKey))
        {
            on = !on;
            if (clickSound != null) audioSource.PlayOneShot(clickSound, 0.6f);
        }

        if (beam == null) return;
        beam.enabled = on;
        if (!on) return;

        float level = intensity;
        float nearest = float.MaxValue;
        foreach (CuratorAI c in CuratorAI.All)
        {
            if (c == null) continue;
            nearest = Mathf.Min(nearest, Vector3.Distance(c.transform.position, transform.position));
        }

        if (nearest < flickerDistance)
        {
            float closeness = 1f - nearest / flickerDistance;
            if (Random.value < closeness * 0.5f) level *= Random.Range(0.1f, 0.7f);
        }
        beam.intensity = level;
    }
}
