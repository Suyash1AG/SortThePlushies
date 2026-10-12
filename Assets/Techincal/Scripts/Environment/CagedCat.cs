using System.Collections;
using UnityEngine;

public class CagedCat : MonoBehaviour
{
    [SerializeField] private AudioSource meowAudioSource;
    [SerializeField] private AudioClip[] meowClips;
    [SerializeField] private GameObject cagedCat, cageGate;

    private bool isCaged = true;
    private WaitForSeconds waitForTwentySeconds = new WaitForSeconds(20f);

    private void Start()
    {
        StartCoroutine(DoMeow());
    }

    private IEnumerator DoMeow()
    {
        if (!isCaged || meowClips != null || meowClips.Length != 0 || meowAudioSource != null)
        {
            AudioClip clip = meowClips[Random.Range(0, meowClips.Length)];
            meowAudioSource.pitch = Random.Range(0.9f, 1.1f);
            meowAudioSource.PlayOneShot(clip, 0.7f);
        }

        yield return waitForTwentySeconds;
        StartCoroutine(DoMeow());
    }

    public void ReleaseCat()
    {
        StopCoroutine(DoMeow());
        isCaged = false;
        cagedCat.SetActive(false);
        cageGate.SetActive(false);
    }
}
