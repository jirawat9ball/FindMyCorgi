using System.Collections;
using UnityEngine;

public class HintCircleEffect : MonoBehaviour
{
    private SpriteRenderer sr;
    private Coroutine loopCoroutine;

    private void Awake()
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
    }

    public void Play(Sprite[] frames, float fps)
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (loopCoroutine != null) StopCoroutine(loopCoroutine);
        gameObject.SetActive(true);
        loopCoroutine = StartCoroutine(LoopRoutine(frames, fps));
    }

    public void Stop()
    {
        if (loopCoroutine != null)
        {
            StopCoroutine(loopCoroutine);
            loopCoroutine = null;
        }
        gameObject.SetActive(false);
    }

    private IEnumerator LoopRoutine(Sprite[] frames, float fps)
    {
        int index = 0;
        float delay = fps > 0 ? (1f / fps) : 0.1f;
        while (true)
        {
            if (sr != null && frames != null && frames.Length > 0)
            {
                sr.sprite = frames[index];
                index = (index + 1) % frames.Length;
            }
            yield return new WaitForSeconds(delay);
        }
    }

    private void OnDisable()
    {
        if (loopCoroutine != null)
        {
            StopCoroutine(loopCoroutine);
            loopCoroutine = null;
        }
    }
}

