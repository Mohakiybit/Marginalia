using UnityEngine;

/// <summary>
/// Background sound for the Archive: a low looping drone plus random drips and creaks
/// that come from a random spot near the player (unsettling, and they hide the Curator's steps a little).
/// Setup: put on any object (for example Managers). Assign the clips.
/// </summary>
public class AmbientAudio : MonoBehaviour
{
    [SerializeField] AudioClip loop;
    [Range(0f, 1f)] [SerializeField] float loopVolume = 0.35f;
    [SerializeField] AudioClip[] oneShots;
    [SerializeField] Vector2 secondsBetween = new Vector2(6f, 16f);
    [SerializeField] float minDistance = 4f;
    [SerializeField] float maxDistance = 14f;
    [Range(0f, 1f)] [SerializeField] float oneShotVolume = 0.6f;

    Transform listener;
    AudioSource loopSource;
    float timer;

    void Start()
    {
        if (loop != null)
        {
            loopSource = gameObject.AddComponent<AudioSource>();
            loopSource.clip = loop;
            loopSource.loop = true;
            loopSource.spatialBlend = 0f;
            loopSource.volume = loopVolume;
            loopSource.Play();
        }
        timer = Random.Range(secondsBetween.x, secondsBetween.y);
    }

    void Update()
    {
        if (oneShots == null || oneShots.Length == 0 || PauseMenu.Paused) return;

        if (listener == null)
        {
            AudioListener l = FindUtil.First<AudioListener>();
            if (l != null) listener = l.transform;
            else return;
        }

        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = Random.Range(secondsBetween.x, secondsBetween.y);

        AudioClip clip = oneShots[Random.Range(0, oneShots.Length)];
        if (clip == null) return;

        Vector2 circle = Random.insideUnitCircle.normalized * Random.Range(minDistance, maxDistance);
        Vector3 pos = listener.position + new Vector3(circle.x, 0f, circle.y);
        AudioSource.PlayClipAtPoint(clip, pos, oneShotVolume);
    }
}
