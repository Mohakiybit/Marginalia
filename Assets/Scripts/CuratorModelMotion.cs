using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Fake walk cycle for a model with no animations (Book Head Monster).
/// Bobs and sways with the Curator's speed, leans forward when he runs, and breathes when still.
/// Setup: the level builder adds it to the model automatically. Put it on the model child of the Curator.
/// </summary>
public class CuratorModelMotion : MonoBehaviour
{
    [SerializeField] float bobHeight = 0.07f;
    [SerializeField] float swayDegrees = 6f;
    [SerializeField] float leanDegrees = 14f;
    [SerializeField] float stepsPerMeter = 0.55f;

    NavMeshAgent agent;
    Vector3 baseLocalPos;
    Quaternion baseLocalRot;
    float phase;
    float lean;

    void Awake()
    {
        agent = GetComponentInParent<NavMeshAgent>();
        baseLocalPos = transform.localPosition;
        baseLocalRot = transform.localRotation;
    }

    void Update()
    {
        float speed = agent != null ? agent.velocity.magnitude : 0f;
        float moving = Mathf.Clamp01(speed / 1.5f);

        phase += speed * stepsPerMeter * 2f * Mathf.PI * Time.deltaTime;
        float breath = Mathf.Sin(Time.time * 1.6f) * 0.012f;

        float bob = Mathf.Abs(Mathf.Sin(phase)) * bobHeight * moving;
        float sway = Mathf.Sin(phase) * swayDegrees * moving;
        float targetLean = Mathf.Clamp01((speed - 2.5f) / 2f) * leanDegrees;
        lean = Mathf.Lerp(lean, targetLean, Time.deltaTime * 6f);

        transform.localPosition = baseLocalPos + new Vector3(0f, bob + breath, 0f);
        transform.localRotation = baseLocalRot * Quaternion.Euler(lean, 0f, sway);
    }
}
