using UnityEngine;

/// <summary>
/// Switches an object on once a progress flag is set or a counter is high enough
/// (the second Curator wakes up after the first bell part is found).
/// Put it on an object that is always active, such as "Managers".
/// </summary>
public class ActivateOnFlag : MonoBehaviour
{
    [SerializeField] GameObject target;
    [SerializeField] string flagName = "";
    [SerializeField] string counterName = "";
    [SerializeField] int counterAtLeast = 1;
    [SerializeField] float delaySeconds = 0f;
    [SerializeField] AudioClip sound;

    float timer = -1f;
    bool done;

    void Update()
    {
        if (done || target == null) return;

        bool met = (!string.IsNullOrEmpty(flagName) && GameProgress.HasFlag(flagName))
                || (!string.IsNullOrEmpty(counterName) && GameProgress.GetCounter(counterName) >= counterAtLeast);
        if (!met) return;

        if (timer < 0f) timer = delaySeconds;
        timer -= Time.deltaTime;
        if (timer > 0f) return;

        done = true;
        target.SetActive(true);
        if (sound != null) AudioSource.PlayClipAtPoint(sound, target.transform.position, 1f);
    }
}
